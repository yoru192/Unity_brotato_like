using System.Collections.Generic;
using CodeBase.StaticData.Weapon;
using UnityEngine;

namespace CodeBase.StaticData.Hero
{
    
    [CreateAssetMenu(menuName = "StaticData/Hero")]
    public class HeroStaticData : ScriptableObject
    {
        public HeroTypeId heroTypeId;
        [Header("Only UI")]
        public string HeroName;
        public string HeroClass;
        [TextArea] public string Description;
        public Sprite HeroImage;
        public Sprite Icon;
        
        [Header("Only Metadata")]
        public float maxStamina;
        public float regenRateStamina;
        public float maxHealth;
        [Tooltip("HP the hero restores per minute of a fight, all the time.")]
        [Min(0f)] public float hpRegenPerMinute;
        public float moveSpeed;
        public List<WeaponTypeId> startWeapons = new() { WeaponTypeId.Melee };

        [Header("Level growth")]
        [Tooltip("The hero's own stats that improve with the level by themselves. Every playable hero needs two.")]
        public List<HeroGrowth> growths = new List<HeroGrowth>();

        [Header("Meta")]
        [Tooltip("Ціна відкриття героя в есенції. 0 — герой доступний із самого початку.")]
        [Min(0)] public int unlockCost;

    }
}