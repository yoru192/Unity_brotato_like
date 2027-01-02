using System;
using System.Collections.Generic;
using System.Globalization;
using CodeBase.Data;
using CodeBase.Infrastructure.Factory;
using CodeBase.Infrastructure.Services.MetaProgress;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.ProgressService;
using CodeBase.Infrastructure.Services.SelectedLevel;
using CodeBase.Logic;
using CodeBase.StaticData;
using CodeBase.StaticData.Enemy;
using CodeBase.StaticData.MetaUpgrade;
using CodeBase.StaticData.Perk;
using UnityEngine;

namespace CodeBase.Infrastructure.Services.RunLogging
{
    public class RunLogService : IRunLogService
    {
        private const string PlayerIdKey = "RunLogPlayerId";
        private const string RunCountKey = "RunLogCount";
        private const float SlowFrame = 1f / 30f;

        private readonly IPersistentProgressService _persistentProgress;
        private readonly IStaticDataService _staticData;
        private readonly IMetaProgressService _metaProgress;
        private readonly ISelectedLevelService _selectedLevel;
        private readonly IGameFactory _gameFactory;
        private readonly RunLogFile _file;
        private readonly Func<float> _clock;

        private RunLogData _run;
        // The run's own progress: by the time an abandoned run is closed the game may already hold a new one.
        private PlayerProgress _progress;
        private WaveController _waves;
        private IRunProbe _probe;
        private ChoiceLog _choice;
        private float _choiceStart;
        private int _frames;
        private int _slowFrames;
        private List<string> _balance;

        /// <param name="file">Where to write; the player's data folder by default.</param>
        /// <param name="clock">Real seconds for the time of choices; screens stop the game time.</param>
        public RunLogService(IPersistentProgressService persistentProgress, IStaticDataService staticData,
            IMetaProgressService metaProgress, IProgressService progressService, ISelectedLevelService selectedLevel,
            IGameFactory gameFactory, RunLogFile file = null, Func<float> clock = null)
        {
            _persistentProgress = persistentProgress;
            _staticData = staticData;
            _metaProgress = metaProgress;
            _selectedLevel = selectedLevel;
            _gameFactory = gameFactory;
            _file = file ?? new RunLogFile();
            _clock = clock ?? (() => Time.unscaledTime);
            progressService.OnXpGained += OnXpGained;
        }

        public FightLog Fight { get; private set; }

        // ---------- Run ----------

        public void StartRun()
        {
            EndRun(RunOutcome.Left);
            Guard(() =>
            {
                DateTime now = DateTime.UtcNow;
                PlayerProgress progress = _persistentProgress.Progress;
                var run = new RunLogData
                {
                    playerId = PlayerId(),
                    playerRun = NextRunNumber(),
                    startedUtc = now.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
                    source = Application.isEditor ? "editor" : "build",
                    gameVersion = Application.version,
                    balanceLabel = BalanceVersion.Label,
                    hero = progress.worldData.selectedHero.ToString(),
                    metaUpgrades = BoughtUpgrades(),
                };

                _file.Begin(run, now);
                _progress = progress;
                _run = run;
            });

            // Apart from the rest: a run without the numbers is still worth keeping.
            Guard(() =>
            {
                if (_run == null) return;

                _balance ??= BalanceFingerprint.ReadGame();
                _run.balance = _balance;
                _run.balanceHash = BalanceFingerprint.Hash(_balance);
            });
            Save();
        }

        public void EndRun(string outcome)
        {
            if (_run == null) return;

            Guard(() =>
            {
                FinishChoice();
                if (outcome == RunOutcome.Died)
                    DescribeDeath();
                CloseFight(outcome == RunOutcome.Won || outcome == RunOutcome.Died ? outcome : RunOutcome.Left);
                _run.outcome = outcome;
            });
            Save();

            _run = null;
            _progress = null;
            _choice = null;
            _frames = 0;
            _slowFrames = 0;
            LeaveFight();
        }

        public void Save()
        {
            if (_run == null) return;

            Guard(() =>
            {
                RefreshFight();
                _run.runKills = _progress.runStats.kills;
                _run.relics = _progress.playerState.relics.ConvertAll(relic => relic.id.ToString());
                _run.slowFrameShare = _frames > 0 ? (float)_slowFrames / _frames : 0f;
                _file.Write(_run);
            });
        }

        private void DescribeDeath()
        {
            RunStats stats = _progress.runStats;
            DeathLog death = _run.death;
            death.killer = stats.hasAttacker ? stats.lastAttacker.ToString() : "Unknown";
            death.row = CurrentRow();
            death.wave = _waves != null ? _waves.currentWave : 0;
            _probe?.DescribeDeath(death);
        }

        private List<string> BoughtUpgrades()
        {
            var bought = new List<string>();
            foreach (MetaUpgradeStaticData upgrade in _staticData.GetAllMetaUpgrades())
            {
                int level = _metaProgress.GetUpgradeLevel(upgrade.id);
                if (level > 0)
                    bought.Add($"{upgrade.id} {level}");
            }

            return bought;
        }

        private static string PlayerId()
        {
            string id = PlayerPrefs.GetString(PlayerIdKey, string.Empty);
            if (!string.IsNullOrEmpty(id)) return id;

            id = "p-" + Guid.NewGuid().ToString("N").Substring(0, 4);
            PlayerPrefs.SetString(PlayerIdKey, id);
            return id;
        }

        private static int NextRunNumber()
        {
            int number = PlayerPrefs.GetInt(RunCountKey, 0) + 1;
            PlayerPrefs.SetInt(RunCountKey, number);
            PlayerPrefs.Save();
            return number;
        }

        // ---------- Fight ----------

        public void FightStarted()
        {
            if (_run == null) return;

            Guard(() =>
            {
                CloseFight(RunOutcome.Left);

                State state = _progress.playerState;
                Fight = new FightLog
                {
                    row = _selectedLevel.SelectedNode != null ? _selectedLevel.SelectedNode.Row : -1,
                    node = _selectedLevel.SelectedNode != null ? _selectedLevel.SelectedNode.Type.ToString() : "",
                    waves = _selectedLevel.SelectedWaveConfig != null ? _selectedLevel.SelectedWaveConfig.name : "",
                    hpStart = state.currentHealth,
                    hpMin = state.currentHealth,
                    levelStart = state.currentLevel,
                    goldStart = state.currentBalance,
                };
                _run.fights.Add(Fight);

                _waves = _gameFactory?.WaveController;
                if (_waves == null) return;

                _waves.OnWaveCompleted += OnWaveChanged;
                // The waves may start while the rest of the level is still loading.
                if (_waves.currentWave > 0)
                    StartWave();
            });
        }

        // Comes when a wave starts and when the last one ends.
        private void OnWaveChanged()
        {
            if (Fight == null) return;

            Guard(() =>
            {
                RefreshFight();
                if (!_waves.IsFinished)
                    StartWave();
            });
            Save();
        }

        private void StartWave()
        {
            float health = Mathf.Max(0f, _progress.playerState.currentHealth);
            Fight.waveLog.Add(new WaveLog
            {
                wave = _waves.currentWave,
                goal = _waves.Objective != null ? _waves.Objective.Target : 0,
                hpStart = health,
                hpEnd = health,
            });
        }

        public void FightEnded(string result)
        {
            if (_run == null || Fight == null) return;

            Guard(() => CloseFight(result));
            Save();
        }

        public void EnemyKilled(EnemyTypeId type, int xpDropped)
        {
            if (Fight == null) return;

            // The boss's death leaves orbs of the enemies that die with it, but they are not the player's kills.
            Fight.xpDropped += xpDropped;
            if (_waves != null && _waves.IsFinished) return;

            Fight.kills++;
            if (Fight.CurrentWave != null)
                Fight.CurrentWave.kills++;
            Fight.ForEnemy(type.ToString()).kills++;
        }

        public void Attach(IRunProbe probe) => _probe = probe;

        public void Detach(IRunProbe probe)
        {
            if (_probe == probe)
                _probe = null;
        }

        public void CountFrame(float unscaledSeconds)
        {
            _frames++;
            if (unscaledSeconds > SlowFrame)
                _slowFrames++;
        }

        private void OnXpGained(int amount)
        {
            if (Fight != null)
                Fight.xpCollected += amount;
        }

        private void CloseFight(string result)
        {
            if (Fight == null) return;

            RefreshFight();
            Fight.result = result;
            _probe?.FinishFight(Fight, result);
            LeaveFight();
        }

        private void LeaveFight()
        {
            if (_waves != null)
                _waves.OnWaveCompleted -= OnWaveChanged;
            _waves = null;
            Fight = null;
        }

        // Before every save, so that the file of a crashed game is up to date too.
        private void RefreshFight()
        {
            if (Fight == null) return;

            State state = _progress.playerState;
            Fight.hpEnd = Mathf.Max(0f, state.currentHealth);
            Fight.hpMin = Mathf.Min(Fight.hpMin, Fight.hpEnd);
            Fight.hpMax = state.maxHealth;
            Fight.levelEnd = state.currentLevel;
            Fight.goldEnd = state.currentBalance;
            // After the last wave the hero can still heal, that is not a part of it.
            if (Fight.CurrentWave != null && (_waves == null || !_waves.IsFinished))
                Fight.CurrentWave.hpEnd = Fight.hpEnd;
            if (_waves != null)
                Fight.wavesCleared = _waves.IsFinished ? _waves.MaxWaves : Mathf.Max(0, _waves.currentWave - 1);
        }

        // ---------- Choices ----------

        public void ChoiceShown(string kind, Func<List<OptionLog>> options, float revealSeconds = 0f, int row = -1)
        {
            if (_run == null) return;

            Guard(() =>
            {
                // The same map drawn again is the same choice.
                if (_choice != null && _choice.kind == kind && kind == ChoiceKind.Map)
                    _run.choices.Remove(_choice);
                else
                    FinishChoice();

                State state = _progress.playerState;
                _choice = new ChoiceLog
                {
                    kind = kind,
                    row = row >= 0 ? row : CurrentRow(),
                    hpShare = state.maxHealth > 0f ? Mathf.Clamp01(state.currentHealth / state.maxHealth) : 0f,
                    gold = state.currentBalance,
                    options = options(),
                };
                _choiceStart = _clock() + revealSeconds;
                _run.choices.Add(_choice);

                if (kind == ChoiceKind.Card && Fight != null && Fight.firstCardAt < 0f)
                    Fight.firstCardAt = Fight.seconds;
            });
        }

        public void ChoiceTaken(string kind, int option, int paid = 0)
        {
            if (!IsOpen(kind) || option < 0 || option >= _choice.options.Count) return;

            _choice.options[option].taken = true;
            _choice.paid += paid;
        }

        public void ChoiceRewarded(string kind, PerkOffer reward)
        {
            if (!IsOpen(kind) || reward == null) return;

            _choice.reward = reward.Perk.name;
            _choice.rewardRarity = RunOptions.RarityId(reward.Rarity);
        }

        public void ChoiceRerolled(string kind, int paid)
        {
            if (!IsOpen(kind)) return;

            _choice.rerolled = true;
            _choice.paid += paid;
            ChoiceClosed(kind);
        }

        public void ChoiceClosed(string kind)
        {
            if (!IsOpen(kind)) return;

            FinishChoice();
            Save();
        }

        private bool IsOpen(string kind) => _choice != null && _choice.kind == kind;

        private void FinishChoice()
        {
            if (_choice != null)
                _choice.seconds = Mathf.Max(0f, _clock() - _choiceStart);
            _choice = null;
        }

        // After a fight or a visit the node is no longer selected: then the last row still counts.
        private int CurrentRow()
        {
            if (_selectedLevel.SelectedNode != null)
                return _selectedLevel.SelectedNode.Row;
            return _run.fights.Count > 0 ? _run.fights[_run.fights.Count - 1].row : 0;
        }

        // The log only watches: its errors must not stop the game.
        private static void Guard(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Run log: {e}");
            }
        }
    }
}
