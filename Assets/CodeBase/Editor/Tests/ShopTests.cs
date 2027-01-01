using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.Infrastructure.Services.Deal;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.ShopService;
using CodeBase.Infrastructure.Services.WeaponMutation;
using CodeBase.StaticData;
using CodeBase.StaticData.Deal;
using CodeBase.StaticData.Weapon;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class ShopTests
    {
        private readonly List<Object> _created = new List<Object>();
        private FakeStaticDataService _staticData;
        private State _state;
        private WeaponMutationService _mutations;
        private DealService _deals;
        private ShopService _shop;

        [SetUp]
        public void SetUp()
        {
            _staticData = new FakeStaticDataService();
            var progress = new PersistentProgressService { Progress = new PlayerProgress("Arena") };
            _state = progress.Progress.playerState;
            _state.OwnedWeapons.Add(WeaponTypeId.Melee);
            _state.maxHealth = 100f;
            _state.currentHealth = 90f;

            AddMutation(WeaponMutationId.FireDragon);
            AddMutation((WeaponMutationId)98);
            AddMutation((WeaponMutationId)99);

            _mutations = new WeaponMutationService(_staticData, progress);
            _deals = new DealService(_staticData, progress);
            _shop = new ShopService(_staticData, null, null, null, progress, _mutations,
                new CodeBase.Infrastructure.Services.Relic.RelicService(_staticData, progress, null));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object asset in _created)
                Object.DestroyImmediate(asset);
            _created.Clear();
        }

        [Test]
        public void ShelfHasTwoTransformationsAndTheAssets()
        {
            AddDeal(DealId.GlassKing);
            _staticData.ShopItems.Add(Create<ShopItemStaticData>());
            _staticData.ShopItems[0].effect = new ShopItemEffect { category = ShopItemCategory.Upgrade };

            List<ShopItemStaticData> shelf = Generate();

            Assert.AreEqual(2, Count(shelf, ShopItemCategory.Mutation));
            Assert.AreEqual(3, shelf.Count, "deals are offered by an event, not by the shop");
        }

        [Test]
        public void BuyingATransformationClosesTheOtherAndThenOffersTheAwakening()
        {
            List<ShopItemStaticData> shelf = Generate();
            _shop.ApplyShopItem(shelf[0]);

            Assert.IsFalse(_shop.IsUseful(shelf[1]));

            List<ShopItemStaticData> next = Generate();
            Assert.AreEqual(1, next.Count);
            Assert.AreEqual(shelf[0].effect.mutationId, next[0].effect.mutationId);
            StringAssert.Contains("Awakening", next[0].itemName);
        }

        [Test]
        public void DealIsTakenOnce()
        {
            AddDeal(DealId.GlassKing).maxHealthFactor = 0.6f;

            _deals.Take(DealId.GlassKing);
            _deals.Take(DealId.GlassKing);

            Assert.AreEqual(60f, _state.maxHealth);
            Assert.AreEqual(60f, _state.currentHealth);
            CollectionAssert.IsEmpty(_deals.GetOffers());
        }

        [Test]
        public void DealNumbersWorkOnlyWhenTaken()
        {
            DealStaticData deal = AddDeal(DealId.Greed);
            deal.goldFactor = 1.5f;
            deal.incomingDamageFactor = 1.25f;
            deal.damageFactor = 1.6f;
            Assert.AreEqual(1f, _deals.GoldFactor);
            Assert.AreEqual(3f, _deals.RollDamage(3f));

            _deals.Take(DealId.Greed);

            Assert.AreEqual(1.5f, _deals.GoldFactor);
            Assert.AreEqual(1.25f, _deals.IncomingDamageFactor);
            Assert.AreEqual(4.8f, _deals.RollDamage(3f), 0.001f);
        }

        [Test]
        public void RandomDamageStaysInRange()
        {
            AddDeal(DealId.Gambler).damageRoll = new Vector2(0.2f, 2f);
            _deals.Take(DealId.Gambler);

            float min = float.MaxValue, max = 0f;
            for (int i = 0; i < 500; i++)
            {
                float damage = _deals.RollDamage(10f);
                min = Mathf.Min(min, damage);
                max = Mathf.Max(max, damage);
            }

            Assert.That(min, Is.InRange(2f, 5f));
            Assert.That(max, Is.InRange(17f, 20f));
        }

        [Test]
        public void DealAssetsAreComplete()
        {
            DealStaticData[] assets = Resources.LoadAll<DealStaticData>("StaticData/Deals");
            var ids = new HashSet<DealId>();

            Assert.GreaterOrEqual(assets.Length, 3);
            foreach (DealStaticData asset in assets)
            {
                Assert.AreNotEqual(DealId.None, asset.id, asset.name);
                Assert.IsTrue(ids.Add(asset.id), $"{asset.name}: duplicate id");
                Assert.IsTrue(asset.icon, asset.name);
                Assert.IsNotEmpty(asset.displayName, asset.name);
                Assert.IsNotEmpty(asset.benefit, asset.name);
                Assert.IsNotEmpty(asset.drawback, asset.name);
                Assert.Greater(asset.price, 0, asset.name);
            }
        }

        // The previous shelf stays alive for the asserts, so the service must not find it to destroy (Edit Mode
        // forbids Destroy): every shelf gets its own service.
        private List<ShopItemStaticData> Generate()
        {
            var progress = new PersistentProgressService { Progress = new PlayerProgress("Arena") { playerState = _state } };
            _shop = new ShopService(_staticData, null, null, null, progress, _mutations,
                new CodeBase.Infrastructure.Services.Relic.RelicService(_staticData, progress, null));
            List<ShopItemStaticData> shelf = _shop.GenerateShopItemOptions();
            _created.AddRange(shelf);
            return shelf;
        }

        private static int Count(List<ShopItemStaticData> shelf, ShopItemCategory category) =>
            shelf.FindAll(item => item.effect.category == category).Count;

        private void AddMutation(WeaponMutationId id)
        {
            var mutation = Create<WeaponMutationStaticData>();
            mutation.id = id;
            mutation.weaponTypeId = WeaponTypeId.Melee;
            mutation.levels.Add(new WeaponMutationLevel());
            mutation.levels.Add(new WeaponMutationLevel());
            _staticData.WeaponMutations.Add(mutation);
        }

        private DealStaticData AddDeal(DealId id)
        {
            var deal = Create<DealStaticData>();
            deal.id = id;
            _staticData.Deals.Add(deal);
            return deal;
        }

        private T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }
    }
}
