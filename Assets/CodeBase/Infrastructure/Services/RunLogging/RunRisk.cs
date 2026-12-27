using System.Collections.Generic;
using CodeBase.Infrastructure.Map;
using CodeBase.StaticData;

namespace CodeBase.Infrastructure.Services.RunLogging
{
    /// <summary>
    /// The only list of what counts as an offer to risk. It answers the question behind every feature:
    /// "does it make me take a risk?"
    /// </summary>
    public static class RunRisk
    {
        /// <summary>An elite, when the player could go round it.</summary>
        public static bool IsRisky(MapNode node, IReadOnlyList<MapNode> available)
        {
            if (node.Type != NodeType.Elite) return false;

            foreach (MapNode other in available)
            {
                if (other.Type != NodeType.Elite)
                    return true;
            }

            return false;
        }

        /// <summary>A deal the player can pay for.</summary>
        public static bool IsRisky(ShopItemStaticData item, int gold) =>
            item.effect != null && item.effect.category == ShopItemCategory.Deal && gold >= item.itemPrice;

        /// <summary>At the campfire: an upgrade instead of the heal.</summary>
        public const bool CampfireUpgrade = true;
    }
}
