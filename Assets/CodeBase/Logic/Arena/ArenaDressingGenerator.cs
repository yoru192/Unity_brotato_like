using System.Collections.Generic;
using CodeBase.StaticData.Arena;
using UnityEngine;

namespace CodeBase.Logic.Arena
{
    /// <summary>
    /// Deterministic obstacle placement for an arena (pure logic, no scene access).
    /// Rules: inside the bounds minus the edge inset, outside the hero clear radius, and every two
    /// obstacles at least <see cref="ArenaDressingStaticData.minPassage"/> apart edge to edge, so with
    /// round footprints no passage is narrower than that and no area gets closed off.
    /// </summary>
    public static class ArenaDressingGenerator
    {
        public static List<ObstaclePlacement> Generate(ArenaDressingStaticData config, Rect bounds,
            Vector2 heroStart, int seed)
        {
            var placements = new List<ObstaclePlacement>();
            if (config == null || config.obstacles == null)
                return placements;

            var random = new System.Random(seed);

            foreach (int entryIndex in EntriesBiggestFirst(config))
            {
                ArenaDressingStaticData.ObstacleEntry entry = config.obstacles[entryIndex];
                float inset = config.edgeInset + entry.radius;
                if (bounds.width <= inset * 2f || bounds.height <= inset * 2f)
                    continue;

                for (int i = 0; i < entry.count; i++)
                {
                    for (int attempt = 0; attempt < config.attemptsPerObstacle; attempt++)
                    {
                        var position = new Vector2(
                            Lerp(bounds.xMin + inset, bounds.xMax - inset, random.NextDouble()),
                            Lerp(bounds.yMin + inset, bounds.yMax - inset, random.NextDouble()));
                        bool flipX = random.Next(2) == 0;

                        if (!IsFree(position, entry.radius, heroStart, config, placements))
                            continue;

                        placements.Add(new ObstaclePlacement(entryIndex, position, entry.radius, flipX));
                        break;
                    }
                }
            }

            return placements;
        }

        private static bool IsFree(Vector2 position, float radius, Vector2 heroStart,
            ArenaDressingStaticData config, List<ObstaclePlacement> placed)
        {
            if (Vector2.Distance(position, heroStart) < config.heroClearRadius + radius)
                return false;

            foreach (ObstaclePlacement other in placed)
            {
                float minDistance = radius + other.Radius + config.minPassage;
                if ((position - other.Position).sqrMagnitude < minDistance * minDistance)
                    return false;
            }

            return true;
        }

        private static List<int> EntriesBiggestFirst(ArenaDressingStaticData config)
        {
            var order = new List<int>(config.obstacles.Count);
            for (int i = 0; i < config.obstacles.Count; i++)
                if (config.obstacles[i] != null)
                    order.Add(i);

            // Stable: equal radii keep their asset order, so the result only depends on the seed.
            order.Sort((a, b) =>
            {
                int byRadius = config.obstacles[b].radius.CompareTo(config.obstacles[a].radius);
                return byRadius != 0 ? byRadius : a.CompareTo(b);
            });
            return order;
        }

        private static float Lerp(float from, float to, double t) => from + (to - from) * (float)t;
    }
}
