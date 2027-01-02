using System.Collections.Generic;
using System.Linq;
using CodeBase.Data;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.Infrastructure.Services.HeroGrowth;
using CodeBase.Infrastructure.Services.Perk;
using CodeBase.Infrastructure.Services.Upgrade;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Map;
using CodeBase.StaticData.Relic;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class RelicTests
    {
        private readonly List<Object> _created = new List<Object>();
        private FakeStaticDataService _staticData;
        private PersistentProgressService _progress;
        private RelicService _relics;
        private int _nextId;

        [SetUp]
        public void SetUp()
        {
            _nextId = 1000;
            _staticData = new FakeStaticDataService { MapSettings = Create<MapStaticData>() };
            _progress = new PersistentProgressService { Progress = new PlayerProgress("Arena") };
            _progress.Progress.worldData.selectedHero = HeroTypeId.Melee;
            _relics = new RelicService(_staticData, _progress,
                new UpgradeService(_staticData, _progress, new PerkService(_progress), new HeroGrowthService(_progress, _staticData)));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object asset in _created)
                Object.DestroyImmediate(asset);
            _created.Clear();
        }

        [Test]
        public void RarityFollowsTheWeights()
        {
            const int count = 20000;
            Add(RelicRarity.Common);
            Add(RelicRarity.Uncommon);
            Add(RelicRarity.Rare);

            var found = new int[3];
            for (int i = 0; i < count; i++)
                found[(int)_relics.GetOffers(1)[0].rarity]++;

            Assert.AreEqual(0.50f, (float)found[0] / count, 0.02f);
            Assert.AreEqual(0.33f, (float)found[1] / count, 0.02f);
            Assert.AreEqual(0.17f, (float)found[2] / count, 0.02f);
        }

        [Test]
        public void EmptyRarityGivesTheNextOneUp()
        {
            Add(RelicRarity.Uncommon);
            Add(RelicRarity.Rare);
            _staticData.MapSettings.uncommonRelicWeight = 0f;
            _staticData.MapSettings.rareRelicWeight = 0f;

            for (int i = 0; i < 50; i++)
                Assert.AreEqual(RelicRarity.Uncommon, _relics.GetOffers(1)[0].rarity);
        }

        [Test]
        public void WithNothingAboveTheBestOneLeftIsGiven()
        {
            Add(RelicRarity.Common);
            Add(RelicRarity.Uncommon);
            _staticData.MapSettings.commonRelicWeight = 0f;
            _staticData.MapSettings.uncommonRelicWeight = 0f;

            for (int i = 0; i < 50; i++)
                Assert.AreEqual(RelicRarity.Uncommon, _relics.GetOffers(1)[0].rarity);
        }

        [Test]
        public void OffersAreDifferentAndShrinkWithThePool()
        {
            for (int i = 0; i < 4; i++)
                Add(RelicRarity.Common);

            for (int i = 0; i < 50; i++)
                Assert.AreEqual(3, _relics.GetOffers(3).Distinct().Count());

            _relics.Take(_staticData.Relics[0].id);
            _relics.Take(_staticData.Relics[1].id);
            Assert.AreEqual(2, _relics.GetOffers(3).Distinct().Count());

            _relics.Take(_staticData.Relics[2].id);
            _relics.Take(_staticData.Relics[3].id);
            CollectionAssert.IsEmpty(_relics.GetOffers(3));
        }

        [Test]
        public void TakenRelicNeverComesUpAgainAndASkippedOneDoes()
        {
            RelicStaticData taken = Add(RelicRarity.Common);
            RelicStaticData skipped = Add(RelicRarity.Common);
            _relics.Take(taken.id);

            for (int i = 0; i < 50; i++)
                Assert.AreSame(skipped, _relics.GetOffers(1).Single());
        }

        [Test]
        public void SpecialRaritiesComeOnlyFromTheirSource()
        {
            Add(RelicRarity.Starter);
            Add(RelicRarity.Event);
            Add(RelicRarity.Ancient);
            RelicStaticData shop = Add(RelicRarity.Shop);

            CollectionAssert.IsEmpty(_relics.GetOffers(3));
            Assert.AreSame(shop, _relics.GetOffers(3, RelicRarity.Shop).Single());
        }

        [Test]
        public void RelicOfAnotherHeroIsNotFound()
        {
            RelicStaticData archers = Add(RelicRarity.Common);
            archers.hero = HeroTypeId.Archer;

            CollectionAssert.IsEmpty(_relics.GetOffers(3));
            _relics.Take(archers.id);
            Assert.IsFalse(_relics.Has(archers.id));

            _progress.Progress.worldData.selectedHero = HeroTypeId.Archer;
            Assert.AreSame(archers, _relics.GetOffers(3).Single());
        }

        [Test]
        public void RelicWorksOnlyWhenTakenAndOnlyOnce()
        {
            RelicStaticData relic = Add(RelicRarity.Common);
            relic.value = 15f;
            int changes = 0;
            _relics.Changed += () => changes++;
            Assert.AreEqual(0f, _relics.GetValue(relic.id));

            _relics.Take(relic.id);
            _relics.Take(relic.id);

            Assert.AreEqual(15f, _relics.GetValue(relic.id));
            Assert.AreEqual(1, changes);
            Assert.AreEqual(1, _progress.Progress.playerState.relics.Count);
        }

        [Test]
        public void CounterIsKeptInTheRun()
        {
            RelicStaticData relic = Add(RelicRarity.Common);
            _relics.SetCounter(relic.id, 3);
            Assert.AreEqual(0, _relics.GetCounter(relic.id), "not taken yet");

            _relics.Take(relic.id);
            _relics.SetCounter(relic.id, 3);
            Assert.AreEqual(3, _relics.GetCounter(relic.id));

            _progress.Progress = new PlayerProgress("Arena");
            Assert.IsFalse(_relics.Has(relic.id), "a new run starts without relics");
        }

        [Test]
        public void DescriptionShowsTheValue()
        {
            RelicStaticData relic = Add(RelicRarity.Common);
            relic.value = 2.5f;
            relic.description = "Heals {value} HP";

            Assert.AreEqual("Heals 2.5 HP", relic.Description);
        }

        [Test]
        public void RelicAssetsAreComplete()
        {
            var ids = new HashSet<RelicId>();
            foreach (RelicStaticData asset in Resources.LoadAll<RelicStaticData>("StaticData/Relics"))
            {
                Assert.AreNotEqual(RelicId.None, asset.id, asset.name);
                Assert.IsTrue(ids.Add(asset.id), $"{asset.name}: duplicate id");
                Assert.IsTrue(asset.icon, asset.name);
                Assert.IsNotEmpty(asset.displayName, asset.name);
                Assert.IsNotEmpty(asset.description, asset.name);
                Assert.Greater(asset.price, 0, asset.name);
            }
        }

        private RelicStaticData Add(RelicRarity rarity)
        {
            var relic = Create<RelicStaticData>();
            relic.id = (RelicId)_nextId++;
            relic.rarity = rarity;
            _staticData.Relics.Add(relic);
            return relic;
        }

        private T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }
    }
}
