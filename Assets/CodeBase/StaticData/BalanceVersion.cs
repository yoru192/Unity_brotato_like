namespace CodeBase.StaticData
{
    /// <summary>
    /// Name of the balance the game is played on, written into every run log. Change it in the same commit as the
    /// balance: only runs with the same name (and the same BalanceFingerprint) are compared.
    /// </summary>
    public static class BalanceVersion
    {
        public const string Label = "v0.1 старі числа, вбивства без подвійного рахунку";
    }
}
