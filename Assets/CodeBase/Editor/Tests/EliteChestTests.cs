using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.Infrastructure.Services.Balance;
using CodeBase.Infrastructure.Services.Loot;
using CodeBase.Infrastructure.Services.Perk;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.Upgrade;
using CodeBase.Infrastructure.Services.WeaponMutation;
using CodeBase.StaticData;
using CodeBase.StaticData.Loot;
using CodeBase.StaticData.Map;
using CodeBase.StaticData.Weapon;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class EliteChestTests
    {
        private readonly List<Object> _created = new List<Object>();
        private FakeStaticDataService _staticData;
        private State _state;
        private WeaponMutationService _mutations;
        private LootService _loot;
        private WeaponMutationStaticData _fireDragon;

        [SetUp]
        public void SetUp()
        {
            _staticData = new FakeStaticDataService();
            var progress = new PersistentProgressService { Progress = new PlayerProgress("Arena") };
            _state = progress.Progress.playerState;
            _state.maxHealth = 100f;
            _state.currentHealth = 100f;

            _fireDragon = Create<WeaponMutationStaticData>();
            _fireDragon.id = WeaponMutationId.FireDragon;
            _fireDragon.weaponTypeId = WeaponTypeId.Melee;
            for (int i = 0; i < 2; i++)
                _fireDragon.levels.Add(new WeaponMutationLevel { description = $"level {i + 1}" });
            _staticData.WeaponMutations.Add(_fireDragon);

            _mutations = new WeaponMutationService(_staticData, progress);
            var upgrades = new UpgradeService(_staticData, progress, new PerkService(progress));
            _loot = new LootService(_staticData, progress, new BalanceService(progress), upgrades, _mutations);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object asset in _created)
                Object.DestroyImmediate(asset);
            _created.Clear();
        }

        [Test]
        public void PickIndex_FollowsTheWeights()
        {
            var weights = new[] { 1, 3 };
            Assert.AreEqual(0, LootService.PickIndex(weights, 0f));
            Assert.AreEqual(0, LootService.PickIndex(weights, 0.24f));
            Assert.AreEqual(1, LootService.PickIndex(weights, 0.26f));
            // Random.value can be exactly 1.
            Assert.AreEqual(1, LootService.PickIndex(weights, 1f));
        }

        [Test]
        public void EliteChest_FollowsTheChance()
        {
            _staticData.EliteChestLoot = Table(Entry(LootRewardKind.Gold, amount: 40));
            Assert.IsNull(_loot.RollEliteChest(), "no map settings");

            _staticData.MapSettings = Create<MapStaticData>();
            _staticData.MapSettings.eliteChestChance = 0f;
            Assert.IsNull(_loot.RollEliteChest());

            _staticData.MapSettings.eliteChestChance = 1.1f;
            LootReward reward = _loot.RollEliteChest();
            Assert.IsNotNull(reward);
            Assert.AreEqual(LootRewardKind.Gold, reward.Kind);
            Assert.AreEqual("+40 gold", reward.Description);

            _staticData.EliteChestLoot = null;
            Assert.IsNull(_loot.RollEliteChest(), "no table");
        }

        [Test]
        public void Heal_IsSkippedAtFullHealthAndRestoresOnlyWhatIsMissing()
        {
            LootTableStaticData table = Table(Entry(LootRewardKind.Heal, amount: 30));
            Assert.IsNull(_loot.Roll(table), "full health");

            _state.currentHealth = 90f;
            LootReward reward = _loot.Roll(table);
            Assert.AreEqual(10f, reward.Amount, 0.001f);
            Assert.AreEqual("+10", reward.Description);

            _state.currentHealth = 20f;
            reward = _loot.Roll(table);
            Assert.AreEqual(30f, reward.Amount, 0.001f);

            _loot.Grant(reward);
            Assert.AreEqual(50f, _state.currentHealth, 0.001f);
        }

        [Test]
        public void Mutation_IsSkippedWhenNoneIsLeft_AndItsWeightGoesToTheOthers()
        {
            LootTableStaticData table = Table(
                Entry(LootRewardKind.Mutation, weight: 1000),
                Entry(LootRewardKind.Gold, amount: 25));

            Assert.AreEqual(LootRewardKind.Gold, _loot.Roll(table).Kind, "no weapon, no transformation");

            _state.OwnedWeapons.Add(WeaponTypeId.Melee);
            _state.currentBalance = 0;
            for (int level = 1; level <= 2; level++)
            {
                LootReward reward = RollUntil(table, LootRewardKind.Mutation);
                Assert.AreSame(_fireDragon, reward.Mutation);
                Assert.AreEqual($"level {level}", reward.Description);
                _loot.Grant(reward);
            }

            Assert.IsTrue(_mutations.TryGet(WeaponTypeId.Melee, out _, out int taken));
            Assert.AreEqual(2, taken);

            LootReward gold = _loot.Roll(table);
            Assert.AreEqual(LootRewardKind.Gold, gold.Kind, "already awakened");
            _loot.Grant(gold);
            Assert.AreEqual(25, _state.currentBalance);
        }

        [Test]
        public void Upgrade_GivesALevelUpCard()
        {
            var upgrade = Create<UpgradeStaticData>();
            upgrade.upgradeName = "Speed";
            upgrade.modifierType = StatModifierType.MoveSpeed;
            upgrade.value = 0.5f;
            LootTableStaticData table = Table(Entry(LootRewardKind.Upgrade));

            Assert.IsNull(_loot.Roll(table), "no upgrades");

            _staticData.Upgrades.Add(upgrade);
            float speed = _state.moveSpeed;
            LootReward reward = _loot.Roll(table);
            Assert.AreSame(upgrade, reward.Upgrade);
            Assert.AreEqual("Speed", reward.Title);

            _loot.Grant(reward);
            Assert.AreEqual(speed + 0.5f, _state.moveSpeed, 0.001f);
        }

        [Test]
        public void ZeroWeight_IsNeverGiven()
        {
            LootTableStaticData table = Table(Entry(LootRewardKind.Gold, weight: 0, amount: 40));
            Assert.IsNull(_loot.Roll(table));
        }

        [Test]
        public void EliteChestAsset_IsComplete()
        {
            var table = Resources.Load<LootTableStaticData>("StaticData/Loot/EliteChest");
            Assert.IsNotNull(table);
            Assert.IsNotEmpty(table.entries);

            var kinds = new HashSet<LootRewardKind>();
            foreach (LootEntry entry in table.entries)
            {
                kinds.Add(entry.kind);
                if (entry.kind != LootRewardKind.Gold && entry.kind != LootRewardKind.Heal) continue;

                Assert.Greater(entry.amount, 0, entry.kind.ToString());
                Assert.IsNotEmpty(entry.title, entry.kind.ToString());
                Assert.IsNotEmpty(entry.description, entry.kind.ToString());
                Assert.IsTrue(entry.icon, entry.kind.ToString());
            }

            // Gold is always possible, so a chest is never empty.
            Assert.IsTrue(kinds.Contains(LootRewardKind.Gold));
        }

        private LootReward RollUntil(LootTableStaticData table, LootRewardKind kind)
        {
            for (int i = 0; i < 200; i++)
            {
                LootReward reward = _loot.Roll(table);
                if (reward.Kind == kind)
                    return reward;
            }

            Assert.Fail($"{kind} was not rolled");
            return null;
        }

        private LootTableStaticData Table(params LootEntry[] entries)
        {
            var table = Create<LootTableStaticData>();
            table.entries.AddRange(entries);
            return table;
        }

        private static LootEntry Entry(LootRewardKind kind, int weight = 1, int amount = 0) =>
            new LootEntry
            {
                kind = kind,
                weight = weight,
                amount = amount,
                title = kind.ToString(),
                description = kind == LootRewardKind.Gold ? "+{0} gold" : "+{0}",
            };

        private T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }
    }
}
