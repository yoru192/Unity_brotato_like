namespace CodeBase.StaticData
{
    /// <summary>
    /// What finishes a wave (see <c>Logic.Waves.IWaveObjective</c>).
    /// Serialized as int in the Wave_* assets: add new values only at the end.
    /// </summary>
    public enum WaveObjectiveKind
    {
        /// <summary>Kill a number of enemies; more keep coming meanwhile.</summary>
        KillCount = 0,
    }
}
