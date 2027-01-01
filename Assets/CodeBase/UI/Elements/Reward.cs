using CodeBase.StaticData.Relic;
using CodeBase.StaticData.Weapon;
using UnityEngine;

namespace CodeBase.UI.Elements
{
    /// <summary>What a card of the reward screen shows.</summary>
    public readonly struct Reward
    {
        public readonly Sprite Icon;
        public readonly string Name;

        /// <summary>Small line under the name: what it is (rich text).</summary>
        public readonly string Kind;
        public readonly string Description;

        private Reward(Sprite icon, string name, string kind, string description)
        {
            Icon = icon;
            Name = name;
            Kind = kind;
            Description = description;
        }

        public static Reward Of(RelicStaticData relic) =>
            new Reward(relic.icon, relic.displayName, RelicText.Rarity(relic.rarity), relic.Description);

        /// <param name="level">1-based level that is given.</param>
        public static Reward Of(WeaponMutationStaticData mutation, int level) =>
            new Reward(mutation.icon, mutation.TitleFor(level), "Weapon transformation", mutation.ForLevel(level).description);
    }
}
