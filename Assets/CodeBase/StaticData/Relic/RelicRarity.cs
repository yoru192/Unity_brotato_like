namespace CodeBase.StaticData.Relic
{
    /// <summary>
    /// Common, Uncommon and Rare come up at random; the others only from their own source.
    /// Serialized as int: add new values at the END only.
    /// </summary>
    public enum RelicRarity
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,

        /// <summary>The one a hero starts the run with.</summary>
        Starter = 3,
        Shop = 4,
        Event = 5,
        Ancient = 6,
    }
}
