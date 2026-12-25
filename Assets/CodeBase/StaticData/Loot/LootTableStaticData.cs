using System;
using System.Collections.Generic;
using UnityEngine;

namespace CodeBase.StaticData.Loot
{
    /// <summary>
    /// A weighted pool of rewards for a chest (Resources/StaticData/Loot). Opening the chest gives one entry. Other
    /// chests (boss, gold) can use their own tables later.
    /// </summary>
    [CreateAssetMenu(fileName = "LootTable", menuName = "StaticData/LootTable")]
    public class LootTableStaticData : ScriptableObject
    {
        public List<LootEntry> entries = new List<LootEntry>();
    }

    [Serializable]
    public class LootEntry
    {
        public LootRewardKind kind;

        [Tooltip("Relative chance among the entries that can be given right now. 0 = never.")]
        [Min(0)] public int weight = 1;

        [Tooltip("Gold: coins. Heal: percent of max health. Ignored by Upgrade and Mutation.")]
        [Min(0)] public int amount;

        [Header("Reward screen (Gold and Heal only; Upgrade and Mutation show their own)")]
        public string title;
        [Tooltip("{0} is replaced by the amount given (gold, or health restored).")]
        public string description;
        public Sprite icon;
    }
}
