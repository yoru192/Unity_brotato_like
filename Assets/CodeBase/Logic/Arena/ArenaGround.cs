using UnityEngine;

namespace CodeBase.Logic.Arena
{
    /// <summary>
    /// Stretches the arena ground layers over the bounds at load time. Each layer is a SpriteRenderer in
    /// Tiled draw mode repeating a seamless texture (e.g. small grass detail + large semi-transparent
    /// dirt patches with a different period, so the repetition is hard to see).
    /// </summary>
    public class ArenaGround : MonoBehaviour
    {
        [Tooltip("Sprite renderers with seamless sprites (Full Rect mesh, wrap mode Repeat), bottom to top.")]
        [SerializeField] private SpriteRenderer[] layers;
        [Tooltip("Extra units around the arena bounds, so the screen edge never shows empty space.")]
        [SerializeField] private float margin = 2f;

        public void Fill(Rect bounds)
        {
            if (layers == null || layers.Length == 0)
            {
                Debug.LogError("ArenaGround: no ground layers set");
                return;
            }

            foreach (SpriteRenderer layer in layers)
            {
                if (layer == null)
                    continue;
                layer.drawMode = SpriteDrawMode.Tiled;
                layer.transform.position = new Vector3(bounds.center.x, bounds.center.y, 0f);
                layer.size = bounds.size + Vector2.one * (margin * 2f);
            }
        }
    }
}
