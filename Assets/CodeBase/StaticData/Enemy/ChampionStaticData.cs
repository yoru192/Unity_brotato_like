using System.Collections.Generic;
using UnityEngine;

namespace CodeBase.StaticData.Enemy
{
    /// <summary>
    /// Champion modifier: a normal enemy made bigger and tougher that buffs the allies around it while alive.
    /// Which fights get champions is set per wave config (<see cref="WaveControllerStaticData"/>).
    /// </summary>
    [CreateAssetMenu(fileName = "ChampionData", menuName = "StaticData/Champion")]
    public class ChampionStaticData : ScriptableObject
    {
        [Header("Champion itself")]
        [Min(1f)] public float healthMultiplier = 4f;
        [Tooltip("Multiplier on the sprite scale (and the body collider on the visual child).")]
        [Min(1f)] public float scaleMultiplier = 1.6f;
        [Tooltip("Multiplier on the XP and gold dropped on death.")]
        [Min(1f)] public float rewardMultiplier = 5f;
        [Tooltip("Enemy types that never become champions (bosses never do anyway).")]
        public List<EnemyTypeId> excludedTypes = new List<EnemyTypeId> { EnemyTypeId.Larva, EnemyTypeId.Splitling };

        [Header("Aura")]
        [Min(0.5f)] public float auraRadius = 5f;
        [Tooltip("Haste: allies' move speed multiplier.")]
        [Min(1f)] public float hasteSpeedMultiplier = 1.3f;
        [Tooltip("Armor: share of damage allies no longer take (0.4 = 40% less).")]
        [Range(0f, 0.9f)] public float armorDamageReduction = 0.4f;
        [Tooltip("Fury: how much faster allies' attack cooldowns run (1.5 = 50% faster).")]
        [Min(1f)] public float furyAttackSpeedMultiplier = 1.5f;

        [Header("Look")]
        public Color hasteColor = new Color(1f, 0.85f, 0.2f, 1f);
        public Color armorColor = new Color(0.35f, 0.65f, 1f, 1f);
        public Color furyColor = new Color(1f, 0.3f, 0.25f, 1f);
        [Tooltip("Ring on the ground at the aura radius.")]
        public Material ringMaterial;
        [Min(0.01f)] public float ringWidth = 0.12f;
        [Range(0f, 1f)] public float ringAlpha = 0.75f;
        [Tooltip("Filled circle sprite for the aura area (UI kit circle, pivot on the left edge).")]
        public Sprite areaSprite;
        public Material areaMaterial;
        [Range(0f, 1f)] public float areaAlpha = 0.12f;
        [Tooltip("Bright ring at the champion's feet, so it stands out in a crowd.")]
        [Min(0.1f)] public float markerRadius = 0.9f;
        [Min(0.01f)] public float markerWidth = 0.16f;

        public bool Allows(EnemyTypeId enemyId) => !excludedTypes.Contains(enemyId);

        public Color ColorFor(ChampionAuraKind kind) =>
            kind == ChampionAuraKind.Haste ? hasteColor
            : kind == ChampionAuraKind.Armor ? armorColor
            : furyColor;
    }
}
