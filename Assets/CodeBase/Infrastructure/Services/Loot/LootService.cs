using System;
using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.Infrastructure.Services.Balance;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.Upgrade;
using CodeBase.Infrastructure.Services.WeaponMutation;
using CodeBase.StaticData;
using CodeBase.StaticData.Loot;
using CodeBase.StaticData.Map;
using CodeBase.StaticData.Weapon;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CodeBase.Infrastructure.Services.Loot
{
    public class LootService : ILootService
    {
        private readonly IStaticDataService _staticData;
        private readonly IPersistentProgressService _progressService;
        private readonly IBalanceService _balance;
        private readonly IUpgradeService _upgrades;
        private readonly IWeaponMutationService _weaponMutations;

        public LootService(IStaticDataService staticData, IPersistentProgressService progressService,
            IBalanceService balance, IUpgradeService upgrades, IWeaponMutationService weaponMutations)
        {
            _staticData = staticData;
            _progressService = progressService;
            _balance = balance;
            _upgrades = upgrades;
            _weaponMutations = weaponMutations;
        }

        // Progress is created anew for every run, so it is read each time instead of being cached.
        private State RunState => _progressService.Progress?.playerState;

        public LootReward RollEliteChest()
        {
            MapStaticData settings = _staticData.GetMapSettings();
            if (settings == null || Random.value >= settings.eliteChestChance) return null;

            return Roll(_staticData.GetEliteChestLoot());
        }

        public LootReward Roll(LootTableStaticData table)
        {
            if (table == null || RunState == null) return null;

            // Every entry is resolved first, so one that cannot be given now (a heal at full health, no
            // transformation left) drops out and its weight goes to the others.
            var rewards = new List<LootReward>();
            var weights = new List<int>();
            foreach (LootEntry entry in table.entries)
            {
                if (entry == null || entry.weight <= 0) continue;

                LootReward reward = Resolve(entry);
                if (reward == null) continue;

                rewards.Add(reward);
                weights.Add(entry.weight);
            }

            if (rewards.Count == 0) return null;
            return rewards[PickIndex(weights, Random.value)];
        }

        public void Grant(LootReward reward)
        {
            if (reward == null || RunState == null) return;

            switch (reward.Kind)
            {
                case LootRewardKind.Gold:
                    _balance.AddBalance(Mathf.RoundToInt(reward.Amount));
                    break;
                case LootRewardKind.Heal:
                    RunState.Heal(reward.Amount);
                    break;
                case LootRewardKind.Upgrade:
                    if (reward.Upgrade != null)
                        _upgrades.ApplyUpgrade(reward.Upgrade);
                    break;
                case LootRewardKind.Mutation:
                    if (reward.Mutation != null)
                        _weaponMutations.Take(reward.Mutation.id);
                    break;
            }
        }

        /// <summary>
        /// Index picked by weight. <paramref name="roll"/> is in [0, 1]; 1 (which Random.value can return) gives the
        /// last index. All weights must be positive.
        /// </summary>
        public static int PickIndex(IReadOnlyList<int> weights, float roll)
        {
            int total = 0;
            foreach (int weight in weights)
                total += weight;

            float target = Mathf.Clamp01(roll) * total;
            int cumulative = 0;
            for (int i = 0; i < weights.Count; i++)
            {
                cumulative += weights[i];
                if (target < cumulative)
                    return i;
            }

            return weights.Count - 1;
        }

        private LootReward Resolve(LootEntry entry)
        {
            switch (entry.kind)
            {
                case LootRewardKind.Gold:
                    if (entry.amount <= 0) return null;
                    return FromEntry(entry, entry.amount, entry.amount);

                case LootRewardKind.Heal:
                    State state = RunState;
                    float missing = state.maxHealth - state.currentHealth;
                    float restored = Mathf.Min(missing, state.maxHealth * entry.amount / 100f);
                    if (restored < 0.5f) return null;
                    return FromEntry(entry, restored, Mathf.RoundToInt(restored));

                case LootRewardKind.Upgrade:
                    List<UpgradeStaticData> options = _upgrades.GenerateUpgradeOptions(1);
                    if (options.Count == 0 || options[0] == null) return null;
                    UpgradeStaticData upgrade = options[0];
                    return new LootReward
                    {
                        Kind = LootRewardKind.Upgrade,
                        Icon = upgrade.icon,
                        Title = upgrade.upgradeName,
                        Description = upgrade.description,
                        Upgrade = upgrade,
                    };

                case LootRewardKind.Mutation:
                    List<WeaponMutationStaticData> offers = _weaponMutations.GetOffers();
                    if (offers.Count == 0) return null;
                    WeaponMutationStaticData mutation = offers[Random.Range(0, offers.Count)];
                    int level = _weaponMutations.NextLevel(mutation);
                    return new LootReward
                    {
                        Kind = LootRewardKind.Mutation,
                        Icon = mutation.icon,
                        Title = mutation.TitleFor(level),
                        Description = mutation.ForLevel(level).description,
                        Mutation = mutation,
                    };

                default:
                    return null;
            }
        }

        private static LootReward FromEntry(LootEntry entry, float amount, int shownAmount) =>
            new LootReward
            {
                Kind = entry.kind,
                Icon = entry.icon,
                Title = entry.title,
                Description = Format(entry.description, shownAmount),
                Amount = amount,
            };

        private static string Format(string text, int amount)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            try
            {
                return string.Format(text, amount);
            }
            catch (FormatException)
            {
                return text;
            }
        }
    }
}
