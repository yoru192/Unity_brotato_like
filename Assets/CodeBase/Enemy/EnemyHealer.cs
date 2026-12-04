using System;
using System.Collections.Generic;
using Assets.FantasyMonsters.Common.Scripts;
using CodeBase.Common;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Vfx;
using CodeBase.Logic;
using CodeBase.StaticData.Enemy;
using CodeBase.StaticData.Vfx;
using Pathfinding;
using UnityEngine;

namespace CodeBase.Enemy
{
    /// <summary>
    /// Healer: does not attack. Stays behind its allies and away from the player; every
    /// <see cref="EnemyStaticData.healInterval"/> it stands still for <see cref="EnemyStaticData.healWindup"/>
    /// (green pulse + a circle on the ground) and then heals every wounded ally in
    /// <see cref="EnemyStaticData.healRadius"/> by <see cref="EnemyStaticData.healFraction"/> of their max HP.
    /// A hit during the windup cancels the heal. It never heals itself or a boss.
    /// When the player gets within <see cref="EnemyStaticData.escapeTriggerDistance"/> it dashes away (stopped agent
    /// moved with <see cref="FollowerEntity.Move"/>, cast against walls, sliding sideways when cornered).
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyHealer : MonoBehaviour, IAttackWithCooldown, IPoolable
    {
        private const float RepathInterval = 0.3f;
        private const float ScanInterval = 0.25f;
        private const float AllySearchRadius = 16f;
        private const float StandBehindAlly = 2f;
        private const float FleeDistance = 4f;
        // Body radius cast ahead of the escape dash against obstacles, and the gap it keeps from them.
        private const float BodyRadius = 0.5f;
        private const float WallGap = 0.05f;
        // The escape tries straight away from the player first, then these angles to either side.
        private static readonly float[] EscapeAngles = { 0f, 40f, -40f, 80f, -80f };
        private static readonly float[] EscapeFree = new float[5];

        private static readonly Collider2D[] Buffer = new Collider2D[96];
        private static readonly ContactFilter2D AllLayers = new ContactFilter2D { useTriggers = true };
        private static readonly HashSet<EnemyHealth> Seen = new HashSet<EnemyHealth>();
        private static readonly List<EnemyHealth> Targets = new List<EnemyHealth>();

        [Tooltip("Pooled circle warning (EggWarning prefab) shown during the windup.")]
        [SerializeField] private GroundTelegraph _warningPrefab;

        public event Action OnCooldownStarted;
        public event Action OnCooldownEnded;

        private Transform _player;
        private float _interval;
        private float _windup;
        private float _radius;
        private float _fraction;
        private float _keepAway;
        private Color _color;
        private float _escapeTrigger;
        private float _escapeDistance;
        private float _escapeSpeed;
        private float _escapeCooldownDuration;

        private EnemyHealth _health;
        private EnemyDeath _death;
        private FollowerEntity _ai;
        private AIDestinationSetter _destinationSetter;
        private EnemyMover _mover;
        private Monster _monster;
        private EnemyHitFeedback _hitFeedback;
        private IVfxService _vfx;

        private float _cooldown;
        private float _windupTimer;
        private bool _isWindingUp;
        private float _repathTimer;
        private float _scanTimer;
        private GroundTelegraph _warning;

        private ContactFilter2D _wallFilter;
        private readonly RaycastHit2D[] _wallHits = new RaycastHit2D[1];
        private bool _isEscaping;
        private float _escapeCooldown;
        private float _escapeLeft;
        private Vector2 _escapeDirection;

        public bool IsWindingUp => _isWindingUp;
        public bool IsEscaping => _isEscaping;

        private Vector2 Position => _ai != null ? (Vector2)_ai.position : (Vector2)transform.position;

        private EnemyAuraBuffs _buffs;

        public void Construct(Transform player, EnemyStaticData data)
        {
            _buffs = GetComponent<EnemyAuraBuffs>();
            _player = player;
            _interval = data.healInterval;
            _windup = data.healWindup;
            _radius = data.healRadius;
            _fraction = data.healFraction;
            _keepAway = data.keepAwayDistance;
            _color = data.healColor;
            _escapeTrigger = data.escapeTriggerDistance;
            _escapeDistance = data.escapeDistance;
            _escapeSpeed = data.escapeSpeed;
            _escapeCooldownDuration = data.escapeCooldown;
            _cooldown = _interval;
        }

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();
            _death = GetComponent<EnemyDeath>();
            _ai = GetComponent<FollowerEntity>();
            _destinationSetter = GetComponent<AIDestinationSetter>();
            _mover = GetComponent<EnemyMover>();
            _monster = GetComponentInChildren<Monster>();
            _vfx = AllServices.Container.Single<IVfxService>();
            _wallFilter = new ContactFilter2D { useTriggers = false };
            _wallFilter.SetLayerMask(PhysicsLayers.WallsMask);
        }

        private void OnEnable()
        {
            // It picks its own destination instead of walking at the player.
            if (_destinationSetter != null)
                _destinationSetter.enabled = false;

            _health.Damaged += OnDamaged;
            if (_death != null)
                _death.OnDying += OnDying;
        }

        private void OnDisable()
        {
            _health.Damaged -= OnDamaged;
            if (_death != null)
                _death.OnDying -= OnDying;
        }

        private void Update()
        {
            if (_player == null || _health.Current <= 0f) return;

            if (_isEscaping)
            {
                UpdateEscape();
                return;
            }

            if (_escapeCooldown > 0f)
                _escapeCooldown -= Time.deltaTime;

            if (_isWindingUp)
            {
                UpdateWindup();
                return;
            }

            if (CanEscape())
            {
                StartEscape();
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

            // Ready: start as soon as a wounded ally is in range (checked a few times a second).
            _scanTimer -= Time.deltaTime;
            if (_scanTimer > 0f) return;
            _scanTimer = ScanInterval;

            if (CollectTargets(transform.position, _radius, _health, Targets) > 0)
                StartWindup();
            Targets.Clear();
        }

        // ---------- Movement ----------

        private void UpdateMovement()
        {
            _repathTimer -= Time.deltaTime;
            if (_repathTimer > 0f || _ai == null) return;
            _repathTimer = RepathInterval;

            Vector2 position = transform.position;
            Vector2 player = _player.position;
            Vector2 fromPlayer = position - player;
            float distance = fromPlayer.magnitude;
            Vector2 away = distance > 0.01f ? fromPlayer / distance : Vector2.right;

            Vector2 destination;
            if (distance < _keepAway)
                destination = position + away * FleeDistance;
            else if (TryFindNearestAlly(position, out Vector2 ally))
            {
                Vector2 allyAway = ally - player;
                destination = ally + (allyAway.sqrMagnitude > 0.01f ? allyAway.normalized : away) * StandBehindAlly;
            }
            else
                destination = player + away * _keepAway;

            _ai.destination = destination;
        }

        private bool TryFindNearestAlly(Vector2 position, out Vector2 ally)
        {
            ally = default;
            float best = float.MaxValue;
            int count = Physics2D.OverlapCircle(position, AllySearchRadius, AllLayers, Buffer);
            for (int i = 0; i < count; i++)
            {
                EnemyHealth other = Buffer[i].GetComponentInParent<EnemyHealth>();
                if (other == null || other == _health || other.Current <= 0f || other.GetComponent<EnemyHealer>() != null)
                    continue;

                float sqr = ((Vector2)other.transform.position - position).sqrMagnitude;
                if (sqr < best)
                {
                    best = sqr;
                    ally = other.transform.position;
                }
            }
            return best < float.MaxValue;
        }

        // ---------- Escape dash ----------

        private bool CanEscape() =>
            _escapeCooldownDuration > 0f && _escapeDistance > 0f && _escapeCooldown <= 0f
            && ((Vector2)_player.position - Position).sqrMagnitude <= _escapeTrigger * _escapeTrigger;

        private void StartEscape()
        {
            // The visual trails the agent (position smoothing): start the dash from where the ghost is drawn.
            if (_ai != null)
                _ai.Teleport(transform.position, false);

            Vector2 position = Position;
            Vector2 fromPlayer = position - (Vector2)_player.position;
            Vector2 away = fromPlayer.sqrMagnitude > 0.0001f ? fromPlayer.normalized : Vector2.right;

            for (int i = 0; i < EscapeAngles.Length; i++)
            {
                Vector2 direction = Rotate(away, EscapeAngles[i]);
                EscapeFree[i] = Physics2D.CircleCast(position, BodyRadius, direction, _wallFilter, _wallHits, _escapeDistance) > 0
                    ? Mathf.Max(0f, _wallHits[0].distance - WallGap)
                    : _escapeDistance;
            }

            int best = PickEscape(EscapeFree, _escapeDistance);
            _escapeDirection = Rotate(away, EscapeAngles[best]);
            _escapeLeft = EscapeFree[best];
            _isEscaping = true;
            _escapeCooldown = _escapeCooldownDuration;

            if (_ai != null)
            {
                _ai.isStopped = true;
                _ai.simulateMovement = false;
                // Only makes EnemyGFX face the end of the dash.
                _ai.destination = position + _escapeDirection * _escapeLeft;
            }
            if (_mover != null)
                _mover.SetAttacking(true);
            if (_monster != null)
                _monster.SetState(MonsterState.Run);
            if (_vfx != null)
                _vfx.Play(VfxId.DashStart, position);
        }

        private void UpdateEscape()
        {
            float step = Mathf.Min(_escapeSpeed * Time.deltaTime, _escapeLeft);
            Vector2 position = Position;

            // A wall can still be met if something moved into the lane: stop there.
            bool hitWall = Physics2D.CircleCast(position, BodyRadius, _escapeDirection, _wallFilter, _wallHits, step) > 0;
            if (hitWall)
                step = Mathf.Max(0f, _wallHits[0].distance - WallGap);

            if (_ai != null)
                _ai.Move(_escapeDirection * step);
            else
                transform.position = position + _escapeDirection * step;
            _escapeLeft -= step;

            if (hitWall || _escapeLeft <= 0.001f)
                EndEscape(releaseAgent: true);
        }

        private void EndEscape(bool releaseAgent)
        {
            _isEscaping = false;
            if (_ai != null)
            {
                _ai.simulateMovement = true;
                if (releaseAgent)
                {
                    _ai.isStopped = false;
                    _ai.SearchPath();
                }
            }
            if (releaseAgent && _mover != null)
                _mover.SetAttacking(false);
            if (_monster != null)
                _monster.SetState(MonsterState.Idle);
            _repathTimer = 0f;
        }

        /// <summary>
        /// Index of the escape direction to take: the first (in priority order) with at least 70% of the wanted
        /// distance free, otherwise the one with the most room.
        /// </summary>
        public static int PickEscape(float[] free, float wanted)
        {
            int longest = 0;
            for (int i = 0; i < free.Length; i++)
            {
                if (free[i] >= wanted * 0.7f)
                    return i;
                if (free[i] > free[longest])
                    longest = i;
            }
            return longest;
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }

        // ---------- Heal ----------

        private void StartWindup()
        {
            _isWindingUp = true;
            _windupTimer = _windup;
            SetHolding(true);

            if (_warningPrefab != null)
            {
                _warning = ObjectPoolManager.SpawnObject(_warningPrefab, transform.position, Quaternion.identity,
                    ObjectPoolManager.PoolType.Projectile);
                _warning.Show(_radius, _windup, _color);
            }
        }

        private void UpdateWindup()
        {
            if (_warning != null)
                _warning.transform.position = transform.position;

            _windupTimer -= Time.deltaTime;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 18f);
            SetTint(Color.Lerp(Color.white, Opaque(_color), pulse));

            if (_windupTimer <= 0f)
                Pulse();
        }

        private void Pulse()
        {
            // The warning returns itself to the pool when its time runs out (= now).
            _warning = null;
            EndWindup();

            if (_monster != null)
                _monster.Attack();
            if (_vfx != null)
                _vfx.Play(VfxId.HealPulse, transform.position);

            CollectTargets(transform.position, _radius, _health, Targets);
            foreach (EnemyHealth target in Targets)
            {
                target.Heal(HealAmount(target.Max, _fraction));
                if (_vfx != null)
                    _vfx.Play(VfxId.VampirismHeal, target.transform.position);
            }
            Targets.Clear();
        }

        private void OnDamaged(float damage, bool isCritical)
        {
            if (_isWindingUp)
                Cancel();
        }

        // EnemyDeath stops the agent itself: keep it stopped, or the corpse would walk on.
        private void OnDying()
        {
            if (_isWindingUp)
                Cancel(releaseAgent: false);
            if (_isEscaping)
                EndEscape(releaseAgent: false);
        }

        private void Cancel(bool releaseAgent = true)
        {
            if (_warning != null)
                _warning.Hide();
            _warning = null;
            EndWindup(releaseAgent);
        }

        private void EndWindup(bool releaseAgent = true)
        {
            _isWindingUp = false;
            if (releaseAgent)
                SetHolding(false);
            SetTint(Color.white);
            _cooldown = _interval;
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

        // ---------- Pure helpers (covered by EnemyHealerTests) ----------

        /// <summary>HP restored to a target: a share of its max HP, at least 1, one decimal.</summary>
        public static float HealAmount(float targetMax, float fraction) =>
            Mathf.Max(1f, Mathf.Round(targetMax * fraction * 10f) / 10f);

        /// <summary>Whether <paramref name="target"/> should be healed by <paramref name="healer"/>.</summary>
        public static bool IsHealTarget(EnemyHealth target, EnemyHealth healer) =>
            target != null && target != healer && target.Current > 0f && target.Current < target.Max
            && target.GetComponent<BossBrain>() == null;

        /// <summary>
        /// Fills <paramref name="result"/> with the enemies to heal around <paramref name="center"/>. Enemies have
        /// colliders on mixed layers and several per body, so all layers are queried and results are deduped.
        /// </summary>
        public static int CollectTargets(Vector2 center, float radius, EnemyHealth healer, List<EnemyHealth> result)
        {
            result.Clear();
            Seen.Clear();
            int count = Physics2D.OverlapCircle(center, radius, AllLayers, Buffer);
            for (int i = 0; i < count; i++)
            {
                EnemyHealth target = Buffer[i].GetComponentInParent<EnemyHealth>();
                if (IsHealTarget(target, healer) && Seen.Add(target))
                    result.Add(target);
            }
            Seen.Clear();
            return result.Count;
        }

        public void OnSpawn()
        {
            _isWindingUp = false;
            _isEscaping = false;
            _escapeCooldown = 0f;
            _warning = null;
            _cooldown = _interval;
            _repathTimer = 0f;
            if (_ai != null)
                _ai.simulateMovement = true;
            SetHolding(false);
        }

        public void OnDespawn()
        {
            if (_isWindingUp)
                Cancel();
            if (_isEscaping)
                EndEscape(releaseAgent: true);
        }
    }
}
