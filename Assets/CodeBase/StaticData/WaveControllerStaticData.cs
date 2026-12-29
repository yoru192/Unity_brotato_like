using System;
using System.Collections.Generic;
using CodeBase.StaticData.Enemy;
using UnityEngine;

namespace CodeBase.StaticData
{
    /// <summary>
    /// One combat fight: enemies keep coming in packs (up to the alive cap) until the wave objective is met;
    /// after the last wave the fight is won and the enemies still alive vanish without rewards. The waves are either
    /// all alike (the common fields) or described one by one in <see cref="stages"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "WaveData", menuName = "StaticData/Wave")]
    public class WaveControllerStaticData : ScriptableObject
    {
        [Header("Waves")]
        [Min(1)] public int maxWaves = 3;
        [Tooltip("Seconds before the first wave starts.")]
        public float initialSpawnTimer = 2f;

        [Header("Objective")]
        public WaveObjectiveKind objective = WaveObjectiveKind.KillCount;
        [Tooltip("Kill count: kills needed in the first wave.")]
        [Min(1)] public int firstWaveKills = 20;
        [Tooltip("Kill count: extra kills needed per later wave.")]
        [Min(0)] public int killsPerWave = 10;

        [Header("Spawning")]
        [Tooltip("Seconds between packs.")]
        public float spawnInterval = 2f;
        [Tooltip("Most enemies alive at once in the last wave.")]
        public int maxAlive = 10;
        [Tooltip("Share of maxAlive allowed in the first wave; grows linearly to 1 by the last wave.")]
        [Range(0.1f, 1f)] public float firstWaveAliveShare = 0.6f;
        [Tooltip("Below this many alive, packs come several times faster (keeps the arena busy).")]
        [Min(0)] public int minAlive = 5;

        [Header("Packs")]
        [Tooltip("Enemies come in packs of this many (random in range) from one side of the screen.")]
        [Min(1)] public int packSizeMin = 1;
        [Min(1)] public int packSizeMax = 1;
        [Tooltip("How far pack members appear from the pack's spawn point.")]
        [Min(0f)] public float packScatter = 2f;

        [Header("Map rows (MapLevelLibrary picks only configs whose range holds the node's row)")]
        [Min(0)] public int minMapRow;
        [Tooltip("-1 = no upper limit.")]
        public int maxMapRow = -1;

        public bool FitsRow(int row) => row >= minMapRow && (maxMapRow < 0 || row <= maxMapRow);

        [Header("Boss")]
        [Tooltip("Бій з босом: бос з'являється на старті, а забіг закінчується його смертю (хвилі й мета ігноруються). " +
                 "Вороги з enemyConfigs ідуть далі як фон.")]
        public bool spawnBoss;
        public EnemyTypeId bossTypeId = EnemyTypeId.BroodQueen;
        [Tooltip("Секунди від старту рівня до появи боса.")]
        public float bossSpawnDelay = 2f;
        [Tooltip("Бос з'являється на точці спавну, чия відстань до гравця найближча до цієї (одразу в полі зору).")]
        public float bossSpawnDistance = 9f;
        [Tooltip("Секунди від смерті боса до завершення забігу.")]
        public float bossDefeatedDelay = 3f;

        [Header("Champions (see ChampionStaticData)")]
        [Tooltip("Champions guaranteed per fight, spread over the waves (evenly inside their wave by kills).")]
        [Min(0)] public int guaranteedChampions;
        [Tooltip("Chance (0..1) for any other spawned enemy to be a champion.")]
        [Range(0f, 1f)] public float championChance;
        [Tooltip("Random champions are not made while this many are alive (guaranteed ones ignore it).")]
        [Min(1)] public int maxChampionsAlive = 1;

        [Header("Enemy Configs")]
        [Tooltip("Enemy types of this fight. Higher cost = rarer (picked with weight 1 / cost).")]
        public List<EnemyConfig> enemyConfigs = new List<EnemyConfig>();

        [Header("Scenario")]
        [Tooltip("Waves described one by one. Empty = the common fields above (Hard, Elite, Boss, Shop).")]
        public List<WaveStage> stages = new List<WaveStage>();
        [Tooltip("Seconds without new enemies before every wave except the first. Used only with stages.")]
        [Min(0f)] public float restBetweenWaves;
        [Tooltip("No new packs once the living enemies are enough to finish the wave. Used only with stages.")]
        public bool clearBetweenWaves;
        [Tooltip("Multiplier on the damage the hero takes in this fight, on top of the map row.")]
        [Range(0.1f, 2f)] public float heroDamageFactor = 1f;

        public int WaveCount => stages.Count > 0 ? stages.Count : Mathf.Max(1, maxWaves);

        /// <summary>The scenario of <paramref name="wave"/> (1-based); null when the common fields apply.</summary>
        public WaveStage StageFor(int wave) =>
            stages.Count > 0 ? stages[Mathf.Clamp(wave - 1, 0, stages.Count - 1)] : null;

        [Serializable]
        public class EnemyConfig
        {
            public EnemyTypeId enemyTypeId;
            [Min(1)] public int cost = 1;
        }

        /// <summary>One wave of a scenario. Its goal still comes from firstWaveKills and killsPerWave.</summary>
        [Serializable]
        public class WaveStage
        {
            [Tooltip("Most enemies alive at once.")]
            [Min(1)] public int maxAlive = 10;
            [Tooltip("Below this many alive, packs come several times faster.")]
            [Min(0)] public int minAlive = 3;
            [Tooltip("Seconds between packs.")]
            [Min(0.1f)] public float spawnInterval = 3f;
            [Min(1)] public int packSizeMin = 2;
            [Min(1)] public int packSizeMax = 3;
            [Tooltip("Enemy types of this wave, each listed once.")]
            public List<StageEnemy> enemies = new List<StageEnemy>();
        }

        [Serializable]
        public class StageEnemy
        {
            public EnemyTypeId enemyTypeId;
            [Tooltip("Higher = more often.")]
            [Min(0.01f)] public float weight = 1f;
            [Tooltip("Most of this type alive at once. 0 = no own limit.")]
            [Min(0)] public int maxAlive;
            [Tooltip("Places taken under the wave's cap. Parasite = 3: that many enemies are left after it dies.")]
            [Min(1)] public int slots = 1;
        }
    }
}
