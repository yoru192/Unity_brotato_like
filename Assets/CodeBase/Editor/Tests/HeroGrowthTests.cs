using CodeBase.Data;
using CodeBase.Infrastructure.Services.HeroGrowth;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.StaticData.Hero;
using CodeBase.UI.Screens;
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
            _archer.growths.Add(new HeroGrowth { stat = HeroGrowthStat.Accuracy, perLevel = 6f, max = 20f });
            _archer.growths.Add(new HeroGrowth
            {
                stat = HeroGrowthStat.Damage, displayName = "Damage", perLevel = 1f, max = 6f, everyLevels = 2, isPercent = false,
            });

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

        [TestCase(1, 0f)]
        [TestCase(2, 1f)]
        [TestCase(3, 1f)]
        [TestCase(4, 2f)]
        [TestCase(10, 5f)]
        [TestCase(12, 6f)]
        [TestCase(50, 6f)]
        public void Damage_GrowsOnEvenLevels(int level, float expected)
        {
            _state.currentLevel = level;
            Assert.AreEqual(expected, _service.GetValue(HeroGrowthStat.Damage), 0.001f);
        }

        [TestCase(1, "")]
        [TestCase(2, "Level 2:   +6% (6% now)    Damage +1 (3 now)")]
        [TestCase(3, "Level 3:   +6% (12% now)")]
        [TestCase(7, "")]
        public void LevelUpScreen_NamesOnlyWhatHasGrown(int level, string expected) =>
            Assert.AreEqual(expected, UpgradeScreen.GrowthLine(_archer.growths, level, 3));

        [Test]
        public void OtherStats_DoNotGrow()
        {
            _state.currentLevel = 5;
            Assert.AreEqual(0f, _service.GetValue(HeroGrowthStat.Armor));
        }

        [Test]
        public void HeroWithoutGrowth_HasNone()
        {
            _archer.growths.Clear();
            _state.currentLevel = 5;
            Assert.IsEmpty(_service.Current);
            Assert.AreEqual(0f, _service.GetValue(HeroGrowthStat.None));
        }

        /// <summary>Fails when a new hero is added without its own level stats.</summary>
        [Test]
        public void EveryPlayableHero_HasGrowthSetUp()
        {
            foreach (HeroStaticData hero in Resources.LoadAll<HeroStaticData>("StaticData/Heroes"))
            {
                if (hero.heroTypeId == HeroTypeId.Unknown)
                    continue;
                Assert.AreEqual(2, hero.growths.Count, $"{hero.name}: level stats");
                Assert.AreNotEqual(hero.growths[0].stat, hero.growths[1].stat, hero.name);
                Assert.Greater(hero.hpRegenPerMinute, 0f, hero.name);
                foreach (HeroGrowth growth in hero.growths)
                {
                    Assert.IsTrue(growth.Exists, $"{hero.name}: an empty level stat");
                    Assert.Greater(growth.perLevel, 0f, hero.name);
                    Assert.Greater(growth.max, 0f, hero.name);
                    Assert.IsNotEmpty(growth.displayName, hero.name);
                    Assert.IsNotNull(growth.icon, hero.name);
                }
            }
        }
    }
}
