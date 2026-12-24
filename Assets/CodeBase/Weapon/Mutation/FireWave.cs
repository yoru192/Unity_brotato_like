using System.Collections.Generic;
using CodeBase.Common;
using CodeBase.Enemy;
using CodeBase.Logic;
using CodeBase.StaticData.Weapon;
using UnityEngine;

namespace CodeBase.Weapon.Mutation
{
    /// <summary>
    /// The Fire Dragon's wave (pooled). Flies straight, hits every enemy on its way once and stops at walls.
    /// At the last level it leaves a burning strip that hurts whoever stands in it.
    /// </summary>
    public class FireWave : MonoBehaviour
    {
        private const float TrailTickInterval = 0.5f;
        private static readonly int LengthId = Shader.PropertyToID("_Length");
        private static readonly int StrengthId = Shader.PropertyToID("_Strength");
        private static readonly List<Collider2D> QueryBuffer = new List<Collider2D>(64);

        [SerializeField] private SpriteRenderer _wave;
        [SerializeField] private SpriteRenderer _trail;
        [Tooltip("Length of the wave picture as a share of its width.")]
        [SerializeField] private float _lengthToWidth = 0.75f;
        [Tooltip("Width of the burning strip as a share of the wave's width.")]
        [SerializeField] private float _trailToWaveWidth = 0.6f;
        [Tooltip("The wave grows to full size and shrinks at the end over this distance.")]
        [SerializeField] private float _easeDistance = 1.5f;
        [SerializeField] private float _trailFadeDuration = 0.5f;

        private readonly HashSet<EnemyHealth> _hit = new HashSet<EnemyHealth>();
        private readonly HashSet<EnemyHealth> _burntThisTick = new HashSet<EnemyHealth>();

        // Enemy colliders lie on different layers, so the query takes all of them and filters by EnemyHealth.
        private ContactFilter2D _filter;
        private MaterialPropertyBlock _trailProperties;
        private WeaponMutationLevel _level;
        private Vector2 _origin;
        private Vector2 _direction;
        private float _range;
        private float _travelled;
        private float _damage;
        private bool _isCritical;
        private float _trailDamagePerSecond;
        private float _trailTimeLeft;
        private float _trailTickTimer;
        private bool _flying;

        private bool HasTrail => _level.trailDuration > 0f;

        private void Awake()
        {
            _filter = new ContactFilter2D { useTriggers = false };
            _trailProperties = new MaterialPropertyBlock();
        }

        public void Launch(Vector2 origin, Vector2 direction, WeaponMutationLevel level, float damage, bool isCritical,
            float trailDamagePerSecond)
        {
            _level = level;
            _origin = origin;
            _direction = direction;
            _damage = damage;
            _isCritical = isCritical;
            _trailDamagePerSecond = trailDamagePerSecond;
            _trailTimeLeft = level.trailDuration;
            _trailTickTimer = TrailTickInterval;
            _travelled = 0f;
            _flying = true;
            _hit.Clear();

            RaycastHit2D wall = Physics2D.Raycast(origin, direction, level.waveRange, PhysicsLayers.WallsMask);
            _range = wall.collider != null ? wall.distance : level.waveRange;

            transform.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.right, direction));
            _wave.enabled = true;
            _trail.enabled = HasTrail;
            UpdateVisual();
        }

        private void Update()
        {
            if (_level == null || Time.deltaTime <= 0f) return;

            if (_flying)
                Fly();
            else
                _trailTimeLeft -= Time.deltaTime;

            if (HasTrail)
                BurnTrail();

            if (!_flying && _trailTimeLeft <= 0f)
            {
                ObjectPoolManager.ReturnObjectToPool(gameObject, ObjectPoolManager.PoolType.Projectile);
                return;
            }

            UpdateVisual();
        }

        private void Fly()
        {
            float step = Mathf.Min(_level.waveSpeed * Time.deltaTime, _range - _travelled);
            float depth = _level.waveWidth * _lengthToWidth * 0.5f;

            // The strip covered this frame, not a point: a fast wave would jump over enemies.
            Vector2 center = _origin + _direction * (_travelled + (step - depth) * 0.5f);
            int count = Physics2D.OverlapBox(center, new Vector2(step + depth, _level.waveWidth),
                transform.eulerAngles.z, _filter, QueryBuffer);
            for (int i = 0; i < count; i++)
            {
                EnemyHealth health = QueryBuffer[i].GetComponentInParent<EnemyHealth>();
                if (health != null && _hit.Add(health))
                    health.TakeDamage(_damage, _isCritical);
            }

            QueryBuffer.Clear();

            _travelled += step;
            if (_travelled < _range - 0.001f) return;

            _flying = false;
            _wave.enabled = false;
        }

        private void BurnTrail()
        {
            _trailTickTimer -= Time.deltaTime;
            if (_trailTickTimer > 0f || _travelled <= 0f) return;
            _trailTickTimer += TrailTickInterval;

            _burntThisTick.Clear();
            int count = Physics2D.OverlapBox(_origin + _direction * (_travelled * 0.5f),
                new Vector2(_travelled, _level.waveWidth * _trailToWaveWidth), transform.eulerAngles.z, _filter,
                QueryBuffer);
            for (int i = 0; i < count; i++)
            {
                EnemyHealth health = QueryBuffer[i].GetComponentInParent<EnemyHealth>();
                if (health != null && _burntThisTick.Add(health))
                    health.TakeStatusDamage(EnemyShield.RoundDamage(_trailDamagePerSecond * TrailTickInterval),
                        DamageElement.Fire);
            }

            QueryBuffer.Clear();
        }

        private void UpdateVisual()
        {
            if (_flying)
            {
                float edge = Mathf.Min(_travelled, _range - _travelled) / _easeDistance;
                float size = _level.waveWidth * Mathf.Lerp(0.5f, 1f, edge);
                Place(_wave, _travelled - size * _lengthToWidth * 0.5f, size * _lengthToWidth, size);
            }

            if (!HasTrail) return;

            float length = Mathf.Max(_travelled, 0.01f);
            Place(_trail, length * 0.5f, length, _level.waveWidth * _trailToWaveWidth);
            _trailProperties.SetFloat(LengthId, length / (_level.waveWidth * _trailToWaveWidth));
            _trailProperties.SetFloat(StrengthId, Mathf.Clamp01(_trailTimeLeft / _trailFadeDuration));
            _trail.SetPropertyBlock(_trailProperties);
        }

        private void Place(SpriteRenderer quad, float forward, float length, float width)
        {
            Vector2 spriteSize = quad.sprite.bounds.size;
            quad.transform.position = _origin + _direction * forward;
            quad.transform.localScale = new Vector3(length / spriteSize.x, width / spriteSize.y, 1f);
        }
    }
}
