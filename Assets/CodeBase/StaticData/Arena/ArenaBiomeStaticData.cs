using System.Collections.Generic;
using UnityEngine;

namespace CodeBase.StaticData.Arena
{
    /// <summary>
    /// Look of an arena: which props dress it (obstacles, border wall, decor), how the ground layers
    /// are tinted, the colour of the ambient light and optionally its own layout prefab. The biome is
    /// picked per map node by <see cref="ArenaBiomeLibrary"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "ArenaBiome", menuName = "StaticData/Arena/Biome")]
    public class ArenaBiomeStaticData : ScriptableObject
    {
        [Tooltip("Addressable arena layout prefab; empty = the default arena (AssetsAddress.DefaultArenaPath).")]
        public string layoutAddress;

        public ArenaDressingStaticData dressing;

        [Tooltip("Multiplied into each ground layer of the layout's ArenaGround, bottom to top (white = unchanged). Missing entries keep the prefab colour.")]
        public List<Color> groundTints = new List<Color>();

        [Tooltip("Colour and intensity of the scene's global 2D light. Intensity 0 keeps the scene's light.")]
        public Color ambientColor = Color.white;

        [Min(0f)] public float ambientIntensity;
    }
}
