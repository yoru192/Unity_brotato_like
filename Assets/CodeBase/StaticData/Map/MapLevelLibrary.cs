using System;
using System.Collections.Generic;
using System.Linq;
using CodeBase.Infrastructure.Map;
using UnityEngine;

namespace CodeBase.StaticData.Map
{
    /// <summary>
    /// Content for the procedural map: a pool of wave configurations per node type. The wave
    /// config for a given node is chosen deterministically (map seed + node id) so the same node
    /// always launches the same run.
    /// </summary>
    [CreateAssetMenu(fileName = "MapLevelLibrary", menuName = "StaticData/Map/Level Library")]
    public class MapLevelLibrary : ScriptableObject
    {
        public List<TypedLevelPool> pools = new List<TypedLevelPool>();

        [Serializable]
        public class TypedLevelPool
        {
            public NodeType type;
            public List<WaveControllerStaticData> configs = new List<WaveControllerStaticData>();
            [Tooltip("Chance of each wave difficulty by map row. Empty = any config, whatever its difficulty.")]
            public List<DifficultyChances> difficultyByRow = new List<DifficultyChances>();
        }

        /// <summary>Relative weights, so they do not have to add up to 100.</summary>
        [Serializable]
        public class DifficultyChances
        {
            [Tooltip("First map row (from 0) with these chances; they hold until the next entry's row.")]
            [Min(0)] public int fromRow;
            [Min(0f)] public float easy;
            [Min(0f)] public float normal;
            [Min(0f)] public float hard;

            public float For(WaveDifficulty difficulty)
            {
                switch (difficulty)
                {
                    case WaveDifficulty.Easy: return easy;
                    case WaveDifficulty.Normal: return normal;
                    case WaveDifficulty.Hard: return hard;
                    default: return 0f;
                }
            }
        }

        public WaveControllerStaticData WaveConfigFor(MapNode node, int mapSeed)
        {
            TypedLevelPool pool = PoolFor(node.RoomType);
            if (pool == null || pool.configs.Count == 0)
            {
                Debug.LogError($"MapLevelLibrary has no wave configs for node type {node.RoomType}");
                return null;
            }

            // Deterministic per node: same map + same node => same config, but varied across the map.
            var random = new System.Random(mapSeed * 73856093 ^ node.Id * 19349663);
            List<WaveControllerStaticData> candidates = CandidatesFor(pool, node.Row, random.NextDouble());
            return candidates[random.Next(candidates.Count)];
        }

        /// <summary>
        /// Configs of the difficulty that <paramref name="roll"/> (0..1) lands on for this row. Difficulties without
        /// configs are left out of the roll; the whole pool if the row has no chances.
        /// </summary>
        public static List<WaveControllerStaticData> CandidatesFor(TypedLevelPool pool, int row, double roll)
        {
            DifficultyChances chances = ChancesFor(pool.difficultyByRow, row);
            if (chances == null)
                return pool.configs;

            var groups = pool.configs
                .Where(config => config != null && chances.For(config.difficulty) > 0f)
                .GroupBy(config => config.difficulty)
                .OrderBy(group => group.Key)
                .ToList();
            if (groups.Count == 0)
                return pool.configs;

            double left = roll * groups.Sum(group => chances.For(group.Key));
            foreach (var group in groups)
            {
                left -= chances.For(group.Key);
                if (left < 0d)
                    return group.ToList();
            }
            return groups[groups.Count - 1].ToList();
        }

        private static DifficultyChances ChancesFor(List<DifficultyChances> byRow, int row) =>
            byRow.Where(chances => chances.fromRow <= row).OrderByDescending(chances => chances.fromRow).FirstOrDefault();

        private TypedLevelPool PoolFor(NodeType type) =>
            pools.FirstOrDefault(p => p.type == type);
    }
}
