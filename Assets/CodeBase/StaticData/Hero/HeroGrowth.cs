using System;
using System.Globalization;
using UnityEngine;

namespace CodeBase.StaticData.Hero
{
    /// <summary>One stat that grows by itself with the hero's level, on top of what the player picks.</summary>
    [Serializable]
    public class HeroGrowth
    {
        public HeroGrowthStat stat;

        [Tooltip("Name shown to the player.")]
        public string displayName;

        public Sprite icon;

        [Tooltip("Added per step (see Every Levels). Level 1 gives nothing yet.")]
        [Min(0f)] public float perLevel;

        [Tooltip("The stat never exceeds this.")]
        [Range(0f, 100f)] public float max = 100f;

        [Tooltip("The stat grows once every this many levels: 1 = every level, 2 = levels 2, 4, 6...")]
        [Min(1)] public int everyLevels = 1;

        [Tooltip("Shown as a percent; otherwise as a plain number.")]
        public bool isPercent = true;

        public bool Exists => stat != HeroGrowthStat.None;

        /// <summary>The stat's value at a hero level.</summary>
        public float ValueAt(int level)
        {
            if (!Exists || level <= 1) return 0f;

            int every = Mathf.Max(1, everyLevels);
            int steps = (level + every - 2) / every;
            return Mathf.Min(perLevel * steps, max);
        }

        /// <summary>"4%" or "4".</summary>
        public string Format(float value) =>
            value.ToString("0.#", CultureInfo.InvariantCulture) + (isPercent ? "%" : string.Empty);
    }
}
