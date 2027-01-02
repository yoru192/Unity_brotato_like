using CodeBase.Data;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.MetaUpgrade;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class MetaProgressToolsTests
    {
        [Test]
        public void MaxOut_BuysEverythingAndKeepsTheRunStats()
        {
            var free = ScriptableObject.CreateInstance<HeroStaticData>();
            free.heroTypeId = (HeroTypeId)0;
            var paid = ScriptableObject.CreateInstance<HeroStaticData>();
            paid.heroTypeId = (HeroTypeId)1;
            paid.unlockCost = 100;
            var upgrade = ScriptableObject.CreateInstance<MetaUpgradeStaticData>();
            upgrade.id = MetaUpgradeId.Toughness;
            upgrade.costs = new[] { 10, 20, 30 };

            var data = new MetaProgress { runsFinished = 7 };
            data.upgrades.Add(new MetaUpgradeEntry { id = MetaUpgradeId.Toughness, level = 1 });
            MetaProgressTools.MaxOut(data, new[] { free, paid }, new[] { upgrade });

            Assert.AreEqual(1, data.upgrades.Count);
            Assert.AreEqual(3, data.upgrades[0].level);
            CollectionAssert.AreEqual(new[] { paid.heroTypeId }, data.unlockedHeroes);
            Assert.AreEqual(7, data.runsFinished);

            Object.DestroyImmediate(free);
            Object.DestroyImmediate(paid);
            Object.DestroyImmediate(upgrade);
        }
    }
}
