using System;
using System.Collections;
using System.Collections.Generic;
using Assets.FantasyMonsters.Common.Scripts;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Balance;
using CodeBase.Infrastructure.Services.Deal;
using CodeBase.Infrastructure.Services.HitFeel;
using CodeBase.Infrastructure.Services.Perk;
using CodeBase.Infrastructure.Services.ProgressService;
using CodeBase.Infrastructure.Services.RunLogging;
using CodeBase.Infrastructure.Services.Vfx;
using CodeBase.StaticData.Vfx;
using CodeBase.Logic;
using CodeBase.Player;
using CodeBase.Loot;
using CodeBase.StaticData.Enemy;
using CodeBase.StaticData.Perk;
using Pathfinding;
using UnityEngine;

namespace CodeBase.Enemy
{
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyDeath : MonoBehaviour
    {
        public EnemyHealth health;
        public event Action OnDying;

        [SerializeField] private float xpSpawnRadius = 2.5f;

        private IProgressService _progressService;
        private EnemyStaticData _enemyData;
        private IBalanceService _balanceService;
        private Monster _monster;
        private XpOrbSet _xpOrbSet;
        private Transform _playerTransform;

        private readonly List<Collider2D> _disabledOnDeath = new List<Collider2D>();
        private readonly List<Collider2D> _colliderBuffer = new List<Collider2D>();

        [Header("Перк Death Explosion")]
        [SerializeField] private float explosionRadius = 2.5f;
        [SerializeField] private float explosionDelay = 0.12f;
        [SerializeField] private float explosionShakeAmplitude = 0.12f;
        [SerializeField] private float explosionShakeDuration = 0.12f;

        private static readonly List<Collider2D> ExplosionBuffer = new List<Collider2D>(32);
        private static readonly HashSet<EnemyHealth> ExplosionVictims = new HashSet<EnemyHealth>();
        private static readonly ContactFilter2D ExplosionFilter = new ContactFilter2D { useTriggers = false };

        private IPerkService _perkService;
        private IDealService _deals;
        private IHitFeelService _hitFeel;
        private IVfxService _vfx;
        private HeroRelics _heroRelics;

        public bool IsConstructed { get; set; }

        /// <summary>
        /// Set before a clean-up kill (<see cref="Logic.EnemySpawner.KillAll"/> after the boss dies): the death
        /// skips on-death effects (Splitter children, Death Explosion). Reset when the enemy is re-enabled.
        /// </summary>
        public bool SuppressOnDeathEffects { get; set; }

        /// <summary>Multiplier on the XP and gold dropped (champions). Reset to 1 when the enemy is re-enabled.</summary>
        public float RewardMultiplier { get; set; } = 1f;

        private void Awake()
        {
            _perkService = AllServices.Container.Single<IPerkService>();
            _deals = AllServices.Container.Single<IDealService>();
            _hitFeel = AllServices.Container.Single<IHitFeelService>();
            _vfx = AllServices.Container.Single<IVfxService>();
        }

        public void Construct(IBalanceService balanceService, IProgressService progressService, EnemyStaticData enemyData, XpOrbSet xpOrbSet, Transform playerTransform)
        {
            _balanceService = balanceService;
            _progressService = progressService;
            _enemyData = enemyData;
            _xpOrbSet = xpOrbSet;
            _playerTransform = playerTransform;
            _heroRelics = playerTransform.GetComponent<HeroRelics>();

            _monster = GetComponentInChildren<Monster>();
            health.HealthChanged += HealthChanged;
        }

        private void OnEnable()
        {
            SetCollidersEnabled(true);
            SuppressOnDeathEffects = false;
            RewardMultiplier = 1f;

            if (IsConstructed)
            {
                _monster = GetComponentInChildren<Monster>();
                health.HealthChanged += HealthChanged;
            }
        }

        private void OnDisable()
        {
            health.HealthChanged -= HealthChanged;
        }

        private void HealthChanged()
        {
            if (health.Current <= 0)
                Die();
        }

        private void Die()
        {
            health.HealthChanged -= HealthChanged;
            // Before OnDying: the last kill can finish the fight.
            RunLog.Current?.EnemyKilled(_enemyData.enemyTypeId, XpReward());
            // The champion stops being one in OnDying.
            bool isChampion = health.IsChampion;
            OnDying?.Invoke();

            SpawnXpOrbs();
            _balanceService.AddBalance(Mathf.RoundToInt(_enemyData.balanceReward * RewardMultiplier * _deals.GoldFactor));
            if (_heroRelics != null && !SuppressOnDeathEffects)
                _heroRelics.OnEnemyKilled(isChampion, health.WasLastHitCritical);

            if (TryGetComponent<IAstarAI>(out var ai)) ai.isStopped = true;
            if (TryGetComponent<EnemyAttack>(out var attack)) attack.enabled = false;
            if (TryGetComponent<EnemyMover>(out var mover)) mover.enabled = false;
            if (TryGetComponent<EnemyRangerAttack>(out var ranger)) ranger.enabled = false;

            // Труп не повинен бути ціллю для зброї гравця, поки грає анімація смерті.
            SetCollidersEnabled(false);

            if (_vfx != null)
                _vfx.Play(VfxId.DeathStain, transform.position);

            _monster.Die();
            StartCoroutine(DestroyAfterAnimation());

            float explosionDamage = _perkService != null ? _perkService.GetValue(PerkId.DeathExplosion) : 0f;
            if (explosionDamage > 0f && !SuppressOnDeathEffects)
                StartCoroutine(ExplodeAfterDelay(explosionDamage));
        }

        /// <summary>
        /// Перк Death Explosion: труп вибухає і ранить ворогів поруч. Із затримкою — щоб ланцюгові вибухи
        /// йшли хвилею, а не всі в одному кадрі (і без рекурсії смертей).
        /// </summary>
        private IEnumerator ExplodeAfterDelay(float damage)
        {
            yield return new WaitForSeconds(explosionDelay);

            // У ворогів колайдери на різних шарах, тому шукаємо по всіх і відбираємо за EnemyHealth.
            int count = Physics2D.OverlapCircle(transform.position, explosionRadius, ExplosionFilter, ExplosionBuffer);

            ExplosionVictims.Clear();
            for (int i = 0; i < count; i++)
            {
                EnemyHealth victim = ExplosionBuffer[i].GetComponentInParent<EnemyHealth>();
                if (victim != null && victim != health)
                    ExplosionVictims.Add(victim);
            }
            ExplosionBuffer.Clear();

            // Ефект показуємо завжди, навіть якщо поруч нікого: гравець має бачити, що перк спрацював.
            if (_vfx != null)
                _vfx.Play(VfxId.DeathExplosion, transform.position);

            if (ExplosionVictims.Count == 0) yield break;

            // Копія в масив не потрібна: TakeDamage не змінює цей набір (смерті обробляються пізніше, зі своєю затримкою).
            foreach (EnemyHealth victim in ExplosionVictims)
                victim.TakeDamage(damage, false);
            ExplosionVictims.Clear();

            if (_hitFeel != null)
                _hitFeel.Shake(explosionShakeAmplitude, explosionShakeDuration);
        }

        private void SetCollidersEnabled(bool value)
        {
            if (value)
            {
                foreach (Collider2D col in _disabledOnDeath)
                    if (col != null) col.enabled = true;
                _disabledOnDeath.Clear();
                return;
            }

            GetComponentsInChildren(_colliderBuffer);
            foreach (Collider2D col in _colliderBuffer)
            {
                if (!col.enabled) continue;
                col.enabled = false;
                _disabledOnDeath.Add(col);
            }
            _colliderBuffer.Clear();
        }

        private int XpReward() => Mathf.RoundToInt(_enemyData.xpReward * RewardMultiplier);

        private void SpawnXpOrbs()
        {
            int remaining = XpReward();

            (int value, XpOrb prefab)[] denominations =
            {
                (XpOrbSet.LargeValue, _xpOrbSet.Large),
                (XpOrbSet.MediumValue, _xpOrbSet.Medium),
                (XpOrbSet.SmallValue, _xpOrbSet.Small),
            };

            foreach (var (value, prefab) in denominations)
            {
                if (prefab == null) continue;
                int count = remaining / value;
                remaining %= value;
                for (int i = 0; i < count; i++)
                    SpawnOrb(prefab, value);
            }
        }

        private void SpawnOrb(XpOrb prefab, int value)
        {
            Vector2 offset = UnityEngine.Random.insideUnitCircle * xpSpawnRadius;
            Vector2 pos = (Vector2)transform.position + offset;
            XpOrb orb = ObjectPoolManager.SpawnObject(prefab, pos, Quaternion.identity, ObjectPoolManager.PoolType.XpOrb);
            orb.Construct(value, _progressService, _playerTransform);
        }

        private IEnumerator DestroyAfterAnimation()
        {
            yield return null;

            var animator = _monster.Animator;
            while (true)
            {
                var state = animator.GetCurrentAnimatorStateInfo(0);
                if (state.IsName("Death") && state.normalizedTime >= 1f)
                    break;
                yield return null;
            }

            ObjectPoolManager.ReturnObjectToPool(gameObject, ObjectPoolManager.PoolType.Enemy);
        }
    }
}
