using UnityEngine;

namespace Duskward
{
    /// <summary>
    /// A solid prop of the forest arena (Props/Forest_*.prefab). Edit the sprite, glows and colliders in the
    /// prefab: any 2D colliders on the Walls layer work, and ForestScenery spaces the props by their size.
    /// </summary>
    public sealed class ForestProp : MonoBehaviour
    {
        [Tooltip("The sprite that fades when a character stands behind it.")]
        [SerializeField] private SpriteRenderer _view;

        [Tooltip("Glows that flicker (may be empty).")]
        [SerializeField] private SpriteRenderer[] _lights;

        public SpriteRenderer View => _view;
        public SpriteRenderer[] Lights => _lights;

        /// <summary>How far the solid colliders reach from the prop's origin. Only for instances: a prefab asset
        /// has no collider bounds.</summary>
        public float FootprintRadius()
        {
            float radius = 0f;
            foreach (Collider2D solid in GetComponentsInChildren<Collider2D>())
            {
                if (solid.isTrigger)
                    continue;
                Bounds bounds = solid.bounds;
                Vector2 offset = bounds.center - transform.position;
                radius = Mathf.Max(radius, offset.magnitude + Mathf.Max(bounds.extents.x, bounds.extents.y));
            }
            return radius;
        }
    }
}
