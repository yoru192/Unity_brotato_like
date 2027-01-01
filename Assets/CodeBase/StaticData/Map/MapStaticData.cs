using CodeBase.Infrastructure.Map;
using UnityEngine;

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
        [Tooltip("With the boss row.")]
        [Min(2)] public int rows = 16;
        [Min(2)] public int columns = 7;

        [Header("Paths")]
        [Min(1)] public int pathCount = 7;

        [Header("Nodes on the whole map (the rest are fights)")]
        [Min(0)] public int eliteCount = 5;
        [Min(0)] public int shopCount = 3;
        [Tooltip("Campfires besides the guaranteed row before the boss.")]
        [Min(0)] public int minCampfires = 6;
        [Min(0)] public int maxCampfires = 7;
        [Tooltip("\"?\" nodes; the middle of the range is the most likely.")]
        [Min(0)] public int minUnknown = 10;
        [Min(0)] public int maxUnknown = 14;

        [Header("Row Rules")]
        [Min(0)] public int guaranteedCombatRows = 1;
        [Tooltip("First row (0 = the bottom one) where elites and campfires may appear.")]
        [Min(0)] public int firstEliteAndCampfireRow = 5;
        [Tooltip("A full row of treasure, counted from the last row before the boss (1 = that row); 0 = none.")]
        [Min(0)] public int treasureRowFromEnd = 7;
        public bool forceCampfireBeforeBoss = true;

        [Header("Difficulty by row (boss nodes are tuned by hand and not scaled)")]
        [Tooltip("Enemy max HP grows by this share per map row (0.1 = +10% per row).")]
        [Min(0f)] public float enemyHealthPerRow = 0.1f;
        [Tooltip("Damage the hero takes grows by this share per map row.")]
        [Min(0f)] public float enemyDamagePerRow = 0.05f;
        [Tooltip("Wave objective (kills needed) grows by this share per map row.")]
        [Min(0f)] public float waveBudgetPerRow = 0.05f;

        [Header("What a \"?\" node turns into (the rest are events)")]
        [Tooltip("Chance of the first \"?\". It grows by itself with every \"?\" that is something else (0.1, 0.2, 0.3...).")]
        [Range(0f, 1f)] public float unknownFightChance = 0.1f;
        [Range(0f, 1f)] public float unknownShopChance = 0.03f;
        [Range(0f, 1f)] public float unknownTreasureChance = 0.02f;

        [Header("Treasure")]
        [Tooltip("Gold in a treasure node.")]
        [Min(0)] public int treasureGold = 50;

        [Header("Elite reward")]
        [Tooltip("Chance that a beaten elite gives a weapon transformation, or awakens the one the hero has.")]
        [Range(0f, 1f)] public float eliteMutationChance = 0.5f;

        [Header("Random relics (weights)")]
        [Tooltip("When a rarity has run out, the next one up is given.")]
        [Min(0f)] public float commonRelicWeight = 50f;
        [Min(0f)] public float uncommonRelicWeight = 33f;
        [Min(0f)] public float rareRelicWeight = 17f;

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
            EliteCount = eliteCount,
            ShopCount = shopCount,
            MinCampfires = minCampfires,
            MaxCampfires = maxCampfires,
            MinUnknown = minUnknown,
            MaxUnknown = maxUnknown,
            GuaranteedCombatRows = guaranteedCombatRows,
            FirstEliteAndCampfireRow = firstEliteAndCampfireRow,
            TreasureRowFromEnd = treasureRowFromEnd,
            ForceCampfireBeforeBoss = forceCampfireBeforeBoss,
        };
    }
}
