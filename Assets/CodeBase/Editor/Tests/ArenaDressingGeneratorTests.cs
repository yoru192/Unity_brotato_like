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
        public void NoConfig_GivesNoObstacles()
        {
            Assert.IsEmpty(ArenaDressingGenerator.Generate(null, Bounds, HeroStart, 1));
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
