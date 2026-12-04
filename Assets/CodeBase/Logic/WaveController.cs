using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CodeBase.Enemy;
using CodeBase.StaticData;
using CodeBase.StaticData.Enemy;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CodeBase.Logic
{
    public class WaveController : MonoBehaviour
    {
        [Serializable]
        public class EnemyWaveConfig
        {
            public EnemyTypeId enemyTypeId;
            public int cost;
        }

        private int _waveValueMultiplier;
        private int _maxEnemiesPerWave;
        private float _initialSpawnTimer;
        private int _maxWaves;

        [Header("Wave Settings")]
        public List<EnemyWaveConfig> enemyConfigs = new List<EnemyWaveConfig>();
        public int waveDuration;
        public float spawnInterval;
        public int maxAlive;

        [Header("End of Run Delay")]
        [Tooltip("Час (сек) після фінальної хвилі перед переходом. Дає гравцю зібрати орби.")]
        [SerializeField] private float _runCompletedDelay = 15f;

        [Header("Wave Info")]
        public int currentWave;
        public int waveBudget;

        private int _waveValue;
        private int _enemiesThisWave;
        private EnemySpawner _spawner;
        private float waveTimer;
        private float spawnTimer;
        private Queue<EnemyTypeId> enemiesToSpawn = new Queue<EnemyTypeId>();

        private enum ChampionRoll
        {
            None,
            Random,
            Guaranteed,
        }

        // One entry per queued enemy (dequeued together with enemiesToSpawn).
        private readonly Queue<ChampionRoll> _championRolls = new Queue<ChampionRoll>();
        private readonly List<ChampionAura> _champions = new List<ChampionAura>();
        // Guaranteed champions that could not be placed yet (empty wave, excluded type): go to the next spawns.
        private int _pendingGuaranteedChampions;
        private WaveControllerStaticData _waveControllerData;
        private bool _isSpawning = false;
        private bool _isWaveCompleting = false;

        private bool _isBossFight;
        private float _bossSpawnTimer;
        private bool _bossRequested;
        private bool _bossDefeated;
        private EnemyDeath _bossDeath;

        public int MaxWaves => _maxWaves;

        /// <summary>Бій з босом: забіг закінчується смертю боса, а не лічильником хвиль.</summary>
        public bool IsBossFight => _isBossFight;

        public event Action OnWaveCompleted;
        public event Action OnRunCompleted;

        /// <summary>Бос з'явився на арені (для смуги HP у HUD).</summary>
        public event Action<GameObject> OnBossSpawned;

        /// <param name="budgetMultiplier">Extra wave budget for deeper map rows (see MapDifficulty).</param>
        public void Construct(WaveControllerStaticData waveControllerData, float budgetMultiplier = 1f)
        {
            _waveControllerData  = waveControllerData;
            _waveValueMultiplier = Mathf.Max(1, Mathf.RoundToInt(_waveControllerData.waveValueMultiplier * budgetMultiplier));
            _maxEnemiesPerWave   = _waveControllerData.maxEnemiesPerWave;
            _initialSpawnTimer   = _waveControllerData.initialSpawnTimer;
            _maxWaves            = _waveControllerData.maxWaves;
            waveDuration         = _waveControllerData.waveDuration;
            spawnInterval        = _waveControllerData.spawnInterval;
            maxAlive             = _waveControllerData.maxAlive;
            enemyConfigs         = _waveControllerData.enemyConfigs
                .Select(e => new EnemyWaveConfig { enemyTypeId = e.enemyTypeId, cost = e.cost })
                .ToList();
            _isBossFight         = _waveControllerData.spawnBoss;
            _bossSpawnTimer      = _waveControllerData.bossSpawnDelay;

            GenerateWave();
        }

        private void OnDestroy()
        {
            if (_bossDeath != null)
                _bossDeath.OnDying -= OnBossDying;
        }

        private void Awake()
        {
            _spawner = GetComponent<EnemySpawner>();
            if (_spawner == null)
                Debug.LogError("EnemySpawner component not found on the same GameObject!");
        }

        void FixedUpdate()
        {
            if (_isBossFight)
            {
                // Після смерті боса нових ворогів немає — лише очікування переходу.
                if (_bossDefeated) return;

                _bossSpawnTimer -= Time.fixedDeltaTime;
                if (!_bossRequested && _bossSpawnTimer <= 0f)
                    SpawnBoss();
            }

            _initialSpawnTimer -= Time.fixedDeltaTime;
            waveTimer -= Time.fixedDeltaTime;

            if (spawnTimer > 0)
                spawnTimer -= Time.fixedDeltaTime;

            if (!_isSpawning && spawnTimer <= 0 && enemiesToSpawn.Count > 0)
                TrySpawnNextEnemy();

            _spawner.CleanupDeadEnemies();

            bool allEnemiesDefeated = enemiesToSpawn.Count == 0 && !_isSpawning && _spawner.GetAliveEnemiesCount() <= 0;
            bool waveCleared = allEnemiesDefeated && (_enemiesThisWave > 0 || waveTimer <= 0);
            if ((!_isWaveCompleting && waveCleared) || (currentWave == 0 && _initialSpawnTimer <= 0))
                CompleteWave();
        }

        private async void TrySpawnNextEnemy()
        {
            if (enemiesToSpawn.Count == 0 || _isSpawning) return;

            _isSpawning = true;
            try
            {
                // A pack: several enemies from one point just off-screen.
                int packSize = PackSize();
                Vector2 packCenter = _spawner.PickSpawnPosition();
                float scatter = _waveControllerData != null ? _waveControllerData.packScatter : 0f;

                for (int i = 0; i < packSize && enemiesToSpawn.Count > 0; i++)
                {
                    EnemyTypeId enemyTypeId = enemiesToSpawn.Peek();
                    GameObject spawnedEnemy = await _spawner.TrySpawnEnemyAt(enemyTypeId, maxAlive, packCenter, scatter);
                    if (spawnedEnemy == null || this == null)
                        break;

                    enemiesToSpawn.Dequeue();
                    ChampionRoll roll = _championRolls.Count > 0 ? _championRolls.Dequeue() : ChampionRoll.None;
                    TryMakeChampion(spawnedEnemy, enemyTypeId, roll);
                    spawnTimer = spawnInterval;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to spawn enemy: {e.Message}");
                spawnTimer = spawnInterval;
            }
            finally
            {
                _isSpawning = false;
            }
        }

        private void CompleteWave()
        {
            _isWaveCompleting = true;
            currentWave++;

            if (!_isBossFight && _maxWaves > 0 && currentWave > _maxWaves)
            {
                StartCoroutine(NotifyRunCompletedDelayed());
                return;
            }

            OnWaveCompleted?.Invoke();
            GenerateWave();
            _isWaveCompleting = false;
        }

        private async void SpawnBoss()
        {
            _bossRequested = true;
            try
            {
                GameObject boss = await _spawner.SpawnUntracked(_waveControllerData.bossTypeId, _waveControllerData.bossSpawnDistance);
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

            enemiesToSpawn.Clear();
            _championRolls.Clear();
            _spawner.KillAll();
            StartCoroutine(NotifyBossDefeatedDelayed());
        }

        private IEnumerator NotifyBossDefeatedDelayed()
        {
            yield return new WaitForSeconds(_waveControllerData.bossDefeatedDelay);
            OnRunCompleted?.Invoke();
        }

        private IEnumerator NotifyRunCompletedDelayed()
        {
            yield return new WaitForSeconds(_runCompletedDelay);
            OnRunCompleted?.Invoke();
            _isWaveCompleting = false;
        }

        public void GenerateWave()
        {
            _waveValue = currentWave * _waveValueMultiplier;
            waveBudget = _waveValue;
            GenerateEnemies();
            waveTimer = waveDuration;
            spawnTimer = spawnInterval;
            Debug.Log($"Wave {currentWave} started with {enemiesToSpawn.Count} enemies");
        }

        private void GenerateEnemies()
        {
            List<EnemyTypeId> generatedEnemies = new List<EnemyTypeId>();

            while (_waveValue > 0 && generatedEnemies.Count < _maxEnemiesPerWave)
            {
                List<EnemyWaveConfig> affordable = enemyConfigs.Where(e => e.cost <= _waveValue).ToList();
                if (affordable.Count == 0) break;

                EnemyWaveConfig chosen = affordable[Random.Range(0, affordable.Count)];
                generatedEnemies.Add(chosen.enemyTypeId);
                _waveValue -= chosen.cost;
            }

            enemiesToSpawn.Clear();
            foreach (var enemy in generatedEnemies)
                enemiesToSpawn.Enqueue(enemy);

            _enemiesThisWave = enemiesToSpawn.Count;
            RollChampions(generatedEnemies.Count);
        }

        private int PackSize()
        {
            if (_waveControllerData == null) return 1;
            int min = Mathf.Max(1, _waveControllerData.packSizeMin);
            int max = Mathf.Max(min, _waveControllerData.packSizeMax);
            return Random.Range(min, max + 1);
        }

        // ---------- Champions ----------

        private void RollChampions(int count)
        {
            _championRolls.Clear();
            if (_waveControllerData == null) return;

            int guaranteed = GuaranteedChampionsInWave(_waveControllerData.guaranteedChampions, _maxWaves, currentWave);
            if (count == 0)
            {
                _pendingGuaranteedChampions += guaranteed;
                return;
            }
            if (guaranteed > count)
                _pendingGuaranteedChampions += guaranteed - count;

            for (int i = 0; i < count; i++)
            {
                bool isGuaranteed = IsGuaranteedSlot(i, count, guaranteed);
                _championRolls.Enqueue(isGuaranteed ? ChampionRoll.Guaranteed
                    : Random.value < _waveControllerData.championChance ? ChampionRoll.Random
                    : ChampionRoll.None);
            }
        }

        private void TryMakeChampion(GameObject enemy, EnemyTypeId enemyTypeId, ChampionRoll roll)
        {
            bool fromPending = roll != ChampionRoll.Guaranteed && _pendingGuaranteedChampions > 0;
            if (fromPending)
                roll = ChampionRoll.Guaranteed;

            if (roll == ChampionRoll.None)
                return;
            if (roll == ChampionRoll.Random && AliveChampions() >= _waveControllerData.maxChampionsAlive)
                return;

            if (_spawner.MakeChampion(enemy, enemyTypeId))
            {
                _champions.Add(enemy.GetComponent<ChampionAura>());
                if (fromPending)
                    _pendingGuaranteedChampions--;
            }
            else if (!fromPending)
            {
                // This type cannot be a champion: the next spawn takes over.
                _pendingGuaranteedChampions++;
            }
        }

        private int AliveChampions()
        {
            _champions.RemoveAll(champion => champion == null || !champion.IsActive);
            return _champions.Count;
        }

        /// <summary>
        /// How many of <paramref name="guaranteed"/> champions per fight come in <paramref name="wave"/> (1-based):
        /// champion i comes in wave 1 + i * maxWaves / guaranteed, so they spread over the fight.
        /// Fights without a wave limit (boss) get them all in wave 1.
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

        /// <summary>Whether queue slot <paramref name="index"/> of <paramref name="count"/> holds one of the
        /// wave's <paramref name="guaranteed"/> champions: they sit evenly inside the wave (one = the middle).</summary>
        public static bool IsGuaranteedSlot(int index, int count, int guaranteed)
        {
            for (int j = 0; j < guaranteed && j < count; j++)
            {
                if ((j + 1) * count / (guaranteed + 1) == index)
                    return true;
            }
            return false;
        }
    }
}