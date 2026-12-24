using System;
using CodeBase.StaticData.Deal;
using CodeBase.StaticData.Weapon;

namespace CodeBase.StaticData
{
    [Serializable]
    public class ShopItemEffect
    {
        public ShopItemCategory category;
        public float value;

        public BuffType buffType;
        public StatModifierType upgradeType;
        public WeaponTypeId weaponTypeId;
        public WeaponMutationId mutationId;
        public DealId dealId;
    }
}