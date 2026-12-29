namespace CodeBase.StaticData.Hero
{
    /// <summary>A stat a hero improves with every level. Serialized as int: add new values at the END.</summary>
    public enum HeroGrowthStat
    {
        None = 0,

        /// <summary>Arrows miss less often: the miss chance is cut by this percent.</summary>
        Accuracy = 1,

        /// <summary>The hero takes this percent less damage.</summary>
        Armor = 2,

        /// <summary>Added to the damage of every weapon.</summary>
        Damage = 3,
    }
}
