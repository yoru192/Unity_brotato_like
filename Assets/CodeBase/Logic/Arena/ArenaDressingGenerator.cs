using System.Collections.Generic;
using CodeBase.StaticData.Arena;
using UnityEngine;

namespace CodeBase.Logic.Arena
{
    /// <summary>
    /// Deterministic obstacle placement for an arena (pure logic, no scene access).
    ///
    /// 1. Clusters: centres at least <c>clusterMinSpacing</c> apart; each grows a solid formation by
    ///    attaching overlapping members to earlier ones (along one axis for a ridge).
    /// 2. Scatter: loose obstacles, partly near cluster centres, partly anywhere.
    ///
    /// Spacing rule for any two obstacles: they overlap (same formation only) or keep
    /// <c>minPassage</c> edge to edge. So passages are never narrower than that; formations are
    /// solid blobs of overlapping rocks and do not enclose walkable pockets.
    /// Everything stays inside the bounds minus <c>edgeInset</c> and outside <c>heroClearRadius</c>.
    /// </summary>
    public class ArenaDressingGenerator
    {
        // Attach distance as a fraction of the two radii: < 1 means the members overlap.
        private const float MinAttach = 0.65f;
        private const float MaxAttach = 0.92f;
        private const float RidgeAngleJitter = 25f * Mathf.Deg2Rad;

        private readonly ArenaDressingStaticData _config;
        private readonly Rect _bounds;
        private readonly Vector2 _heroStart;
        private readonly System.Random _random;
        private readonly List<ObstaclePlacement> _placements = new List<ObstaclePlacement>();
        private readonly List<Vector2> _clusterCentres = new List<Vector2>();

        public static List<ObstaclePlacement> Generate(ArenaDressingStaticData config, Rect bounds,
            Vector2 heroStart, int seed)
        {
            if (config == null || config.obstacles == null || config.obstacles.Count == 0)
                return new List<ObstaclePlacement>();

            var generator = new ArenaDressingGenerator(config, bounds, heroStart, seed);
            generator.PlaceClusters();
            generator.PlaceScatter();
            return generator._placements;
        }

        /// <summary>
        /// A solid wall of overlapping obstacles along the arena edge (indices into <c>config.border</c>),
        /// so the boundary is visible. Every footprint stays within <c>borderDepth</c> from the edge
        /// (centres may sit outside the bounds); pieces overlap their neighbours, so there are no gaps.
        /// </summary>
        public static List<ObstaclePlacement> GenerateBorder(ArenaDressingStaticData config, Rect bounds, int seed)
        {
            var wall = new List<ObstaclePlacement>();
            if (config == null || config.border == null || config.border.Count == 0 || TotalBorderWeight(config) <= 0f)
                return wall;

            var generator = new ArenaDressingGenerator(config, bounds, bounds.center, unchecked(seed * 7 + 3));
            // start, direction along the side, inward normal, length
            generator.BuildWallSide(wall, new Vector2(bounds.xMin, bounds.yMin), Vector2.right, Vector2.up, bounds.width);
            generator.BuildWallSide(wall, new Vector2(bounds.xMin, bounds.yMax), Vector2.right, Vector2.down, bounds.width);
            generator.BuildWallSide(wall, new Vector2(bounds.xMin, bounds.yMin), Vector2.up, Vector2.right, bounds.height);
            generator.BuildWallSide(wall, new Vector2(bounds.xMax, bounds.yMin), Vector2.up, Vector2.left, bounds.height);
            return wall;
        }

        private void BuildWallSide(List<ObstaclePlacement> wall, Vector2 start, Vector2 along, Vector2 inward, float length)
        {
            int entry = RandomBorderEntry();
            float offset = WallOffset(entry);
            float t = 0f;
            while (t <= length)
            {
                float radius = _config.border[entry].radius;
                wall.Add(new ObstaclePlacement(entry, start + along * t + inward * offset, radius,
                    _random.Next(2) == 0, ObstaclePlacement.NoCluster));

                // Next piece overlaps this one: centre distance = (r1 + r2) * 0.6..0.8, taking the
                // sideways difference of the two centres into account.
                int next = RandomBorderEntry();
                float nextOffset = WallOffset(next);
                float sum = radius + _config.border[next].radius;
                float target = sum * RandomRange(0.6f, 0.8f);
                float side = nextOffset - offset;
                t += Mathf.Sqrt(Mathf.Max(target * target - side * side, 0.09f * sum * sum));
                entry = next;
                offset = nextOffset;
            }
        }

        // Inner edge of the footprint lands 0..1 unit short of borderDepth; the centre may be outside the bounds.
        private float WallOffset(int entry) =>
            _config.borderDepth - _config.border[entry].radius - RandomRange(0f, 1f);

        private int RandomBorderEntry()
        {
            float pick = (float)_random.NextDouble() * TotalBorderWeight(_config);
            for (int i = 0; i < _config.border.Count; i++)
            {
                ArenaDressingStaticData.BorderEntry entry = _config.border[i];
                if (entry == null || entry.weight <= 0f)
                    continue;
                pick -= entry.weight;
                if (pick <= 0f)
                    return i;
            }
            for (int i = _config.border.Count - 1; i >= 0; i--)
                if (_config.border[i] != null && _config.border[i].weight > 0f)
                    return i;
            return 0;
        }

        private static float TotalBorderWeight(ArenaDressingStaticData config)
        {
            float total = 0f;
            foreach (ArenaDressingStaticData.BorderEntry entry in config.border)
                if (entry != null && entry.weight > 0f)
                    total += entry.weight;
            return total;
        }

        /// <summary>
        /// Walk-through decor (indices into <c>config.decor</c>): never on top of an obstacle or another
        /// prop, partly near the cluster centres. Not bound by minPassage, since it has no collision.
        /// </summary>
        public static List<ObstaclePlacement> GenerateDecor(ArenaDressingStaticData config, Rect bounds,
            Vector2 heroStart, int seed, List<ObstaclePlacement> obstacles)
        {
            var decor = new List<ObstaclePlacement>();
            if (config == null || config.decor == null || config.decor.Count == 0)
                return decor;

            // Own random stream, so adding decor never changes the obstacle layout of a seed.
            var generator = new ArenaDressingGenerator(config, bounds, heroStart, unchecked(seed * 31 + 17));
            // Clusters are generated one after another and start with their centre.
            int lastCluster = ObstaclePlacement.NoCluster;
            foreach (ObstaclePlacement obstacle in obstacles)
            {
                if (obstacle.ClusterId != ObstaclePlacement.NoCluster && obstacle.ClusterId != lastCluster)
                    generator._clusterCentres.Add(obstacle.Position);
                lastCluster = obstacle.ClusterId;
            }

            for (int entry = 0; entry < config.decor.Count; entry++)
            {
                ArenaDressingStaticData.DecorEntry decorEntry = config.decor[entry];
                if (decorEntry == null)
                    continue;

                for (int i = 0; i < decorEntry.count; i++)
                {
                    for (int attempt = 0; attempt < config.attemptsPerObstacle; attempt++)
                    {
                        Vector2 position = generator.DecorCandidate(decorEntry.radius);
                        if (!generator.DecorFits(position, decorEntry.radius, obstacles, decor))
                            continue;

                        decor.Add(new ObstaclePlacement(entry, position, decorEntry.radius,
                            generator._random.Next(2) == 0, ObstaclePlacement.NoCluster));
                        break;
                    }
                }
            }

            return decor;
        }

        private Vector2 DecorCandidate(float radius)
        {
            if (_clusterCentres.Count > 0 && _random.NextDouble() < _config.decorNearClusterChance)
            {
                Vector2 centre = _clusterCentres[_random.Next(_clusterCentres.Count)];
                float angle = (float)(_random.NextDouble() * Mathf.PI * 2f);
                float distance = Mathf.Sqrt((float)_random.NextDouble()) * _config.scatterNearClusterRadius;
                return centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
            }

            return new Vector2(
                RandomRange(_bounds.xMin + radius, _bounds.xMax - radius),
                RandomRange(_bounds.yMin + radius, _bounds.yMax - radius));
        }

        private bool DecorFits(Vector2 position, float radius, List<ObstaclePlacement> obstacles,
            List<ObstaclePlacement> decor)
        {
            if (position.x < _bounds.xMin + radius || position.x > _bounds.xMax - radius ||
                position.y < _bounds.yMin + radius || position.y > _bounds.yMax - radius)
                return false;

            // Keep the start area readable.
            if (Vector2.Distance(position, _heroStart) < _config.heroClearRadius * 0.5f + radius)
                return false;

            foreach (ObstaclePlacement other in obstacles)
                if (Vector2.Distance(position, other.Position) < radius + other.Radius)
                    return false;
            foreach (ObstaclePlacement other in decor)
                if (Vector2.Distance(position, other.Position) < radius + other.Radius)
                    return false;
            return true;
        }

        private ArenaDressingGenerator(ArenaDressingStaticData config, Rect bounds, Vector2 heroStart, int seed)
        {
            _config = config;
            _bounds = bounds;
            _heroStart = heroStart;
            _random = new System.Random(seed);
        }

        private void PlaceClusters()
        {
            int core = BiggestClusterEntry();
            if (core < 0)
                return;

            for (int clusterId = 0; clusterId < _config.clusterCount; clusterId++)
            {
                if (!TryFindClusterCentre(core, out Vector2 centre))
                    continue;

                _clusterCentres.Add(centre);
                Add(core, centre, clusterId);
                GrowFormation(clusterId, centre);
            }
        }

        private bool TryFindClusterCentre(int coreEntry, out Vector2 centre)
        {
            float radius = _config.obstacles[coreEntry].radius;
            for (int attempt = 0; attempt < _config.attemptsPerObstacle; attempt++)
            {
                centre = RandomPointInside(radius);
                if (!FarFromClusterCentres(centre) || !IsFree(centre, radius, ObstaclePlacement.NoCluster))
                    continue;
                return true;
            }

            centre = default;
            return false;
        }

        private void GrowFormation(int clusterId, Vector2 centre)
        {
            int members = _random.Next(_config.clusterMinMembers, Mathf.Max(_config.clusterMinMembers, _config.clusterMaxMembers) + 1);
            bool ridge = _random.NextDouble() < _config.ridgeChance;
            float axis = (float)(_random.NextDouble() * Mathf.PI);
            int firstMember = _placements.Count - 1;

            for (int member = 1; member < members; member++)
            {
                int entry = RandomClusterEntry();
                float radius = _config.obstacles[entry].radius;

                for (int attempt = 0; attempt < _config.attemptsPerObstacle; attempt++)
                {
                    ObstaclePlacement anchor = _placements[firstMember + _random.Next(_placements.Count - firstMember)];
                    float angle = ridge
                        ? axis + (_random.Next(2) == 0 ? 0f : Mathf.PI) + RandomRange(-RidgeAngleJitter, RidgeAngleJitter)
                        : (float)(_random.NextDouble() * Mathf.PI * 2f);
                    float distance = (anchor.Radius + radius) * RandomRange(MinAttach, MaxAttach);
                    Vector2 position = anchor.Position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

                    if (!InsideArea(position, radius) || !IsFree(position, radius, clusterId))
                        continue;

                    Add(entry, position, clusterId);
                    break;
                }
            }
        }

        private void PlaceScatter()
        {
            foreach (int entry in EntriesBiggestFirst())
            {
                float radius = _config.obstacles[entry].radius;
                for (int i = 0; i < _config.obstacles[entry].scatterCount; i++)
                {
                    for (int attempt = 0; attempt < _config.attemptsPerObstacle; attempt++)
                    {
                        Vector2 position = ScatterCandidate(radius);
                        if (!InsideArea(position, radius) || !IsFree(position, radius, ObstaclePlacement.NoCluster))
                            continue;

                        Add(entry, position, ObstaclePlacement.NoCluster);
                        break;
                    }
                }
            }
        }

        private Vector2 ScatterCandidate(float radius)
        {
            if (_clusterCentres.Count > 0 && _random.NextDouble() < _config.scatterNearClusterChance)
            {
                Vector2 centre = _clusterCentres[_random.Next(_clusterCentres.Count)];
                float angle = (float)(_random.NextDouble() * Mathf.PI * 2f);
                float distance = Mathf.Sqrt((float)_random.NextDouble()) * _config.scatterNearClusterRadius;
                return centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
            }

            return RandomPointInside(radius);
        }

        /// <summary>
        /// Two obstacles either overlap (only inside one formation) or keep minPassage edge to edge.
        /// </summary>
        private bool IsFree(Vector2 position, float radius, int clusterId)
        {
            if (Vector2.Distance(position, _heroStart) < _config.heroClearRadius + radius)
                return false;

            foreach (ObstaclePlacement other in _placements)
            {
                float gap = Vector2.Distance(position, other.Position) - radius - other.Radius;
                bool sameFormation = clusterId != ObstaclePlacement.NoCluster && other.ClusterId == clusterId;
                if (sameFormation && gap < 0f)
                    continue;
                if (gap < _config.minPassage)
                    return false;
            }

            return true;
        }

        private bool FarFromClusterCentres(Vector2 centre)
        {
            float minSqr = _config.clusterMinSpacing * _config.clusterMinSpacing;
            foreach (Vector2 other in _clusterCentres)
                if ((centre - other).sqrMagnitude < minSqr)
                    return false;
            return true;
        }

        private bool InsideArea(Vector2 position, float radius)
        {
            float inset = _config.edgeInset + radius;
            return position.x >= _bounds.xMin + inset && position.x <= _bounds.xMax - inset
                && position.y >= _bounds.yMin + inset && position.y <= _bounds.yMax - inset;
        }

        private Vector2 RandomPointInside(float radius)
        {
            float inset = _config.edgeInset + radius;
            return new Vector2(
                RandomRange(_bounds.xMin + inset, _bounds.xMax - inset),
                RandomRange(_bounds.yMin + inset, _bounds.yMax - inset));
        }

        private void Add(int entry, Vector2 position, int clusterId) =>
            _placements.Add(new ObstaclePlacement(entry, position, _config.obstacles[entry].radius,
                _random.Next(2) == 0, clusterId));

        private int BiggestClusterEntry()
        {
            int best = -1;
            for (int i = 0; i < _config.obstacles.Count; i++)
            {
                ArenaDressingStaticData.ObstacleEntry entry = _config.obstacles[i];
                if (entry != null && entry.clusterWeight > 0f &&
                    (best < 0 || entry.radius > _config.obstacles[best].radius))
                    best = i;
            }
            return best;
        }

        private int RandomClusterEntry()
        {
            float total = 0f;
            foreach (ArenaDressingStaticData.ObstacleEntry entry in _config.obstacles)
                if (entry != null)
                    total += entry.clusterWeight;

            float pick = (float)_random.NextDouble() * total;
            for (int i = 0; i < _config.obstacles.Count; i++)
            {
                ArenaDressingStaticData.ObstacleEntry entry = _config.obstacles[i];
                if (entry == null || entry.clusterWeight <= 0f)
                    continue;
                pick -= entry.clusterWeight;
                if (pick <= 0f)
                    return i;
            }
            return BiggestClusterEntry();
        }

        private List<int> EntriesBiggestFirst()
        {
            var order = new List<int>(_config.obstacles.Count);
            for (int i = 0; i < _config.obstacles.Count; i++)
                if (_config.obstacles[i] != null)
                    order.Add(i);

            // Stable: equal radii keep their asset order, so the result only depends on the seed.
            order.Sort((a, b) =>
            {
                int byRadius = _config.obstacles[b].radius.CompareTo(_config.obstacles[a].radius);
                return byRadius != 0 ? byRadius : a.CompareTo(b);
            });
            return order;
        }

        private float RandomRange(float from, float to) => from + (to - from) * (float)_random.NextDouble();
    }
}
