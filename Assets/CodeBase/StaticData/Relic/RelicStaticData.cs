using System.Globalization;
using CodeBase.StaticData.Hero;
using UnityEngine;

namespace CodeBase.StaticData.Relic
{
    /// <summary>
    /// A relic (Resources/StaticData/Relics): lasts until the end of the run and never repeats in it. What it does is
    /// read by id at the point of use (IRelicService), like perks.
    /// </summary>
    [CreateAssetMenu(fileName = "Relic", menuName = "StaticData/Relic")]
    public class RelicStaticData : ScriptableObject
    {
        public RelicId id;
        public string displayName;
        [Tooltip("{value} is replaced with the number below.")]
        [TextArea] public string description;
        public Sprite icon;
        public RelicRarity rarity;

        [Tooltip("Only this hero can find it; Unknown = any hero.")]
        public HeroTypeId hero = HeroTypeId.Unknown;

        [Tooltip("Strength of the effect.")]
        public float value;
        [Tooltip("Price in the shop.")]
        [Min(0)] public int price = 100;

        public string Description =>
            description.Replace("{value}", value.ToString("0.##", CultureInfo.InvariantCulture));
    }
}
