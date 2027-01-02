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

        [TestCase(0, 0.79, WaveDifficulty.Easy)]
        [TestCase(2, 0.81, WaveDifficulty.Normal)]
        [TestCase(3, 0.05, WaveDifficulty.Easy)]
        [TestCase(3, 0.15, WaveDifficulty.Normal)]
        [TestCase(9, 0.99, WaveDifficulty.Hard)]
        public void CandidatesFor_RollsTheDifficultyOfTheRow(int row, double roll, WaveDifficulty expected)
        {
            MapLevelLibrary.TypedLevelPool pool = Pool(WaveDifficulty.Hard, WaveDifficulty.Easy, WaveDifficulty.Normal);

            List<WaveControllerStaticData> candidates = MapLevelLibrary.CandidatesFor(pool, row, roll);

            Assert.AreEqual(1, candidates.Count);
            Assert.AreEqual(expected, candidates[0].difficulty);
        }

        [Test]
        public void CandidatesFor_SkipsDifficultiesWithoutConfigs()
        {
            MapLevelLibrary.TypedLevelPool pool = Pool(WaveDifficulty.Normal);
            Assert.AreEqual(WaveDifficulty.Normal, MapLevelLibrary.CandidatesFor(pool, 0, 0.0)[0].difficulty);
        }

        [Test]
        public void CandidatesFor_NoChances_IsTheWholePool()
        {
            MapLevelLibrary.TypedLevelPool pool = Pool(WaveDifficulty.Easy, WaveDifficulty.Hard);
            pool.difficultyByRow.Clear();
            Assert.AreEqual(2, MapLevelLibrary.CandidatesFor(pool, 0, 0.5).Count);
        }

        /// <summary>Rows 0-2: easy 80, normal 20. Rows 3+: easy 10, normal 40, hard 50.</summary>
        private MapLevelLibrary.TypedLevelPool Pool(params WaveDifficulty[] difficulties)
        {
            var pool = new MapLevelLibrary.TypedLevelPool();
            foreach (WaveDifficulty difficulty in difficulties)
            {
                WaveControllerStaticData wave = Create<WaveControllerStaticData>();
                wave.difficulty = difficulty;
                pool.configs.Add(wave);
            }
            pool.difficultyByRow.Add(new MapLevelLibrary.DifficultyChances { fromRow = 0, easy = 80f, normal = 20f });
            pool.difficultyByRow.Add(new MapLevelLibrary.DifficultyChances { fromRow = 3, easy = 10f, normal = 40f, hard = 50f });
            return pool;
        }

        private T Create<T>() where T : ScriptableObject
        {
            T so = ScriptableObject.CreateInstance<T>();
            _created.Add(so);
            return so;
        }
    }
}
