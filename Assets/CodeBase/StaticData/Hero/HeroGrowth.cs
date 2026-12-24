using System;
using UnityEngine;

namespace CodeBase.StaticData.Hero
{
    /// <summary>What a hero gets for every level of the run, on top of the chosen upgrade card.</summary>
    [Serializable]
    public class HeroGrowth
    {
        public HeroGrowthStat stat;

        [Tooltip("Name shown to the player.")]
        public string displayName;

        public Sprite icon;

        [Tooltip("Percent added per level. Level 1 gives nothing yet.")]
        [Min(0f)] public float perLevel;

        [Tooltip("Percent the stat never exceeds.")]
        [Range(0f, 100f)] public float max = 100f;

        public bool Exists => stat != HeroGrowthStat.None;

        /// <summary>The stat's value (percent) at a hero level.</summary>
        public float ValueAt(int level) =>
            Exists ? Mathf.Min(perLevel * Mathf.Max(0, level - 1), max) : 0f;
    }
}
