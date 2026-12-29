using System.Collections.Generic;
using System.Linq;
using CodeBase.Data;
using CodeBase.Infrastructure.Services.HeroGrowth;
using CodeBase.Infrastructure.Services.Perk;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.RunLogging;
using CodeBase.Infrastructure.Services.Upgrade;
using CodeBase.StaticData;
using CodeBase.StaticData.Perk;
using CodeBase.StaticData.Weapon;
using CodeBase.Weapon;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    /// <summary>Rarity of the perk cards, on the real assets.</summary>
    public class PerkRarityTests
    {
        private FakeStaticDataService _staticData;
        private PersistentProgressService _progress;
        private PerkService _perks;
        private UpgradeService _service;

        [SetUp]
        public void SetUp()
        {
            _staticData = new FakeStaticDataService { PerkRarity = Load() };
            _staticData.Upgrades.AddRange(Resources.LoadAll<UpgradeStaticData>("StaticData/Upgrades"));
            _progress = new PersistentProgressService { Progress = new PlayerProgress("Arena") };
            _progress.Progress.playerState.OwnedWeapons.Add(WeaponTypeId.Melee);
            _perks = new PerkService(_progress);
            _service = new UpgradeService(_staticData, _progress, _perks, new HeroGrowthService(_progress, _staticData));
        }

        [TestCase(0, PerkRarity.Common)]
        [TestCase(79, PerkRarity.Common)]
        [TestCase(80, PerkRarity.Rare)]
        [TestCase(96, PerkRarity.Rare)]
        [TestCase(97, PerkRarity.Epic)]
        [TestCase(99, PerkRarity.Epic)]
        public void Pick_FollowsTheChances(int roll, PerkRarity expected) =>
            Assert.AreEqual(expected, new RarityChances { common = 80, rare = 17, epic = 3 }.Pick(roll));

        [TestCase(PerkSource.LevelUp, 80, 17, 3)]
        [TestCase(PerkSource.Campfire, 50, 40, 10)]
        [TestCase(PerkSource.EliteChest, 0, 80, 20)]
        public void Asset_HasTheChancesOfEverySource(PerkSource source, int common, int rare, int epic)
        {
            var counted = new Dictionary<PerkRarity, int>
                { [PerkRarity.Common] = 0, [PerkRarity.Rare] = 0, [PerkRarity.Epic] = 0 };
            for (int i = 0; i < 100; i++)
                counted[Load().Pick(source, (i + 0.5f) / 100f)]++;

            Assert.AreEqual(common, counted[PerkRarity.Common]);
            Assert.AreEqual(rare, counted[PerkRarity.Rare]);
            Assert.AreEqual(epic, counted[PerkRarity.Epic]);

            // Random.value can be exactly 1.
            Assert.AreEqual(PerkRarity.Epic, Load().Pick(source, 1f));
        }

        [Test]
        public void EveryPerk_GetsStrongerWithRarityAndShowsTheNumber()
        {
            List<UpgradeStaticData> perks = _staticData.Upgrades.FindAll(upgrade => upgrade.IsPerk);
            Assert.IsNotEmpty(perks);
            foreach (UpgradeStaticData perk in perks)
            {
                Assert.Less(perk.value, perk.rareValue, perk.name);
                Assert.Less(perk.rareValue, perk.epicValue, perk.name);
                Assert.Greater(perk.maxPicks, 0, perk.name);
                StringAssert.Contains("{0", perk.description, perk.name);
                StringAssert.DoesNotContain("{", perk.DescriptionFor(PerkRarity.Rare), perk.name);
            }
        }

        [Test]
        public void Description_HasTheNumberOfTheCardWithADot()
        {
            UpgradeStaticData thorns = Perk(PerkId.Thorns);
            StringAssert.Contains("take 2.5 damage", new PerkOffer(thorns, PerkRarity.Common).Description);
            StringAssert.Contains("take 5 damage", new PerkOffer(thorns, PerkRarity.Epic).Description);
        }

        [Test]
        public void TheSamePerkTwice_AddsUpAndTakesTwoPlaces()
        {
            UpgradeStaticData thorns = Perk(PerkId.Thorns);
            _service.ApplyPerk(new PerkOffer(thorns, PerkRarity.Common));
            _service.ApplyPerk(new PerkOffer(thorns, PerkRarity.Epic));

            Assert.AreEqual(7.5f, _perks.GetValue(PerkId.Thorns), 0.001f);
            Assert.AreEqual(2, _service.GetPicks(thorns));
        }

        [Test]
        public void Multishot_GivesOneArrowPerCardWithTheAverageDamage()
        {
            Assert.AreEqual(0f, PerkDamage.ExtraArrowFactor(_perks));

            UpgradeStaticData multishot = Perk(PerkId.MultiShot);
            _service.ApplyPerk(new PerkOffer(multishot, PerkRarity.Common));
            _service.ApplyPerk(new PerkOffer(multishot, PerkRarity.Epic));

            Assert.AreEqual(2, _perks.GetPicks(PerkId.MultiShot));
            Assert.AreEqual(0.6f, PerkDamage.ExtraArrowFactor(_perks), 0.001f);
        }

        [TestCase(0, 0f)]
        [TestCase(1, 0f)]
        [TestCase(2, 0.6f)]
        [TestCase(5, 0.6f)]
        public void Vampirism_HealsOnceForASwingThroughTwoOrMore(int targetsHit, float healed)
        {
            _service.ApplyPerk(new PerkOffer(Perk(PerkId.Vampirism), PerkRarity.Common));
            Assert.AreEqual(healed, PerkDamage.VampirismHeal(_perks, targetsHit), 0.001f);
        }

        [Test]
        public void WithoutTheChances_CardsAreCommon()
        {
            _staticData.PerkRarity = null;
            Assert.IsTrue(_service.GenerateUpgradeOptions(4, PerkSource.EliteChest)
                .All(card => card.Rarity == PerkRarity.Common));

            _staticData.PerkRarity = ScriptableObject.CreateInstance<PerkRarityStaticData>();
            Assert.IsTrue(_service.GenerateUpgradeOptions(4, PerkSource.EliteChest)
                .All(card => card.Rarity == PerkRarity.Common));
        }

        [Test]
        public void EliteChest_NeverGivesACommonCard()
        {
            for (int i = 0; i < 50; i++)
                Assert.IsTrue(_service.GenerateUpgradeOptions(4, PerkSource.EliteChest)
                    .All(card => card.Rarity != PerkRarity.Common));
        }

        [Test]
        public void Log_KnowsTheRarityOfACard()
        {
            List<OptionLog> options = RunOptions.Cards(new List<PerkOffer>
                { new PerkOffer(Perk(PerkId.Frost), PerkRarity.Rare) });

            Assert.AreEqual("[Perk] Frost", options[0].id);
            Assert.AreEqual("rare", options[0].rarity);
        }

        private UpgradeStaticData Perk(PerkId id) => _staticData.Upgrades.Find(upgrade => upgrade.perkId == id);

        private static PerkRarityStaticData Load() =>
            Resources.Load<PerkRarityStaticData>("StaticData/Perks/PerkRarity");
    }
}
