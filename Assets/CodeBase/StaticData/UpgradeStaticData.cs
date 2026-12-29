using System.Globalization;
using CodeBase.Data;
using CodeBase.StaticData.Perk;
using UnityEngine;

namespace CodeBase.StaticData
{
    [CreateAssetMenu(fileName = "Upgrade", menuName = "StaticData/Upgrade")]
    public class UpgradeStaticData : ScriptableObject
    {
        [Header("UI Info")]
        public string upgradeName;
        [Tooltip("Perks: {0:0.#} is the value of the card's rarity.")]
        [TextArea] public string description;
        public Sprite icon;
        public Sprite background;
    
        [Header("Effect")]
        public StatModifierType modifierType;
        [Tooltip("Для Stat — скільки додати до характеристики. Для Perk — значення перку за один вибір, картка Common (див. PerkId).")]
        public float value;
        [Tooltip("Perks only: the value of a Rare and of an Epic card.")]
        public float rareValue;
        public float epicValue;

        [Header("Perk (лише коли kind = Perk; modifierType тоді ігнорується)")]
        public UpgradeKind kind = UpgradeKind.Stat;
        public PerkId perkId = PerkId.None;
        [Tooltip("Скільки разів перк або стату можна взяти за забіг. 0 — без обмеження.")]
        [Min(0)] public int maxPicks;

        [Header("Optional")]
        public int weight = 1;

        public bool IsPerk => kind == UpgradeKind.Perk && perkId != PerkId.None;

        public float ValueFor(PerkRarity rarity) =>
            rarity == PerkRarity.Epic ? epicValue : rarity == PerkRarity.Rare ? rareValue : value;

        /// <summary>The description with the number of this rarity in place of {0}.</summary>
        public string DescriptionFor(PerkRarity rarity) =>
            string.Format(CultureInfo.InvariantCulture, description, ValueFor(rarity));
    }

    public enum UpgradeKind
    {
        /// <summary>Додає value до характеристики modifierType.</summary>
        Stat = 0,

        /// <summary>Дає перк perkId (ефект, що змінює поведінку).</summary>
        Perk = 1,
    }

    /// <summary>Serialized as int in the upgrades and the shop: add new values at the END.</summary>
    public enum StatModifierType
    {
        MaxHealth,
        CurrentHealth,
        MaxHealthPercent,
        MoveSpeed,
        Damage,
        Cooldown,
        MaxStamina,
        RegenRateStamina,

        /// <summary>HP per minute; the value is a percent of the hero's starting max HP, so it means the same for every hero.</summary>
        HpRegen,
    }

}
