using CodeBase.StaticData.Enemy;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.HitFeel;
using CodeBase.Infrastructure.Services.Vfx;
using CodeBase.Logic;
using CodeBase.Player;
using CodeBase.StaticData.Vfx;
using Pathfinding;
using UnityEngine;

namespace CodeBase.Enemy
{
    /// <summary>
    /// Runs at the player and, once within <c>fuseTriggerRange</c>, stops and lights a fuse: a warning circle of the
    /// blast radius on the ground and a red pulse that speeds up. When the fuse burns out it blows up (damage if the
    /// player is inside the circle) and is gone without rewards. Killed before that, it does not explode — so a
    /// melee player can either kill it in time or step out of the circle.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    [RequireComponent(typeof(EnemyDeath))]
    public class EnemyKamikadzeAttack : MonoBehaviour, IPoolable
    {
        private const float PulseStartFrequency = 2f;
        private const float PulseEndFrequency = 8f;
        private const float BlastShakeAmplitude = 0.25f;
        private const float BlastShakeDuration = 0.2f;

        // In a crowd it may never get within the trigger range: other enemies block the way and keep jostling it.
        // If it is this close (blast radius + StuckExtraRange) and has not got ProgressStep closer for StuckTime,
        // it lights the fuse anyway.
        private const float StuckExtraRange = 1f;
        private const float ProgressStep = 0.15f;
        private const float StuckTime = 0.5f;

        [Tooltip("Pooled warning circle (same prefab as the boss egg warning).")]
        [SerializeField] private GroundTelegraph _warningPrefab;

        private Transform _playerTransform;
        private PlayerHealth _playerHealth;
        private int _explosionDamage;
        private float _explosionRadius;
        private float _triggerRange;
        private float _fuseDuration;
        private Color _fuseColor;

        private EnemyDeath _enemyDeath;
        private IAstarAI _ai;
        private EnemyHitFeedback _hitFeedback;
        private IVfxService _vfx;
        private IHitFeelService _hitFeel;

        private EnemyTypeId _typeId;
        private bool _isFusing;
        public float FuseProgress => _isFusing && _fuseDuration > 0 ? 1 - Mathf.Clamp01(_fuseTimer / _fuseDuration) : 0;
        private bool _isDone;
        private float _fuseTimer;
        private float _stuckTimer;
        private float _closestDistance = float.MaxValue;
        private GroundTelegraph _warning;

        public void Construct(Transform playerTransform, int damage, float explosionRadius, float triggerRange,
            float fuseDuration, Color fuseColor, EnemyTypeId typeId)
        {
            _playerTransform = playerTransform;
            _playerHealth = playerTransform != null ? playerTransform.GetComponent<PlayerHealth>() : null;
            _explosionDamage = damage;
            _typeId = typeId;
            _explosionRadius = explosionRadius;
            _triggerRange = triggerRange;
            _fuseDuration = fuseDuration;
            _fuseColor = fuseColor;
        }

        private void Awake()
        {
            _enemyDeath = GetComponent<EnemyDeath>();
            _ai = GetComponent<IAstarAI>();
            _vfx = AllServices.Container.Single<IVfxService>();
            _hitFeel = AllServices.Container.Single<IHitFeelService>();
        }

        private void Start()
        {
            _enemyDeath.OnDying += OnEnemyDying;
        }

        private void OnDestroy()
        {
            if (_enemyDeath != null)
                _enemyDeath.OnDying -= OnEnemyDying;
        }

        private void Update()
        {
            if (_isDone || _playerTransform == null)
                return;

            if (!_isFusing)
            {
                if (ShouldLightFuse())
                    LightFuse();
                return;
            }

            // Other enemies can push it while it stands: the warning (and the blast centre) move with it.
            if (_warning != null)
                _warning.transform.position = transform.position;

            _fuseTimer -= Time.deltaTime;
            PulseTint();
            if (_fuseTimer <= 0f)
                Detonate();
        }

        private bool ShouldLightFuse()
        {
            float sqrDistance = ((Vector2)(_playerTransform.position - transform.position)).sqrMagnitude;
            if (sqrDistance <= _triggerRange * _triggerRange)
                return true;

            float stuckRange = _explosionRadius + StuckExtraRange;
            if (sqrDistance > stuckRange * stuckRange)
            {
                _stuckTimer = 0f;
                _closestDistance = float.MaxValue;
                return false;
            }

            float distance = Mathf.Sqrt(sqrDistance);
            if (distance < _closestDistance - ProgressStep)
            {
                _closestDistance = distance;
                _stuckTimer = 0f;
                return false;
            }

            _stuckTimer += Time.deltaTime;
            return _stuckTimer >= StuckTime;
        }

        private void LightFuse()
        {
            _isFusing = true;
            _fuseTimer = _fuseDuration;
            if (_ai != null)
                _ai.isStopped = true;

            if (_warningPrefab != null)
            {
                _warning = ObjectPoolManager.SpawnObject(_warningPrefab, transform.position, Quaternion.identity,
                    ObjectPoolManager.PoolType.Projectile);
                _warning.Show(_explosionRadius, _fuseDuration, _fuseColor);
            }
        }

        private void Detonate()
        {
            _isDone = true;
            ClearFuseVisuals(hideWarning: false);

            Vector3 position = transform.position;
            if (_vfx != null)
                _vfx.Play(VfxId.DeathExplosion, position);
            if (_hitFeel != null)
                _hitFeel.Shake(BlastShakeAmplitude, BlastShakeDuration);

            if (_playerHealth != null &&
                ((Vector2)(_playerTransform.position - position)).sqrMagnitude <= _explosionRadius * _explosionRadius)
                _playerHealth.TakeDamage(_explosionDamage, _typeId);

            ObjectPoolManager.ReturnObjectToPool(gameObject, ObjectPoolManager.PoolType.Enemy);
        }

        // Killed before the blast: a dud.
        private void OnEnemyDying()
        {
            _isDone = true;
            ClearFuseVisuals(hideWarning: true);
        }

        private void PulseTint()
        {
            EnemyHitFeedback hitFeedback = HitFeedback();
            if (hitFeedback != null)
                hitFeedback.SetTelegraphTint(Color.Lerp(Color.white, OpaqueFuseColor(), PulseAmount()));
        }

        // 0..1, a sine whose frequency rises from PulseStartFrequency to PulseEndFrequency over the fuse.
        private float PulseAmount()
        {
            float progress = 1f - Mathf.Clamp01(_fuseTimer / _fuseDuration);
            float elapsed = _fuseDuration - _fuseTimer;
            float frequency = Mathf.Lerp(PulseStartFrequency, PulseEndFrequency, progress);
            return 0.5f + 0.5f * Mathf.Sin(elapsed * frequency * Mathf.PI * 2f);
        }

        private Color OpaqueFuseColor()
        {
            Color color = _fuseColor;
            color.a = 1f;
            return color;
        }

        private void ClearFuseVisuals(bool hideWarning)
        {
            EnemyHitFeedback hitFeedback = HitFeedback();
            if (hitFeedback != null)
                hitFeedback.SetTelegraphTint(Color.white);

            // The warning returns itself to the pool when its time runs out (= at the blast).
            if (hideWarning && _warning != null)
                _warning.Hide();
            _warning = null;
        }

        // Added by the factory after Construct, so it is looked up lazily.
        private EnemyHitFeedback HitFeedback()
        {
            if (_hitFeedback == null)
                _hitFeedback = GetComponent<EnemyHitFeedback>();
            return _hitFeedback;
        }

        public void OnSpawn()
        {
            _isFusing = false;
            _isDone = false;
            _fuseTimer = 0f;
            _stuckTimer = 0f;
            _closestDistance = float.MaxValue;
            _warning = null;
        }

        public void OnDespawn()
        {
            if (_isFusing && !_isDone)
                ClearFuseVisuals(hideWarning: true);
            _isFusing = false;
        }
    }
}
