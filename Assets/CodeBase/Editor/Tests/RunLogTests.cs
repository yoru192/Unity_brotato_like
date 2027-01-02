using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CodeBase.Data;
using CodeBase.StaticData.Event;
using CodeBase.Infrastructure.Services.Event;
using CodeBase.Infrastructure.Services.Balance;
using CodeBase.Editor.RunLogs;
using CodeBase.Infrastructure.Map;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Deal;
using CodeBase.Infrastructure.Services.HeroGrowth;
using CodeBase.Infrastructure.Services.MetaProgress;
using CodeBase.Infrastructure.Services.Perk;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.ProgressService;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.Infrastructure.Services.RunLogging;
using CodeBase.Infrastructure.Services.SelectedLevel;
using CodeBase.Infrastructure.Services.Vfx;
using CodeBase.Player;
using CodeBase.StaticData;
using CodeBase.StaticData.Deal;
using CodeBase.StaticData.Enemy;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Perk;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    /// <summary>
    /// The run log: the file, the balance fingerprint, how a fight and a choice are recorded. Files go to a temporary
    /// folder, and the player's own id and run number are put back afterwards.
    /// </summary>
    public class RunLogTests
    {
        private const string PlayerIdKey = "RunLogPlayerId";
        private const string RunCountKey = "RunLogCount";

        private readonly List<Object> _created = new List<Object>();
        private string _folder;
        private string _savedId;
        private int _savedCount;

        private FakeStaticDataService _staticData;
        private PersistentProgressService _progress;
        private PerkService _perks;
        private ProgressService _xp;
        private SelectedLevelService _level;
        private RunLogFile _file;
        private RunLogService _log;
        private float _time;

        [SetUp]
        public void SetUp()
        {
            _savedId = PlayerPrefs.GetString(PlayerIdKey, string.Empty);
            _savedCount = PlayerPrefs.GetInt(RunCountKey, 0);
            _folder = Path.Combine(Path.GetTempPath(), "DuskwardRunLogTests_" + System.Guid.NewGuid().ToString("N"));

            _staticData = new FakeStaticDataService();
            _progress = new PersistentProgressService { Progress = new PlayerProgress("Arena") };
            _progress.Progress.worldData.selectedHero = HeroTypeId.Archer;
            State state = _progress.Progress.playerState;
            state.maxHealth = 50f;
            state.currentHealth = 50f;

            _perks = new PerkService(_progress);
            _xp = new ProgressService(_progress);
            _level = new SelectedLevelService();
            _file = new RunLogFile(_folder);
            _time = 0f;
            _log = new RunLogService(_progress, _staticData, new MetaProgressService(_staticData, _progress, _perks), _xp,
                _level, null, _file, () => _time);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object item in _created)
                Object.DestroyImmediate(item);
            _created.Clear();

            if (string.IsNullOrEmpty(_savedId))
                PlayerPrefs.DeleteKey(PlayerIdKey);
            else
                PlayerPrefs.SetString(PlayerIdKey, _savedId);
            PlayerPrefs.SetInt(RunCountKey, _savedCount);
            if (Directory.Exists(_folder))
                Directory.Delete(_folder, true);
        }

        // ---------- The file ----------

        [Test]
        public void FileKeepsTheRun()
        {
            var run = new RunLogData { playerId = "p-7f3a", hero = "Archer", balanceLabel = "v0 старі числа" };
            run.fights.Add(new FightLog { waves = "Wave_Combat_Easy", seconds = 12.3456f, hpStart = 50f });
            run.choices.Add(new ChoiceLog { kind = ChoiceKind.Shop, options = { new OptionLog { id = "Greed", price = 50 } } });

            string json = RunLogFile.ToJson(run);
            RunLogData read = RunLogFile.FromJson(json);

            Assert.AreEqual(json, RunLogFile.ToJson(read));
            Assert.AreEqual("v0 старі числа", read.balanceLabel);
            Assert.AreEqual(12.35f, read.fights[0].seconds, 0.0001f);
            Assert.AreEqual(-1f, read.fights[0].firstCardAt);
            Assert.AreEqual("Greed", read.choices[0].options[0].id);
            Assert.IsEmpty(read.death.killer);
            StringAssert.Contains("12.35", json);
            StringAssert.DoesNotContain("12.3456", json);
        }

        [Test]
        public void RunsOfTheSameMinuteGetTheirOwnFiles()
        {
            foreach (string outcome in new[] { RunOutcome.GaveUp, RunOutcome.Restarted, RunOutcome.Quit })
            {
                _log.StartRun();
                _log.EndRun(outcome);
            }

            List<RunLogData> runs = Directory.GetFiles(_folder).Select(file => RunLogFile.FromJson(File.ReadAllText(file)))
                .OrderBy(run => run.playerRun).ToList();

            CollectionAssert.AreEqual(new[] { RunOutcome.GaveUp, RunOutcome.Restarted, RunOutcome.Quit },
                runs.Select(run => run.outcome));
            Assert.AreEqual(1, runs.Select(run => run.playerId).Distinct().Count());
            Assert.AreEqual(runs[0].playerRun + 2, runs[2].playerRun);
        }

        [Test]
        public void KilledGameLeavesAReadableFile()
        {
            _log.StartRun();
            StartFight();
            _log.EnemyKilled(EnemyTypeId.Base, 3);
            _log.Save();

            RunLogData run = Read();
            Assert.AreEqual(RunOutcome.Unfinished, run.outcome);
            Assert.AreEqual(RunOutcome.Unfinished, run.fights[0].result);
            Assert.AreEqual(1, run.fights[0].kills);
        }

        [Test]
        public void NewRunClosesTheAbandonedOne()
        {
            _log.StartRun();
            string first = _file.Path;
            _progress.Progress = new PlayerProgress("Arena");
            _log.StartRun();

            Assert.AreEqual(RunOutcome.Left, RunLogFile.FromJson(File.ReadAllText(first)).outcome);
            Assert.AreNotEqual(first, _file.Path);
        }

        // ---------- The fingerprint ----------

        [Test]
        public void FingerprintFollowsNumbersOnly()
        {
            var bat = Create<EnemyStaticData>();
            bat.damage = 2;
            string before = Fingerprint(("Enemy/Ranger", bat));

            bat.displayName = "Bat";
            bat.fuseColor = Color.black;
            Assert.AreEqual(before, Fingerprint(("Enemy/Ranger", bat)));

            bat.damage = 3;
            Assert.AreNotEqual(before, Fingerprint(("Enemy/Ranger", bat)));
        }

        [Test]
        public void FingerprintDoesNotDependOnTheOrderOfAssets()
        {
            var bat = Create<EnemyStaticData>();
            var deal = Create<DealStaticData>();
            Assert.AreEqual(Fingerprint(("Enemy/Ranger", bat), ("Deals/Greed", deal)),
                Fingerprint(("Deals/Greed", deal), ("Enemy/Ranger", bat)));
        }

        [Test]
        public void FingerprintReadsNestedNumbers()
        {
            var waves = Create<WaveControllerStaticData>();
            waves.enemyConfigs.Add(new WaveControllerStaticData.EnemyConfig { enemyTypeId = EnemyTypeId.Tank, cost = 4 });
            var deal = Create<DealStaticData>();
            deal.damageRoll = new Vector2(0.5f, 2f);

            var lines = new List<string>();
            BalanceFingerprint.AddAsset(lines, "Waves/Easy", waves);
            BalanceFingerprint.AddAsset(lines, "Deals/Gambler", deal);

            CollectionAssert.Contains(lines, "Waves/Easy.enemyConfigs[0].enemyTypeId=Tank");
            CollectionAssert.Contains(lines, "Waves/Easy.enemyConfigs[0].cost=4");
            CollectionAssert.Contains(lines, "Deals/Gambler.damageRoll=0.5;2");
        }

        [Test]
        public void GameBalanceIsReadTheSameTwice()
        {
            List<string> lines = BalanceFingerprint.ReadGame();

            Assert.IsTrue(lines.Exists(line => line.StartsWith("Enemy/Ranger.damage=")));
            Assert.AreEqual(BalanceFingerprint.Hash(lines), BalanceFingerprint.Hash(BalanceFingerprint.ReadGame()));
        }

        // ---------- Surrounded ----------

        [Test]
        public void FiveSectorsSurroundAndTwoFreeChecksEndIt()
        {
            var tracker = new SurroundTracker();
            Check(tracker, Vector2.zero, 0, 1, 2, 3);
            Assert.IsFalse(tracker.IsSurrounded);
            Check(tracker, Vector2.zero, 0, 1, 2, 3, 4);
            Assert.IsTrue(tracker.IsSurrounded);

            Check(tracker, Vector2.zero, 0, 1, 2);
            Assert.IsTrue(tracker.IsSurrounded);
            Check(tracker, Vector2.zero, 0, 1, 2, 3);
            Check(tracker, Vector2.zero, 0, 1, 2);
            Assert.IsTrue(tracker.IsSurrounded, "a busier check in between starts the count again");
            Assert.AreEqual(SurroundExit.Cleared, Check(tracker, Vector2.zero, 0, 1, 2));
            Assert.IsFalse(tracker.IsSurrounded);
        }

        [TestCase(0, SurroundExit.Through)]
        [TestCase(6, SurroundExit.Gap)]
        public void ExitDependsOnWhereTheHeroWent(int sector, SurroundExit expected)
        {
            var tracker = new SurroundTracker();
            Check(tracker, Vector2.zero, 0, 1, 2, 3, 4);
            Vector2 step = Direction(sector);
            Check(tracker, step, 0, 1, 2, 3, 4);
            Check(tracker, step * 2f, 0);
            Assert.AreEqual(expected, Check(tracker, step * 3f, 0));
        }

        [Test]
        public void FarEnemiesDoNotSurround()
        {
            var tracker = new SurroundTracker();
            for (int sector = 0; sector < 8; sector++)
                tracker.Add(Direction(sector) * (SurroundTracker.Radius + 0.1f));
            tracker.Check(Vector2.zero);
            Assert.IsFalse(tracker.IsSurrounded);
        }

        // ---------- Hits ----------

        [Test]
        public void DeadlyHitIsReportedBeforeTheDeath()
        {
            PlayerHealth health = Hero();
            var order = new List<string>();
            float lost = 0f;
            health.HitTaken += (enemy, hp) =>
            {
                lost = hp;
                order.Add($"hit {enemy}");
            };
            health.HealthChanged += () =>
            {
                if (health.Current <= 0f && !order.Contains("death"))
                    order.Add("death");
            };
            _progress.Progress.playerState.currentHealth = 3f;

            health.TakeDamage(10f, EnemyTypeId.Ranger);
            health.TakeDamage(10f, EnemyTypeId.Tank);

            CollectionAssert.AreEqual(new[] { "hit Ranger", "death" }, order);
            Assert.AreEqual(3f, lost, 0.001f);
            Assert.AreEqual(EnemyTypeId.Ranger, _progress.Progress.runStats.lastAttacker);
        }

        [Test]
        public void SecondChanceCountsTheHealthThatWasLeft()
        {
            PlayerHealth health = Hero();
            float lost = 0f;
            health.HitTaken += (_, hp) => lost += hp;
            _perks.Add(PerkId.SecondChance, 30f);
            _progress.Progress.playerState.currentHealth = 4f;

            health.TakeDamage(10f, EnemyTypeId.Ranger);

            Assert.AreEqual(4f, lost, 0.001f);
            Assert.AreEqual(15f, health.Current, 0.001f);
        }

        [Test]
        public void LastSecondsForgetOldHitsAndEndWithTheKiller()
        {
            var last = new LastSeconds();
            for (int i = 0; i <= 100; i++)
                last.AddSample(i * 0.2f, 1f - i * 0.01f, i > 75);
            last.AddHit(2f, "Tank", 5f);
            last.AddHit(12f, "Ranger", 2f);
            last.AddHit(15f, "Base", 1f);
            last.AddHit(20f, "Ranger", 3f);

            var death = new DeathLog();
            last.Describe(death, 20f);

            CollectionAssert.AreEqual(new[] { "Base", "Ranger" }, death.lastHits.Select(hit => hit.type));
            Assert.AreEqual(5f, death.lastHits[1].hpLost, 0.001f);
            Assert.AreEqual(2, death.lastHits[1].hits);
            Assert.AreEqual(0.5f, death.hpShare10sBefore, 0.011f);
            Assert.AreEqual(0.5f, death.standShareLast10s, 0.02f);
        }

        // ---------- Choices ----------

        [Test]
        public void ClosingTwiceAddsNothing()
        {
            _log.StartRun();
            _log.ChoiceShown(ChoiceKind.Campfire, RunOptions.Campfire);
            _log.ChoiceTaken(ChoiceKind.Campfire, RunOptions.CampfireRest);
            _time = 4f;
            _log.ChoiceClosed(ChoiceKind.Campfire);
            // The map is drawn between the two calls of the campfire screen.
            _log.ChoiceShown(ChoiceKind.Map, () => RunOptions.Map(Nodes(NodeType.Combat)), row: 3);
            _log.ChoiceClosed(ChoiceKind.Campfire);
            _time = 7f;
            _log.ChoiceTaken(ChoiceKind.Map, 0);
            _log.ChoiceClosed(ChoiceKind.Map);

            RunLogData run = Read();
            CollectionAssert.AreEqual(new[] { ChoiceKind.Campfire, ChoiceKind.Map }, run.choices.Select(choice => choice.kind));
            Assert.AreEqual(4f, run.choices[0].seconds, 0.001f);
            Assert.AreEqual(3f, run.choices[1].seconds, 0.001f);
            Assert.AreEqual(3, run.choices[1].row);
        }

        [Test]
        public void EveryRerollIsAChoiceOfItsOwn()
        {
            _log.StartRun();
            StartFight();
            ShowCards();
            _time = 1f;
            _log.ChoiceRerolled(ChoiceKind.Card, 5);
            ShowCards();
            _time = 6f;
            _log.ChoiceRerolled(ChoiceKind.Card, 10);
            ShowCards();
            _log.ChoiceTaken(ChoiceKind.Card, 1);
            _log.ChoiceClosed(ChoiceKind.Card);

            List<ChoiceLog> choices = Read().choices;
            CollectionAssert.AreEqual(new[] { true, true, false }, choices.Select(choice => choice.rerolled));
            CollectionAssert.AreEqual(new[] { 5, 10, 0 }, choices.Select(choice => choice.paid));
            // The cards need 2.25 seconds to turn over: that is not thinking, and there is no negative time.
            Assert.AreEqual(0f, choices[0].seconds, 0.001f);
            Assert.AreEqual(2.75f, choices[1].seconds, 0.001f);
            Assert.IsTrue(choices[2].options[1].taken);
        }

        [Test]
        public void EliteIsARiskOnlyWhenThereIsAWayRound()
        {
            CollectionAssert.AreEqual(new[] { true, false },
                RunOptions.Map(Nodes(NodeType.Elite, NodeType.Combat)).Select(option => option.risky));
            CollectionAssert.AreEqual(new[] { false }, RunOptions.Map(Nodes(NodeType.Elite)).Select(option => option.risky));
        }

        [TestCase(60, true)]
        [TestCase(40, false)]
        public void DealIsARiskOnlyWhenItCanBePaid(int gold, bool risky)
        {
            var deal = Create<DealStaticData>();
            deal.id = DealId.Greed;
            deal.price = 50;
            var data = Create<EventStaticData>();
            data.id = EventId.DemonContract;
            data.options.Add(new EventOption
            {
                label = "Sign",
                effects = { new EventEffect { kind = EventEffectKind.Deal } },
            });
            var progress = new PersistentProgressService { Progress = new PlayerProgress("Arena") };
            progress.Progress.playerState.currentBalance = gold;
            var events = new EventService(new FakeStaticDataService(), progress, new BalanceService(progress), null, null, null);

            OptionLog option = RunOptions.Event(new EventVisit(data, deal), events)[0];

            Assert.AreEqual("DemonContract: Sign (Greed)", option.id);
            Assert.AreEqual(50, option.price);
            Assert.AreEqual(risky, option.risky);
            Assert.AreEqual(risky, option.available);
        }

        [Test]
        public void ErrorInTheLogDoesNotReachTheGame()
        {
            _log.StartRun();
            Assert.DoesNotThrow(() => _log.ChoiceShown(ChoiceKind.Map, () => throw new System.InvalidOperationException()));
        }

        [Test]
        public void WithoutARunNothingHappens()
        {
            _log.FightStarted();
            _log.EnemyKilled(EnemyTypeId.Base, 1);
            _log.ChoiceShown(ChoiceKind.Map, () => null);
            _log.ChoiceTaken(ChoiceKind.Map, 0);
            _log.ChoiceClosed(ChoiceKind.Map);
            _log.EndRun(RunOutcome.Died);

            Assert.IsNull(_log.Fight);
            Assert.IsFalse(Directory.Exists(_folder));
        }

        // ---------- A whole run ----------

        [Test]
        public void GoodRunPassesTheChecks()
        {
            PlayFightAndDie();
            CollectionAssert.IsEmpty(RunLogChecks.Validate(Read()));
        }

        [Test]
        public void ChecksFindWhatDoesNotAddUp()
        {
            PlayFightAndDie();
            RunLogData run = Read();
            run.fights[0].standSeconds += 5f;
            run.fights[0].xpCollected = 100;
            run.runKills++;
            run.death.killer = "Tank";

            Assert.AreEqual(4, RunLogChecks.Validate(run).Count);
        }

        [Test]
        public void WavesMustAddUpToTheFight()
        {
            PlayFightAndDie();
            RunLogData run = Read();
            FightLog fight = run.fights[0];
            fight.secondsBeforeWaves = 3f;
            fight.waveLog.Add(new WaveLog { wave = 1, goal = 1, kills = 1, seconds = 5f });
            fight.waveLog.Add(new WaveLog { wave = 2, goal = 30, seconds = 2f });
            CollectionAssert.IsEmpty(RunLogChecks.Validate(run));

            fight.waveLog[1].seconds = 4f;
            fight.waveLog[1].kills = 2;
            Assert.AreEqual(2, RunLogChecks.Validate(run).Count);
        }

        [Test]
        public void EveryCardNeedsAStat()
        {
            PlayFightAndDie();
            RunLogData run = Read();
            run.fights[0].levelEnd = run.fights[0].levelStart + 2;
            run.choices.Add(Taken(ChoiceKind.Card));
            run.choices.Add(Taken(ChoiceKind.Card));
            CollectionAssert.IsEmpty(RunLogChecks.Validate(run), "a file from before the stats");

            // Cards have had a rarity as long as there are stats after them, so here the stats are lost.
            run.choices[1].options[0].rarity = "common";
            Assert.AreEqual(1, RunLogChecks.Validate(run).Count);
            run.choices[1].options[0].rarity = "";

            // The hero died between the last card and its stat.
            run.choices.Add(Taken(ChoiceKind.Stat));
            CollectionAssert.IsEmpty(RunLogChecks.Validate(run));

            run.fights[0].levelEnd++;
            run.choices.Add(Taken(ChoiceKind.Card));
            Assert.AreEqual(1, RunLogChecks.Validate(run).Count);
        }

        private static ChoiceLog Taken(string kind) =>
            new ChoiceLog { kind = kind, options = { new OptionLog { id = "a", taken = true } } };

        [Test]
        public void FileFromBeforeTheWavesIsStillRead()
        {
            PlayFightAndDie();
            // A reader that does not find a field keeps its default, and unknown names are skipped.
            string old = File.ReadAllText(_file.Path).Replace("\"waveLog\"", "\"a\"")
                .Replace("\"secondsBeforeWaves\"", "\"b\"");

            RunLogData run = RunLogFile.FromJson(old);
            Assert.IsNull(run.fights[0].CurrentWave);
            var summary = new RunLogSummary();
            summary.Add("old.json", run);

            CollectionAssert.IsEmpty(RunLogChecks.Validate(run));
            StringAssert.DoesNotContain("## Хвилі", summary.ToMarkdown());
            Assert.AreEqual(1, summary.WavesCsv().Trim().Split('\n').Length);
        }

        [Test]
        public void SummaryShowsTheWaves()
        {
            PlayFightAndDie();
            RunLogData run = Read();
            run.fights[0].waves = "Wave_Combat_Easy";
            run.fights[0].waveLog.Add(new WaveLog { wave = 1, seconds = 40f, hpStart = 100f, hpEnd = 80f, longestNoHit = 9f });
            run.fights[0].waveLog.Add(new WaveLog { wave = 2, seconds = 5f, hpStart = 80f, longestNoHit = 4f });
            var summary = new RunLogSummary();
            summary.Add("run.json", run);

            string text = summary.ToMarkdown();

            StringAssert.Contains("| Wave_Combat_Easy | 1 | 1 | 1 | 40 | 100 | 80 | 9 | 9 | 0 |", text);
            // The hero died in it: its seconds are not the time of a finished wave.
            StringAssert.Contains("| Wave_Combat_Easy | 2 | 1 | 0 | – | 80 | 0 | 4 | 4 | 0 |", text);
            Assert.AreEqual(3, summary.WavesCsv().Trim().Split('\n').Length);
        }

        [Test]
        public void SummaryListsRunsAndRejectsBrokenFiles()
        {
            PlayFightAndDie();
            RunLogData run = Read();
            var summary = new RunLogSummary(new Dictionary<string, string> { [run.playerId] = "я" });
            summary.Add("run.json", run);
            summary.Add("broken.json", null);

            string text = summary.ToMarkdown();

            StringAssert.Contains("Узято забігів: 1, відкинуто файлів: 1", text);
            StringAssert.Contains($"я ({run.playerId})", text);
            Assert.AreEqual(1 + run.fights.Count, summary.FightsCsv().Trim().Split('\n').Length);
            Assert.AreEqual(1 + run.choices.Sum(choice => choice.options.Count),
                summary.ChoicesCsv().Trim().Split('\n').Length);
        }

        private void PlayFightAndDie()
        {
            _log.StartRun();
            _log.ChoiceShown(ChoiceKind.Map, () => RunOptions.Map(Nodes(NodeType.Combat, NodeType.Combat)), row: 0);
            _log.ChoiceTaken(ChoiceKind.Map, 1);
            _log.ChoiceClosed(ChoiceKind.Map);

            StartFight();
            _log.Attach(new DeadlyProbe());
            FightLog fight = _log.Fight;
            fight.seconds = 10f;
            fight.standSeconds = 4f;
            fight.walkSeconds = 6f;
            fight.hpLostMoving = 50f;
            fight.ForEnemy("Ranger").hpLost = 50f;
            _log.EnemyKilled(EnemyTypeId.Base, 5);
            _progress.Progress.runStats.kills++;
            _xp.AddXp(3);

            _progress.Progress.runStats.RecordAttacker(EnemyTypeId.Ranger);
            _progress.Progress.playerState.currentHealth = -2f;
            _log.EndRun(RunOutcome.Died);
        }

        private class DeadlyProbe : IRunProbe
        {
            public void FinishFight(FightLog fight, string result)
            {
            }

            public void DescribeDeath(DeathLog death) =>
                death.lastHits.Add(new EnemyLog { type = "Ranger", hits = 1, hpLost = 50f });
        }

        private void StartFight()
        {
            _level.Select(new MapNode(0, 2), null);
            _log.FightStarted();
        }

        private void ShowCards() => _log.ChoiceShown(ChoiceKind.Card,
            () => new List<OptionLog> { new OptionLog { id = "a" }, new OptionLog { id = "b" } }, 2.25f);

        private RunLogData Read() => RunLogFile.FromJson(File.ReadAllText(_file.Path));

        private static List<MapNode> Nodes(params NodeType[] types) =>
            types.Select((type, i) => new MapNode(3, i) { Type = type }).ToList();

        private static string Fingerprint(params (string path, ScriptableObject asset)[] assets)
        {
            var lines = new List<string>();
            foreach ((string path, ScriptableObject asset) in assets)
                BalanceFingerprint.AddAsset(lines, path, asset);
            BalanceFingerprint.Sort(lines);
            return BalanceFingerprint.Hash(lines);
        }

        private static SurroundExit Check(SurroundTracker tracker, Vector2 hero, params int[] sectors)
        {
            foreach (int sector in sectors)
                tracker.Add(Direction(sector) * 4f);
            return tracker.Check(hero);
        }

        private static Vector2 Direction(int sector)
        {
            float angle = (sector + 0.5f) * Mathf.PI / 4f;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        private T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        /// <summary>A hero with 50 HP that takes damage as in the game. EditMode does not call Awake by itself.</summary>
        private PlayerHealth Hero()
        {
            AllServices services = AllServices.Container;
            services.RegisterSingle<IPerkService>(_perks);
            services.RegisterSingle<IHeroGrowthService>(new HeroGrowthService(_progress, _staticData));
            services.RegisterSingle<IDealService>(new DealService(_staticData, _progress));
            // Left alive after a Play Mode session, they would act in the test.
            services.RegisterSingle<IRelicService>(null);
            services.RegisterSingle<IVfxService>(null);

            var hero = new GameObject("Hero");
            _created.Add(hero);
            PlayerHealth health = hero.AddComponent<PlayerHealth>();
            typeof(PlayerHealth).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(health, null);

            services.RegisterSingle<IPerkService>(null);
            services.RegisterSingle<IHeroGrowthService>(null);
            services.RegisterSingle<IDealService>(null);

            health.Construct(null, _progress);
            return health;
        }
    }
}
