using System;
using System.Collections.Generic;
using UnityEngine;

namespace CodeBase.StaticData.Perk
{
    /// <summary>Chances of a Common, Rare and Epic card for every source of perks.</summary>
    [CreateAssetMenu(fileName = "PerkRarity", menuName = "StaticData/Perk Rarity")]
    public class PerkRarityStaticData : ScriptableObject
    {
        public List<RarityChances> chances = new List<RarityChances>();

        /// <param name="roll">0..1, for example Random.value.</param>
        public PerkRarity Pick(PerkSource source, float roll)
        {
            RarityChances row = chances.Find(entry => entry.source == source);
            // A row that was lost or left empty must not break the cards.
            if (row == null || row.Total <= 0) return PerkRarity.Common;

            return row.Pick(Mathf.Min(Mathf.FloorToInt(roll * row.Total), row.Total - 1));
        }
    }

    [Serializable]
    public class RarityChances
    {
        public PerkSource source;
        [Min(0)] public int common;
        [Min(0)] public int rare;
        [Min(0)] public int epic;

        public int Total => common + rare + epic;

        /// <param name="roll">From 0 to Total - 1.</param>
        public PerkRarity Pick(int roll) =>
            roll < common ? PerkRarity.Common : roll < common + rare ? PerkRarity.Rare : PerkRarity.Epic;
    }
}
