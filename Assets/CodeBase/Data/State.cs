using System;
using System.Collections.Generic;
using CodeBase.StaticData;
using CodeBase.StaticData.Deal;
using CodeBase.StaticData.Perk;
using CodeBase.StaticData.Relic;
using CodeBase.StaticData.Weapon;
using UnityEngine;

namespace CodeBase.Data
{
    [Serializable]
    public class State
    {
        public MeleeWeaponState MeleeWeaponState = new MeleeWeaponState();
        public ArrowWeaponState ArrowWeaponState = new ArrowWeaponState();
        public List<WeaponTypeId> OwnedWeapons = new List<WeaponTypeId>();

        /// <summary>Перки, отримані в цьому забігу. Працювати з ними через IPerkService.</summary>
        public List<PerkEntry> perks = new List<PerkEntry>();

        /// <summary>How many times each stat was chosen on level-up. Work with it through IUpgradeService.</summary>
        public List<StatPickEntry> statPicks = new List<StatPickEntry>();

        /// <summary>Weapon transformations of this run. Work with them through IWeaponMutationService.</summary>
        public List<WeaponMutationEntry> weaponMutations = new List<WeaponMutationEntry>();

        /// <summary>Deals of this run. Work with them through IDealService.</summary>
        public List<DealId> deals = new List<DealId>();

        /// <summary>Relics of this run in the order they were found. Work with them through IRelicService.</summary>
        public List<RelicEntry> relics = new List<RelicEntry>();
        public float currentStamina;
        public float maxStamina;
        public float regenRateStamina;
        public int currentXp;
        public int currentLevel = 1;
        public int maxLevel = 10;
        public float currentHealth;
        public float maxHealth;
        public float moveSpeed;

        /// <summary>HP restored per minute of a fight. 0 = not seeded yet: HealthRegen takes the hero's own number.</summary>
        public float hpRegenPerMinute;
        public int currentBalance = 0;
        
        public void ResetHealth() =>
            currentHealth = maxHealth;

        /// <summary>Restores health by <paramref name="amount"/>, clamped to maxHealth.</summary>
        public void Heal(float amount) =>
            currentHealth = Mathf.Min(currentHealth + amount, maxHealth);

        public void ResetXp() => 
            currentXp = 0;
        public void LevelUp()
        {
            if (currentLevel < maxLevel)
            {
                currentLevel++;
                Debug.Log($"Level up! currentLevel: {currentLevel}");
                ResetXp();
            }
        }
    }

    [Serializable]
    public struct PerkEntry
    {
        public PerkId id;

        /// <summary>Сума value всіх узятих апгрейдів цього перку.</summary>
        public float value;

        /// <summary>Скільки разів перк було взято.</summary>
        public int picks;
    }

    [Serializable]
    public struct RelicEntry
    {
        public RelicId id;

        /// <summary>Progress of a relic that counts something (every Nth kill); 0 for the others.</summary>
        public int counter;
    }

    [Serializable]
    public struct StatPickEntry
    {
        public StatModifierType stat;
        public int picks;
    }

    [Serializable]
    public struct WeaponMutationEntry
    {
        public WeaponMutationId id;

        /// <summary>1-based.</summary>
        public int level;
    }

    // [Serializable] обов'язковий: без нього JsonUtility мовчки пропускає ці поля у збереженні.
    [Serializable]
    public class WeaponState
    {
        public float weaponDamage;
        public float weaponCooldown;
    }

    [Serializable]
    public class ArrowWeaponState : WeaponState
    {
    }

    [Serializable]
    public class MeleeWeaponState : WeaponState
    {
    }
}