namespace CodeBase.StaticData.Enemy
{
    /// <summary>
    /// Bonus a champion's aura gives to the allies around it.
    /// Serialized as int in <see cref="ChampionStaticData"/>: add new values only at the end.
    /// </summary>
    public enum ChampionAuraKind
    {
        /// <summary>Allies move faster.</summary>
        Haste = 0,

        /// <summary>Allies take less damage.</summary>
        Armor = 1,

        /// <summary>Allies attack more often (cooldowns run faster).</summary>
        Fury = 2,
    }
}
