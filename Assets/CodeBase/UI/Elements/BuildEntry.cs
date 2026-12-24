using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.StaticData;
using CodeBase.StaticData.Deal;
using CodeBase.StaticData.Weapon;
using UnityEngine;

namespace CodeBase.UI.Elements
{
    /// <summary>Something the player took this run: a weapon transformation, a shop deal or a perk.</summary>
    public readonly struct BuildEntry
    {
        public readonly Sprite Icon;
        public readonly string Name;

        /// <summary>"Lv 2" for a transformation, "x3" for a perk taken several times, empty for one pick.</summary>
        public readonly string Count;

        public BuildEntry(Sprite icon, string name, string count)
        {
            Icon = icon;
            Name = name;
            Count = count;
        }

        /// <summary>Transformations first, then deals, then perks in the order they were taken.</summary>
        public static List<BuildEntry> Collect(State state, IStaticDataService staticData)
        {
            var entries = new List<BuildEntry>();

            foreach (WeaponMutationEntry taken in state.weaponMutations)
            {
                WeaponMutationStaticData mutation = staticData.GetAllWeaponMutations().Find(data => data.id == taken.id);
                if (mutation != null)
                    entries.Add(new BuildEntry(mutation.icon, mutation.displayName, $"Lv {taken.level}"));
            }

            foreach (DealId taken in state.deals)
            {
                DealStaticData deal = staticData.GetAllDeals().Find(data => data.id == taken);
                if (deal != null)
                    entries.Add(new BuildEntry(deal.icon, deal.displayName, string.Empty));
            }

            List<UpgradeStaticData> upgrades = staticData.GetAllUpgrades();
            foreach (PerkEntry taken in state.perks)
            {
                UpgradeStaticData perk = upgrades.Find(data => data.IsPerk && data.perkId == taken.id);
                if (perk != null)
                    entries.Add(new BuildEntry(perk.icon, perk.upgradeName, taken.picks > 1 ? $"x{taken.picks}" : string.Empty));
            }

            return entries;
        }
    }
}
