using UnityEngine;

namespace CodeBase.StaticData.Deal
{
    /// <summary>
    /// A deal from the Demon Contract event (Resources/StaticData/Deals): a strong effect with a drawback for the rest of the run. Every number
    /// works in any deal, so a new one that only combines them needs just an id and an asset.
    /// </summary>
    [CreateAssetMenu(fileName = "Deal", menuName = "StaticData/Deal")]
    public class DealStaticData : ScriptableObject
    {
        public DealId id;
        public string displayName;
        public Sprite icon;
        [Min(0)] public int price = 50;

        [Tooltip("Green line on the card.")]
        public string benefit;
        [Tooltip("Red line on the card.")]
        public string drawback;

        [Header("Numbers (multipliers, 1 = no change)")]
        [Min(0f)] public float damageFactor = 1f;
        [Tooltip("Every hit is multiplied by a random number from this range.")]
        public Vector2 damageRoll = Vector2.one;
        [Tooltip("Applied to the max health once, when the deal is taken.")]
        [Range(0.05f, 2f)] public float maxHealthFactor = 1f;
        [Min(0f)] public float incomingDamageFactor = 1f;
        [Min(0f)] public float goldFactor = 1f;
    }
}
