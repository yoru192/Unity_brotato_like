using UnityEngine;

namespace CodeBase.Logic.Arena
{
    /// <summary>One obstacle chosen by ArenaDressingGenerator: which entry, where, and whether it is mirrored.</summary>
    public readonly struct ObstaclePlacement
    {
        public readonly int EntryIndex;
        public readonly Vector2 Position;
        public readonly float Radius;
        public readonly bool FlipX;

        public ObstaclePlacement(int entryIndex, Vector2 position, float radius, bool flipX)
        {
            EntryIndex = entryIndex;
            Position = position;
            Radius = radius;
            FlipX = flipX;
        }
    }
}
