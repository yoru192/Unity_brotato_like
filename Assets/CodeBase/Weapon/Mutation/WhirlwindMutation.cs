using System.Collections.Generic;
using CodeBase.Enemy;
using CodeBase.Logic;
using CodeBase.StaticData.Weapon;
using UnityEngine;

namespace CodeBase.Weapon.Mutation
{
    /// <summary>
    /// Sword transformation: a slower swing all the way round the hero. Awakened, the storm keeps spinning around the
    /// hero for a while and cuts everyone in it.
    /// </summary>
    [RequireComponent(typeof(MeleeWeapon))]
    public class WhirlwindMutation : MonoBehaviour
    {
        private const float SpinDuration = 0.35f;
        private static readonly List<Collider2D> QueryBuffer = new List<Collider2D>(64);

        private readonly HashSet<EnemyHealth> _cutThisTick = new HashSet<EnemyHealth>();

        // Enemy colliders lie on different layers, so the query takes all of them and filters by EnemyHealth.
        private readonly ContactFilter2D _filter = new ContactFilter2D { useTriggers = false };
        private MeleeWeapon _sword;
        private WeaponMutationLevel _level;
        private GameObject _effectPrefab;
        private float _stormTimeLeft;
        private float _tickTimer;

        private void Awake() => _sword = GetComponent<MeleeWeapon>();

        private void OnEnable() => _sword.Swung += OnSwung;

        private void OnDisable() => _sword.Swung -= OnSwung;

        public void Construct(WeaponMutationLevel level, GameObject effectPrefab)
        {
            _level = level;
            _effectPrefab = effectPrefab;
            _sword.DirectDamageFactor = level.directDamageFactor;
            _sword.CooldownFactor = level.cooldownFactor;
            _sword.SetFullCircle(level.radiusFactor);
        }

        private void OnSwung(Vector2 origin, Vector2 direction)
        {
            if (_level == null) return;

            _stormTimeLeft = _level.stormDuration;
            _tickTimer = _level.stormTickInterval;

            GameObject effect = ObjectPoolManager.SpawnObject(_effectPrefab, _sword.CircleCenter, Quaternion.identity,
                ObjectPoolManager.PoolType.Projectile);
            effect.GetComponent<WhirlwindEffect>()
                .Play(_sword, Mathf.Max(SpinDuration, _level.stormDuration));
        }

        private void Update()
        {
            if (_stormTimeLeft <= 0f) return;

            _stormTimeLeft -= Time.deltaTime;
            _tickTimer -= Time.deltaTime;
            if (_tickTimer > 0f) return;

            _tickTimer += _level.stormTickInterval;
            Cut();
        }

        private void Cut()
        {
            _cutThisTick.Clear();
            int count = Physics2D.OverlapCircle(_sword.CircleCenter, _sword.CircleRadius, _filter, QueryBuffer);
            for (int i = 0; i < count; i++)
            {
                EnemyHealth health = QueryBuffer[i].GetComponentInParent<EnemyHealth>();
                if (health == null || health.Current <= 0f || !_cutThisTick.Add(health)) continue;

                float damage = _sword.RollDamage(out bool isCritical) * _level.stormDamageFactor;
                health.TakeDamage(EnemyShield.RoundDamage(damage), isCritical);
            }

            QueryBuffer.Clear();
        }
    }
}
