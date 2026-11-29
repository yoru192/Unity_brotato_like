using UnityEngine;
using UnityEngine.AddressableAssets;

namespace CodeBase.StaticData.Enemy
{
    [CreateAssetMenu(fileName = "EnemyData", menuName = "StaticData/Enemy")]
    public class EnemyStaticData : ScriptableObject
    {
        public EnemyTypeId enemyTypeId;
        [Range(1, 500)]
        public int health;
        [Range(0,10)]
        public int damage;
        [Range(1,10)]
        public float moveSpeed;
        [Range(0.1f, 10)] 
        public float cooldown;
        [Range(.5f,100f)]
        public float radius = .5f;
        [Range(1, 50)] 
        public int xpReward;
        [Range(1, 50)] 
        public int balanceReward;
        public AssetReferenceGameObject prefabReference;
        public Vector3 spriteScale;
        [Header("Only Ranger")]
        public float projectileSpeed;

        [Header("Only Kamikadze")]
        [Tooltip("Distance to the player at which it stops and lights the fuse. Keep it clearly above the body contact distance (~1.4) and below radius (the blast), so standing still gets you hit.")]
        [Min(0.1f)] public float fuseTriggerRange = 1.9f;
        [Tooltip("Seconds from lighting the fuse to the blast. Killing it before that cancels the blast.")]
        [Min(0.1f)] public float fuseDuration = 1f;
        [Tooltip("Colour of the warning circle on the ground and of the pulsing tint.")]
        public Color fuseColor = new Color(1f, 0.25f, 0.2f, 0.45f);
    }
}