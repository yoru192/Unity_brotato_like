using System.Globalization;
using CodeBase.Data;
using CodeBase.Logic;
using CodeBase.Logic.Waves;
using CodeBase.StaticData;
using CodeBase.StaticData.Enemy;
using UnityEngine;

namespace CodeBase.Infrastructure.Services.MetaProgress
{
    /// <summary>How the run's fights went, ready to show on the Win / Game Over screens.</summary>
    public readonly struct RunReport
    {
        public readonly int Kills;
        public readonly float FightSeconds;

        /// <summary>The wave the hero died in ("2 / 3"), or "Boss".</summary>
        public readonly string Wave;

        /// <summary>Progress of that wave ("15 / 30 kills"); empty in a boss fight.</summary>
        public readonly string WaveProgress;

        /// <summary>Name of the enemy that dealt the last hit; empty if unknown.</summary>
        public readonly string Killer;

        public string Time => FormatTime(FightSeconds);

        public RunReport(int kills, float fightSeconds, string wave, string waveProgress, string killer)
        {
            Kills = kills;
            FightSeconds = fightSeconds;
            Wave = wave;
            WaveProgress = waveProgress;
            Killer = killer;
        }

        /// <param name="waves">The fight the run ended in; may be null.</param>
        public static RunReport Create(RunStats stats, WaveController waves, IStaticDataService staticData)
        {
            string wave = "-";
            string progress = string.Empty;
            if (waves != null)
            {
                IWaveObjective objective = waves.Objective;
                wave = waves.IsBossFight ? "Boss" : $"{Mathf.Max(1, waves.currentWave)} / {waves.MaxWaves}";
                if (objective != null)
                    progress = $"{objective.Progress} / {objective.Target} kills";
            }

            return new RunReport(stats.kills, stats.fightSeconds, wave, progress, KillerName(stats, staticData));
        }

        public static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", total / 60, total % 60);
        }

        private static string KillerName(RunStats stats, IStaticDataService staticData)
        {
            if (!stats.hasAttacker) return string.Empty;

            EnemyStaticData enemy = staticData.ForEnemy(stats.lastAttacker);
            return enemy != null && !string.IsNullOrEmpty(enemy.displayName) ? enemy.displayName : string.Empty;
        }
    }
}
