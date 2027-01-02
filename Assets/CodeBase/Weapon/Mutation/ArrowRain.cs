using System.Collections.Generic;
using CodeBase.Enemy;
using CodeBase.Logic;
using CodeBase.StaticData.Weapon;
using CodeBase.Weapon.ArrowWeapon;
using UnityEngine;

namespace CodeBase.Weapon.Mutation
{
    /// <summary>
    /// One rain of arrows (pooled): marks the ground, then every wave of arrows hits everyone inside the circle.
    /// </summary>
    public class ArrowRain : MonoBehaviour
    {
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int StrengthId = Shader.PropertyToID("_Strength");
        private static readonly List<Collider2D> QueryBuffer = new List<Collider2D>(64);

        [SerializeField] private SpriteRenderer _mark;
        [Tooltip("Inactive child copied for every arrow. The sprite points along +X.")]
        [SerializeField] private SpriteRenderer _arrowTemplate;
        [SerializeField] private int _arrowsPerWave = 8;
        [SerializeField] private float _arrowLength = 2.6f;
        [SerializeField] private float _fallHeight = 9f;
        [SerializeField] private float _fallDuration = 0.22f;
        [SerializeField] private float _stuckDuration = 0.45f;
        [Tooltip("Arrows of one wave land spread over this time around the hit.")]
        [SerializeField] private float _landingSpread = 0.1f;
        [SerializeField] private Vector2 _fallDirection = new Vector2(0.28f, -1f);
        [Tooltip("Above the characters while falling, under them once stuck in the ground.")]
        [SerializeField] private int _fallingOrder = 110;
        [SerializeField] private int _stuckOrder = 1;

        private struct Arrow
        {
            public SpriteRenderer Renderer;
            public Vector2 Landing;
            public float LandingTime;
        }

        private readonly List<Arrow> _arrows = new List<Arrow>();
        private readonly HashSet<EnemyHealth> _hitThisWave = new HashSet<EnemyHealth>();

        // Enemy colliders lie on different layers, so the query takes all of them and filters by EnemyHealth.
        private readonly ContactFilter2D _filter = new ContactFilter2D { useTriggers = false };
        private MaterialPropertyBlock _markProperties;
        private ArrowAttack _bow;
        private WeaponMutationLevel _level;
        private float _damageFactor = 1f;
        private float _elapsed;
        private int _wavesLanded;
        private bool _isSureShot;

        private float LastWaveTime => WaveTime(_level.rainWaves - 1);

        private void Awake() => _markProperties = new MaterialPropertyBlock();

        /// <param name="damageFactor">Weaker for the rains of Multishot.</param>
        public void Launch(ArrowAttack bow, WeaponMutationLevel level, float damageFactor)
        {
            _damageFactor = damageFactor;
            _bow = bow;
            _level = level;
            _elapsed = 0f;
            _wavesLanded = 0;
            _isSureShot = bow.IsSureShot;

            float markSize = level.rainRadius * 2f / _mark.sprite.bounds.size.x;
            _mark.transform.localScale = new Vector3(markSize, markSize, 1f);

            PlanArrows();
            Refresh();
        }

        private float WaveTime(int wave) => _level.rainDelay + _level.rainWaveInterval * wave;

        private void PlanArrows()
        {
            int needed = _arrowsPerWave * _level.rainWaves;
            Vector2 direction = _fallDirection.normalized;
            Quaternion rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.right, direction));
            float scale = _arrowLength / _arrowTemplate.sprite.bounds.size.x;

            while (_arrows.Count < needed)
            {
                SpriteRenderer copy = Instantiate(_arrowTemplate, transform);
                copy.transform.localRotation = rotation;
                copy.transform.localScale = new Vector3(scale, scale, 1f);
                copy.gameObject.SetActive(true);
                _arrows.Add(new Arrow { Renderer = copy });
            }

            for (int i = 0; i < _arrows.Count; i++)
            {
                Arrow arrow = _arrows[i];
                arrow.Renderer.enabled = false;
                arrow.Landing = Random.insideUnitCircle * (_level.rainRadius * 0.95f);

                // Arrows left over from a rain with more waves never appear.
                arrow.LandingTime = i < needed
                    ? WaveTime(i / _arrowsPerWave) + Random.Range(-0.5f, 0.5f) * _landingSpread
                    : float.MaxValue;
                _arrows[i] = arrow;
            }
        }

        private void Update()
        {
            if (_level == null) return;

            _elapsed += Time.deltaTime;
            while (_wavesLanded < _level.rainWaves && _elapsed >= WaveTime(_wavesLanded))
            {
                _wavesLanded++;
                HitEveryoneInside();
            }

            if (_elapsed >= LastWaveTime + _landingSpread + _stuckDuration)
            {
                ObjectPoolManager.ReturnObjectToPool(gameObject, ObjectPoolManager.PoolType.Projectile);
                return;
            }

            Refresh();
        }

        private void HitEveryoneInside()
        {
            if (_bow == null) return;

            _hitThisWave.Clear();
            int count = Physics2D.OverlapCircle(transform.position, _level.rainRadius, _filter, QueryBuffer);
            for (int i = 0; i < count; i++)
            {
                EnemyHealth health = QueryBuffer[i].GetComponentInParent<EnemyHealth>();
                if (health == null || health.Current <= 0f || !_hitThisWave.Add(health)) continue;

                float damage = _bow.RollDamage(out bool isCritical, _damageFactor, _isSureShot);
                health.TakeDamage(damage, isCritical);
            }

            QueryBuffer.Clear();
        }

        private void Refresh()
        {
            _markProperties.SetFloat(ProgressId, _level.rainDelay > 0f ? Mathf.Clamp01(_elapsed / _level.rainDelay) : 1f);
            _markProperties.SetFloat(StrengthId, 1f - Mathf.Clamp01((_elapsed - LastWaveTime) / _stuckDuration));
            _mark.SetPropertyBlock(_markProperties);

            Vector2 direction = _fallDirection.normalized;
            for (int i = 0; i < _arrows.Count; i++)
            {
                Arrow arrow = _arrows[i];
                float untilLanding = arrow.LandingTime - _elapsed;
                float sinceLanding = -untilLanding;
                bool visible = untilLanding < _fallDuration && sinceLanding < _stuckDuration;
                arrow.Renderer.enabled = visible;
                if (!visible) continue;

                bool falling = untilLanding > 0f;
                float height = falling ? untilLanding / _fallDuration * _fallHeight : 0f;

                // The tip is at the landing point, slightly inside the ground once stuck.
                float tail = _arrowLength * (falling ? 0.5f : 0.4f);
                arrow.Renderer.transform.localPosition = arrow.Landing - direction * (height + tail);
                arrow.Renderer.sortingOrder = falling ? _fallingOrder : _stuckOrder;

                Color color = arrow.Renderer.color;
                color.a = falling ? 1f : Mathf.Clamp01((_stuckDuration - sinceLanding) / (_stuckDuration * 0.5f));
                arrow.Renderer.color = color;
            }
        }
    }
}
