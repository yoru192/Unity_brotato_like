using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI.Elements
{
    /// <summary>Small pieces of interface built from code, for screens that get new parts without a change of the prefab.</summary>
    public static class UiParts
    {
        public static readonly Color Gold = new Color(0.965f, 0.882f, 0.612f, 1f);
        public static readonly Color Pale = new Color(0.88f, 0.85f, 0.92f, 1f);

        /// <param name="anchor">Point of the parent, also the pivot of the new rect.</param>
        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        /// <param name="sample">A text of the screen to take the font from; may be null.</param>
        public static TextMeshProUGUI Text(RectTransform rect, TMP_Text sample, string content, float size, Color color,
            TextAlignmentOptions alignment)
        {
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (sample != null)
                text.font = sample.font;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        /// <summary>
        /// A row of diamonds around the middle of <paramref name="parent"/>, the first <paramref name="filled"/> of them
        /// bright. Drawn, because the fonts of the game have no such sign.
        /// </summary>
        public static void Diamonds(Transform parent, Vector2 anchor, Vector2 position, int count, int filled, float size,
            float step, Color bright, Color dark)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 offset = new Vector2((i - (count - 1) * 0.5f) * step, 0f);
                RectTransform rect = Rect("Diamond", parent, anchor, position + offset, new Vector2(size, size));
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.localRotation = Quaternion.Euler(0f, 0f, 45f);
                Image image = rect.gameObject.AddComponent<Image>();
                image.color = i < filled ? bright : dark;
                image.raycastTarget = false;
            }
        }
    }
}
