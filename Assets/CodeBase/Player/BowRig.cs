using UnityEngine;

namespace CodeBase.Player
{
    /// <summary>The parts of a hero that <see cref="BowPose"/> moves. The bow shoots along its local +X.</summary>
    public struct BowRig
    {
        public Transform BowArm, BowForearm, BowHand, Bow;
        public Transform DrawArm, DrawForearm, DrawHand;
        /// <summary>String attachment points.</summary>
        public Transform UpperTip, LowerTip;
        /// <summary>Turned around when the target is behind the hero. Must not hold the hero's collider.</summary>
        public Transform Body;
        public Material LineMaterial;
        public Sprite Arrow;
        public int StringOrder, ArrowOrder;
        /// <summary>In world units.</summary>
        public float StringWidth;
        public Color StringColor;
        /// <summary>In the bow's local units.</summary>
        public float PullLength, ArrowLength;
    }
}
