using UnityEngine;

namespace CodeBase.Logic
{
    /// <summary>
    /// A timed slow. Slows do not stack: the strongest active one wins, and a new one extends the time left.
    /// Plain class so it can be tested without a scene.
    /// </summary>
    public class SlowEffect
    {
        private float _fraction;
        private float _timeLeft;

        public bool IsActive => _timeLeft > 0f;

        /// <summary>Speed multiplier: 1 when not slowed, 1 - fraction while slowed.</summary>
        public float Multiplier => IsActive ? 1f - _fraction : 1f;

        public void Apply(float fraction, float duration)
        {
            if (duration <= 0f || fraction <= 0f) return;

            fraction = Mathf.Clamp01(fraction);
            _fraction = IsActive ? Mathf.Max(_fraction, fraction) : fraction;
            _timeLeft = Mathf.Max(_timeLeft, duration);
        }

        /// <summary>Advances the timer. Returns true on the tick the slow runs out.</summary>
        public bool Tick(float deltaTime)
        {
            if (!IsActive) return false;

            _timeLeft -= deltaTime;
            if (_timeLeft > 0f) return false;

            Clear();
            return true;
        }

        public void Clear()
        {
            _timeLeft = 0f;
            _fraction = 0f;
        }
    }
}
