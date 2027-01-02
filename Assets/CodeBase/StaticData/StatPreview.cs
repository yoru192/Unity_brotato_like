namespace CodeBase.StaticData
{
    /// <summary>A stat offered on level-up: what the hero has now and what one more pick gives.</summary>
    public readonly struct StatPreview
    {
        public readonly UpgradeStaticData Stat;
        public readonly float Now;
        public readonly float After;

        /// <summary>Times it was already chosen in this run.</summary>
        public readonly int Picks;

        public StatPreview(UpgradeStaticData stat, float now, float after, int picks)
        {
            Stat = stat;
            Now = now;
            After = after;
            Picks = picks;
        }
    }
}
