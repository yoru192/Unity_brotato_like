using UnityEngine;

namespace CodeBase.Logic.Arena
{
    /// <summary>One obstacle chosen by ArenaDressingGenerator: which entry, where, whether it is mirrored,
    /// and which formation it belongs to (-1 = loose scatter).</summary>
    public readonly struct ObstaclePlacement
    {
        public const int NoCluster = -1;

        public readonly int EntryIndex;
        public readonly Vector2 Position;
        public readonly float Radius;
        public readonly bool FlipX;
        public readonly int ClusterId;

        public ObstaclePlacement(int entryIndex, Vector2 position, float radius, bool flipX, int clusterId)
        {
            EntryIndex = entryIndex;
            Position = position;
            Radius = radius;
            FlipX = flipX;
            ClusterId = clusterId;
        }
    }
}
