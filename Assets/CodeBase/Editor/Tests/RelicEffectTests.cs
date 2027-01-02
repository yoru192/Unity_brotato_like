using System.Collections.Generic;
using System.Linq;
using CodeBase.Data;
using CodeBase.Infrastructure.Map;
using CodeBase.Infrastructure.Services.Balance;
using CodeBase.Infrastructure.Services.Deal;
using CodeBase.Infrastructure.Services.Event;
using CodeBase.Infrastructure.Services.Map;
using CodeBase.Infrastructure.Services.HeroGrowth;
using CodeBase.Infrastructure.Services.Perk;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.Infrastructure.Services.ShopService;
using CodeBase.Infrastructure.Services.Upgrade;
using CodeBase.Infrastructure.Services.WeaponMutation;
using CodeBase.StaticData;
using CodeBase.StaticData.Deal;
using CodeBase.StaticData.Event;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Map;
using CodeBase.StaticData.Perk;
using CodeBase.StaticData.Relic;
using CodeBase.StaticData.Weapon;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    /// <summary>What every relic does, with its own numbers, and where relics come from.</summary>
    public class RelicEffectTests
    {
        private readonly List<Object> _created = new List<Object>();
        private FakeStaticDataService _staticData;
        private PersistentProgressService _progress;
        private BalanceService _balance;
        private PerkService _perks;
        private DealService _deals;
        private RelicService _relics;
        private ShopService _shop;
        private EventService _events;
        private UnknownRoomService _rooms;

        private State Hero => _progress.Progress.playerState;

        [SetUp]
        public void SetUp()
        {
            _staticData = new FakeStaticDataService { MapSettings = Create<MapStaticData>() };
            _progress = new PersistentProgressService { Progress = new PlayerProgress("Arena") };
            _progress.Progress.worldData.selectedHero = HeroTypeId.Melee;
            Hero.maxHealth = 100f;
            Hero.currentHealth = 50f;
            Hero.currentBalance = 100;

            _balance = new BalanceService(_progress);
            _perks = new PerkService(_progress);
            _deals = new DealService(_staticData, _progress);
            var upgrades = new UpgradeService(_staticData, _progress, _perks, new HeroGrowthService(_progress, _staticData));
            _relics = new RelicService(_staticData, _progress, upgrades);
            _shop = new ShopService(_staticData, null, null, null, _progress,
                new WeaponMutationService(_staticData, _progress), _relics);
            _events = new EventService(_staticData, _progress, _balance, upgrades, _deals, _relics);
            _rooms = new UnknownRoomService(_staticData, _progress, _relics, _balance);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object asset in _created)
                Object.DestroyImmediate(asset);
            _created.Clear();
        }

        // ---------- Damage and defence ----------

        [Test]
        public void WithoutRelicsNothingChanges()
        {
            Assert.AreEqual(3f, RelicRules.Damage(3f, _relics, 2, 0f));
            Assert.AreEqual(3f, RelicRules.Damage(3f, null, 2, 0f));
            Assert.AreEqual(1f, RelicRules.AttackCooldown(_relics));
            Assert.AreEqual(1f, RelicRules.EnemySpeed(_relics));
            Assert.AreEqual(1f, RelicRules.EliteHealth(_relics));
            Assert.AreEqual(1, RelicRules.EliteRelics(_relics));
            Assert.AreEqual(1f, RelicRules.IncomingDamage(_relics, 0.01f));
            Assert.IsFalse(RelicRules.Executes(_relics, 0.1f, 100f));
            Assert.AreEqual(1f, RelicRules.SprintUnlockShare(_relics));
            Assert.AreEqual(30, RelicRules.ShopPrice(30, _relics));
            Assert.AreEqual("Heal 30% of Max Health", RelicRules.DescribeRest(_relics, 0.3f));
        }

        [Test]
        public void WhetstoneWorksOnlyAtTheStartOfAWave()
        {
            Own(RelicId.Whetstone, 25f, 10f);

            Assert.AreEqual(12.5f, RelicRules.Damage(10f, _relics, 0, 9.9f));
            Assert.AreEqual(10f, RelicRules.Damage(10f, _relics, 0, 10f));
        }

        [Test]
        public void DamageRelicsWorkTogether()
        {
            Own(RelicId.TrophySkull, 1f);
            _relics.SetCounter(RelicId.TrophySkull, 2);
            Assert.AreEqual(12f, RelicRules.Damage(10f, _relics, 0, 60f));

            Own(RelicId.DemonsEye, 10f);
            Assert.AreEqual(12f, RelicRules.Damage(10f, _relics, 0, 60f), "no deals, no bonus");
            Assert.AreEqual(14.4f, RelicRules.Damage(10f, _relics, 2, 60f), 0.001f);

            Own(RelicId.MoonCrown, 40f);
            Assert.AreEqual(20.2f, RelicRules.Damage(10f, _relics, 2, 60f), 0.001f);
        }

        [Test]
        public void CrackedHourglassSpeedsUpEveryone()
        {
            Own(RelicId.CrackedHourglass, 25f, 10f);

            Assert.AreEqual(0.8f, RelicRules.AttackCooldown(_relics), 0.001f);
            Assert.AreEqual(1.1f, RelicRules.EnemySpeed(_relics), 0.001f);
        }

        [Test]
        public void IronBuckleProtectsOnlyAWeakHero()
        {
            Own(RelicId.IronBuckle, 20f, 30f);

            Assert.AreEqual(0.8f, RelicRules.IncomingDamage(_relics, 0.29f), 0.001f);
            Assert.AreEqual(1f, RelicRules.IncomingDamage(_relics, 0.3f));
        }

        [Test]
        public void ExecutionersCoinFinishesTheWeak()
        {
            Own(RelicId.ExecutionersCoin, 15f);

            Assert.IsTrue(RelicRules.Executes(_relics, 1.4f, 10f));
            Assert.IsFalse(RelicRules.Executes(_relics, 1.5f, 10f));
            Assert.IsFalse(RelicRules.Executes(_relics, 0f, 10f), "already dead");
        }

        [Test]
        public void ForgeTokenHalvesOnlyThePenalty()
        {
            Own(RelicId.ForgeToken, 50f);
            var level = new WeaponMutationLevel { directDamageFactor = 0.8f, cooldownFactor = 1.4f };

            WeaponMutationLevel softer = RelicRules.SoftenPenalty(level, _relics);
            Assert.AreEqual(0.9f, softer.directDamageFactor, 0.001f);
            Assert.AreEqual(1.2f, softer.cooldownFactor, 0.001f);
            Assert.AreEqual(0.8f, level.directDamageFactor, "the asset stays as it is");

            var gain = new WeaponMutationLevel { directDamageFactor = 1.5f, cooldownFactor = 0.5f };
            Assert.AreEqual(1.5f, RelicRules.SoftenPenalty(gain, _relics).directDamageFactor);
            Assert.AreEqual(0.5f, RelicRules.SoftenPenalty(gain, _relics).cooldownFactor);
        }

        // ---------- After a fight and at the campfire ----------

        [Test]
        public void WonFightHealsPaysAndCountsElites()
        {
            Own(RelicId.TravelersFlask, 6f);
            Own(RelicId.SmugglersPurse, 10f, 15f);
            Own(RelicId.TrophySkull, 1f);

            RelicRules.AfterFight(_relics, _balance, Hero, wasElite: false);
            Assert.AreEqual(56f, Hero.currentHealth);
            Assert.AreEqual(110, Hero.currentBalance);
            Assert.AreEqual(0, _relics.GetCounter(RelicId.TrophySkull));

            Hero.currentBalance = 400;
            RelicRules.AfterFight(_relics, _balance, Hero, wasElite: true);
            Assert.AreEqual(415, Hero.currentBalance, "the limit");
            Assert.AreEqual(1, _relics.GetCounter(RelicId.TrophySkull));
        }

        [Test]
        public void WarmBlanketAddsHealthToARest()
        {
            Own(RelicId.WarmBlanket, 5f);

            RelicRules.Rest(_relics, Hero, 0.3f);

            Assert.AreEqual(105f, Hero.maxHealth);
            Assert.AreEqual(50f + 5f + 31.5f, Hero.currentHealth, 0.001f);
            StringAssert.Contains("+5 Max Health", RelicRules.DescribeRest(_relics, 0.3f));
        }

        [Test]
        public void MoonCrownStopsCampfireHealing()
        {
            Own(RelicId.MoonCrown, 40f);
            Own(RelicId.WarmBlanket, 5f);

            RelicRules.Rest(_relics, Hero, 0.3f);

            Assert.AreEqual(50f, Hero.currentHealth);
            Assert.AreEqual(105f, Hero.maxHealth);
            StringAssert.DoesNotContain("Heal ", RelicRules.DescribeRest(_relics, 0.3f));
        }

        // ---------- On the map ----------

        [Test]
        public void HungryIdolTradesHealthForPerks()
        {
            AddPerk(PerkId.Magnet);
            AddPerk(PerkId.Thorns);
            AddPerk(PerkId.Ignite);
            Hero.currentHealth = 100f;
            Add(RelicId.HungryIdol, RelicRarity.Ancient, 3f, 25f);

            List<PerkOffer> perks = _relics.Take(RelicId.HungryIdol);

            Assert.AreEqual(3, perks.Count);
            Assert.AreEqual(3, Hero.perks.Sum(perk => perk.picks));
            Assert.AreEqual(75f, Hero.maxHealth);
            Assert.AreEqual(75f, Hero.currentHealth);
            CollectionAssert.IsEmpty(_relics.Take(RelicId.HungryIdol), "only once");
        }

        [Test]
        public void TatteredMapPaysOnceForEveryUnknownRoom()
        {
            Own(RelicId.TatteredMap, 15f);

            _rooms.Open(Node(1));
            _rooms.Open(Node(1));
            Assert.AreEqual(115, Hero.currentBalance);

            _rooms.Open(Node(2));
            Assert.AreEqual(130, Hero.currentBalance);
        }

        [Test]
        public void PilgrimsCompassKeepsFightsAway()
        {
            Own(RelicId.PilgrimsCompass);

            for (int seed = 0; seed < 100; seed++)
            {
                _progress.Progress.mapProgress.Reset(1, seed);
                for (int id = 0; id < 12; id++)
                    Assert.AreNotEqual(NodeType.Combat, _rooms.Open(Node(id)));
            }
        }

        [Test]
        public void EventGivesItsRelicOnce()
        {
            Add(RelicId.DemonsEye, RelicRarity.Event, 10f);
            var option = new EventOption
            {
                effects = { new EventEffect { kind = EventEffectKind.Relic, relic = RelicId.DemonsEye } },
            };
            var visit = new EventVisit(Create<EventStaticData>(), null);

            StringAssert.Contains("DemonsEye", _events.Describe(visit, option));
            Assert.IsNotNull(_events.Take(visit, option));
            Assert.IsTrue(_relics.Has(RelicId.DemonsEye));
            Assert.IsNotNull(_events.WhyBlocked(visit, option));
        }

        [Test]
        public void EventGivesARandomRelicWhileThereAreAny()
        {
            Add(RelicId.LuckyCoin, RelicRarity.Common);
            Add(RelicId.MoonCrown, RelicRarity.Ancient);
            var option = new EventOption { effects = { new EventEffect { kind = EventEffectKind.RandomRelic } } };
            var visit = new EventVisit(Create<EventStaticData>(), null);

            StringAssert.Contains("LuckyCoin", _events.Take(visit, option).Details);
            Assert.IsTrue(_relics.Has(RelicId.LuckyCoin));
            Assert.IsNull(_events.Take(visit, option), "the Ancient's relic is not in the pool");
        }

        // ---------- Sources ----------

        [Test]
        public void StarterRelicBelongsToTheHero()
        {
            Add(RelicId.MoonCrest, RelicRarity.Starter).hero = HeroTypeId.Melee;
            Add(RelicId.HawkFeather, RelicRarity.Starter).hero = HeroTypeId.Archer;
            Add(RelicId.LuckyCoin, RelicRarity.Common);

            _relics.TakeStarter();

            CollectionAssert.AreEqual(new[] { RelicId.MoonCrest }, Hero.relics.Select(relic => relic.id));
        }

        [Test]
        public void ShelfHasTwoRandomRelicsAndOneOfTheShop()
        {
            Add(RelicId.MerchantsSeal, RelicRarity.Common).notInShop = true;
            Add(RelicId.LuckyCoin, RelicRarity.Common);
            Add(RelicId.OldBoots, RelicRarity.Uncommon);
            Add(RelicId.BoneCharm, RelicRarity.Rare);
            Add(RelicId.SmugglersPurse, RelicRarity.Shop);
            Add(RelicId.MoonCrown, RelicRarity.Ancient);

            for (int i = 0; i < 50; i++)
            {
                List<RelicStaticData> offers = _relics.GetShopOffers();
                Assert.AreEqual(3, offers.Distinct().Count());
                Assert.AreEqual(RelicRarity.Shop, offers[2].rarity);
                Assert.IsFalse(offers.Exists(relic => relic.id == RelicId.MerchantsSeal || relic.id == RelicId.MoonCrown));
            }
        }

        [Test]
        public void BoughtRelicIsTaken()
        {
            Add(RelicId.SmugglersPurse, RelicRarity.Shop).price = 80;
            ShopItemStaticData item = Shelf().Single();
            Assert.AreEqual(80, item.itemPrice);
            Assert.IsTrue(_shop.IsUseful(item));

            _shop.ApplyShopItem(item);

            Assert.IsTrue(_relics.Has(RelicId.SmugglersPurse));
            Assert.IsFalse(_shop.IsUseful(item));
        }

        [Test]
        public void MerchantsSealLowersPricesButNotTheAssets()
        {
            ShopItemStaticData potion = Create<ShopItemStaticData>();
            potion.name = "Potion";
            potion.itemPrice = 30;
            potion.effect = new ShopItemEffect { category = ShopItemCategory.Upgrade };
            _staticData.ShopItems.Add(potion);
            Add(RelicId.SmugglersPurse, RelicRarity.Shop).price = 80;
            Own(RelicId.MerchantsSeal, 20f);

            List<ShopItemStaticData> shelf = Shelf();

            CollectionAssert.AreEqual(new[] { 24, 64 }, shelf.Select(item => item.itemPrice));
            Assert.AreEqual("Potion", shelf[0].name, "the run log names items by the asset");
            Assert.AreEqual(30, potion.itemPrice);
        }

        // ---------- Ancient ----------

        [Test]
        public void EveryRouteStartsAtTheAncient()
        {
            GeneratedMap map = new MapGenerator(new MapGenerationConfig()).Generate(7);

            Assert.AreSame(map.Ancient, map.NodeById(MapNode.AncientId));
            Assert.AreEqual(1, map.AllNodes.Count(node => node.Type == NodeType.Ancient));
            CollectionAssert.AreEquivalent(map.Entrances, map.Ancient.Outgoing);
            Assert.AreEqual(map.AllNodes.Count(), map.AllNodes.Select(node => node.Id).Distinct().Count());
        }

        // ---------- The assets of the game ----------

        [Test]
        public void EveryRelicHasAnAsset()
        {
            List<RelicId> assets = Resources.LoadAll<RelicStaticData>("StaticData/Relics").Select(relic => relic.id).ToList();
            CollectionAssert.AreEquivalent(
                System.Enum.GetValues(typeof(RelicId)).Cast<RelicId>().Where(id => id != RelicId.None), assets);
        }

        [Test]
        public void EverySourceHasEnoughRelics()
        {
            RelicStaticData[] assets = Resources.LoadAll<RelicStaticData>("StaticData/Relics");
            foreach (HeroTypeId hero in new[] { HeroTypeId.Melee, HeroTypeId.Archer })
                Assert.AreEqual(1, assets.Count(relic => relic.rarity == RelicRarity.Starter && relic.hero == hero), hero.ToString());
            Assert.GreaterOrEqual(assets.Count(relic => relic.rarity == RelicRarity.Ancient), 3);
            Assert.GreaterOrEqual(assets.Count(relic => relic.rarity == RelicRarity.Shop), 1);
        }

        [Test]
        public void EventRelicsOfTheGameExist()
        {
            var relics = Resources.LoadAll<RelicStaticData>("StaticData/Relics").Select(relic => relic.id).ToList();
            foreach (EventStaticData item in Resources.LoadAll<EventStaticData>("StaticData/Events"))
            foreach (EventEffect effect in item.options.SelectMany(option => option.effects.Concat(option.luckyEffects)))
                if (effect.kind == EventEffectKind.Relic)
                    CollectionAssert.Contains(relics, effect.relic, item.name);
        }

        private List<ShopItemStaticData> Shelf()
        {
            List<ShopItemStaticData> shelf = _shop.GenerateShopItemOptions();
            foreach (ShopItemStaticData item in shelf)
                if (!_staticData.ShopItems.Contains(item))
                    _created.Add(item);
            return shelf;
        }

        private static MapNode Node(int id) => new MapNode(0, 0) { Id = id, Type = NodeType.Unknown };

        private void AddPerk(PerkId id)
        {
            var upgrade = Create<UpgradeStaticData>();
            upgrade.kind = UpgradeKind.Perk;
            upgrade.perkId = id;
            upgrade.value = 1f;
            upgrade.weight = 1;
            _staticData.Upgrades.Add(upgrade);
        }

        private void Own(RelicId id, float value = 0f, float second = 0f)
        {
            Add(id, RelicRarity.Event, value, second);
            _relics.Take(id);
        }

        private RelicStaticData Add(RelicId id, RelicRarity rarity, float value = 0f, float second = 0f)
        {
            var relic = Create<RelicStaticData>();
            relic.id = id;
            relic.displayName = id.ToString();
            relic.description = "";
            relic.rarity = rarity;
            relic.value = value;
            relic.secondValue = second;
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
