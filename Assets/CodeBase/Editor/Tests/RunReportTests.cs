using System;
using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.Infrastructure.Services.MetaProgress;
using CodeBase.Infrastructure.Services.Perk;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.ShopService;
using CodeBase.StaticData;
using CodeBase.StaticData.Enemy;
using CodeBase.StaticData.Perk;
using CodeBase.StaticData.Weapon;
using CodeBase.UI.Elements;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CodeBase.Editor.Tests
{
    /// <summary>The run report on the result screens, heals in the shop and the build list on the pause screen.</summary>
    public class RunReportTests
    {
        private readonly List<Object> _created = new List<Object>();
        private FakeStaticDataService _staticData;
        private PersistentProgressService _progress;

        [SetUp]
        public void SetUp()
        {
            _staticData = new FakeStaticDataService();
            _progress = new PersistentProgressService { Progress = new PlayerProgress("Arena") };
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object asset in _created)
                Object.DestroyImmediate(asset);
            _created.Clear();
        }

        [TestCase(0f, "0:00")]
        [TestCase(65.9f, "1:05")]
        [TestCase(600f, "10:00")]
        public void TimeIsMinutesAndSeconds(float seconds, string expected) =>
            Assert.AreEqual(expected, RunReport.FormatTime(seconds));

        [Test]
        public void ReportNamesTheLastAttacker()
        {
            var bat = Create<EnemyStaticData>();
            bat.displayName = "Bat";
            _staticData.Enemies[EnemyTypeId.Ranger] = bat;
            RunStats stats = _progress.Progress.runStats;
            stats.kills = 7;
            stats.RecordAttacker(EnemyTypeId.Base);
            stats.RecordAttacker(EnemyTypeId.Ranger);

            RunReport report = RunReport.Create(stats, null, _staticData);

            Assert.AreEqual("Bat", report.Killer);
            Assert.AreEqual(7, report.Kills);
        }

        [Test]
        public void ReportWithoutAHitHasNoKiller() =>
            Assert.IsEmpty(RunReport.Create(new RunStats(), null, _staticData).Killer);

        [Test]
        public void EveryEnemyHasAName()
        {
            foreach (EnemyTypeId type in Enum.GetValues(typeof(EnemyTypeId)))
            {
                var data = AssetDatabase.LoadAssetAtPath<EnemyStaticData>($"Assets/Resources/StaticData/Enemy/{type}.asset");
                Assert.IsTrue(data, type.ToString());
                Assert.IsNotEmpty(data.displayName, type.ToString());
            }
        }

        [TestCase(100f, 0f, false)]
        [TestCase(88f, 12f, true)]
        [TestCase(10f, 25f, true)]
        public void HealIsOfferedForWhatItRestores(float health, float expected, bool useful)
        {
            _progress.Progress.playerState.maxHealth = 100f;
            _progress.Progress.playerState.currentHealth = health;
            ShopItemStaticData heal = ShopItem(StatModifierType.CurrentHealth, 25f);
            ShopService shop = Shop();

            Assert.IsTrue(shop.TryGetHeal(heal, out float restored));
            Assert.AreEqual(expected, restored, 0.001f);
            Assert.AreEqual(useful, shop.IsUseful(heal));
        }

        [Test]
        public void MaxHealthIsUsefulAtFullHealth()
        {
            _progress.Progress.playerState.maxHealth = 100f;
            _progress.Progress.playerState.currentHealth = 100f;
            ShopItemStaticData maxHealth = ShopItem(StatModifierType.MaxHealth, 20f);

            Assert.IsFalse(Shop().TryGetHeal(maxHealth, out _));
            Assert.IsTrue(Shop().IsUseful(maxHealth));
        }

        [Test]
        public void BuildListsTransformationsThenPerks()
        {
            var mutation = Create<WeaponMutationStaticData>();
            mutation.id = WeaponMutationId.Ricochet;
            mutation.displayName = "Ricochet";
            _staticData.WeaponMutations.Add(mutation);
            AddPerk(PerkId.Frost, "Frost");
            AddPerk(PerkId.Magnet, "Magnet");

            State state = _progress.Progress.playerState;
            var perks = new PerkService(_progress);
            perks.Add(PerkId.Magnet, 0.5f);
            perks.Add(PerkId.Frost, 15f);
            perks.Add(PerkId.Frost, 15f);
            state.weaponMutations.Add(new WeaponMutationEntry { id = WeaponMutationId.Ricochet, level = 2 });

            List<BuildEntry> build = BuildEntry.Collect(state, _staticData);

            Assert.AreEqual(3, build.Count);
            Assert.AreEqual("Ricochet Lv 2", $"{build[0].Name} {build[0].Count}");
            Assert.AreEqual("Magnet", build[1].Name);
            Assert.IsEmpty(build[1].Count);
            Assert.AreEqual("Frost x2", $"{build[2].Name} {build[2].Count}");
        }

        private ShopService Shop() => new ShopService(_staticData, null, null, null, _progress, null, null);

        private ShopItemStaticData ShopItem(StatModifierType type, float value)
        {
            var item = Create<ShopItemStaticData>();
            item.effect = new ShopItemEffect { category = ShopItemCategory.Upgrade, upgradeType = type, value = value };
            return item;
        }

        private void AddPerk(PerkId id, string perkName)
        {
            var perk = Create<UpgradeStaticData>();
            perk.kind = UpgradeKind.Perk;
            perk.perkId = id;
            perk.upgradeName = perkName;
            _staticData.Upgrades.Add(perk);
        }

        private T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }
    }
}
