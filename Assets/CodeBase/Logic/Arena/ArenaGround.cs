using System.Collections.Generic;
using UnityEngine;

namespace CodeBase.Logic.Arena
{
    /// <summary>
    /// Stretches the arena ground layers over the bounds at load time. Each layer is a SpriteRenderer in
    /// Tiled draw mode repeating a seamless texture (e.g. small grass detail + large semi-transparent
    /// dirt patches with a different period, so the repetition is hard to see). A biome can tint the layers.
    /// </summary>
    public class ArenaGround : MonoBehaviour
    {
        [Tooltip("Sprite renderers with seamless sprites (Full Rect mesh, wrap mode Repeat), bottom to top.")]
        [SerializeField] private SpriteRenderer[] layers;
        [Tooltip("Extra units around the arena bounds, so the screen edge never shows empty space.")]
        [SerializeField] private float margin = 2f;

        /// <param name="tints">Multiplied into each layer's colour, bottom to top (white = unchanged, the layer's alpha is kept
        /// unless the tint lowers it); null or missing entries keep the prefab colour. Call once per arena instance.</param>
        public void Fill(Rect bounds, IReadOnlyList<Color> tints = null)
        {
            if (layers == null || layers.Length == 0)
            {
                Debug.LogError("ArenaGround: no ground layers set");
                return;
            }

            for (int i = 0; i < layers.Length; i++)
            {
                SpriteRenderer layer = layers[i];
                if (layer == null)
                    continue;
                layer.drawMode = SpriteDrawMode.Tiled;
                layer.transform.position = new Vector3(bounds.center.x, bounds.center.y, 0f);
                layer.size = bounds.size + Vector2.one * (margin * 2f);
                if (tints != null && i < tints.Count)
                    layer.color *= tints[i];
            }
        }
    }
}
