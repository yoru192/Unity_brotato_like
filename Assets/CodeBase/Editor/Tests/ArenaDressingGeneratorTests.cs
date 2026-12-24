using System.Collections.Generic;
using CodeBase.Logic.Arena;
using CodeBase.StaticData.Arena;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class ArenaDressingGeneratorTests
    {
        private static readonly Rect Bounds = new Rect(-162f, -90f, 324f, 180f);
        private static readonly Vector2 HeroStart = Vector2.zero;

        private ArenaDressingStaticData _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<ArenaDressingStaticData>();
            _config.minPassage = 4f;
            _config.heroClearRadius = 12f;
            _config.edgeInset = 4f;
            _config.attemptsPerObstacle = 30;
            _config.clusterCount = 20;
            _config.clusterMinSpacing = 30f;
            _config.clusterMinMembers = 3;
            _config.clusterMaxMembers = 7;
            _config.ridgeChance = 0.5f;
            _config.scatterNearClusterChance = 0.6f;
            _config.scatterNearClusterRadius = 14f;
            _config.obstacles = new List<ArenaDressingStaticData.ObstacleEntry>
            {
                new ArenaDressingStaticData.ObstacleEntry { radius = 1f, clusterWeight = 1f, scatterCount = 60 },
                new ArenaDressingStaticData.ObstacleEntry { radius = 3.5f, clusterWeight = 1f, scatterCount = 2 },
                new ArenaDressingStaticData.ObstacleEntry { radius = 2f, clusterWeight = 2f, scatterCount = 20 },
            };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void SameSeed_GivesSameLayout()
        {
            List<ObstaclePlacement> first = Generate(42);
            List<ObstaclePlacement> second = Generate(42);

            Assert.AreEqual(first.Count, second.Count);
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].EntryIndex, second[i].EntryIndex);
                Assert.AreEqual(first[i].Position, second[i].Position);
                Assert.AreEqual(first[i].FlipX, second[i].FlipX);
                Assert.AreEqual(first[i].ClusterId, second[i].ClusterId);
            }
        }

        [Test]
        public void DifferentSeeds_GiveDifferentLayouts()
        {
            Assert.AreNotEqual(Generate(1)[0].Position, Generate(2)[0].Position);
        }

        [Test]
        public void Obstacles_OverlapOnlyInsideOneFormation_OtherwiseKeepMinPassage()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                List<ObstaclePlacement> placements = Generate(seed);

                for (int i = 0; i < placements.Count; i++)
                for (int j = i + 1; j < placements.Count; j++)
                {
                    ObstaclePlacement a = placements[i];
                    ObstaclePlacement b = placements[j];
                    float gap = Vector2.Distance(a.Position, b.Position) - a.Radius - b.Radius;
                    bool sameFormation = a.ClusterId != ObstaclePlacement.NoCluster && a.ClusterId == b.ClusterId;

                    if (sameFormation && gap < 0f)
                        continue;
                    Assert.GreaterOrEqual(gap, _config.minPassage - 0.001f, $"seed {seed}: obstacles {i} and {j}");
                }
            }
        }

        [Test]
        public void Obstacles_StayInsideBoundsAndAwayFromHeroStart()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                foreach (ObstaclePlacement placement in Generate(seed))
                {
                    float inset = _config.edgeInset + placement.Radius;
                    Assert.GreaterOrEqual(placement.Position.x, Bounds.xMin + inset - 0.001f);
                    Assert.LessOrEqual(placement.Position.x, Bounds.xMax - inset + 0.001f);
                    Assert.GreaterOrEqual(placement.Position.y, Bounds.yMin + inset - 0.001f);
                    Assert.LessOrEqual(placement.Position.y, Bounds.yMax - inset + 0.001f);
                    Assert.GreaterOrEqual(Vector2.Distance(placement.Position, HeroStart),
                        _config.heroClearRadius + placement.Radius - 0.001f);
                }
            }
        }

        [Test]
        public void Formations_AreSolid_EveryMemberOverlapsAnother()
        {
            List<ObstaclePlacement> placements = Generate(5);
            var byCluster = new Dictionary<int, List<ObstaclePlacement>>();
            foreach (ObstaclePlacement placement in placements)
            {
                if (placement.ClusterId == ObstaclePlacement.NoCluster)
                    continue;
                if (!byCluster.TryGetValue(placement.ClusterId, out List<ObstaclePlacement> members))
                    byCluster[placement.ClusterId] = members = new List<ObstaclePlacement>();
                members.Add(placement);
            }

            Assert.Greater(byCluster.Count, 10, "most clusters should fit on a 324x180 arena");
            int grown = 0;
            foreach (KeyValuePair<int, List<ObstaclePlacement>> cluster in byCluster)
            {
                // A centre with no room to grow is a valid (single-rock) cluster.
                if (cluster.Value.Count < 2)
                    continue;
                grown++;
                foreach (ObstaclePlacement member in cluster.Value)
                {
                    bool overlapsAnother = false;
                    foreach (ObstaclePlacement other in cluster.Value)
                        if (!other.Equals(member) &&
                            Vector2.Distance(member.Position, other.Position) < member.Radius + other.Radius)
                            overlapsAnother = true;
                    Assert.IsTrue(overlapsAnother, $"cluster {cluster.Key} has a detached member");
                }
            }
            Assert.Greater(grown, byCluster.Count / 2, "most clusters should grow into formations");
        }

        [Test]
        public void Formations_DoNotPileMembersOnTopOfEachOther()
        {
            // Regression (2026-11-29): a member could land almost on another one (only its anchor was checked),
            // so big formations turned into heaps of props drawn over each other.
            for (int seed = 0; seed < 20; seed++)
            {
                List<ObstaclePlacement> placements = Generate(seed);
                for (int i = 0; i < placements.Count; i++)
                for (int j = i + 1; j < placements.Count; j++)
                {
                    ObstaclePlacement a = placements[i];
                    ObstaclePlacement b = placements[j];
                    if (a.ClusterId == ObstaclePlacement.NoCluster || a.ClusterId != b.ClusterId)
                        continue;

                    Assert.GreaterOrEqual(Vector2.Distance(a.Position, b.Position), (a.Radius + b.Radius) * 0.5f - 0.001f,
                        $"seed {seed}: members {i} and {j} of formation {a.ClusterId}");
                }
            }
        }

        [Test]
        public void ClusterCentres_KeepMinSpacing()
        {
            List<ObstaclePlacement> placements = Generate(9);
            var centres = new List<Vector2>();
            int lastCluster = ObstaclePlacement.NoCluster;
            foreach (ObstaclePlacement placement in placements)
            {
                // The first member of each cluster is its centre.
                if (placement.ClusterId != ObstaclePlacement.NoCluster && placement.ClusterId != lastCluster)
                    centres.Add(placement.Position);
                lastCluster = placement.ClusterId;
            }

            for (int i = 0; i < centres.Count; i++)
            for (int j = i + 1; j < centres.Count; j++)
                Assert.GreaterOrEqual(Vector2.Distance(centres[i], centres[j]), _config.clusterMinSpacing - 0.001f);
        }

        [Test]
        public void NoClusters_GivesOnlyScatter()
        {
            _config.clusterCount = 0;

            foreach (ObstaclePlacement placement in Generate(3))
                Assert.AreEqual(ObstaclePlacement.NoCluster, placement.ClusterId);
        }

        [Test]
        public void Decor_NeverOverlapsObstaclesOrOtherDecor()
        {
            AddDecor();
            for (int seed = 0; seed < 10; seed++)
            {
                List<ObstaclePlacement> obstacles = Generate(seed);
                List<ObstaclePlacement> decor =
                    ArenaDressingGenerator.GenerateDecor(_config, Bounds, HeroStart, seed, obstacles);

                Assert.Greater(decor.Count, 0);
                for (int i = 0; i < decor.Count; i++)
                {
                    foreach (ObstaclePlacement obstacle in obstacles)
                        Assert.GreaterOrEqual(Vector2.Distance(decor[i].Position, obstacle.Position),
                            decor[i].Radius + obstacle.Radius - 0.001f, $"seed {seed}: decor {i} on an obstacle");
                    for (int j = i + 1; j < decor.Count; j++)
                        Assert.GreaterOrEqual(Vector2.Distance(decor[i].Position, decor[j].Position),
                            decor[i].Radius + decor[j].Radius - 0.001f, $"seed {seed}: decor {i} and {j}");
                }
            }
        }

        [Test]
        public void Decor_IsDeterministic_AndDoesNotChangeObstacles()
        {
            List<ObstaclePlacement> before = Generate(11);
            AddDecor();
            List<ObstaclePlacement> after = Generate(11);
            List<ObstaclePlacement> first = ArenaDressingGenerator.GenerateDecor(_config, Bounds, HeroStart, 11, after);
            List<ObstaclePlacement> second = ArenaDressingGenerator.GenerateDecor(_config, Bounds, HeroStart, 11, after);

            Assert.AreEqual(before.Count, after.Count);
            Assert.AreEqual(before[before.Count - 1].Position, after[after.Count - 1].Position);
            Assert.AreEqual(first.Count, second.Count);
            for (int i = 0; i < first.Count; i++)
                Assert.AreEqual(first[i].Position, second[i].Position);
        }

        [Test]
        public void Border_StaysWithinBorderDepth_AndHasNoGaps()
        {
            AddBorder();
            List<ObstaclePlacement> wall = ArenaDressingGenerator.GenerateBorder(_config, Bounds, 4);

            Assert.Greater(wall.Count, 20);
            foreach (ObstaclePlacement piece in wall)
            {
                // Inner edge of the footprint, measured from the nearest side.
                float fromSide = Mathf.Min(
                    Mathf.Min(piece.Position.x - Bounds.xMin, Bounds.xMax - piece.Position.x),
                    Mathf.Min(piece.Position.y - Bounds.yMin, Bounds.yMax - piece.Position.y));
                Assert.LessOrEqual(fromSide + piece.Radius, _config.borderDepth + 0.001f);
            }

            // Consecutive pieces along a side overlap, so the wall is solid.
            for (int i = 1; i < wall.Count; i++)
            {
                float distance = Vector2.Distance(wall[i - 1].Position, wall[i].Position);
                bool newSide = distance > 3f * (wall[i - 1].Radius + wall[i].Radius);
                if (!newSide)
                    Assert.Less(distance, wall[i - 1].Radius + wall[i].Radius, $"gap between wall pieces {i - 1} and {i}");
            }
        }

        [Test]
        public void InnerObstacles_KeepMinPassageFromBorder_WhenEdgeInsetCoversIt()
        {
            AddBorder();
            _config.edgeInset = _config.borderDepth + _config.minPassage;
            for (int seed = 0; seed < 10; seed++)
            {
                List<ObstaclePlacement> wall = ArenaDressingGenerator.GenerateBorder(_config, Bounds, seed);
                foreach (ObstaclePlacement obstacle in Generate(seed))
                foreach (ObstaclePlacement piece in wall)
                {
                    float gap = Vector2.Distance(obstacle.Position, piece.Position) - obstacle.Radius - piece.Radius;
                    Assert.GreaterOrEqual(gap, _config.minPassage - 0.001f, $"seed {seed}");
                }
            }
        }

        private static readonly Rect BossBounds = new Rect(-60f, -38f, 120f, 76f);

        [Test]
        public void Landmark_KeepsObstaclesAndDecorAway()
        {
            AddDecor();
            var nest = new ArenaDressingStaticData.LandmarkEntry
                { position = new Vector2(0f, 24f), footprint = new Rect(-11f, 0f, 22f, 10f) };
            _config.heroClearRadius = 4f;
            for (int seed = 0; seed < 10; seed++)
            {
                _config.landmarks.Clear();
                _config.landmarks.Add(nest);
                List<ObstaclePlacement> obstacles =
                    ArenaDressingGenerator.Generate(_config, BossBounds, HeroStart, seed, ArenaShape.Ellipse);
                List<ObstaclePlacement> decor = ArenaDressingGenerator.GenerateDecor(_config, BossBounds, HeroStart,
                    seed, obstacles, ArenaShape.Ellipse);

                Assert.Greater(obstacles.Count, 0);
                Assert.Greater(decor.Count, 0);
                foreach (ObstaclePlacement obstacle in obstacles)
                    Assert.GreaterOrEqual(nest.Distance(BossBounds.center, obstacle.Position),
                        obstacle.Radius + _config.minPassage - 0.001f, $"seed {seed}: obstacle too close");
                foreach (ObstaclePlacement prop in decor)
                    Assert.GreaterOrEqual(nest.Distance(BossBounds.center, prop.Position), prop.Radius - 0.001f,
                        $"seed {seed}: decor on the landmark");
            }
        }

        [Test]
        public void Ellipse_ObstaclesAndDecorStayInsideTheEllipse()
        {
            AddDecor();
            _config.clusterCount = 5;
            _config.clusterMinSpacing = 20f;
            for (int seed = 0; seed < 10; seed++)
            {
                List<ObstaclePlacement> obstacles =
                    ArenaDressingGenerator.Generate(_config, BossBounds, HeroStart, seed, ArenaShape.Ellipse);
                List<ObstaclePlacement> decor = ArenaDressingGenerator.GenerateDecor(_config, BossBounds, HeroStart,
                    seed, obstacles, ArenaShape.Ellipse);

                Assert.Greater(obstacles.Count, 0);
                foreach (ObstaclePlacement obstacle in obstacles)
                    Assert.IsTrue(ArenaShape.Ellipse.Contains(BossBounds, obstacle.Position,
                        _config.edgeInset + obstacle.Radius - 0.001f), $"seed {seed}: obstacle outside the ellipse");
                foreach (ObstaclePlacement prop in decor)
                    Assert.IsTrue(ArenaShape.Ellipse.Contains(BossBounds, prop.Position, prop.Radius - 0.001f),
                        $"seed {seed}: decor outside the ellipse");
            }
        }

        [Test]
        public void Ellipse_BorderIsSolidAlongTheEdge_AndFillsTheCorners()
        {
            AddBorder();
            for (int seed = 0; seed < 5; seed++)
            {
                List<ObstaclePlacement> wall = ArenaDressingGenerator.GenerateBorder(_config, BossBounds, seed, ArenaShape.Ellipse);

                // Solid: walking from the centre over free ground never gets out of the ellipse.
                Assert.IsFalse(EscapesEllipse(wall, BossBounds), $"seed {seed}: the wall has a passage");

                // Corners: (almost) every point of the bounds outside the ellipse is under a piece.
                int outside = 0, uncovered = 0;
                for (float x = BossBounds.xMin + 0.5f; x < BossBounds.xMax; x += 1f)
                for (float y = BossBounds.yMin + 0.5f; y < BossBounds.yMax; y += 1f)
                {
                    var point = new Vector2(x, y);
                    if (ArenaShape.Ellipse.Contains(BossBounds, point, 0f))
                        continue;
                    outside++;
                    if (!Covered(wall, point))
                        uncovered++;
                }
                Assert.Less(uncovered, outside * 0.03f, $"seed {seed}: {uncovered} of {outside} corner points uncovered");
            }
        }

        [Test]
        public void Ellipse_WallLeavesTheInsideFree()
        {
            AddBorder();
            List<ObstaclePlacement> wall = ArenaDressingGenerator.GenerateBorder(_config, BossBounds, 3, ArenaShape.Ellipse);

            // Nothing of the wall reaches deeper than borderDepth (+1 unit of jitter) into the ellipse.
            foreach (ObstaclePlacement piece in wall)
            {
                Vector2 towardsCentre = (BossBounds.center - piece.Position).normalized;
                Vector2 innermost = piece.Position + towardsCentre * piece.Radius;
                Assert.IsFalse(ArenaShape.Ellipse.Contains(BossBounds, innermost, _config.borderDepth + 1f));
            }
        }

        [Test]
        public void NoConfig_GivesNoObstacles()
        {
            Assert.IsEmpty(ArenaDressingGenerator.Generate(null, Bounds, HeroStart, 1));
        }

        /// <summary>Flood fill over a 0.5-unit grid of points not under a wall piece, starting at the centre:
        /// true if it reaches a point more than a unit outside the ellipse.</summary>
        private static bool EscapesEllipse(List<ObstaclePlacement> wall, Rect bounds)
        {
            const float cell = 0.5f;
            int width = Mathf.CeilToInt(bounds.width / cell), height = Mathf.CeilToInt(bounds.height / cell);
            var visited = new bool[width * height];
            var queue = new Queue<int>();
            int start = (height / 2) * width + width / 2;
            visited[start] = true;
            queue.Enqueue(start);
            var outer = new Rect(bounds.xMin - 1f, bounds.yMin - 1f, bounds.width + 2f, bounds.height + 2f);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                int x = i % width, y = i / width;
                var point = new Vector2(bounds.xMin + (x + 0.5f) * cell, bounds.yMin + (y + 0.5f) * cell);
                if (!ArenaShape.Ellipse.Contains(outer, point, 0f))
                    return true;
                Visit(x - 1, y); Visit(x + 1, y); Visit(x, y - 1); Visit(x, y + 1);
            }
            return false;

            void Visit(int x, int y)
            {
                if (x < 0 || y < 0 || x >= width || y >= height || visited[y * width + x])
                    return;
                visited[y * width + x] = true;
                var point = new Vector2(bounds.xMin + (x + 0.5f) * cell, bounds.yMin + (y + 0.5f) * cell);
                if (!Covered(wall, point))
                    queue.Enqueue(y * width + x);
            }
        }

        private static bool Covered(List<ObstaclePlacement> pieces, Vector2 point)
        {
            foreach (ObstaclePlacement piece in pieces)
                if (Vector2.Distance(piece.Position, point) <= piece.Radius)
                    return true;
            return false;
        }

        private void AddBorder()
        {
            _config.borderDepth = 4f;
            _config.border = new List<ArenaDressingStaticData.BorderEntry>
            {
                new ArenaDressingStaticData.BorderEntry { radius = 3.5f, weight = 1f },
                new ArenaDressingStaticData.BorderEntry { radius = 2f, weight = 2f },
                new ArenaDressingStaticData.BorderEntry { radius = 1.2f, weight = 1f },
            };
        }

        private void AddDecor()
        {
            _config.decorNearClusterChance = 0.5f;
            _config.decor = new List<ArenaDressingStaticData.DecorEntry>
            {
                new ArenaDressingStaticData.DecorEntry { radius = 1.2f, count = 60 },
                new ArenaDressingStaticData.DecorEntry { radius = 0.6f, count = 80 },
            };
        }

        private List<ObstaclePlacement> Generate(int seed) =>
            ArenaDressingGenerator.Generate(_config, Bounds, HeroStart, seed);
    }
}
