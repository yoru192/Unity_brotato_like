using System;
using System.Globalization;
using CodeBase.StaticData;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI.Elements
{
    /// <summary>
    /// One stat of the second step of a level-up: icon, name, "now > after" and how many times it was already taken.
    /// Built from code in the look of the cards.
    /// </summary>
    public static class StatButton
    {
        public static readonly Vector2 Size = new Vector2(360f, 116f);

        private static readonly Color DigitColor = new Color(0.88f, 0.85f, 0.92f, 0.55f);
        private static readonly Color EmptyColor = new Color(0f, 0f, 0f, 0.55f);

        /// <param name="look">The card prefab: its back, frame and font are used.</param>
        /// <param name="number">1-based, the key that chooses this stat.</param>
        public static Button Create(Transform parent, Vector2 position, StatPreview preview, int number, UpgradeButton look,
            Action onClick)
        {
            RectTransform rect = UiParts.Rect("Stat_" + preview.Stat.upgradeName, parent, new Vector2(0.5f, 0.5f), position, Size);
            Image back = AddImage(rect, look.BackImage, look.BackImage.color, true);

            RectTransform frame = UiParts.Rect("Frame", rect, new Vector2(0.5f, 0.5f), Vector2.zero, Size);
            Image frameImage = AddImage(frame, look.FrameImage, Color.white, false);

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = frameImage;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.normalColor = new Color(0.72f, 0.7f, 0.78f, 1f);
            colors.highlightedColor = UiParts.Gold;
            colors.pressedColor = new Color(0.6f, 0.52f, 0.34f, 1f);
            colors.selectedColor = colors.normalColor;
            button.colors = colors;
            button.onClick.AddListener(() => onClick());
            back.raycastTarget = true;

            var middleLeft = new Vector2(0f, 0.5f);
            Image icon = UiParts.Rect("Icon", rect, middleLeft, new Vector2(22f, 0f), new Vector2(76f, 76f))
                .gameObject.AddComponent<Image>();
            icon.sprite = preview.Stat.icon;
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            var topLeft = new Vector2(0f, 1f);
            UiParts.Text(UiParts.Rect("Name", rect, topLeft, new Vector2(112f, -14f), new Vector2(210f, 36f)),
                look.NameText, preview.Stat.upgradeName, 26f, UiParts.Pale, TextAlignmentOptions.Left);
            UiParts.Text(UiParts.Rect("Value", rect, topLeft, new Vector2(112f, -52f), new Vector2(172f, 44f)),
                look.NameText, ValueText(preview), 28f, UiParts.Gold, TextAlignmentOptions.Left);
            UiParts.Text(UiParts.Rect("Key", rect, new Vector2(1f, 1f), new Vector2(-18f, -12f), new Vector2(30f, 28f)),
                look.NameText, number.ToString(), 20f, DigitColor, TextAlignmentOptions.Right);

            if (preview.Stat.maxPicks > 0)
                UiParts.Diamonds(rect, new Vector2(1f, 0f), new Vector2(-46f, 40f), preview.Stat.maxPicks, preview.Picks, 11f, 21f,
                    UiParts.Gold, EmptyColor);
            return button;
        }

        /// <summary>"5 > 6". The fonts of the game have no arrow sign.</summary>
        public static string ValueText(StatPreview preview)
        {
            string unit = Unit(preview.Stat.modifierType);
            return $"{Number(preview.Now)} > {Number(preview.After)}{unit}";
        }

        private static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        private static string Unit(StatModifierType stat)
        {
            switch (stat)
            {
                case StatModifierType.Cooldown: return " s";
                case StatModifierType.HpRegen: return " / min";
                case StatModifierType.RegenRateStamina: return " / s";
                default: return string.Empty;
            }
        }

        private static Image AddImage(RectTransform rect, Image look, Color color, bool raycastTarget)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = look.sprite;
            image.type = look.type;
            image.pixelsPerUnitMultiplier = look.pixelsPerUnitMultiplier;
            image.color = color;
            image.raycastTarget = raycastTarget;
            return image;
        }
    }
}
