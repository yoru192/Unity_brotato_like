using UnityEngine;

namespace CodeBase.Logic.Waves
{
    /// <summary>The wave ends after <see cref="Target"/> enemies die (any enemy of this fight counts, Splitlings too).</summary>
    public class KillCountObjective : IWaveObjective
    {
        public int Progress { get; private set; }
        public int Target { get; }
        public bool IsComplete => Progress >= Target;
        public string ProgressText => $"{Mathf.Min(Progress, Target)}/{Target}";

        public KillCountObjective(int target)
        {
            Target = Mathf.Max(1, target);
        }

        public void OnEnemyKilled() => Progress++;

        public void Tick(float deltaTime)
        {
        }

        /// <summary>Kills needed in <paramref name="wave"/> (1-based), scaled by the map row multiplier.</summary>
        public static int TargetFor(int wave, int firstWaveKills, int killsPerWave, float multiplier) =>
            Mathf.Max(1, Mathf.RoundToInt((firstWaveKills + killsPerWave * Mathf.Max(0, wave - 1)) * multiplier));
    }
}
