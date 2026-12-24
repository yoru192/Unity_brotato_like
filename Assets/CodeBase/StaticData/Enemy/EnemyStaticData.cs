using UnityEngine;
using UnityEngine.AddressableAssets;

namespace CodeBase.StaticData.Enemy
{
    [CreateAssetMenu(fileName = "EnemyData", menuName = "StaticData/Enemy")]
    public class EnemyStaticData : ScriptableObject
    {
        public EnemyTypeId enemyTypeId;
        [Tooltip("Name on the Game Over screen (\"Slain by ...\").")]
        public string displayName;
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

        [Header("Only Charger")]
        [Tooltip("Seconds it stands still showing the charge lane before it dashes.")]
        [Min(0.1f)] public float chargeWindup = 0.7f;
        [Tooltip("Speed of the dash (units per second).")]
        [Min(1f)] public float chargeSpeed = 20f;
        [Tooltip("Length of the dash; the warning lane has this length.")]
        [Min(1f)] public float chargeDistance = 9f;
        [Tooltip("Seconds it stands still after the dash (the window to hit it back).")]
        [Min(0f)] public float chargeRecover = 0.8f;
        [Tooltip("Distance from its centre at which the dash hits the player.")]
        [Min(0.1f)] public float chargeHitRadius = 1.3f;
        [Tooltip("Width of the warning lane on the ground.")]
        [Min(0.1f)] public float chargeLaneWidth = 1.6f;
        [Tooltip("Colour of the warning lane and of the pulsing tint.")]
        public Color chargeColor = new Color(1f, 0.35f, 0.2f, 0.45f);

        [Header("Only Shielded")]
        [Tooltip("Full width of the shield's front arc, in degrees. Hits from the player inside it are reduced.")]
        [Range(10f, 360f)] public float shieldArc = 120f;
        [Tooltip("How fast the shield turns toward the player (degrees per second). Lower = easier to get round it.")]
        [Min(1f)] public float shieldTurnSpeed = 90f;
        [Tooltip("Part of the damage the shield absorbs (0.8 = 80%).")]
        [Range(0f, 1f)] public float shieldBlockFraction = 0.8f;
        [Tooltip("Colour of the shield arc on the ground.")]
        public Color shieldColor = new Color(0.55f, 0.8f, 1f, 0.5f);

        [Header("Only Splitter")]
        [Tooltip("Enemy type spawned when it dies.")]
        public EnemyTypeId splitIntoTypeId = EnemyTypeId.Splitling;
        [Tooltip("How many enemies it splits into.")]
        [Min(0)] public int splitCount = 3;
        [Tooltip("Distance from the corpse at which the children appear.")]
        [Min(0f)] public float splitScatter = 1.5f;

        [Header("Only Healer")]
        [Tooltip("Seconds between heals (counted after a heal or a cancelled windup).")]
        [Min(0.1f)] public float healInterval = 4f;
        [Tooltip("Seconds it stands still glowing before the heal. A hit during it cancels the heal.")]
        [Min(0.1f)] public float healWindup = 0.8f;
        [Tooltip("Radius of the heal around the healer.")]
        [Min(0.5f)] public float healRadius = 5f;
        [Tooltip("Share of each ally's max HP restored (0.3 = 30%), at least 1.")]
        [Range(0f, 1f)] public float healFraction = 0.3f;
        [Tooltip("Closer than this to the player it backs off.")]
        [Min(0f)] public float keepAwayDistance = 6f;
        [Tooltip("Colour of the heal circle on the ground and of the pulsing tint.")]
        public Color healColor = new Color(0.35f, 1f, 0.45f, 0.45f);
        [Tooltip("When the player gets this close, it dashes away (if the dash is ready).")]
        [Min(0f)] public float escapeTriggerDistance = 3.5f;
        [Tooltip("Length of the escape dash.")]
        [Min(0f)] public float escapeDistance = 5f;
        [Tooltip("Speed of the escape dash, units per second.")]
        [Min(0.1f)] public float escapeSpeed = 16f;
        [Tooltip("Seconds between escape dashes. 0 disables the dash.")]
        [Min(0f)] public float escapeCooldown = 4f;

        [Header("Only Caster (cast range = radius, trap damage = damage)")]
        [Tooltip("Seconds it stands still before marking the trap.")]
        [Min(0f)] public float castWindup = 0.4f;
        [Tooltip("Seconds from the warning circle appearing to the trap landing (time to step out).")]
        [Min(0.1f)] public float castDelay = 1f;
        [Tooltip("Radius of the frost trap.")]
        [Min(0.5f)] public float castRadius = 2.2f;
        [Tooltip("How much slower the hero gets (0.45 = 45% slower).")]
        [Range(0f, 0.95f)] public float slowFraction = 0.45f;
        [Tooltip("Seconds the slow lasts.")]
        [Min(0f)] public float slowDuration = 2.5f;
        [Tooltip("Distance it tries to keep from the player.")]
        [Min(2f)] public float preferredDistance = 9.5f;
        [Tooltip("Colour of the trap circle and of the pulsing tint.")]
        public Color castColor = new Color(0.45f, 0.8f, 1f, 0.45f);
    }
}