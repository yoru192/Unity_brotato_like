using System;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.CritDamage;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.Infrastructure.Services.Settings;
using CodeBase.Logic;
using CodeBase.UI.Elements;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CodeBase.Enemy
{
    public class EnemyHealth : MonoBehaviour, IHealth
    {
        [SerializeField] private float current;
        [SerializeField] private float max;
        [SerializeField] private GameObject damageNumberPrefab;
        [SerializeField] private Transform damageSpawnPoint;

        [Header("Розкид спавну")]
        [SerializeField] private float spawnOffsetX = 0.3f;
        [SerializeField] private float spawnOffsetY = 0.2f;

        private ICritDamageService _critDamageService;
        private ISettingsService _settings;
        private EnemyShield _shield;
        private IRelicService _relics;
        private bool _isBoss;

        public event Action HealthChanged;

        /// <summary>Ворог отримав урон: (величина урону, чи був це крит).</summary>
        public event Action<float, bool> Damaged;

        /// <summary>Some enemy lost health to a hit (not to burning).</summary>
        public static event Action AnyHit;

        public float Current { get => current; set => current = value; }
        public float Max { get => max; set => max = value; }

        /// <summary>Урон ігнорується (бос під час зміни фази). Скидає той, хто ввімкнув.</summary>
        public bool IsInvulnerable { get; set; }

        /// <summary>
        /// Multiplier on hit damage (<see cref="TakeDamage(float, bool)"/>): below 1 under a champion's Armor aura
        /// (<see cref="EnemyAuraBuffs"/>). Status damage ignores it, so clean-up kills still kill.
        /// </summary>
        public float DamageTakenMultiplier { get; set; } = 1f;

        /// <summary>The last damage was a critical hit: known when the enemy dies of it.</summary>
        public bool WasLastHitCritical { get; private set; }

        private void Awake()
        {
            _critDamageService = AllServices.Container.Single<ICritDamageService>();
            _settings = AllServices.Container.Single<ISettingsService>();
            _shield = GetComponent<EnemyShield>();
            _relics = AllServices.Container.Single<IRelicService>();
            _isBoss = GetComponent<BossBrain>() != null;
        }

        public bool IsChampion => TryGetComponent(out ChampionAura aura) && aura.IsActive;

        /// <summary>
        /// Урон без явної ознаки криту: беремо результат останнього кидка із сервісу.
        /// Коректно лише коли кидок і удар відбуваються одразу один за одним (меч).
        /// </summary>
        public void TakeDamage(float damage) =>
            TakeDamage(damage, _critDamageService != null && _critDamageService.LastHitWasCritical);

        public void TakeDamage(float damage, bool isCritical)
        {
            if (Current <= 0 || IsInvulnerable) return;

            if (DamageTakenMultiplier < 1f)
                damage = EnemyShield.RoundDamage(damage * DamageTakenMultiplier);

            bool blocked = false;
            if (_shield != null)
                damage = _shield.Filter(damage, out blocked);

            Vector3 spawnPos = GetSpawnPosition();

            WasLastHitCritical = isCritical;
            Current -= damage;
            if (RelicRules.Executes(_relics, Current, Max) && !_isBoss && !IsChampion)
                Current = 0f;

            DamageNumberKind kind = blocked ? DamageNumberKind.Blocked
                : isCritical ? DamageNumberKind.Critical
                : DamageNumberKind.Normal;
            SpawnDamageNumber(damage, spawnPos, kind);

            Damaged?.Invoke(damage, isCritical);
            if (damage > 0f)
                AnyHit?.Invoke();
            HealthChanged?.Invoke();
        }

        /// <summary>
        /// Урон від статус-ефекту (горіння тощо). На відміну від TakeDamage не шле подію Damaged,
        /// тому не викликає віддачу/тряску і не запускає нові ефекти "при ударі".
        /// <paramref name="element"/> задає колір цифри урону.
        /// </summary>
        public void TakeStatusDamage(float damage, DamageElement element)
        {
            if (Current <= 0 || IsInvulnerable) return;

            Vector3 spawnPos = GetSpawnPosition();

            WasLastHitCritical = false;
            Current -= damage;

            SpawnDamageNumber(damage, spawnPos, KindFor(element));
            HealthChanged?.Invoke();
        }

        /// <summary>Лікування (хілер): не вище Max, показує зелене "+N". Мертвих не лікує.</summary>
        public void Heal(float amount)
        {
            if (Current <= 0 || amount <= 0f) return;

            float restored = Mathf.Min(amount, Max - Current);
            if (restored <= 0f) return;

            Current += restored;
            SpawnDamageNumber(EnemyShield.RoundDamage(restored), GetSpawnPosition(), DamageNumberKind.Heal);
            HealthChanged?.Invoke();
        }

        /// <summary>Атака була спрямована на цього ворога, але промазала. HP не змінюється, крит не рахуємо.</summary>
        public void Miss()
        {
            if (Current <= 0) return;

            Vector3 spawnPos = GetSpawnPosition();
            SpawnDamageNumber(0f, spawnPos, DamageNumberKind.Miss);
        }

        private static DamageNumberKind KindFor(DamageElement element)
        {
            switch (element)
            {
                case DamageElement.Fire: return DamageNumberKind.Fire;
                case DamageElement.Frost: return DamageNumberKind.Frost;
                case DamageElement.Poison: return DamageNumberKind.Poison;
                default: return DamageNumberKind.Normal;
            }
        }

        private Vector3 GetSpawnPosition()
        {
            Vector3 basePos = damageSpawnPoint != null
                ? damageSpawnPoint.position
                : transform.position + Vector3.up * 1.5f;

            return basePos + new Vector3(
                Random.Range(-spawnOffsetX, spawnOffsetX),
                Random.Range(0f, spawnOffsetY),
                0f);
        }

        private void SpawnDamageNumber(float amount, Vector3 spawnPos, DamageNumberKind kind)
        {
            if (_settings != null && !_settings.DamageNumbers)
                return;
            if (damageNumberPrefab == null)
            {
                Debug.LogWarning("DamageNumber prefab не призначений!", this);
                return;
            }

            if (DamageNumberCanvas.Instance == null)
            {
                Debug.LogWarning("DamageNumberCanvas не знайдений у сцені!", this);
                return;
            }

            DamageNumber number = DamageNumberCanvas.Instance.Spawn(damageNumberPrefab, spawnPos);
            if (number != null)
                number.Initialize(amount, kind);
        }
    }
}
