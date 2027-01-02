namespace CodeBase.Weapon
{
    /// <summary>
    /// Timing of the Vengeance perk: a hit charges one attack for a short time, and the next charge has to wait.
    /// Without the wait almost every attack in a crowd would be charged.
    /// </summary>
    public class VengeanceCharge
    {
        public const float ChargeSeconds = 2f;
        public const float CooldownSeconds = 8f;

        private float _chargedUntil = float.MinValue;
        private float _readyAt = float.MinValue;

        public bool IsCharged(float now) => now < _chargedUntil;

        /// <summary>The hero was hit. The wait counts from the hit that charged.</summary>
        public void OnHit(float now)
        {
            if (now < _readyAt) return;

            _chargedUntil = now + ChargeSeconds;
            _readyAt = now + CooldownSeconds;
        }

        /// <summary>An attack starts: true = it is the charged one, and the charge is spent.</summary>
        public bool TryConsume(float now)
        {
            if (!IsCharged(now)) return false;

            _chargedUntil = float.MinValue;
            return true;
        }
    }
}
