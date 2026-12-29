using CodeBase.Enemy;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Deal;
using CodeBase.Logic;
using CodeBase.StaticData.Weapon;
using UnityEngine;

namespace CodeBase.Weapon.Mutation
{
    /// <summary>Sword transformation: every Nth swing also sends a wave of fire toward the nearest target.</summary>
    [RequireComponent(typeof(MeleeWeapon))]
    public class FireDragonMutation : MonoBehaviour
    {
        private MeleeWeapon _sword;
        private WeaponMutationLevel _level;
        private GameObject _wavePrefab;
        private int _swings;
        private IDealService _deals;

        private void Awake()
        {
            _sword = GetComponent<MeleeWeapon>();
            _deals = AllServices.Container.Single<IDealService>();
        }

        private void OnEnable() => _sword.Swung += OnSwung;

        private void OnDisable() => _sword.Swung -= OnSwung;

        public void Construct(WeaponMutationLevel level, GameObject wavePrefab)
        {
            _level = level;
            _wavePrefab = wavePrefab;
            _sword.DirectDamageFactor = level.directDamageFactor;
        }

        private void OnSwung(Vector2 origin, Vector2 direction)
        {
            if (_level == null || ++_swings < _level.swingsPerWave) return;
            _swings = 0;

            float damage = EnemyShield.RoundDamage(_sword.RollDamage(out bool isCritical) * _level.waveDamageFactor);

            GameObject wave = ObjectPoolManager.SpawnObject(_wavePrefab, origin, Quaternion.identity,
                ObjectPoolManager.PoolType.Projectile);
            wave.GetComponent<FireWave>()
                .Launch(origin, direction, _level, damage, isCritical,
                    _sword.AttackDamage * _deals.DamageFactor * _level.trailDamageFactor);
        }
    }
}
