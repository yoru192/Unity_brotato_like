using CodeBase.Enemy;
using CodeBase.Infrastructure.Services.Perk;
using CodeBase.Logic;
using CodeBase.StaticData.Perk;
using UnityEngine;

namespace CodeBase.Weapon
{
    /// <summary>Що перки роблять з ударом зброї, без самої зброї.</summary>
    public static class PerkDamage
    {
        /// <summary>Enemies that one swing has to hit for Vampirism.</summary>
        private const int VampirismTargets = 2;

        /// <summary>HP that a swing gives back: once, however many enemies above two it hit. 0 = nothing.</summary>
        public static float VampirismHeal(IPerkService perkService, int targetsHit) =>
            perkService != null && targetsHit >= VampirismTargets ? perkService.GetValue(PerkId.Vampirism) : 0f;

        /// <summary>Damage of a Multishot arrow against the first one: the average of the cards that were taken.</summary>
        public static float ExtraArrowFactor(IPerkService perkService)
        {
            int picks = perkService != null ? perkService.GetPicks(PerkId.MultiShot) : 0;
            return picks > 0 ? perkService.GetValue(PerkId.MultiShot) / picks / 100f : 0f;
        }

        /// <summary>
        /// Перк Berserk: що менше здоров'я у власника, то більший урон. Значення перку — максимальний бонус
        /// у відсотках, який досягається при майже нульовому здоров'ї; при повному здоров'ї бонусу немає.
        /// </summary>
        public static float WithBerserk(float baseDamage, IPerkService perkService, IHealth owner)
        {
            if (perkService == null || owner == null) return baseDamage;

            float maxBonusPercent = perkService.GetValue(PerkId.Berserk);
            if (maxBonusPercent <= 0f || owner.Max <= 0f) return baseDamage;

            float missingHealth = 1f - Mathf.Clamp01(owner.Current / owner.Max);
            if (missingHealth <= 0f) return baseDamage;

            // One decimal: rounded to a whole number, 20% of a sword's 3 damage would never be seen.
            return EnemyShield.RoundDamage(baseDamage * (1f + maxBonusPercent / 100f * missingHealth));
        }
    }
}
