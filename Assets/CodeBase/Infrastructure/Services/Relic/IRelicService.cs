using System;
using System.Collections.Generic;
using CodeBase.StaticData;
using CodeBase.StaticData.Perk;
using CodeBase.StaticData.Relic;

namespace CodeBase.Infrastructure.Services.Relic
{
    /// <summary>Relics of the current run: each can be taken once and lasts until the run ends.</summary>
    public interface IRelicService : IService
    {
        /// <summary>A relic was taken.</summary>
        event Action Changed;

        event Action<RelicId> CounterChanged;

        bool Has(RelicId id);

        /// <summary>Value of the relic; 0 when the hero does not have it.</summary>
        float GetValue(RelicId id);

        /// <summary>The other number of the relic; 0 when the hero does not have it.</summary>
        float GetSecondValue(RelicId id);

        /// <summary>Progress of a relic that counts something; 0 when the hero does not have it.</summary>
        int GetCounter(RelicId id);

        /// <summary>Ignored when the hero does not have the relic.</summary>
        void SetCounter(RelicId id, int counter);

        /// <summary>Ignored when it was taken already or belongs to another hero.</summary>
        /// <returns>The perks that came with the relic; empty for most of them.</returns>
        List<PerkOffer> Take(RelicId id);

        /// <summary>Gives the selected hero the relic the run starts with.</summary>
        void TakeStarter();

        /// <summary>
        /// Different random relics: each rolls its rarity (Common, Uncommon or Rare). Fewer when the pool runs out.
        /// What is not taken can come up again.
        /// </summary>
        List<RelicStaticData> GetOffers(int count);

        /// <summary>Different relics of exactly this rarity; fewer when there are not enough.</summary>
        List<RelicStaticData> GetOffers(int count, RelicRarity rarity);

        /// <summary>The shelf of a shop: two random relics and one that only shops sell.</summary>
        List<RelicStaticData> GetShopOffers();
    }
}
