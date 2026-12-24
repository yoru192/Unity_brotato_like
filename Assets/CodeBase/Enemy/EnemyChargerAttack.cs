using System;
using Assets.FantasyMonsters.Common.Scripts;
using CodeBase.Common;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.HitFeel;
using CodeBase.Logic;
using CodeBase.Player;
using CodeBase.StaticData.Enemy;
using Pathfinding;
using UnityEngine;

namespace CodeBase.Enemy
{
    /// <summary>
    /// Charger: chases normally; when the attack is ready and the player is within <c>radius</c>, it stops and shows
    /// a lane on the ground (direction and length of the dash) while pulsing red, then dashes along it at
    /// <c>chargeSpeed</c> and hits the player once if it passes through them. After the dash it stands still for
    /// <c>chargeRecover</c> — the window to hit it back.
    /// The dash moves the stopped agent straight along the lane (<see cref="FollowerEntity.Move"/>) and casts ahead
    /// against the Walls layer, so it stops at rocks and the arena edge but runs through the player. (Driving it
    /// with a far destination + high max speed did not work: the agent waits for a new path and barely moves.)
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    [RequireComponent(typeof(EnemyDeath))]
    public class EnemyChargerAttack : MonoBehaviour, IAttackWithCooldown, IPoolable
    {
        private const float PulseFrequency = 5f;
        private const float HitShakeAmplitude = 0.2f;
        private const float HitShakeDuration = 0.15f;
        // First charge is ready this soon after spawning, so it charges on the way in instead of walking up first.
        private const float InitialCooldown = 0.6f;
        // Radius of the body cast ahead of the dash against obstacles, and the gap it keeps from them.
        private const float BodyRadius = 0.5f;
        private const float WallGap = 0.05f;

        private enum Phase
        {
            Chase,
            Windup,
            Dash,
            Recover,
        }

        public event Action OnCooldownStarted;
        public event Action OnCooldownEnded;

        [Tooltip("Plain white quad sprite for the warning lane.")]
        [SerializeField] private Sprite _laneSprite;
        [Tooltip("Unlit sprite material, so the lane is visible in the dark arena.")]
        [SerializeField] private Material _laneMaterial;

        private Transform _playerTransform;
        private PlayerHealth _playerHealth;
        private int _damage;
        private EnemyTypeId _typeId;
        private float _cooldown;
        private float _triggerRange;
        private float _windup;
        private float _dashSpeed;
        private float _dashDistance;
        private float _recover;
        private float _hitRadius;
        private float _laneWidth;
        private Color _color;

        private FollowerEntity _ai;
        private AIDestinationSetter _destinationSetter;
        private EnemyMover _mover;
        private Monster _monster;
        private EnemyDeath _death;
        private EnemyHitFeedback _hitFeedback;
        private IHitFeelService _hitFeel;

        private SpriteRenderer _laneArea;
        private SpriteRenderer _laneFill;

        private Phase _phase;
        public bool IsPreparing => _phase == Phase.Windup;
        public bool IsDashing => _phase == Phase.Dash;
        private float _timer;
        private float _cooldownTimer;
        private float _travelled;
        private readonly RaycastHit2D[] _wallHits = new RaycastHit2D[1];
        private ContactFilter2D _wallFilter;
        private Vector2 _direction;
        private bool _hasHit;
        private bool _isDead;

        // The agent's own position: the transform of a FollowerEntity lags behind it while it moves (by ~1.8 units
        // while chasing here), which aimed the lane and the dash past the player.
        private Vector2 Position => _ai != null ? (Vector2)_ai.position : (Vector2)transform.position;

        private EnemyAuraBuffs _buffs;

        public void Construct(Transform playerTransform, EnemyStaticData data)
        {
            _buffs = GetComponent<EnemyAuraBuffs>();
            _playerTransform = playerTransform;
            _playerHealth = playerTransform != null ? playerTransform.GetComponent<PlayerHealth>() : null;
            _damage = data.damage;
            _typeId = data.enemyTypeId;
            _cooldown = data.cooldown;
            _triggerRange = data.radius;
            _windup = data.chargeWindup;
            _dashSpeed = data.chargeSpeed;
            _dashDistance = data.chargeDistance;
            _recover = data.chargeRecover;
            _hitRadius = data.chargeHitRadius;
            _laneWidth = data.chargeLaneWidth;
            _color = data.chargeColor;
            _cooldownTimer = InitialCooldown;
        }

        private void Awake()
        {
            _ai = GetComponent<FollowerEntity>();
            _destinationSetter = GetComponent<AIDestinationSetter>();
            _mover = GetComponent<EnemyMover>();
            _monster = GetComponentInChildren<Monster>();
            _death = GetComponent<EnemyDeath>();
            _hitFeel = AllServices.Container.Single<IHitFeelService>();
            _wallFilter = new ContactFilter2D { useTriggers = false };
            _wallFilter.SetLayerMask(PhysicsLayers.WallsMask);
            CreateLane();
        }

        private void Start()
        {
            _death.OnDying += OnDying;
        }

        private void OnDestroy()
        {
            if (_death != null)
                _death.OnDying -= OnDying;
        }

        private void Update()
        {
            if (_isDead || _playerTransform == null)
                return;

            switch (_phase)
            {
                case Phase.Chase:
                    UpdateChase();
                    break;
                case Phase.Windup:
                    UpdateWindup();
                    break;
                case Phase.Dash:
                    UpdateDash();
                    break;
                case Phase.Recover:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f)
                        EnterChase();
                    break;
            }
        }

        private void UpdateChase()
        {
            if (_cooldownTimer > 0f)
            {
                _cooldownTimer -= EnemyAuraBuffs.AttackSpeed(_buffs);
                if (_cooldownTimer <= 0f)
                    OnCooldownEnded?.Invoke();
                return;
            }

            Vector2 toPlayer = (Vector2)_playerTransform.position - Position;
            if (toPlayer.sqrMagnitude <= _triggerRange * _triggerRange)
                EnterWindup();
        }

        private void EnterWindup()
        {
            // The visual trails the agent (FollowerEntity position smoothing) and stops following it while the
            // agent is held, so pull the agent back to where it is drawn: the lane, the sprite and the dash then
            // all start from the same point.
            if (_ai != null)
                _ai.Teleport(transform.position, false);

            Vector2 toPlayer = (Vector2)_playerTransform.position - Position;
            _phase = Phase.Windup;
            _timer = _windup;
            _direction = toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector2.right;
            SetHolding(true);
            if (_monster != null)
                _monster.SetState(MonsterState.Ready);
            ShowLane();
        }

        private void UpdateWindup()
        {
            _timer -= Time.deltaTime;
            float progress = 1f - Mathf.Clamp01(_timer / _windup);
            UpdateLaneFill(progress);
            SetTint(Color.Lerp(Color.white, Opaque(_color), 0.5f + 0.5f * Mathf.Sin(progress * _windup * PulseFrequency * Mathf.PI * 2f)));

            if (_timer <= 0f)
                EnterDash();
        }

        private void EnterDash()
        {
            _phase = Phase.Dash;
            _travelled = 0f;
            _hasHit = false;
            HideLane();
            SetTint(Color.white);

            // The agent stays stopped; the dash moves it directly. The destination only makes EnemyGFX face the
            // end of the lane.
            if (_destinationSetter != null)
                _destinationSetter.enabled = false;
            if (_ai != null)
                _ai.destination = Position + _direction * _dashDistance;
            if (_monster != null)
                _monster.SetState(MonsterState.Run);

            OnCooldownStarted?.Invoke();
        }

        private void UpdateDash()
        {
            float step = Mathf.Min(_dashSpeed * Time.deltaTime, _dashDistance - _travelled);
            Vector2 position = Position;

            bool hitWall = Physics2D.CircleCast(position, BodyRadius, _direction, _wallFilter, _wallHits, step) > 0;
            if (hitWall)
                step = Mathf.Max(0f, _wallHits[0].distance - WallGap);

            if (_ai != null)
                _ai.Move(_direction * step);
            else
                transform.position = position + _direction * step;
            _travelled += step;

            if (!_hasHit && _playerHealth != null &&
                ((Vector2)_playerTransform.position - Position).sqrMagnitude <= _hitRadius * _hitRadius)
            {
                _hasHit = true;
                _playerHealth.TakeDamage(_damage, _typeId);
                if (_hitFeel != null)
                    _hitFeel.Shake(HitShakeAmplitude, HitShakeDuration);
            }

            if (hitWall || _travelled >= _dashDistance - 0.001f)
                EnterRecover();
        }

        private void EnterRecover()
        {
            _phase = Phase.Recover;
            _timer = _recover;
            RestoreMovement();
            if (_ai != null)
                _ai.SearchPath();
            SetHolding(true);
            if (_monster != null)
                _monster.SetState(MonsterState.Idle);
        }

        private void EnterChase()
        {
            _phase = Phase.Chase;
            _cooldownTimer = _cooldown;
            SetHolding(false);
        }

        private void OnDying()
        {
            _isDead = true;
            HideLane();
            SetTint(Color.white);
            RestoreMovement();
            if (_ai != null)
                _ai.simulateMovement = true;
        }

        // Back to chasing the player at the normal speed (destination comes from the setter again).
        private void RestoreMovement()
        {
            if (_destinationSetter != null)
                _destinationSetter.enabled = true;
        }

        // Standing still: the agent does not move and EnemyMover does not override the animation. isStopped alone
        // only brakes smoothly (it drifted ~2.5 units and pulled the lane off the player), so the agent's own
        // movement is switched off completely; the dash moves it with FollowerEntity.Move.
        private void SetHolding(bool holding)
        {
            if (_ai != null)
            {
                _ai.isStopped = holding;
                _ai.simulateMovement = !holding;
            }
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

        // ---------- Warning lane ----------

        private void CreateLane()
        {
            var lane = new GameObject("ChargeLane");
            lane.transform.SetParent(transform, false);
            _laneArea = CreateLaneSprite(lane.transform, "Area", 0);
            _laneFill = CreateLaneSprite(lane.transform, "Fill", 1);
            lane.SetActive(false);
        }

        private SpriteRenderer CreateLaneSprite(Transform parent, string name, int order)
        {
            var spriteObject = new GameObject(name);
            spriteObject.transform.SetParent(parent, false);
            var sprite = spriteObject.AddComponent<SpriteRenderer>();
            sprite.sprite = _laneSprite;
            if (_laneMaterial != null)
                sprite.sharedMaterial = _laneMaterial;
            sprite.sortingOrder = order;
            return sprite;
        }

        private void ShowLane()
        {
            Transform lane = _laneArea.transform.parent;
            lane.gameObject.SetActive(true);
            lane.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
            lane.localPosition = Vector3.zero;

            Color area = _color;
            area.a *= 0.45f;
            _laneArea.color = area;
            _laneFill.color = _color;
            PlaceAlongLane(_laneArea.transform, 1f);
            UpdateLaneFill(0f);
        }

        private void UpdateLaneFill(float progress) => PlaceAlongLane(_laneFill.transform, progress);

        // Stretches a unit quad from the start of the lane to `fraction` of its length (the lane points along +X).
        private void PlaceAlongLane(Transform quad, float fraction)
        {
            float length = _dashDistance * fraction;
            Vector2 spriteSize = _laneSprite != null ? (Vector2)_laneSprite.bounds.size : Vector2.one;
            quad.localScale = new Vector3(length / spriteSize.x, _laneWidth / spriteSize.y, 1f);
            quad.localPosition = new Vector3(length * 0.5f, 0f, 0f);
        }

        private void HideLane()
        {
            if (_laneArea != null)
                _laneArea.transform.parent.gameObject.SetActive(false);
        }

        private static Color Opaque(Color color)
        {
            color.a = 1f;
            return color;
        }

        public void OnSpawn()
        {
            _isDead = false;
            _phase = Phase.Chase;
            _cooldownTimer = InitialCooldown;
            HideLane();
            RestoreMovement();
            if (_ai != null)
                _ai.simulateMovement = true;
        }

        public void OnDespawn()
        {
            HideLane();
            SetTint(Color.white);
            RestoreMovement();
        }
    }
}
