using CodeBase.Enemy;
using CodeBase.UI.Elements;
using UnityEngine;

namespace Duskward
{
    /// <summary>
    /// Keeps the enemy's HP bar right above the head of its Duskward puppet. The prefabs place the bar for the old
    /// art, which has other heights: it floated over short puppets and hid behind tall ones.
    /// </summary>
    public sealed class HealthBarAnchor : MonoBehaviour
    {
        private const float Margin = 0.35f;

        private Transform _canvas;
        private EnemyGFX _gfx;
        private float _feet, _height, _multiplier;

        /// <param name="puppet">The puppet in its rest pose, somewhere under <paramref name="gfx"/>.</param>
        /// <param name="spriteScale">The scale EnemyGFX gives the sprite (the prefab may still have another one).</param>
        public void Attach(EnemyGFX gfx, Transform puppet, float spriteScale)
        {
            var bar = GetComponentInChildren<HpBar>(true);
            if (!bar) return;

            _canvas = bar.GetComponentInParent<Canvas>(true).transform;
            _gfx = gfx;
            _feet = transform.InverseTransformPoint(gfx.transform.position).y;
            _height = Top(gfx.transform, puppet) * Mathf.Abs(spriteScale);
            Place();
        }

        // Champions change the multiplier after spawn and lose it on despawn.
        private void LateUpdate()
        {
            if (_canvas && !Mathf.Approximately(_multiplier, _gfx.ScaleMultiplier))
                Place();
        }

        private void Place()
        {
            _multiplier = _gfx.ScaleMultiplier;
            Vector3 position = _canvas.localPosition;
            position.y = _feet + _height * _multiplier + Margin;
            _canvas.localPosition = position;
        }

        /// <summary>Highest sprite corner of <paramref name="puppet"/> in the local space of <paramref name="space"/>.</summary>
        public static float Top(Transform space, Transform puppet)
        {
            float top = 0f;
            foreach (SpriteRenderer part in puppet.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!part.sprite) continue;
                Bounds bounds = part.sprite.bounds;
                for (int i = 0; i < 4; i++)
                {
                    var corner = new Vector3(i < 2 ? bounds.min.x : bounds.max.x, i % 2 == 0 ? bounds.min.y : bounds.max.y);
                    top = Mathf.Max(top, space.InverseTransformPoint(part.transform.TransformPoint(corner)).y);
                }
            }
            return top;
        }
    }
}
