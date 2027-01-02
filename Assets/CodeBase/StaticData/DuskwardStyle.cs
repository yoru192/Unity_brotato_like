using CodeBase.StaticData.Arena;
using UnityEngine;

namespace Duskward
{
    public sealed class DuskwardStyle : ScriptableObject
    {
        public ArenaBiomeStaticData forest;
        public Texture2D landmarks, soil;
        public Sprite shadow, arc;

        [Header("Forest arena props")]
        [Tooltip("The seven landmarks; the first one (Lantern Oak) stands near the hero start.")]
        public ForestProp[] forestSites;
        public ForestProp forestTree, forestThicket;

        public Animator abrams, talon, mouse;
        public ForestEnemyRig[] enemies;
        public float heroScale = .62f;
        public float mouseScale = 1.13f;

        public Animator SkinPrefab(DuskwardSkin skin)
        {
            switch (skin)
            {
                case DuskwardSkin.Talon: return talon;
                case DuskwardSkin.Mouse: return mouse;
                default: return abrams;
            }
        }
    }
}
