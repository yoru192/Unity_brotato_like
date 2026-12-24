using UnityEngine;

namespace CodeBase.UI.Elements
{
    /// <summary>Rotates a UI element at a constant speed (loading spinner).</summary>
    public class UISpin : MonoBehaviour
    {
        [Tooltip("Degrees per second, clockwise.")]
        [SerializeField] private float speed = 120f;

        private void Update() =>
            transform.Rotate(0f, 0f, -speed * Time.unscaledDeltaTime);
    }
}
