namespace CodeBase.StaticData.Perk
{
    /// <summary>A perk card: which perk and how strong.</summary>
    public class PerkOffer
    {
        public readonly UpgradeStaticData Perk;
        public readonly PerkRarity Rarity;

        public PerkOffer(UpgradeStaticData perk, PerkRarity rarity)
        {
            Perk = perk;
            Rarity = rarity;
        }

        public float Value => Perk.ValueFor(Rarity);
        public string Description => Perk.DescriptionFor(Rarity);
    }
}
