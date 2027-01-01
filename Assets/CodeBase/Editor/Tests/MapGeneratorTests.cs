using System.Collections.Generic;
using System.Linq;
using CodeBase.Infrastructure.Map;
using CodeBase.StaticData.Map;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class MapGeneratorTests
    {
        private const int Seeds = 1000;

        private readonly MapGenerationConfig _config = new MapGenerationConfig();

        [Test]
        public void MapHasFifteenRowsAndOneBoss()
        {
            ForEachMap(map =>
            {
                Assert.AreEqual(16, map.NodesByRow.Count);
                Assert.IsTrue(map.NodesByRow.All(row => row.Count > 0));
                Assert.AreEqual(1, Count(map, NodeType.Boss));
                Assert.IsTrue(map.NodesByRow[15].Single().IsBoss);
            });
        }

        [Test]
        public void FixedRowsHaveTheirType()
        {
            ForEachMap(map =>
            {
                Assert.IsTrue(map.NodesByRow[0].All(node => node.Type == NodeType.Combat));
                Assert.IsTrue(map.NodesByRow[8].All(node => node.Type == NodeType.Treasure), "7th row from the end");
                Assert.IsTrue(map.NodesByRow[14].All(node => node.Type == NodeType.Campfire));
                Assert.AreEqual(map.NodesByRow[8].Count, Count(map, NodeType.Treasure));
            });
        }

        [Test]
        public void CountsNeverExceedTheQuotas()
        {
            ForEachMap(map =>
            {
                Assert.LessOrEqual(Count(map, NodeType.Elite), _config.EliteCount);
                Assert.LessOrEqual(Count(map, NodeType.Shop), _config.ShopCount);
                Assert.LessOrEqual(Count(map, NodeType.Campfire) - map.NodesByRow[14].Count, _config.MaxCampfires);
                Assert.LessOrEqual(Count(map, NodeType.Unknown), _config.MaxUnknown);
            });
        }

        [Test]
        public void QuotasAreMetOnAlmostEveryMap()
        {
            int full = 0;
            ForEachMap(map =>
            {
                if (Count(map, NodeType.Elite) == _config.EliteCount &&
                    Count(map, NodeType.Shop) == _config.ShopCount &&
                    Count(map, NodeType.Campfire) - map.NodesByRow[14].Count >= _config.MinCampfires &&
                    Count(map, NodeType.Unknown) >= _config.MinUnknown)
                    full++;
            });

            Assert.Greater(full, Seeds * 0.97f);
        }

        [Test]
        public void ElitesAndCampfiresKeepOutOfTheFirstRows()
        {
            ForEachMap(map => Assert.IsFalse(map.AllNodes.Any(node => node.Row < 5 &&
                (node.Type == NodeType.Elite || node.Type == NodeType.Campfire))));
        }

        [Test]
        public void NoTwoElitesShopsOrCampfiresInARow()
        {
            ForEachMap(map =>
            {
                foreach (MapNode node in map.AllNodes)
                {
                    if (node.Type == NodeType.Elite || node.Type == NodeType.Shop || node.Type == NodeType.Campfire)
                        Assert.IsFalse(node.Outgoing.Any(next => next.Type == node.Type), $"{node.Type} after itself");
                }
            });
        }

        [Test]
        public void EveryNodeIsReachableAndLeadsToTheBoss()
        {
            ForEachMap(map =>
            {
                foreach (MapNode node in map.AllNodes)
                {
                    Assert.IsTrue(node.Row <= 0 || node.Incoming.Count > 0);
                    Assert.IsTrue(node.IsBoss || node.Outgoing.Count > 0);
                    Assert.IsTrue(node.Outgoing.All(next => next.Row == node.Row + 1));
                }
            });
        }

        [Test]
        public void SameSeedGivesTheSameMap()
        {
            for (int seed = 0; seed < 50; seed++)
                Assert.AreEqual(Describe(Generate(seed)), Describe(Generate(seed)));
            Assert.AreNotEqual(Describe(Generate(1)), Describe(Generate(2)));
        }

        [Test]
        public void ImpossibleQuotasDoNotBreakTheMap()
        {
            var config = new MapGenerationConfig
            {
                Rows = 3, EliteCount = 100, ShopCount = 100, MinCampfires = 100, MaxCampfires = 100, MinUnknown = 100,
                MaxUnknown = 100, TreasureRowFromEnd = 50,
            };

            Assert.AreEqual(3, new MapGenerator(config).Generate(1).NodesByRow.Count);
        }

        [Test]
        public void GameSettingsHaveWavesForEveryFight()
        {
            MapStaticData settings = Resources.Load<MapStaticData>("StaticData/Map/MapStaticData");
            MapLevelLibrary library = Resources.Load<MapLevelLibrary>("StaticData/Map/MapLevelLibrary");
            GeneratedMap map = new MapGenerator(settings.ToGenerationConfig()).Generate(1);

            foreach (MapNode node in map.AllNodes)
            {
                // Any "?" can turn out to be a fight.
                if (node.Type == NodeType.Unknown)
                    node.Resolved = NodeType.Combat;

                if (node.RoomType != NodeType.Shop && node.RoomType != NodeType.Campfire &&
                    node.RoomType != NodeType.Treasure && node.RoomType != NodeType.Ancient)
                    Assert.IsNotNull(library.WaveConfigFor(node, map.Seed), node.Type.ToString());
            }
        }

        private void ForEachMap(System.Action<GeneratedMap> check)
        {
            for (int seed = 0; seed < Seeds; seed++)
                check(Generate(seed));
        }

        private GeneratedMap Generate(int seed) => new MapGenerator(_config).Generate(seed);

        private static int Count(GeneratedMap map, NodeType type) => map.AllNodes.Count(node => node.Type == type);

        private static string Describe(GeneratedMap map)
        {
            IEnumerable<string> nodes = map.AllNodes.Select(node =>
                $"{node.Row}:{node.Column}:{node.Type}>{string.Join(",", node.Outgoing.Select(next => next.Column))}");
            return string.Join(" ", nodes);
        }
    }
}
