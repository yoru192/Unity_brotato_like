using System.Collections.Generic;
using CodeBase.StaticData.Arena;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class ArenaBiomeLibraryTests
    {
        private readonly List<ScriptableObject> _created = new List<ScriptableObject>();
        private ArenaBiomeLibrary _library;
        private ArenaBiomeStaticData _forest;
        private ArenaBiomeStaticData _swamp;
        private ArenaBiomeStaticData _hive;
        private ArenaBiomeStaticData _boss;

        [SetUp]
        public void SetUp()
        {
            _library = Create<ArenaBiomeLibrary>();
            _forest = Create<ArenaBiomeStaticData>();
            _swamp = Create<ArenaBiomeStaticData>();
            _hive = Create<ArenaBiomeStaticData>();
            _boss = Create<ArenaBiomeStaticData>();
            _library.byMapProgress = new List<ArenaBiomeStaticData> { _forest, _swamp, _hive };
            _library.boss = _boss;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (ScriptableObject asset in _created)
                Object.DestroyImmediate(asset);
            _created.Clear();
        }

        [TestCase(0, ExpectedResult = 0)]
        [TestCase(3, ExpectedResult = 0)]
        [TestCase(4, ExpectedResult = 1)]
        [TestCase(7, ExpectedResult = 1)]
        [TestCase(8, ExpectedResult = 2)]
        [TestCase(11, ExpectedResult = 2)]
        public int Rows_AreSplitEvenlyBetweenBiomes(int row) =>
            _library.byMapProgress.IndexOf(_library.ForNode(row, 12, isBoss: false));

        [Test]
        public void BossNode_GetsBossBiome() =>
            Assert.AreSame(_boss, _library.ForNode(11, 12, isBoss: true));

        [Test]
        public void BossNode_WithoutBossBiome_UsesRowBiome()
        {
            _library.boss = null;

            Assert.AreSame(_hive, _library.ForNode(11, 12, isBoss: true));
        }

        [Test]
        public void OutsideMap_GetsFirstBiome() =>
            Assert.AreSame(_forest, _library.ForNode(-1, 12, isBoss: false));

        [Test]
        public void RowPastTheMap_IsClamped() =>
            Assert.AreSame(_hive, _library.ForNode(20, 12, isBoss: false));

        [Test]
        public void NoBiomes_ReturnsNull()
        {
            _library.byMapProgress.Clear();

            Assert.IsNull(_library.ForNode(0, 12, isBoss: false));
        }

        private T Create<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }
    }
}
