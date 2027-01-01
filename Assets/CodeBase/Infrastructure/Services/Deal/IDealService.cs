using System.Collections.Generic;
using CodeBase.StaticData.Deal;

namespace CodeBase.Infrastructure.Services.Deal
{
    /// <summary>Deals of the current run: each can be taken once and lasts until the run ends.</summary>
    public interface IDealService : IService
    {
        /// <summary>Deals that were not taken yet.</summary>
        List<DealStaticData> GetOffers();

        /// <summary>Ignored if it is not on offer.</summary>
        void Take(DealId id);

        /// <summary>How many deals were taken in this run.</summary>
        int TakenCount { get; }

        /// <summary>Multiplier on the hero's damage, without the random part.</summary>
        float DamageFactor { get; }

        /// <summary>Multiplier on the damage the hero takes.</summary>
        float IncomingDamageFactor { get; }

        /// <summary>Multiplier on the gold from enemies.</summary>
        float GoldFactor { get; }

        /// <summary>Damage of one hit with all deals, the random ones are rolled here.</summary>
        float RollDamage(float damage);
    }
}
