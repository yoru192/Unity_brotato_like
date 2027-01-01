using System.Collections.Generic;
using CodeBase.Infrastructure.Map;
using CodeBase.StaticData.Event;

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

        /// <summary>In an event: a deal, a gamble or paying with health, when the hero can pay.</summary>
        public static bool IsRisky(EventOption option, bool available) =>
            available && (option.IsGamble || option.effects.Exists(effect =>
                effect.kind == EventEffectKind.Deal || effect.kind == EventEffectKind.Health && effect.value < 0f));

        /// <summary>At the campfire: an upgrade instead of the heal.</summary>
        public const bool CampfireUpgrade = true;
    }
}
