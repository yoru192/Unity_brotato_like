using CodeBase.Data;
using CodeBase.Infrastructure.Services.HeroGrowth;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.StaticData.Hero;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class HeroGrowthTests
    {
        private HeroStaticData _archer;
        private State _state;
        private HeroGrowthService _service;

        [SetUp]
        public void SetUp()
        {
            _archer = ScriptableObject.CreateInstance<HeroStaticData>();
            _archer.growth.stat = HeroGrowthStat.Accuracy;
            _archer.growth.perLevel = 6f;
            _archer.growth.max = 20f;

            var staticData = new FakeStaticDataService();
            staticData.Heroes[HeroTypeId.Archer] = _archer;
            var progress = new PersistentProgressService { Progress = new PlayerProgress("Arena") };
            progress.Progress.worldData.selectedHero = HeroTypeId.Archer;
            _state = progress.Progress.playerState;
            _service = new HeroGrowthService(progress, staticData);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_archer);

        [TestCase(1, 0f)]
        [TestCase(2, 6f)]
        [TestCase(4, 18f)]
        [TestCase(5, 20f)]
        [TestCase(50, 20f)]
        public void Value_GrowsWithLevelUpToTheCap(int level, float expected)
        {
            _state.currentLevel = level;
            Assert.AreEqual(expected, _service.GetValue(HeroGrowthStat.Accuracy), 0.001f);
        }

        [Test]
        public void OtherStats_DoNotGrow()
        {
            _state.currentLevel = 5;
            Assert.AreEqual(0f, _service.GetValue(HeroGrowthStat.Armor));
        }

        [Test]
        public void HeroWithoutGrowth_HasNone()
        {
            _archer.growth.stat = HeroGrowthStat.None;
            _state.currentLevel = 5;
            Assert.IsNull(_service.Current);
            Assert.AreEqual(0f, _service.GetValue(HeroGrowthStat.None));
        }

        /// <summary>Fails when a new hero is added without its own level stat.</summary>
        [Test]
        public void EveryPlayableHero_HasGrowthSetUp()
        {
            foreach (HeroStaticData hero in Resources.LoadAll<HeroStaticData>("StaticData/Heroes"))
            {
                if (hero.heroTypeId == HeroTypeId.Unknown)
                    continue;
                Assert.IsTrue(hero.growth.Exists, $"{hero.name}: no level stat");
                Assert.Greater(hero.growth.perLevel, 0f, hero.name);
                Assert.IsNotEmpty(hero.growth.displayName, hero.name);
                Assert.IsNotNull(hero.growth.icon, hero.name);
            }
        }
    }
}
