using UnityEngine;

namespace CodeBase.Logic.Arena
{
    public static class ArenaShapeExtensions
    {
        /// <summary>True if <paramref name="position"/> is at least <paramref name="inset"/> inside the playable area.</summary>
        public static bool Contains(this ArenaShape shape, Rect bounds, Vector2 position, float inset)
        {
            if (shape == ArenaShape.Rectangle)
                return position.x >= bounds.xMin + inset && position.x <= bounds.xMax - inset
                    && position.y >= bounds.yMin + inset && position.y <= bounds.yMax - inset;

            float a = bounds.width * 0.5f - inset;
            float b = bounds.height * 0.5f - inset;
            if (a <= 0f || b <= 0f)
                return false;
            Vector2 d = position - bounds.center;
            return (d.x * d.x) / (a * a) + (d.y * d.y) / (b * b) <= 1f;
        }

        /// <summary>The closest point that is at least <paramref name="inset"/> inside the playable area
        /// (for the ellipse: pulled straight towards the centre, which is close enough for spawning).</summary>
        public static Vector2 Clamp(this ArenaShape shape, Rect bounds, Vector2 position, float inset)
        {
            if (shape == ArenaShape.Rectangle)
                return new Vector2(
                    Mathf.Clamp(position.x, bounds.xMin + inset, bounds.xMax - inset),
                    Mathf.Clamp(position.y, bounds.yMin + inset, bounds.yMax - inset));

            float a = Mathf.Max(0.01f, bounds.width * 0.5f - inset);
            float b = Mathf.Max(0.01f, bounds.height * 0.5f - inset);
            Vector2 d = position - bounds.center;
            float k = Mathf.Sqrt((d.x * d.x) / (a * a) + (d.y * d.y) / (b * b));
            return k <= 1f ? position : bounds.center + d / k;
        }
    }
}
