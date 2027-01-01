using CodeBase.Data;
using CodeBase.Infrastructure.Services.Balance;
using CodeBase.StaticData.Relic;
using CodeBase.StaticData.Weapon;
using UnityEngine;

namespace CodeBase.Infrastructure.Services.Relic
{
    /// <summary>
    /// The numbers behind the relics, apart from the components that use them. Called in fights: no allocations.
    /// Without the relic (or the service, in tests) everything stays as it was.
    /// </summary>
    public static class RelicRules
    {
        /// <param name="waveSeconds">How long the current wave lasts.</param>
        public static float Damage(float damage, IRelicService relics, int dealsTaken, float waveSeconds)
        {
            if (relics == null) return damage;

            float bonus = relics.GetCounter(RelicId.TrophySkull) * relics.GetValue(RelicId.TrophySkull);
            float factor = Percent(relics.GetValue(RelicId.MoonCrown)) *
                           Percent(relics.GetValue(RelicId.DemonsEye) * dealsTaken);
            if (waveSeconds < relics.GetSecondValue(RelicId.Whetstone))
                factor *= Percent(relics.GetValue(RelicId.Whetstone));

            // One decimal, like the other partial damage in the game.
            return bonus == 0f && factor == 1f ? damage : Mathf.Round((damage + bonus) * factor * 10f) / 10f;
        }

        /// <summary>Multiplier on the pause between the hero's attacks.</summary>
        public static float AttackCooldown(IRelicService relics) =>
            relics == null ? 1f : 1f / Percent(relics.GetValue(RelicId.CrackedHourglass));

        /// <summary>Multiplier on the speed of every enemy, bosses included.</summary>
        public static float EnemySpeed(IRelicService relics) =>
            relics == null ? 1f : Percent(relics.GetSecondValue(RelicId.CrackedHourglass));

        /// <summary>Multiplier on the health of enemies in elite fights.</summary>
        public static float EliteHealth(IRelicService relics) =>
            relics == null ? 1f : Percent(relics.GetSecondValue(RelicId.WolfsPact));

        /// <summary>How many relics a beaten elite gives.</summary>
        public static int EliteRelics(IRelicService relics) =>
            relics.Has(RelicId.WolfsPact) ? Mathf.RoundToInt(relics.GetValue(RelicId.WolfsPact)) : 1;

        /// <summary>Multiplier on the damage the hero takes.</summary>
        /// <param name="healthShare">Current health, 0..1 of the maximum.</param>
        public static float IncomingDamage(IRelicService relics, float healthShare) =>
            relics != null && healthShare < relics.GetSecondValue(RelicId.IronBuckle) / 100f
                ? Percent(-relics.GetValue(RelicId.IronBuckle))
                : 1f;

        /// <summary>A hit leaves the enemy so weak that it dies at once.</summary>
        public static bool Executes(IRelicService relics, float health, float maxHealth) =>
            relics != null && health > 0f && health < maxHealth * relics.GetValue(RelicId.ExecutionersCoin) / 100f;

        /// <summary>Share of stamina that lets a drained hero sprint again.</summary>
        public static float SprintUnlockShare(IRelicService relics) =>
            relics != null && relics.Has(RelicId.RunnersHeart) ? relics.GetValue(RelicId.RunnersHeart) / 100f : 1f;

        /// <summary>The transformation with a smaller trade-off.</summary>
        public static WeaponMutationLevel SoftenPenalty(WeaponMutationLevel level, IRelicService relics)
        {
            float cut = relics == null ? 0f : relics.GetValue(RelicId.ForgeToken) / 100f;
            return cut > 0f ? level.WithSmallerPenalty(cut) : level;
        }

        public static int ShopPrice(int price, IRelicService relics) =>
            relics == null ? price : Mathf.RoundToInt(price * Percent(-relics.GetValue(RelicId.MerchantsSeal)));

        /// <summary>A won fight, before its reward: healing, gold and trophies.</summary>
        public static void AfterFight(IRelicService relics, IBalanceService balance, State hero, bool wasElite)
        {
            hero.Heal(relics.GetValue(RelicId.TravelersFlask));

            float gold = hero.currentBalance * relics.GetValue(RelicId.SmugglersPurse) / 100f;
            int kept = Mathf.RoundToInt(Mathf.Min(gold, relics.GetSecondValue(RelicId.SmugglersPurse)));
            if (kept > 0)
                balance.AddBalance(kept);

            if (wasElite)
                relics.SetCounter(RelicId.TrophySkull, relics.GetCounter(RelicId.TrophySkull) + 1);
        }

        /// <summary>A rest at the campfire.</summary>
        /// <param name="healShare">Share of the maximum health that a rest heals without relics.</param>
        public static void Rest(IRelicService relics, State hero, float healShare)
        {
            float extraHealth = relics.GetValue(RelicId.WarmBlanket);
            hero.maxHealth += extraHealth;
            if (!relics.Has(RelicId.MoonCrown))
                hero.Heal(extraHealth + hero.maxHealth * healShare);
        }

        /// <summary>What <see cref="Rest"/> does, for the campfire card.</summary>
        public static string DescribeRest(IRelicService relics, float healShare)
        {
            string text = relics.Has(RelicId.MoonCrown)
                ? "The Moon Crown forbids healing"
                : $"Heal {Mathf.RoundToInt(healShare * 100f)}% of Max Health";
            return relics.Has(RelicId.WarmBlanket)
                ? $"{text}\n+{relics.GetValue(RelicId.WarmBlanket):0.#} Max Health"
                : text;
        }

        private static float Percent(float change) => 1f + change / 100f;
    }
}
