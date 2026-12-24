using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace CodeBase.UI.Elements
{
    public class HpBar : MonoBehaviour
    {
        public Image imageCurrent;

        private Image[] _images;

        /// <summary>Hidden at full health and at zero: in a crowd only the wounded enemies show a bar.</summary>
        public void SetValue(float current, float max)
        {
            // The images, not the object: a prefab may switch the whole bar off (the boss has its own in the HUD).
            if (_images == null)
                _images = GetComponentsInChildren<Image>(true);
            bool visible = IsVisible(current, max);
            foreach (Image image in _images)
                image.enabled = visible;

            imageCurrent.fillAmount = current / max;
        }

        public static bool IsVisible(float current, float max) => current > 0f && current < max;
    }
}