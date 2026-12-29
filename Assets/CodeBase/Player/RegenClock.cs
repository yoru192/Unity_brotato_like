using UnityEngine;

namespace CodeBase.Player
{
    /// <summary>Turns a slow rate into whole HP, so that the bar does not tremble and every point is seen.</summary>
    public class RegenClock
    {
        // Many small steps add up to a hair less than a whole point.
        private const float Rounding = 0.0001f;

        private float _stored;

        /// <returns>Whole HP that have come up by now.</returns>
        public int Advance(float perMinute, float deltaTime)
        {
            _stored += perMinute / 60f * deltaTime;
            int whole = Mathf.FloorToInt(_stored + Rounding);
            _stored -= whole;
            return whole;
        }

        public void Reset() => _stored = 0f;
    }
}
