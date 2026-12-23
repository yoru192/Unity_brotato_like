using System;
using System.Collections.Generic;
using UnityEngine;

namespace CodeBase.StaticData.Hero
{
    /// <summary>
    /// HeroEditor parts that replace the default knight on the shared player prefab.
    /// Empty armor = keep the prefab's own look.
    /// </summary>
    [Serializable]
    public class HeroLook
    {
        [Tooltip("All sprites of one HeroEditor armor sheet.")]
        public List<Sprite> armor = new();
        [Tooltip("All sprites of one HeroEditor bow sheet. Shown in the left hand instead of the shield.")]
        public List<Sprite> bow = new();
        [Tooltip("Optional. Empty = no helmet.")]
        public Sprite helmet;
        public Sprite hair;
        public Color hairColor = Color.white;

        public bool IsSet => armor != null && armor.Count > 0;
    }
}
