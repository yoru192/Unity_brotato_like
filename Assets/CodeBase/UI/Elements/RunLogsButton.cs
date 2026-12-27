using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI.Elements
{
    /// <summary>
    /// The "Run logs" button with a line under it, built from code in the bottom left corner of the menu: the testers
    /// get it without changing the menu scene.
    /// </summary>
    public static class RunLogsButton
    {
        private const string Label = "Run logs";
        private const string Note = "Runs are saved on this computer. Nothing is sent.";

        private static readonly Color BackColor = new Color(0.16f, 0.1f, 0.2f, 0.85f);
        private static readonly Color TextColor = new Color(0.93f, 0.89f, 0.8f, 1f);

        /// <param name="screen">A full-screen rect of the menu canvas.</param>
        /// <param name="sample">A text of the menu to take the font from; may be null.</param>
        public static Button Create(Transform screen, TextMeshProUGUI sample)
        {
            RectTransform rect = CreateRect("Button_RunLogs", screen, new Vector2(40f, 76f), new Vector2(200f, 56f));
            Image back = rect.gameObject.AddComponent<Image>();
            back.color = BackColor;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = back;

            RectTransform label = CreateRect("Label", rect, Vector2.zero, rect.sizeDelta);
            AddText(label, sample, Label, 28f, TextAlignmentOptions.Center);

            RectTransform note = CreateRect("Text_RunLogs", screen, new Vector2(40f, 32f), new Vector2(900f, 36f));
            AddText(note, sample, Note, 22f, TextAlignmentOptions.Left);
            return button;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static void AddText(RectTransform rect, TextMeshProUGUI sample, string content, float size,
            TextAlignmentOptions alignment)
        {
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (sample != null)
                text.font = sample.font;
            text.text = content;
            text.fontSize = size;
            text.color = TextColor;
            text.alignment = alignment;
            text.raycastTarget = false;
        }
    }
}
