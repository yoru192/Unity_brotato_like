using CodeBase.StaticData.Perk;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI.Elements
{
    /// <summary>
    /// How a perk's rarity looks on a card: the word, the number of diamonds and the frame, not the color alone.
    /// Common is the plain grey frame, Rare the same one in blue, Epic the purple one with corners.
    /// </summary>
    public static class RarityLook
    {
        private const float DiamondSize = 10f;
        private const float DiamondStep = 17f;

        // Multiplied with the grey art of the frame.
        private static readonly Color RareFrame = new Color(0.45f, 0.68f, 1f, 1f);

        public static Color ColorOf(PerkRarity rarity)
        {
            switch (rarity)
            {
                case PerkRarity.Epic: return new Color(0.84f, 0.66f, 1f, 1f);
                case PerkRarity.Rare: return new Color(0.53f, 0.77f, 1f, 1f);
                default: return new Color(0.78f, 0.77f, 0.81f, 1f);
            }
        }

        /// <summary>Picks the frame of a card and writes the rarity where the prefab has its PERK tag.</summary>
        /// <param name="plainFrame">Grey frame of the prefab.</param>
        /// <param name="richFrame">Purple frame with corners and the PERK tag.</param>
        public static void Apply(PerkRarity rarity, GameObject plainFrame, GameObject richFrame)
        {
            bool isEpic = rarity == PerkRarity.Epic;
            richFrame.SetActive(isEpic);
            plainFrame.SetActive(!isEpic);
            foreach (Image image in plainFrame.GetComponentsInChildren<Image>(true))
                image.color = rarity == PerkRarity.Rare ? RareFrame : Color.white;

            TMP_Text perkTag = richFrame.GetComponentInChildren<TMP_Text>(true);
            if (perkTag != null)
                perkTag.gameObject.SetActive(false);

            CreateTag(rarity, isEpic ? richFrame.transform : plainFrame.transform, perkTag);
        }

        private static void CreateTag(PerkRarity rarity, Transform frame, TMP_Text sample)
        {
            var top = new Vector2(0.5f, 1f);
            Color color = ColorOf(rarity);
            int count = (int)rarity + 1;
            float wordWidth = rarity == PerkRarity.Common ? 106f : 66f;
            float diamondsWidth = count * DiamondStep;
            float left = -(diamondsWidth + wordWidth) * 0.5f;

            UiParts.Diamonds(frame, top, new Vector2(left + diamondsWidth * 0.5f, -33f), count, count, DiamondSize,
                DiamondStep, color, color);
            UiParts.Text(UiParts.Rect("RarityTag", frame, top,
                    new Vector2(left + diamondsWidth + 6f + wordWidth * 0.5f, -16f), new Vector2(wordWidth, 34f)),
                sample, rarity.ToString().ToUpperInvariant(), 22f, color, TextAlignmentOptions.Left);
        }
    }
}
