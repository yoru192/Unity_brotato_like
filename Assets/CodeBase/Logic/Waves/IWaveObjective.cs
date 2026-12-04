namespace CodeBase.Logic.Waves
{
    /// <summary>
    /// What the player must do to finish a wave. Enemies keep coming until it is done. Kill count is the only kind so
    /// far; new kinds (survive N seconds, kill the champion, …) implement this and are created in
    /// <see cref="WaveController"/> from <see cref="StaticData.WaveObjectiveKind"/>.
    /// </summary>
    public interface IWaveObjective
    {
        int Progress { get; }
        int Target { get; }
        bool IsComplete { get; }

        /// <summary>Short HUD text, e.g. "12/30".</summary>
        string ProgressText { get; }

        void OnEnemyKilled();
        void Tick(float deltaTime);
    }
}
