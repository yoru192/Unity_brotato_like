using CodeBase.StaticData.Relic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI.Elements
{
    /// <summary>Name, rarity and effect of a relic under its icon, or above it near the bottom of the screen.</summary>
    public class RelicTooltip : MonoBehaviour
    {
        private const float Gap = 8f;

        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI rarityText;
        [SerializeField] private TextMeshProUGUI descriptionText;

        private readonly Vector3[] _corners = new Vector3[4];

        public void Show(RelicStaticData relic, RectTransform target)
        {
            nameText.text = relic.displayName;
            rarityText.text = RelicText.Rarity(relic.rarity);
            descriptionText.text = relic.Description;
            gameObject.SetActive(true);

            var rect = (RectTransform)transform;
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            Place(rect, target);
        }

        public void Hide() => gameObject.SetActive(false);

        // The pivot is the top left corner. Everything is measured in the space of the root canvas.
        private void Place(RectTransform rect, RectTransform target)
        {
            var canvas = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
            target.GetWorldCorners(_corners);
            Vector2 bottomLeft = canvas.InverseTransformPoint(_corners[0]);
            Vector2 topLeft = canvas.InverseTransformPoint(_corners[1]);

            float x = Mathf.Min(bottomLeft.x, canvas.rect.xMax - rect.rect.width - Gap);
            float y = bottomLeft.y - Gap;
            if (y - rect.rect.height < canvas.rect.yMin)
                y = topLeft.y + Gap + rect.rect.height;

            rect.position = canvas.TransformPoint(new Vector3(x, y));
        }
    }
}
