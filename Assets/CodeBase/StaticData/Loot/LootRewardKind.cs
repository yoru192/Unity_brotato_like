namespace CodeBase.StaticData.Loot
{
    /// <summary>What one entry of a loot table gives. Add new kinds at the END: assets store the number.</summary>
    public enum LootRewardKind
    {
        /// <summary>Gold: <see cref="LootEntry.amount"/> coins.</summary>
        Gold = 0,

        /// <summary>Restores <see cref="LootEntry.amount"/> percent of max health. Skipped at full health.</summary>
        Heal = 1,

        /// <summary>One random level-up card (a stat or a perk), as if it was picked on level-up.</summary>
        Upgrade = 2,

        /// <summary>A weapon transformation, or the awakening of the one the hero has. Skipped when none is left.</summary>
        Mutation = 3,
    }
}
