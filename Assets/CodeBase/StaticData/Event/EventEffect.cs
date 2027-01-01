using System;

namespace CodeBase.StaticData.Event
{
    /// <summary>Serialized as int: add new values at the END only.</summary>
    public enum EventEffectKind
    {
        None = 0,

        /// <summary>value = gold; below 0 is a price.</summary>
        Gold = 1,

        /// <summary>value = percent of the max health; below 0 the hero pays with it.</summary>
        Health = 2,

        /// <summary>value = max health, a gain heals by the same amount.</summary>
        MaxHealth = 3,

        /// <summary>A random perk the hero can use; the value is ignored.</summary>
        RandomPerk = 4,

        /// <summary>The deal on offer for its own price; the value is ignored.</summary>
        Deal = 5,
    }

    [Serializable]
    public struct EventEffect
    {
        public EventEffectKind kind;
        public float value;
    }
}
