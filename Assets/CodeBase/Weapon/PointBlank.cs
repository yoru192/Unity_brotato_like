namespace CodeBase.Weapon
{
    /// <summary>The Point Blank perk: arrows hit close enemies harder and distant ones weaker.</summary>
    public static class PointBlank
    {
        public const float CloseDistance = 4f;
        public const float FarDistance = 10f;
        public const float FarFactor = 0.7f;

        /// <param name="distance">From the bow to the target at the moment of the shot.</param>
        /// <param name="bonusPercent">Value of the perk; 0 = not taken.</param>
        public static float Factor(float distance, float bonusPercent)
        {
            if (bonusPercent <= 0f) return 1f;
            if (distance < CloseDistance) return 1f + bonusPercent / 100f;
            return distance > FarDistance ? FarFactor : 1f;
        }
    }
}
