using CodeBase.Data;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.RunLogging;
using CodeBase.StaticData.Hero;
using UnityEngine;

namespace CodeBase.Player
{
    /// <summary>
    /// The hero slowly restores HP all the time of a fight. It stands still together with the game time, saves nothing up
    /// at full health and never revives. Added by the factory.
    /// </summary>
    [RequireComponent(typeof(PlayerHealth))]
    public class HealthRegen : MonoBehaviour
    {
        private readonly RegenClock _clock = new RegenClock();
        private IPersistentProgressService _progress;
        private PlayerHealth _health;

        public void Construct(HeroStaticData hero, IPersistentProgressService progress)
        {
            _progress = progress;
            _health = GetComponent<PlayerHealth>();

            // A run that did not start on hero select, or a state saved before regeneration: like the other stats.
            State state = progress.Progress.playerState;
            if (state.hpRegenPerMinute <= 0f)
                state.hpRegenPerMinute = hero.hpRegenPerMinute;
        }

        private void Update()
        {
            if (_progress == null) return;

            if (_health.Current <= 0f || _health.Current >= _health.Max)
            {
                _clock.Reset();
                return;
            }

            float restored = _health.Heal(_clock.Advance(_progress.Progress.playerState.hpRegenPerMinute, Time.deltaTime));
            FightLog fight = restored > 0f ? RunLog.Current?.Fight : null;
            if (fight != null)
                fight.hpRegenerated += restored;
        }
    }
}
