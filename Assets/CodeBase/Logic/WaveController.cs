using System;
using System.Collections;
using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.Enemy;
using CodeBase.Logic.Waves;
using CodeBase.StaticData;
using CodeBase.StaticData.Enemy;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CodeBase.Logic
{
    /// <summary>
    /// Runs one combat fight. Enemies come in packs just off-screen (picked with weight 1 / cost), up to an alive cap
    /// that grows over the waves; below <see cref="WaveControllerStaticData.minAlive"/> packs come faster. A wave ends
    /// when its objective (<see cref="IWaveObjective"/>, kill count for now) is met; enemies alive then stay. After the
    /// last wave the leftovers vanish without rewards and the run completes. In a boss fight there is no objective:
    /// enemies are background and the boss's death ends the run. A fight with a scenario
    /// (<see cref="WaveControllerStaticData.stages"/>) has its own enemies and limits in every wave (see
    /// <see cref="SpawnPlan"/>) and a rest between the waves.
    /// </summary>
    public class WaveController : MonoBehaviour
    {
        // Below minAlive the next pack comes this many times sooner.
        private const float RefillIntervalFactor = 0.3f;

        [Header("End of Run Delay")]
        [Tooltip("Час (сек) після фінальної хвилі перед переходом. Дає гравцю зібрати орби.")]
        [SerializeField] private float _runCompletedDelay = 15f;

        [Header("Wave Info")]
        public int currentWave;

        private EnemySpawner _spawner;
        private WaveControllerStaticData _data;
        private float _objectiveMultiplier = 1f;
        private int _maxWaves;
        private float _initialTimer;
        private float _spawnTimer;
        private float _restTimer;
        private bool _isSpawning;
        private bool _isFinished;
        private IWaveObjective _objective;
        private RunStats _stats = new RunStats();

        private readonly List<ChampionAura> _champions = new List<ChampionAura>();
        // Kill counts (within the current wave) at which the wave's guaranteed champions are due.
        private readonly List<int> _championThresholds = new List<int>();
        private int _nextChampion;

        private bool _isBossFight;
        private float _bossSpawnTimer;
        private bool _bossRequested;
        private bool _bossDefeated;
        private EnemyDeath _bossDeath;

        public int MaxWaves => _maxWaves;

        /// <summary>Бій з босом: забіг закінчується смертю боса, а не лічильником хвиль.</summary>
        public bool IsBossFight => _isBossFight;

        /// <summary>The fight is won: the leftovers are gone, the player collects the loot.</summary>
        public bool IsFinished => _isFinished;

        /// <summary>Seconds left to collect the loot of a won fight; 0 before the end and in boss fights.</summary>
        public float SecondsToLeave { get; private set; }

        /// <summary>The quiet seconds before a wave of a scenario: no new enemies yet.</summary>
        public bool IsResting => _restTimer > 0f;

        /// <summary>The current wave's goal; null before the first wave and in boss fights.</summary>
        public IWaveObjective Objective => _objective;

        public event Action OnWaveCompleted;
        public event Action OnRunCompleted;

        /// <summary>The objective moved (a kill counted): for the HUD.</summary>
        public event Action OnObjectiveProgress;

        /// <summary>Бос з'явився на арені (для смуги HP у HUD).</summary>
        public event Action<GameObject> OnBossSpawned;

        /// <param name="objectiveMultiplier">Bigger objectives on deeper map rows (see MapDifficulty).</param>
        /// <param name="stats">Kills and fight time of the run are added here.</param>
        public void Construct(WaveControllerStaticData data, float objectiveMultiplier = 1f, RunStats stats = null)
        {
            _data = data;
            _stats = stats ?? new RunStats();
            _objectiveMultiplier = objectiveMultiplier;
            _maxWaves = data.WaveCount;
            _initialTimer = data.initialSpawnTimer;
            _isBossFight = data.spawnBoss;
            _bossSpawnTimer = data.bossSpawnDelay;
            currentWave = 0;
            _restTimer = 0f;
            _objective = null;
            _isFinished = false;
            SecondsToLeave = 0f;
        }

        private void Awake()
        {
            _spawner = GetComponent<EnemySpawner>();
            if (_spawner == null)
                Debug.LogError("EnemySpawner component not found on the same GameObject!");
        }

        private void OnEnable()
        {
            if (_spawner != null)
                _spawner.EnemyKilled += OnEnemyKilled;
        }

        private void OnDisable()
        {
            if (_spawner != null)
                _spawner.EnemyKilled -= OnEnemyKilled;
        }

        private void OnDestroy()
        {
            if (_bossDeath != null)
                _bossDeath.OnDying -= OnBossDying;
        }

        private void FixedUpdate()
        {
            if (_data == null || _isFinished) return;

            _stats.fightSeconds += Time.fixedDeltaTime;

            if (_isBossFight)
            {
                // Після смерті боса нових ворогів немає — лише очікування переходу.
                if (_bossDefeated) return;

                _bossSpawnTimer -= Time.fixedDeltaTime;
                if (!_bossRequested && _bossSpawnTimer <= 0f)
                    SpawnBoss();
            }

            if (currentWave == 0)
            {
                _initialTimer -= Time.fixedDeltaTime;
                if (_initialTimer <= 0f)
                    StartWave(1);
                return;
            }

            if (_objective != null)
            {
                _objective.Tick(Time.fixedDeltaTime);
                if (_objective.IsComplete)
                {
                    CompleteWave();
                    return;
                }
            }

            _spawner.CleanupDeadEnemies();
            if (_restTimer > 0f)
            {
                _restTimer -= Time.fixedDeltaTime;
                return;
            }

            WaveControllerStaticData.WaveStage stage = _data.StageFor(currentWave);
            int alive = _spawner.GetAliveEnemiesCount();
            int minAlive = stage != null ? stage.minAlive : _data.minAlive;
            _spawnTimer -= alive < minAlive ? Time.fixedDeltaTime / RefillIntervalFactor : Time.fixedDeltaTime;

            if (!_isSpawning && _spawnTimer <= 0f && (stage != null ? Room(stage) > 0 : alive < AliveCap(currentWave)))
                SpawnPack();
        }

        // ---------- Waves ----------

        /// <summary>
        /// Starts <paramref name="wave"/> (1-based): new objective, champions due in it. In a scenario the enemies come
        /// after a rest, but kills count at once.
        /// </summary>
        public void StartWave(int wave)
        {
            currentWave = wave;
            _spawnTimer = 0f;
            _restTimer = wave > 1 && _data.StageFor(wave) != null ? _data.restBetweenWaves : 0f;
            _objective = _isBossFight ? null : CreateObjective(wave);
            PlanChampions(wave);
            OnWaveCompleted?.Invoke();
            OnObjectiveProgress?.Invoke();
        }

        private IWaveObjective CreateObjective(int wave)
        {
            switch (_data.objective)
            {
                default:
                    return new KillCountObjective(
                        KillCountObjective.TargetFor(wave, _data.firstWaveKills, _data.killsPerWave, _objectiveMultiplier));
            }
        }

        private void CompleteWave()
        {
            if (currentWave >= _maxWaves)
            {
                FinishFight();
                return;
            }

            StartWave(currentWave + 1);
        }

        private void FinishFight()
        {
            _isFinished = true;
            SecondsToLeave = _runCompletedDelay;
            // Leftovers vanish (no XP, no gold, no splits): the fight is won.
            _spawner.KillAll(withRewards: false);
            OnWaveCompleted?.Invoke();
            StartCoroutine(NotifyRunCompletedDelayed());
        }

        private void OnEnemyKilled()
        {
            // Leftovers cleared at the end of a fight are not the player's kills.
            if (_isFinished) return;

            _stats.kills++;
            if (_objective == null) return;

            _objective.OnEnemyKilled();
            OnObjectiveProgress?.Invoke();
        }

        /// <summary>Alive cap in <paramref name="wave"/>: firstWaveAliveShare of maxAlive, growing to all of it.</summary>
        public static int AliveCap(int wave, int maxWaves, int maxAlive, float firstWaveShare)
        {
            float t = maxWaves > 1 ? Mathf.Clamp01((wave - 1) / (float)(maxWaves - 1)) : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(maxAlive * Mathf.Lerp(firstWaveShare, 1f, t)));
        }

        private int AliveCap(int wave)
        {
            WaveControllerStaticData.WaveStage stage = _data.StageFor(wave);
            return stage != null
                ? Mathf.Max(1, stage.maxAlive)
                : AliveCap(wave, _maxWaves, _data.maxAlive, _data.firstWaveAliveShare);
        }

        /// <summary>Places free for new enemies in a wave of a scenario.</summary>
        private int Room(WaveControllerStaticData.WaveStage stage)
        {
            int used = SpawnPlan.UsedSlots(stage, _spawner.GetAliveEnemiesCount(), _spawner.CountAlive);
            bool isClearing = _data.clearBetweenWaves && _objective != null;
            int killsLeft = isClearing ? _objective.Target - _objective.Progress : 0;
            return SpawnPlan.Room(AliveCap(currentWave), used, killsLeft, isClearing);
        }

        // ---------- Spawning ----------

        private async void SpawnPack()
        {
            _isSpawning = true;
            WaveControllerStaticData.WaveStage stage = _data.StageFor(currentWave);
            _spawnTimer = stage != null ? stage.spawnInterval : _data.spawnInterval;
            try
            {
                int packSize = stage != null
                    ? PackSize(stage.packSizeMin, stage.packSizeMax)
                    : PackSize(_data.packSizeMin, _data.packSizeMax);
                Vector2 packCenter = _spawner.PickSpawnPosition();
                int cap = AliveCap(currentWave);

                for (int i = 0; i < packSize; i++)
                {
                    if (!TryPickEnemyType(out EnemyTypeId enemyTypeId))
                        break;

                    GameObject enemy = await _spawner.TrySpawnEnemyAt(enemyTypeId, cap, packCenter, _data.packScatter);
                    if (enemy == null || this == null || _isFinished)
                        break;

                    TryMakeChampion(enemy, enemyTypeId);
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                _isSpawning = false;
            }
        }

        private static int PackSize(int sizeMin, int sizeMax)
        {
            int min = Mathf.Max(1, sizeMin);
            int max = Mathf.Max(min, sizeMax);
            return Random.Range(min, max + 1);
        }

        /// <summary>
        /// The next member of a pack. In a scenario the limits are checked anew for every member, because enemies load
        /// asynchronously: some may have died and the wave may have ended meanwhile. False = the pack ends here.
        /// </summary>
        private bool TryPickEnemyType(out EnemyTypeId enemyTypeId)
        {
            WaveControllerStaticData.WaveStage stage = _data.StageFor(currentWave);
            if (stage == null)
            {
                enemyTypeId = PickEnemyType();
                return true;
            }

            WaveControllerStaticData.StageEnemy pick = IsResting
                ? null
                : SpawnPlan.Pick(stage, Room(stage), _spawner.CountAlive, Random.value);
            enemyTypeId = pick != null ? pick.enemyTypeId : default;
            return pick != null;
        }

        private EnemyTypeId PickEnemyType()
        {
            List<WaveControllerStaticData.EnemyConfig> configs = _data.enemyConfigs;
            float total = 0f;
            for (int i = 0; i < configs.Count; i++)
                total += Weight(configs[i]);

            float roll = Random.value * total;
            for (int i = 0; i < configs.Count; i++)
            {
                roll -= Weight(configs[i]);
                if (roll <= 0f)
                    return configs[i].enemyTypeId;
            }
            return configs.Count > 0 ? configs[configs.Count - 1].enemyTypeId : EnemyTypeId.Base;
        }

        private static float Weight(WaveControllerStaticData.EnemyConfig config) => 1f / Mathf.Max(1, config.cost);

        // ---------- Champions ----------

        private void PlanChampions(int wave)
        {
            _championThresholds.Clear();
            _nextChampion = 0;
            if (_objective == null) return;

            int count = GuaranteedChampionsInWave(_data.guaranteedChampions, _maxWaves, wave);
            for (int j = 0; j < count; j++)
                _championThresholds.Add(ChampionKillThreshold(j, count, _objective.Target));
        }

        private void TryMakeChampion(GameObject enemy, EnemyTypeId enemyTypeId)
        {
            bool guaranteedDue = _objective != null && _nextChampion < _championThresholds.Count
                && _objective.Progress >= _championThresholds[_nextChampion];

            if (!guaranteedDue)
            {
                if (Random.value >= _data.championChance || AliveChampions() >= _data.maxChampionsAlive)
                    return;
            }

            // An excluded type (Larva, Splitling) fails: a due guaranteed champion then waits for the next spawn.
            if (!_spawner.MakeChampion(enemy, enemyTypeId))
                return;

            _champions.Add(enemy.GetComponent<ChampionAura>());
            if (guaranteedDue)
                _nextChampion++;
        }

        private int AliveChampions()
        {
            _champions.RemoveAll(champion => champion == null || !champion.IsActive);
            return _champions.Count;
        }

        /// <summary>
        /// How many of <paramref name="guaranteed"/> champions per fight come in <paramref name="wave"/> (1-based):
        /// champion i comes in wave 1 + i * maxWaves / guaranteed, so they spread over the fight.
        /// </summary>
        public static int GuaranteedChampionsInWave(int guaranteed, int maxWaves, int wave)
        {
            if (guaranteed <= 0 || wave <= 0) return 0;

            int waves = Mathf.Max(1, maxWaves);
            int result = 0;
            for (int i = 0; i < guaranteed; i++)
            {
                if (1 + i * waves / guaranteed == wave)
                    result++;
            }
            return result;
        }

        /// <summary>Kills into the wave after which champion <paramref name="index"/> of <paramref name="count"/>
        /// is due: evenly inside the wave (one champion = halfway).</summary>
        public static int ChampionKillThreshold(int index, int count, int target) =>
            (index + 1) * target / (count + 1);

        // ---------- Boss ----------

        private async void SpawnBoss()
        {
            _bossRequested = true;
            try
            {
                GameObject boss = await _spawner.SpawnUntracked(_data.bossTypeId, _data.bossSpawnDistance);
                if (boss == null || this == null) return;

                _bossDeath = boss.GetComponent<EnemyDeath>();
                if (_bossDeath != null)
                    _bossDeath.OnDying += OnBossDying;

                OnBossSpawned?.Invoke(boss);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void OnBossDying()
        {
            _bossDeath.OnDying -= OnBossDying;
            _bossDeath = null;
            _bossDefeated = true;
            _stats.kills++;
            _isFinished = true;

            _spawner.KillAll();
            StartCoroutine(NotifyBossDefeatedDelayed());
        }

        private IEnumerator NotifyBossDefeatedDelayed()
        {
            yield return new WaitForSeconds(_data.bossDefeatedDelay);
            OnRunCompleted?.Invoke();
        }

        private IEnumerator NotifyRunCompletedDelayed()
        {
            while (SecondsToLeave > 0f)
            {
                yield return null;
                SecondsToLeave = Mathf.Max(0f, SecondsToLeave - Time.deltaTime);
            }

            OnRunCompleted?.Invoke();
        }
    }
}
