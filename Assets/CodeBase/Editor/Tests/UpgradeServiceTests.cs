using System.Collections.Generic;
using System.Linq;
using CodeBase.Data;
using CodeBase.Infrastructure.Services.HeroGrowth;
using CodeBase.Infrastructure.Services.MetaProgress;
using CodeBase.Infrastructure.Services.Perk;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.ShopService;
using CodeBase.Infrastructure.Services.Upgrade;
using CodeBase.StaticData;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Perk;
using CodeBase.StaticData.Weapon;
using CodeBase.UI.Elements;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    /// <summary>A level-up on the real assets: which cards and stats are offered and what they do.</summary>
    public class UpgradeServiceTests
    {
        private FakeStaticDataService _staticData;
        private PersistentProgressService _progress;
        private PerkService _perks;
        private UpgradeService _service;

        private State State => _progress.Progress.playerState;

        [SetUp]
        public void SetUp()
        {
            _staticData = new FakeStaticDataService();
            _staticData.Upgrades.AddRange(Resources.LoadAll<UpgradeStaticData>("StaticData/Upgrades"));
            foreach (HeroStaticData hero in Resources.LoadAll<HeroStaticData>("StaticData/Heroes"))
                _staticData.Heroes[hero.heroTypeId] = hero;
            foreach (WeaponStaticData weapon in Resources.LoadAll<WeaponStaticData>("StaticData/Weapons"))
                _staticData.Weapons[weapon.weaponTypeId] = weapon;
        }

        [TestCase(HeroTypeId.Melee)]
        [TestCase(HeroTypeId.Archer)]
        public void Cards_AreDifferentPerksOnly(HeroTypeId hero)
        {
            StartRun(hero);
            for (int i = 0; i < 50; i++)
            {
                List<PerkOffer> cards = _service.GenerateUpgradeOptions(4, PerkSource.LevelUp);
                Assert.AreEqual(4, cards.Count);
                Assert.IsTrue(cards.All(card => card.Perk.IsPerk));
                CollectionAssert.AllItemsAreUnique(cards.Select(card => card.Perk));
            }
        }

        [TestCase(HeroTypeId.Melee, false)]
        [TestCase(HeroTypeId.Archer, true)]
        public void Cards_OfTheBowNeedABow(HeroTypeId hero, bool isOffered)
        {
            StartRun(hero);
            List<PerkOffer> cards = _service.GenerateUpgradeOptions(100, PerkSource.LevelUp);

            Assert.AreEqual(isOffered, cards.Exists(card => card.Perk.perkId == PerkId.PointBlank));
            Assert.AreEqual(11, cards.Count);
        }

        [Test]
        public void Cards_EndWhenEveryPerkIsTakenToTheLimit()
        {
            StartRun(HeroTypeId.Melee);
            for (int i = 0; i < 200; i++)
            {
                foreach (PerkOffer card in _service.GenerateUpgradeOptions(1, PerkSource.LevelUp))
                    _service.ApplyPerk(card);
            }

            CollectionAssert.IsEmpty(_service.GenerateUpgradeOptions(4, PerkSource.LevelUp));
        }

        [Test]
        public void Stats_AreThreeDifferentAndEndAtTheLimit()
        {
            StartRun(HeroTypeId.Melee);
            var taken = new Dictionary<string, int>();
            for (int i = 0; i < 200; i++)
            {
                List<UpgradeStaticData> stats = _service.GenerateStatOptions();
                CollectionAssert.AllItemsAreUnique(stats);
                Assert.IsTrue(stats.All(stat => stat.kind == UpgradeKind.Stat));
                if (stats.Count == 0) break;

                if (i == 0) Assert.AreEqual(3, stats.Count);
                _service.ApplyUpgrade(stats[0]);
                taken.TryGetValue(stats[0].name, out int count);
                taken[stats[0].name] = count + 1;
            }

            CollectionAssert.IsEmpty(_service.GenerateStatOptions());
            Assert.AreEqual(6, taken.Count);
            Assert.IsTrue(taken.Values.All(count => count == 3), string.Join(", ", taken));
        }

        [TestCase(HeroTypeId.Melee, StatModifierType.Damage, "3 > 4")]
        [TestCase(HeroTypeId.Archer, StatModifierType.Damage, "2 > 3")]
        [TestCase(HeroTypeId.Melee, StatModifierType.Cooldown, "0.8 > 0.7 s")]
        [TestCase(HeroTypeId.Archer, StatModifierType.Cooldown, "1.5 > 1.4 s")]
        [TestCase(HeroTypeId.Melee, StatModifierType.MaxHealthPercent, "100 > 115")]
        [TestCase(HeroTypeId.Archer, StatModifierType.MaxHealthPercent, "50 > 58")]
        [TestCase(HeroTypeId.Melee, StatModifierType.HpRegen, "6 > 8 / min")]
        [TestCase(HeroTypeId.Archer, StatModifierType.HpRegen, "3 > 4 / min")]
        [TestCase(HeroTypeId.Melee, StatModifierType.MoveSpeed, "7 > 7.5")]
        [TestCase(HeroTypeId.Archer, StatModifierType.MoveSpeed, "5 > 5.5")]
        [TestCase(HeroTypeId.Melee, StatModifierType.RegenRateStamina, "10 > 15 / s")]
        [TestCase(HeroTypeId.Archer, StatModifierType.RegenRateStamina, "20 > 25 / s")]
        public void FirstPick_GivesWhatTheButtonPromises(HeroTypeId hero, StatModifierType type, string text)
        {
            StartRun(hero);
            UpgradeStaticData stat = Stat(type);
            StatPreview first = _service.PreviewStat(stat);
            Assert.AreEqual(text, StatButton.ValueText(first));
            Assert.AreEqual(0, first.Picks);

            _service.ApplyUpgrade(stat);

            StatPreview second = _service.PreviewStat(stat);
            Assert.AreEqual(first.After, second.Now, 0.001f);
            Assert.AreEqual(1, second.Picks);
        }

        [Test]
        public void MaxHealth_KeepsTheWounds()
        {
            StartRun(HeroTypeId.Melee);
            State.currentHealth = 40f;
            _service.ApplyUpgrade(Stat(StatModifierType.MaxHealthPercent));
            Assert.AreEqual(115f, State.maxHealth);
            Assert.AreEqual(55f, State.currentHealth, 0.001f);
        }

        [Test]
        public void Cooldown_StopsAtTheLimitOfTheWeapon()
        {
            StartRun(HeroTypeId.Archer);
            UpgradeStaticData cooldown = Stat(StatModifierType.Cooldown);
            State.ArrowWeaponState.weaponCooldown = 0.55f;
            _service.ApplyUpgrade(cooldown);
            Assert.AreEqual(0.5f, State.ArrowWeaponState.weaponCooldown, 0.001f);

            for (int i = 0; i < 50; i++)
                CollectionAssert.DoesNotContain(_service.GenerateStatOptions(), cooldown);

            // Already faster than the limit: nothing slows it down.
            State.ArrowWeaponState.weaponCooldown = 0.3f;
            _service.ApplyUpgrade(cooldown);
            Assert.AreEqual(0.3f, State.ArrowWeaponState.weaponCooldown, 0.001f);
        }

        [Test]
        public void ShopHeal_StillWorksAndIsNotALevelUpPick()
        {
            StartRun(HeroTypeId.Melee);
            State.currentHealth = 60f;
            ShopItemStaticData heal = Resources.LoadAll<ShopItemStaticData>("StaticData/ShopItems")
                .Single(item => item.effect.category == ShopItemCategory.Upgrade &&
                                item.effect.upgradeType == StatModifierType.CurrentHealth);

            new ShopService(_staticData, _service, null, null, _progress, null, null).ApplyShopItem(heal);

            Assert.AreEqual(85f, State.currentHealth, 0.001f);
            CollectionAssert.IsEmpty(State.statPicks);
        }

        /// <summary>The run starts as in the game: hero select gives the hero's numbers, then the weapon is equipped.</summary>
        private void StartRun(HeroTypeId hero)
        {
            _progress = new PersistentProgressService { Progress = new PlayerProgress("Arena") };
            _progress.Progress.worldData.selectedHero = hero;
            _perks = new PerkService(_progress);
            new MetaProgressService(_staticData, _progress, _perks).ApplyRunBonuses(_staticData.Heroes[hero]);
            State.OwnedWeapons.AddRange(_staticData.Heroes[hero].startWeapons);
            _service = new UpgradeService(_staticData, _progress, _perks, new HeroGrowthService(_progress, _staticData));
        }

        private UpgradeStaticData Stat(StatModifierType type) =>
            _staticData.Upgrades.Single(upgrade => upgrade.kind == UpgradeKind.Stat && upgrade.modifierType == type);
    }
}
