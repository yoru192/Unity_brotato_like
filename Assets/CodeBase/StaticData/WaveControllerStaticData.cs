using System;
using System.Collections.Generic;
using CodeBase.StaticData.Enemy;
using UnityEngine;

namespace CodeBase.StaticData
{
    [CreateAssetMenu(fileName = "WaveData", menuName = "StaticData/Wave")]
    public class WaveControllerStaticData : ScriptableObject
    {
        [Header("Wave Settings")]
        public int maxWaves = 20;
        public int waveValueMultiplier = 10;
        public int maxEnemiesPerWave = 50;
        public float initialSpawnTimer;
        public int waveDuration = 60;
        public float spawnInterval = 2f;
        public int maxAlive = 10;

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
        [Tooltip("Бій з босом: бос з'являється на старті, а забіг закінчується його смертю (maxWaves ігнорується). " +
                 "Звичайні хвилі з enemyConfigs ідуть далі як фон.")]
        public bool spawnBoss;
        public EnemyTypeId bossTypeId = EnemyTypeId.BroodQueen;
        [Tooltip("Секунди від старту рівня до появи боса.")]
        public float bossSpawnDelay = 2f;
        [Tooltip("Бос з'являється на точці спавну, чия відстань до гравця найближча до цієї (одразу в полі зору).")]
        public float bossSpawnDistance = 9f;
        [Tooltip("Секунди від смерті боса до завершення забігу.")]
        public float bossDefeatedDelay = 3f;

        [Header("Champions (see ChampionStaticData)")]
        [Tooltip("Champions guaranteed per fight, spread over the waves (each in the middle of its wave).")]
        [Min(0)] public int guaranteedChampions;
        [Tooltip("Chance (0..1) for any other spawned enemy to be a champion.")]
        [Range(0f, 1f)] public float championChance;
        [Tooltip("Random champions are not made while this many are alive (guaranteed ones ignore it).")]
        [Min(1)] public int maxChampionsAlive = 1;

        [Header("Enemy Configs")]
        public List<EnemyConfig> enemyConfigs = new List<EnemyConfig>();

        [Serializable]
        public class EnemyConfig
        {
            public EnemyTypeId enemyTypeId;
            public int cost = 1;
        }
    }
}