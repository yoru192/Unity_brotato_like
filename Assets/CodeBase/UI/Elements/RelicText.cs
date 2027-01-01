using CodeBase.StaticData.Relic;

namespace CodeBase.UI.Elements
{
    public static class RelicText
    {
        /// <summary>"Rare relic" in the colour of the rarity (rich text).</summary>
        public static string Rarity(RelicRarity rarity) => $"<color={Color(rarity)}>{rarity} relic</color>";

        private static string Color(RelicRarity rarity)
        {
            switch (rarity)
            {
                case RelicRarity.Uncommon: return "#7FC4F2";
                case RelicRarity.Rare: return "#FBB037";
                case RelicRarity.Shop: return "#8FD694";
                case RelicRarity.Event: return "#C79BF2";
                case RelicRarity.Ancient: return "#F2856B";
                default: return "#B9AFC9";
            }
        }
    }
}
