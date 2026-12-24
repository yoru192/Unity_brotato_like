using System;
using Assets.FantasyMonsters.Common.Scripts;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Vfx;
using CodeBase.Logic;
using CodeBase.Player;
using CodeBase.Player.Movement;
using CodeBase.StaticData.Enemy;
using CodeBase.StaticData.Vfx;
using Pathfinding;
using UnityEngine;

namespace CodeBase.Enemy
{
    /// <summary>
    /// Caster: keeps its distance from the player and drops frost traps on them. Every <c>cooldown</c>, with the
    /// player within <c>radius</c>, it stands for <see cref="EnemyStaticData.castWindup"/> (blue pulse), then marks
    /// the player's position with a <see cref="GroundTelegraph"/> of <see cref="EnemyStaticData.castRadius"/>.
    /// After <see cref="EnemyStaticData.castDelay"/> the trap lands: <c>damage</c> and a slow
    /// (<see cref="PlayerMovement.ApplySlow"/>) if the player is still inside. The trap is resolved by the
    /// telegraph's own callback, so it lands even if the caster has died meanwhile.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyCasterAttack : MonoBehaviour, IAttackWithCooldown, IPoolable
    {
        private const float RepathInterval = 0.3f;
        private const float DistanceBand = 1.5f;
        private const float FleeStep = 4f;
        private const float PlayerBodyRadius = 0.3f;
        private const float FacingDeadzoneX = 0.15f;

        [Tooltip("Pooled circle warning (EggWarning prefab) for the trap.")]
        [SerializeField] private GroundTelegraph _warningPrefab;

        public event Action OnCooldownStarted;
        public event Action OnCooldownEnded;

        private Transform _player;
        private PlayerHealth _playerHealth;
        private PlayerMovement _playerMovement;
        private int _damage;
        private EnemyTypeId _typeId;
        private float _cooldownDuration;
        private float _castRange;
        private float _windup;
        private float _delay;
        private float _trapRadius;
        private float _slowFraction;
        private float _slowDuration;
        private float _preferredDistance;
        private Color _color;

        private EnemyHealth _health;
        private EnemyDeath _death;
        private FollowerEntity _ai;
        private AIDestinationSetter _destinationSetter;
        private EnemyMover _mover;
        private Monster _monster;
        private EnemyGFX _gfx;
        private EnemyHitFeedback _hitFeedback;
        private IVfxService _vfx;

        private float _cooldown;
        private float _windupTimer;
        private bool _isCasting;
        private float _repathTimer;

        public bool IsCasting => _isCasting;

        private EnemyAuraBuffs _buffs;

        public void Construct(Transform player, EnemyStaticData data)
        {
            _buffs = GetComponent<EnemyAuraBuffs>();
            _player = player;
            _playerHealth = player != null ? player.GetComponent<PlayerHealth>() : null;
            _playerMovement = player != null ? player.GetComponent<PlayerMovement>() : null;
            _damage = data.damage;
            _typeId = data.enemyTypeId;
            _cooldownDuration = data.cooldown;
            _castRange = data.radius;
            _windup = data.castWindup;
            _delay = data.castDelay;
            _trapRadius = data.castRadius;
            _slowFraction = data.slowFraction;
            _slowDuration = data.slowDuration;
            _preferredDistance = data.preferredDistance;
            _color = data.castColor;
            _cooldown = _cooldownDuration;
        }

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();
            _death = GetComponent<EnemyDeath>();
            _ai = GetComponent<FollowerEntity>();
            _destinationSetter = GetComponent<AIDestinationSetter>();
            _mover = GetComponent<EnemyMover>();
            _monster = GetComponentInChildren<Monster>();
            _gfx = GetComponentInChildren<EnemyGFX>();
            _vfx = AllServices.Container.Single<IVfxService>();
        }

        private void OnEnable()
        {
            // It keeps its distance instead of walking at the player.
            if (_destinationSetter != null)
                _destinationSetter.enabled = false;

            if (_death != null)
                _death.OnDying += OnDying;
        }

        private void OnDisable()
        {
            if (_death != null)
                _death.OnDying -= OnDying;
        }

        private void Update()
        {
            if (_player == null || _health.Current <= 0f) return;

            FacePlayer();
            if (_isCasting)
            {
                UpdateCast();
                return;
            }

            UpdateMovement();

            if (_cooldown > 0f)
            {
                _cooldown -= EnemyAuraBuffs.AttackSpeed(_buffs);
                if (_cooldown <= 0f)
                    OnCooldownEnded?.Invoke();
                return;
            }

            if (((Vector2)(_player.position - transform.position)).sqrMagnitude <= _castRange * _castRange)
                StartCast();
        }

        // Its destination is its own spot, not the player, so EnemyGFX cannot tell where to look.
        private void FacePlayer()
        {
            float x = _player.position.x - transform.position.x;
            if (_gfx != null && Mathf.Abs(x) > FacingDeadzoneX)
                _gfx.SetFacingOverride(x > 0f ? 1 : -1);
        }

        // ---------- Movement ----------

        private void UpdateMovement()
        {
            _repathTimer -= Time.deltaTime;
            if (_repathTimer > 0f || _ai == null) return;
            _repathTimer = RepathInterval;

            // The agent's own position: the transform trails it (positionSmoothing), and "hold here" computed
            // from the transform kept pulling the agent back.
            _ai.destination = KeepDistanceDestination(_ai.position, _player.position, _preferredDistance);
        }

        /// <summary>
        /// Where to go to stay about <paramref name="preferred"/> from the player: step away when closer than
        /// preferred - band, come in when further than preferred + band, otherwise hold the current spot.
        /// </summary>
        public static Vector2 KeepDistanceDestination(Vector2 position, Vector2 player, float preferred)
        {
            Vector2 fromPlayer = position - player;
            float distance = fromPlayer.magnitude;
            Vector2 away = distance > 0.01f ? fromPlayer / distance : Vector2.right;

            if (distance < preferred - DistanceBand)
                return position + away * FleeStep;
            if (distance > preferred + DistanceBand)
                return player + away * preferred;
            return position;
        }

        // ---------- Cast ----------

        private void StartCast()
        {
            _isCasting = true;
            _windupTimer = _windup;
            SetHolding(true);
        }

        private void UpdateCast()
        {
            _windupTimer -= Time.deltaTime;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 18f);
            SetTint(Color.Lerp(Color.white, Opaque(_color), pulse));

            if (_windupTimer <= 0f)
            {
                EndCast(releaseAgent: true);
                DropTrap(_player.position);
            }
        }

        private void DropTrap(Vector2 point)
        {
            if (_monster != null)
                _monster.Attack();

            if (_warningPrefab == null)
            {
                LandTrap(point);
                return;
            }

            GroundTelegraph warning = ObjectPoolManager.SpawnObject(_warningPrefab, point, Quaternion.identity,
                ObjectPoolManager.PoolType.Projectile);
            warning.Show(_trapRadius, _delay, _color, () => LandTrap(point));
        }

        private void LandTrap(Vector2 point)
        {
            // The level may have been unloaded while the trap was falling.
            if (_playerHealth == null) return;

            if (_vfx != null)
                _vfx.Play(VfxId.FrostHit, point);

            if (!IsInsideTrap(_playerHealth.transform.position, point, _trapRadius + PlayerBodyRadius))
                return;

            _playerHealth.TakeDamage(_damage, _typeId);
            if (_playerMovement != null)
                _playerMovement.ApplySlow(_slowFraction, _slowDuration);
        }

        public static bool IsInsideTrap(Vector2 player, Vector2 trapCenter, float radius) =>
            (player - trapCenter).sqrMagnitude <= radius * radius;

        // EnemyDeath stops the agent itself: keep it stopped, or the corpse would walk on.
        private void OnDying()
        {
            if (_isCasting)
                EndCast(releaseAgent: false);
        }

        private void EndCast(bool releaseAgent)
        {
            _isCasting = false;
            if (releaseAgent)
                SetHolding(false);
            SetTint(Color.white);
            _cooldown = _cooldownDuration;
            OnCooldownStarted?.Invoke();
        }

        private void SetHolding(bool holding)
        {
            if (_ai != null)
                _ai.isStopped = holding;
            if (_mover != null)
                _mover.SetAttacking(holding);
        }

        private void SetTint(Color tint)
        {
            if (_hitFeedback == null)
                _hitFeedback = GetComponent<EnemyHitFeedback>();
            if (_hitFeedback != null)
                _hitFeedback.SetTelegraphTint(tint);
        }

        private static Color Opaque(Color color)
        {
            color.a = 1f;
            return color;
        }

        public void OnSpawn()
        {
            _isCasting = false;
            _cooldown = _cooldownDuration;
            _repathTimer = 0f;
            SetHolding(false);
        }

        public void OnDespawn()
        {
            if (_isCasting)
                EndCast(releaseAgent: true);
        }
    }
}
