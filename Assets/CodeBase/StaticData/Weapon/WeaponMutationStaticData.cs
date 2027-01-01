using System;
using System.Collections.Generic;
using UnityEngine;

namespace CodeBase.StaticData.Weapon
{
    /// <summary>A weapon transformation (Resources/StaticData/WeaponMutations). Comes from the shop or an elite.</summary>
    [CreateAssetMenu(fileName = "WeaponMutation", menuName = "StaticData/Weapon Mutation")]
    public class WeaponMutationStaticData : ScriptableObject
    {
        public WeaponMutationId id;
        public WeaponTypeId weaponTypeId;
        public string displayName;
        public Sprite icon;

        [Tooltip("Pooled prefab the transformation spawns (the Fire Dragon's wave, the falling arrows). Empty if it needs none.")]
        public GameObject effectPrefab;

        [Tooltip("Element 0 = the transformation, element 1 = its awakening.")]
        public List<WeaponMutationLevel> levels = new List<WeaponMutationLevel>();

        public int MaxLevel => levels.Count;

        /// <summary>Name of the step on a card: the transformation itself or its awakening.</summary>
        public string TitleFor(int level) => level > 1 ? $"{displayName}: Awakening" : displayName;

        /// <param name="level">1-based.</param>
        public WeaponMutationLevel ForLevel(int level) => levels[Mathf.Clamp(level, 1, levels.Count) - 1];
    }

    [Serializable]
    public class WeaponMutationLevel
    {
        [Min(0)] public int price = 60;
        [TextArea] public string description;

        [Tooltip("The trade-off: multiplier on the weapon's own hit.")]
        [Range(0.1f, 2f)] public float directDamageFactor = 1f;
        [Tooltip("The trade-off: multiplier on the weapon's cooldown (above 1 = slower).")]
        [Range(0.2f, 4f)] public float cooldownFactor = 1f;

        [Header("Only Fire Dragon")]
        [Tooltip("Every Nth swing sends a wave.")]
        [Min(1)] public int swingsPerWave = 3;
        [Tooltip("Wave damage as a share of the sword's damage.")]
        [Min(0f)] public float waveDamageFactor = 1.5f;
        [Min(0f)] public float waveRange = 9f;
        [Min(0.1f)] public float waveSpeed = 14f;
        [Min(0.1f)] public float waveWidth = 3f;
        [Tooltip("How long the burning trail stays after the wave. 0 = no trail.")]
        [Min(0f)] public float trailDuration;
        [Tooltip("Trail damage per second as a share of the sword's damage.")]
        [Min(0f)] public float trailDamageFactor;

        [Header("Only Ricochet")]
        [Min(0)] public int bounces = 1;
        [Min(0f)] public float bounceRadius = 7f;
        [Tooltip("Damage multiplier of every bounce, applied again each time (above 1 = grows).")]
        [Min(0f)] public float bounceDamageFactor = 0.7f;

        [Header("Only Whirlwind")]
        [Tooltip("Radius of the full circle as a share of the sword's radius. The circle is centred on the hero, the usual sector is 1.1 units in front.")]
        [Min(0.1f)] public float radiusFactor = 1.55f;
        [Tooltip("How long the storm keeps spinning around the hero after a swing. 0 = no storm.")]
        [Min(0f)] public float stormDuration;
        [Min(0.05f)] public float stormTickInterval = 0.3f;
        [Tooltip("Damage of one storm tick as a share of the sword's damage.")]
        [Min(0f)] public float stormDamageFactor = 0.4f;

        [Header("Only Arrow Rain")]
        [Min(0.1f)] public float rainRadius = 2.2f;
        [Tooltip("From the shot until the first arrows land.")]
        [Min(0f)] public float rainDelay = 0.45f;
        [Tooltip("The densest group is looked for within this distance; farther away the nearest enemy is the target.")]
        [Min(0f)] public float rainRange = 12f;
        [Tooltip("How far the rain can land from the aimed point at the bow's full miss chance.")]
        [Min(0f)] public float rainScatter = 2.5f;
        [Min(1)] public int rainWaves = 1;
        [Min(0.05f)] public float rainWaveInterval = 0.35f;

        /// <param name="cut">Part of the trade-off that goes away: 0.5 = half of it.</param>
        public WeaponMutationLevel WithSmallerPenalty(float cut)
        {
            var copy = (WeaponMutationLevel)MemberwiseClone();
            if (directDamageFactor < 1f)
                copy.directDamageFactor = Mathf.Lerp(directDamageFactor, 1f, cut);
            if (cooldownFactor > 1f)
                copy.cooldownFactor = Mathf.Lerp(cooldownFactor, 1f, cut);
            return copy;
        }
    }
}
