using System;
using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.Infrastructure.Map;
using CodeBase.Infrastructure.Services.Event;
using CodeBase.StaticData;
using CodeBase.StaticData.Event;
using CodeBase.StaticData.Perk;
using CodeBase.StaticData.Relic;

namespace CodeBase.Infrastructure.Services.RunLogging
{
    /// <summary>Turns what a screen offers into options of the run log, in the same order.</summary>
    public static class RunOptions
    {
        public const int CampfireRest = 0;
        public const int CampfireUpgrade = 1;

        public static List<OptionLog> Map(IReadOnlyList<MapNode> nodes)
        {
            var options = new List<OptionLog>();
            foreach (MapNode node in nodes)
                options.Add(Option(node.Type.ToString(), 0, true, RunRisk.IsRisky(node, nodes)));
            return options;
        }

        public static List<OptionLog> Cards(List<PerkOffer> offers)
        {
            var options = new List<OptionLog>();
            foreach (PerkOffer offer in offers)
            {
                OptionLog option = Option(offer.Perk.name, 0, true, false);
                option.rarity = RarityId(offer.Rarity);
                options.Add(option);
            }

            return options;
        }

        /// <summary>The stats after a perk card.</summary>
        public static List<OptionLog> Stats(List<UpgradeStaticData> stats)
        {
            var options = new List<OptionLog>();
            foreach (UpgradeStaticData stat in stats)
                options.Add(Option(stat.name, 0, true, false));
            return options;
        }

        public static string RarityId(PerkRarity rarity) => rarity.ToString().ToLowerInvariant();

        public static List<OptionLog> Shop(List<ShopItemStaticData> items, int gold, Func<ShopItemStaticData, bool> isUseful)
        {
            var options = new List<OptionLog>();
            foreach (ShopItemStaticData item in items)
                options.Add(Option(ShopId(item), item.itemPrice, gold >= item.itemPrice && isUseful(item), false));
            return options;
        }

        public static List<OptionLog> Campfire() => new List<OptionLog>
        {
            Option("Rest", 0, true, false),
            Option("Upgrade", 0, true, RunRisk.CampfireUpgrade),
        };

        public static List<OptionLog> Chest(string reward) => new List<OptionLog> { Option(reward, 0, true, false) };

        /// <summary>The relics, then skipping them when it is allowed.</summary>
        public static List<OptionLog> Relics(List<RelicStaticData> relics, bool canSkip)
        {
            List<OptionLog> options = relics.ConvertAll(relic => Option(relic.id.ToString(), 0, true, false));
            if (canSkip)
                options.Add(Option("Skip", 0, true, false));
            return options;
        }

        /// <summary>The options of the event, then leaving.</summary>
        public static List<OptionLog> Event(EventVisit visit, IEventService events)
        {
            var options = new List<OptionLog>();
            foreach (EventOption option in visit.Event.options)
            {
                bool available = events.WhyBlocked(visit, option) == null;
                string deal = visit.Deal != null && visit.Event.OffersDeal ? $" ({visit.Deal.id})" : "";
                options.Add(Option($"{visit.Event.id}: {option.label}{deal}", events.GoldPrice(visit, option), available,
                    RunRisk.IsRisky(option, available)));
            }

            options.Add(Option($"{visit.Event.id}: {visit.Event.leaveLabel}", 0, true, false));
            return options;
        }

        public static int IndexOf(IReadOnlyList<MapNode> nodes, MapNode node)
        {
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i] == node)
                    return i;
            }

            return -1;
        }

        // Transformations are built at runtime and have no asset name.
        private static string ShopId(ShopItemStaticData item) =>
            string.IsNullOrEmpty(item.name) ? item.itemName : item.name;

        private static OptionLog Option(string id, int price, bool available, bool risky) =>
            new OptionLog { id = id, price = price, available = available, risky = risky };
    }
}
