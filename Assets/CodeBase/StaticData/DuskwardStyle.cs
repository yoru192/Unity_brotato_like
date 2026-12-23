using CodeBase.StaticData.Arena;
using UnityEngine;

namespace Duskward
{
    public sealed class DuskwardStyle : ScriptableObject
    {
        public ArenaBiomeStaticData forest;
        public Texture2D landmarks, soil;
        public Sprite shadow, arc;
        public Animator abrams, mouse;
        public ForestEnemyRig[] enemies;
        public float heroScale = .62f;
        public float mouseScale = 1.13f;
    }
}
