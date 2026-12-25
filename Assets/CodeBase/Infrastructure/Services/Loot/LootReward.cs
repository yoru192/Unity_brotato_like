using CodeBase.StaticData;
using CodeBase.StaticData.Loot;
using CodeBase.StaticData.Weapon;
using UnityEngine;

namespace CodeBase.Infrastructure.Services.Loot
{
    /// <summary>A rolled reward: what it is, what the reward screen shows and what <see cref="ILootService.Grant"/> gives.</summary>
    public class LootReward
    {
        public LootRewardKind Kind;
        public Sprite Icon;
        public string Title;
        public string Description;

        /// <summary>Gold: coins. Heal: health restored, worked out when the reward was rolled.</summary>
        public float Amount;

        /// <summary>Set for <see cref="LootRewardKind.Upgrade"/>.</summary>
        public UpgradeStaticData Upgrade;

        /// <summary>Set for <see cref="LootRewardKind.Mutation"/>.</summary>
        public WeaponMutationStaticData Mutation;
    }
}
