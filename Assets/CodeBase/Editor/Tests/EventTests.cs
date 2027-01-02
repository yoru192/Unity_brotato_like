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
using CodeBase.Infrastructure.Services.Upgrade;
using CodeBase.StaticData;
using CodeBase.StaticData.Deal;
using CodeBase.StaticData.Event;
using CodeBase.StaticData.Map;
using CodeBase.StaticData.Perk;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class EventTests
    {
        private readonly List<Object> _created = new List<Object>();
        private FakeStaticDataService _staticData;
        private PersistentProgressService _progress;
        private PerkService _perks;
        private DealService _deals;
        private EventService _events;
        private UnknownRoomService _rooms;
        private RelicService _relics;

        private State Hero => _progress.Progress.playerState;
        private MapProgress Map => _progress.Progress.mapProgress;

        [SetUp]
        public void SetUp()
        {
            _staticData = new FakeStaticDataService();
            _staticData.MapSettings = Create<MapStaticData>();
            _progress = new PersistentProgressService { Progress = new PlayerProgress("Arena") };
            Hero.maxHealth = 80f;
            Hero.currentHealth = 40f;
            Hero.currentBalance = 100;

            _perks = new PerkService(_progress);
            _deals = new DealService(_staticData, _progress);
            var upgrades = new UpgradeService(_staticData, _progress, _perks, new HeroGrowthService(_progress, _staticData));
            var balance = new BalanceService(_progress);
            _relics = new RelicService(_staticData, _progress, upgrades);
            _events = new EventService(_staticData, _progress, balance, upgrades, _deals, _relics);
            _rooms = new UnknownRoomService(_staticData, _progress, _relics, balance);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object asset in _created)
                Object.DestroyImmediate(asset);
            _created.Clear();
        }

        // ---------- What is behind a "?" ----------

        [Test]
        public void FirstUnknownRoomFollowsTheTable()
        {
            const int count = 20000;
            var found = new Dictionary<NodeType, int>();
            for (int seed = 0; seed < count; seed++)
            {
                Map.Reset(1, seed);
                NodeType type = _rooms.Open(Node(20));
                found[type] = found.TryGetValue(type, out int times) ? times + 1 : 1;
            }

            Assert.AreEqual(0.10f, (float)found[NodeType.Combat] / count, 0.01f);
            Assert.AreEqual(0.03f, (float)found[NodeType.Shop] / count, 0.006f);
            Assert.AreEqual(0.02f, (float)found[NodeType.Treasure] / count, 0.006f);
            Assert.AreEqual(4, found.Count, "the rest are events");
        }

        [Test]
        public void ChanceGrowsUntilTheRoomComesUp()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                Map.Reset(1, seed);
                int fight = 0, shop = 0, treasure = 0;
                for (int id = 0; id < 12; id++)
                {
                    NodeType type = _rooms.Open(Node(id));
                    fight = type == NodeType.Combat ? 0 : fight + 1;
                    shop = type == NodeType.Shop ? 0 : shop + 1;
                    treasure = type == NodeType.Treasure ? 0 : treasure + 1;

                    Assert.AreEqual((fight, shop, treasure),
                        (Map.unknownWithoutFight, Map.unknownWithoutShop, Map.unknownWithoutTreasure));
                    Assert.Less(fight, 10, "the tenth ? in a row is a fight for sure");
                }
            }
        }

        [Test]
        public void OpenedRoomStaysTheSame()
        {
            Map.Reset(1, 5);
            NodeType first = _rooms.Open(Node(3));
            int fights = Map.unknownWithoutFight;

            for (int i = 0; i < 20; i++)
                Assert.AreEqual(first, _rooms.Open(Node(3)));

            Assert.AreEqual(1, Map.openedRooms.Count);
            Assert.AreEqual(fights, Map.unknownWithoutFight);
        }

        // ---------- Events ----------

        [Test]
        public void EventsDoNotRepeatUntilAllWereSeen()
        {
            for (int id = 1; id <= 4; id++)
                AddEvent((EventId)id);

            List<EventId> seen = Enumerable.Range(0, 8).Select(id => _events.Open(Node(id)).Event.id).ToList();

            Assert.AreEqual(4, seen.Take(4).Distinct().Count());
            Assert.AreEqual(4, seen.Skip(4).Distinct().Count());
        }

        [Test]
        public void DealEventNeedsADealToOffer()
        {
            EventStaticData data = AddEvent(EventId.DemonContract, Effect(EventEffectKind.Deal));
            Assert.IsNull(_events.Open(Node(1)));

            var deal = Create<DealStaticData>();
            deal.id = DealId.Greed;
            deal.price = 40;
            _staticData.Deals.Add(deal);
            EventVisit visit = _events.Open(Node(1));
            EventOutcome outcome = _events.Take(visit, data.options[0]);

            Assert.AreEqual(40, outcome.GoldPaid);
            Assert.AreEqual(60, Hero.currentBalance);
            CollectionAssert.Contains(Hero.deals, DealId.Greed);
            Assert.IsNull(_events.Open(Node(2)), "no deals left");
        }

        [Test]
        public void HealthIsAShareOfTheMaximum()
        {
            EventVisit visit = Visit(Effect(EventEffectKind.Health, 25f));

            StringAssert.Contains("+20 HP", _events.Describe(visit, visit.Event.options[0]));
            _events.Take(visit, visit.Event.options[0]);

            Assert.AreEqual(60f, Hero.currentHealth);
        }

        [Test]
        public void HealingIsNotSoldAtFullHealth()
        {
            Hero.currentHealth = Hero.maxHealth;
            EventVisit healing = Visit(Effect(EventEffectKind.Gold, -30f), Effect(EventEffectKind.Health, 50f));
            EventVisit mixed = Visit(Effect(EventEffectKind.Health, 50f), Effect(EventEffectKind.MaxHealth, 5f));

            Assert.IsNotNull(_events.WhyBlocked(healing, healing.Event.options[0]));
            Assert.IsNull(_events.Take(healing, healing.Event.options[0]));
            Assert.AreEqual(100, Hero.currentBalance);
            Assert.IsNull(_events.WhyBlocked(mixed, mixed.Event.options[0]));
        }

        [TestCase(-49f, true)]
        [TestCase(-50f, false)]
        public void EventNeverKills(float percent, bool canTake)
        {
            EventVisit visit = Visit(Effect(EventEffectKind.Health, percent));

            Assert.AreEqual(canTake, _events.Take(visit, visit.Event.options[0]) != null);
            Assert.Greater(Hero.currentHealth, 0f);
        }

        [TestCase(-100f, true)]
        [TestCase(-101f, false)]
        public void PriceNeedsEnoughGold(float gold, bool canTake)
        {
            EventVisit visit = Visit(Effect(EventEffectKind.Gold, gold));

            Assert.AreEqual(canTake, _events.Take(visit, visit.Event.options[0]) != null);
            Assert.AreEqual(canTake ? 0 : 100, Hero.currentBalance);
        }

        [TestCase(1f, 150, "won")]
        [TestCase(0f, 50, "lost")]
        public void GambleGivesTheLuckyEffectsOnlyWhenItIsWon(float chance, int gold, string text)
        {
            EventVisit visit = Visit(Effect(EventEffectKind.Gold, -50f));
            EventOption option = visit.Event.options[0];
            option.luckyEffects.Add(Effect(EventEffectKind.Gold, 100f));
            option.luckyChance = chance;
            option.result = "won";
            option.unluckyResult = "lost";

            EventOutcome outcome = _events.Take(visit, option);

            Assert.AreEqual(gold, Hero.currentBalance);
            Assert.AreEqual(text, outcome.Text);
        }

        [Test]
        public void RandomPerkIsAddedToTheHero()
        {
            var perk = Create<UpgradeStaticData>();
            perk.kind = UpgradeKind.Perk;
            perk.perkId = PerkId.Frost;
            perk.upgradeName = "Frost";
            perk.description = "{0:0.#}% to slow";
            perk.value = 15f;
            perk.weight = 1;
            _staticData.Upgrades.Add(perk);
            var stat = Create<UpgradeStaticData>();
            stat.weight = 1000;
            _staticData.Upgrades.Add(stat);
            EventVisit visit = Visit(Effect(EventEffectKind.RandomPerk));

            EventOutcome outcome = _events.Take(visit, visit.Event.options[0]);

            Assert.IsTrue(_perks.Has(PerkId.Frost));
            StringAssert.Contains("Frost", outcome.Details);
            StringAssert.Contains(": 15% to slow", outcome.Details);
        }

        [Test]
        public void EventAssetsAreComplete()
        {
            EventStaticData[] assets = Resources.LoadAll<EventStaticData>("StaticData/Events");
            var ids = new HashSet<EventId>();

            Assert.GreaterOrEqual(assets.Length, 6);
            foreach (EventStaticData asset in assets)
            {
                Assert.AreNotEqual(EventId.None, asset.id, asset.name);
                Assert.IsTrue(ids.Add(asset.id), $"{asset.name}: duplicate id");
                Assert.IsTrue(asset.icon, asset.name);
                Assert.IsNotEmpty(asset.title, asset.name);
                Assert.IsNotEmpty(asset.text, asset.name);
                Assert.IsNotEmpty(asset.leaveLabel, asset.name);
                Assert.That(asset.options.Count, Is.InRange(1, 3), asset.name);
                foreach (EventOption option in asset.options)
                {
                    Assert.IsNotEmpty(option.label, asset.name);
                    Assert.IsNotEmpty(option.result, asset.name);
                    Assert.Greater(option.effects.Count + option.luckyEffects.Count, 0, asset.name);
                    Assert.AreEqual(option.IsGamble, option.luckyChance > 0f, asset.name);
                    Assert.AreEqual(option.IsGamble, !string.IsNullOrEmpty(option.unluckyResult), asset.name);
                }
            }
        }

        private static MapNode Node(int id) => new MapNode(0, 0) { Id = id, Type = NodeType.Unknown };

        private static EventEffect Effect(EventEffectKind kind, float value = 0f) =>
            new EventEffect { kind = kind, value = value };

        private EventVisit Visit(params EventEffect[] effects) =>
            new EventVisit(AddEvent(EventId.Wager, effects), null);

        private EventStaticData AddEvent(EventId id, params EventEffect[] effects)
        {
            var data = Create<EventStaticData>();
            data.id = id;
            data.options.Add(new EventOption { label = "Yes", effects = effects.ToList() });
            _staticData.Events.Add(data);
            return data;
        }

        private T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }
    }
}
