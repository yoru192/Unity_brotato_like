namespace CodeBase.Infrastructure.Map
{
    /// <summary>
    /// Tunable parameters for procedural map generation, sized like an act of Slay the Spire 2. Plain class (no Unity
    /// dependency) so the generator stays unit-testable; <see cref="StaticData.Map.MapStaticData"/> feeds it.
    /// The counts are for the whole map, not per route; nodes left over are regular fights.
    /// </summary>
    public class MapGenerationConfig
    {
        /// <summary>Rows with the boss row.</summary>
        public int Rows = 16;
        public int Columns = 7;

        /// <summary>How many start-to-boss paths are walked. More paths => denser branching.</summary>
        public int PathCount = 7;

        public int EliteCount = 5;
        public int ShopCount = 3;

        /// <summary>Campfires besides the guaranteed row before the boss.</summary>
        public int MinCampfires = 6;
        public int MaxCampfires = 7;

        /// <summary>"?" nodes: the middle of the range is the most likely.</summary>
        public int MinUnknown = 10;
        public int MaxUnknown = 14;

        /// <summary>Rows from the bottom that are always regular combat nodes.</summary>
        public int GuaranteedCombatRows = 1;

        /// <summary>First row (0-based) where elites and campfires may appear.</summary>
        public int FirstEliteAndCampfireRow = 5;

        /// <summary>The row of treasure nodes, counted from the last row before the boss (1 = that row); 0 = none.</summary>
        public int TreasureRowFromEnd = 7;

        /// <summary>When true, the row before the single boss is always campfires/rest sites.</summary>
        public bool ForceCampfireBeforeBoss = true;
    }
}
