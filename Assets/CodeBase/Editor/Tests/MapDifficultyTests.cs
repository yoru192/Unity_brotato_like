using System.Collections.Generic;
using CodeBase.Infrastructure.Map;
using CodeBase.StaticData;
using CodeBase.StaticData.Map;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class MapDifficultyTests
    {
        private readonly List<ScriptableObject> _created = new List<ScriptableObject>();
        private MapStaticData _map;

        [SetUp]
        public void SetUp()
        {
            _map = Create<MapStaticData>();
            _map.enemyHealthPerRow = 0.1f;
            _map.enemyDamagePerRow = 0.05f;
            _map.waveBudgetPerRow = 0.05f;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (ScriptableObject so in _created)
                Object.DestroyImmediate(so);
            _created.Clear();
        }

        [Test]
        public void FirstRow_IsNotScaled()
        {
            MapDifficulty difficulty = MapDifficulty.For(new MapNode(0, 0) { Type = NodeType.Combat }, _map);
            Assert.AreEqual(1f, difficulty.EnemyHealth, 0.001f);
            Assert.AreEqual(1f, difficulty.EnemyDamage, 0.001f);
            Assert.AreEqual(1f, difficulty.WaveBudget, 0.001f);
        }

        [Test]
        public void DeeperRow_ScalesLinearly()
        {
            MapDifficulty difficulty = MapDifficulty.For(new MapNode(5, 0) { Type = NodeType.Elite }, _map);
            Assert.AreEqual(1.5f, difficulty.EnemyHealth, 0.001f);
            Assert.AreEqual(1.25f, difficulty.EnemyDamage, 0.001f);
            Assert.AreEqual(1.25f, difficulty.WaveBudget, 0.001f);
        }

        [Test]
        public void BossNode_IsNotScaled() =>
            Assert.AreEqual(1f, MapDifficulty.For(new MapNode(9, 0) { Type = NodeType.Boss }, _map).EnemyHealth, 0.001f);

        [Test]
        public void NoNode_IsNotScaled() =>
            Assert.AreEqual(1f, MapDifficulty.For(null, _map).EnemyHealth, 0.001f);

        [Test]
        public void ForRow_PicksConfigsWhoseRangeHoldsTheRow()
        {
            WaveControllerStaticData easy = Wave(0, 3);
            WaveControllerStaticData hard = Wave(4, -1);
            var pool = new List<WaveControllerStaticData> { easy, hard };

            CollectionAssert.AreEqual(new[] { easy }, MapLevelLibrary.ForRow(pool, 2));
            CollectionAssert.AreEqual(new[] { hard }, MapLevelLibrary.ForRow(pool, 4));
            CollectionAssert.AreEqual(new[] { hard }, MapLevelLibrary.ForRow(pool, 9));
        }

        [Test]
        public void ForRow_NoneFits_FallsBackToTheWholePool()
        {
            var pool = new List<WaveControllerStaticData> { Wave(5, 6) };
            Assert.AreEqual(1, MapLevelLibrary.ForRow(pool, 0).Count);
        }

        private WaveControllerStaticData Wave(int minRow, int maxRow)
        {
            WaveControllerStaticData wave = Create<WaveControllerStaticData>();
            wave.minMapRow = minRow;
            wave.maxMapRow = maxRow;
            return wave;
        }

        private T Create<T>() where T : ScriptableObject
        {
            T so = ScriptableObject.CreateInstance<T>();
            _created.Add(so);
            return so;
        }
    }
}
