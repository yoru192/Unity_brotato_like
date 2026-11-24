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
            _config.obstacles = new List<ArenaDressingStaticData.ObstacleEntry>
            {
                new ArenaDressingStaticData.ObstacleEntry { radius = 1f, count = 80 },
                new ArenaDressingStaticData.ObstacleEntry { radius = 3.5f, count = 12 },
                new ArenaDressingStaticData.ObstacleEntry { radius = 2f, count = 40 },
            };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void SameSeed_GivesSameLayout()
        {
            List<ObstaclePlacement> first = ArenaDressingGenerator.Generate(_config, Bounds, HeroStart, 42);
            List<ObstaclePlacement> second = ArenaDressingGenerator.Generate(_config, Bounds, HeroStart, 42);

            Assert.AreEqual(first.Count, second.Count);
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].EntryIndex, second[i].EntryIndex);
                Assert.AreEqual(first[i].Position, second[i].Position);
                Assert.AreEqual(first[i].FlipX, second[i].FlipX);
            }
        }

        [Test]
        public void DifferentSeeds_GiveDifferentLayouts()
        {
            List<ObstaclePlacement> first = ArenaDressingGenerator.Generate(_config, Bounds, HeroStart, 1);
            List<ObstaclePlacement> second = ArenaDressingGenerator.Generate(_config, Bounds, HeroStart, 2);

            Assert.AreNotEqual(first[0].Position, second[0].Position);
        }

        [Test]
        public void PlacesAllObstacles_WhenThereIsRoom()
        {
            List<ObstaclePlacement> placements = ArenaDressingGenerator.Generate(_config, Bounds, HeroStart, 7);

            Assert.AreEqual(80 + 12 + 40, placements.Count);
        }

        [Test]
        public void Obstacles_KeepMinPassageBetweenEachOther()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                List<ObstaclePlacement> placements = ArenaDressingGenerator.Generate(_config, Bounds, HeroStart, seed);

                for (int i = 0; i < placements.Count; i++)
                for (int j = i + 1; j < placements.Count; j++)
                {
                    float gap = Vector2.Distance(placements[i].Position, placements[j].Position)
                                - placements[i].Radius - placements[j].Radius;
                    Assert.GreaterOrEqual(gap, _config.minPassage - 0.001f, $"seed {seed}: obstacles {i} and {j}");
                }
            }
        }

        [Test]
        public void Obstacles_StayInsideBoundsAndAwayFromHeroStart()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                foreach (ObstaclePlacement placement in ArenaDressingGenerator.Generate(_config, Bounds, HeroStart, seed))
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
        public void BiggestObstaclesArePlacedFirst()
        {
            List<ObstaclePlacement> placements = ArenaDressingGenerator.Generate(_config, Bounds, HeroStart, 3);

            Assert.AreEqual(1, placements[0].EntryIndex);
        }

        [Test]
        public void NoConfig_GivesNoObstacles()
        {
            Assert.IsEmpty(ArenaDressingGenerator.Generate(null, Bounds, HeroStart, 1));
        }
    }
}
