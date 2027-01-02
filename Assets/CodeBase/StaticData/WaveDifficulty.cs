namespace CodeBase.StaticData
{
    /// <summary>
    /// How hard a fight is; the chance of each on a map row is in <see cref="Map.MapLevelLibrary"/>.
    /// Serialized as int in the Wave_* assets: add new values only at the end.
    /// </summary>
    public enum WaveDifficulty
    {
        Easy = 0,
        Normal = 1,
        Hard = 2,
    }
}
