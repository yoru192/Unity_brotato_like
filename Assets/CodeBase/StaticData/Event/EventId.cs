namespace CodeBase.StaticData.Event
{
    /// <summary>Events behind "?" nodes. Serialized as int: add new values at the END only.</summary>
    public enum EventId
    {
        None = 0,
        WanderingTrader = 1,

        /// <summary>Offers one of the deals (Resources/StaticData/Deals).</summary>
        DemonContract = 2,
        WoundedKnight = 3,
        Wager = 4,
        AbandonedShrine = 5,
        MoonlitSpring = 6,
    }
}
