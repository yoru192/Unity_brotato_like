namespace CodeBase.StaticData.Deal
{
    /// <summary>Deals of the Demon Contract event. Serialized as int: add new values at the END only.</summary>
    public enum DealId
    {
        None = 0,

        /// <summary>Much more damage, much less max health.</summary>
        GlassKing = 1,

        /// <summary>Every hit deals a random share of its damage.</summary>
        Gambler = 2,

        /// <summary>More gold from enemies, but they hit harder.</summary>
        Greed = 3,
    }
}
