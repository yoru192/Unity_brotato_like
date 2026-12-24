namespace CodeBase.StaticData.Weapon
{
    /// <summary>Weapon transformations. Serialized as int: add new values at the END only.</summary>
    public enum WeaponMutationId
    {
        None = 0,

        /// <summary>Sword: every few swings send a wave of fire.</summary>
        FireDragon = 1,

        /// <summary>Bow: arrows bounce to other enemies.</summary>
        Ricochet = 2,

        /// <summary>Sword: every swing goes all the way round the hero.</summary>
        Whirlwind = 3,

        /// <summary>Bow: arrows fall from the sky on a group instead of flying at one enemy.</summary>
        ArrowRain = 4,
    }
}
