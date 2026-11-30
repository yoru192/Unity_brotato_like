using System;
using System.Collections.Generic;
using Assets.FantasyMonsters.Common.Scripts;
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
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyHealer : MonoBehaviour, IAttackWithCooldown, IPoolable
    {
        private const float RepathInterval = 0.3f;
        private const float ScanInterval = 0.25f;
        private const float AllySearchRadius = 16f;
        private const float StandBehindAlly = 2f;
        private const float FleeDistance = 4f;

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

        public bool IsWindingUp => _isWindingUp;

        public void Construct(Transform player, EnemyStaticData data)
        {
            _player = player;
            _interval = data.healInterval;
            _windup = data.healWindup;
            _radius = data.healRadius;
            _fraction = data.healFraction;
            _keepAway = data.keepAwayDistance;
            _color = data.healColor;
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

            if (_isWindingUp)
            {
                UpdateWindup();
                return;
            }

            UpdateMovement();

            if (_cooldown > 0f)
            {
                _cooldown -= Time.deltaTime;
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
            _warning = null;
            _cooldown = _interval;
            _repathTimer = 0f;
            SetHolding(false);
        }

        public void OnDespawn()
        {
            if (_isWindingUp)
                Cancel();
        }
    }
}
