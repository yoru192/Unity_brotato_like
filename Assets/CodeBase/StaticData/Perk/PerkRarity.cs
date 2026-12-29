namespace CodeBase.StaticData.Perk
{
    /// <summary>How strong a perk card is; what the perk does stays the same. Serialized as int: keep the order.</summary>
    public enum PerkRarity
    {
        Common = 0,
        Rare = 1,
        Epic = 2,
    }

    /// <summary>Where a perk card comes from: every source has its own chances. Serialized as int: keep the order.</summary>
    public enum PerkSource
    {
        LevelUp = 0,
        Campfire = 1,
        EliteChest = 2,
    }
}
