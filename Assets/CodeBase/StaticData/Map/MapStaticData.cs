using CodeBase.Infrastructure.Map;
using UnityEngine;
using UnityEngine.Serialization;

namespace CodeBase.StaticData.Map
{
    /// <summary>
    /// Editor-tunable parameters for procedural map generation. Mirrors
    /// <see cref="MapGenerationConfig"/> and converts to it for the pure generator.
    /// </summary>
    [CreateAssetMenu(fileName = "MapStaticData", menuName = "StaticData/Map/Map Settings")]
    public class MapStaticData : ScriptableObject
    {
        [Header("Grid")]
        [Min(2)] public int rows = 12;
        [Min(2)] public int columns = 7;

        [Header("Paths")]
        [Min(1)] public int pathCount = 6;

        [Header("Node Type Chances")]
        [Range(0f, 1f)] public float eliteChance = 0.16f;
        [Range(0f, 1f)] public float shopChance = 0.12f;
        [Range(0f, 1f)] public float campfireChance = 0.10f;
        [Min(0)] public int minEliteRow = 3;

        [Header("Row Rules")]
        [Min(0)] public int guaranteedCombatRows = 2;
        public bool forceCampfireBeforeBoss = true;

        [Header("Difficulty by row (boss nodes are tuned by hand and not scaled)")]
        [Tooltip("Enemy max HP grows by this share per map row (0.1 = +10% per row).")]
        [Min(0f)] public float enemyHealthPerRow = 0.1f;
        [Tooltip("Damage the hero takes grows by this share per map row.")]
        [Min(0f)] public float enemyDamagePerRow = 0.05f;
        [Tooltip("Wave objective (kills needed) grows by this share per map row.")]
        [Min(0f)] public float waveBudgetPerRow = 0.05f;

        [Header("Elite reward")]
        [Tooltip("Chance that a beaten elite drops a chest. The reward is rolled from " +
                 "Resources/StaticData/Loot/EliteChest.")]
        [FormerlySerializedAs("eliteMutationChance")]
        [Range(0f, 1f)] public float eliteChestChance = 1f;

        [Header("Meta Rewards (есенція між забігами)")]
        [Tooltip("Скільки есенції дається за кожен пройдений вузол карти наприкінці забігу.")]
        [Min(0)] public int essencePerCompletedNode = 5;
        [Tooltip("Додаткова есенція за перемогу (пройдену карту).")]
        [Min(0)] public int essenceForWin = 50;

        public MapGenerationConfig ToGenerationConfig() => new MapGenerationConfig
        {
            Rows = rows,
            Columns = columns,
            PathCount = pathCount,
            EliteChance = eliteChance,
            ShopChance = shopChance,
            CampfireChance = campfireChance,
            MinEliteRow = minEliteRow,
            GuaranteedCombatRows = guaranteedCombatRows,
            ForceCampfireBeforeBoss = forceCampfireBeforeBoss,
        };
    }
}
