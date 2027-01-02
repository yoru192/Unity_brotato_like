using System.Collections.Generic;
using CodeBase.Common;
using CodeBase.Data;
using CodeBase.Enemy;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Audio;
using CodeBase.Infrastructure.Services.CritDamage;
using CodeBase.Infrastructure.Services.HeroGrowth;
using CodeBase.Infrastructure.Services.Deal;
using CodeBase.Infrastructure.Services.Perk;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.Logic;
using CodeBase.Player;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Perk;
using CodeBase.Infrastructure.Services.PersistentProgress;
using UnityEngine;

namespace CodeBase.Weapon.ArrowWeapon
{
    public class ArrowAttack : WeaponBase, ISavedProgress
    {
        [Header("Miss Chance")]
        [Tooltip("Дистанція, на якій і ближче — 100% влучення (промах неможливий).")]
        [SerializeField] private float _guaranteedHitRadius = 3f;

        [Tooltip("Максимальний шанс промаху (%) на максимальній дистанції виявлення цілі (_detectionRadius).")]
        [Range(0f, 100f)]
        [SerializeField] private float _maxMissChance = 70f;

        [Header("Bow draw (visual)")]
        [Tooltip("Скільки до пострілу герой натягує лук. На темп стрільби не впливає.")]
        [SerializeField] private float _drawDuration = 0.45f;
        [Tooltip("Натягування не довше за цю частку перезарядки (для швидкої стрільби).")]
        [Range(0.1f, 1f)]
        [SerializeField] private float _maxDrawFraction = 0.6f;

        private const float TargetSearchInterval = 0.1f;

        // Спільний буфер для пошуку цілей: без алокації масиву на кожен запит.
        private static readonly List<Collider2D> TargetBuffer = new List<Collider2D>(64);

        private const int MaxExtraArrows = 8;

        // Точка відліку для сортування цілей; статична, щоб компаратор не захоплював змінні (без алокацій).
        private static Vector2 _sortOrigin;
        private static readonly System.Comparison<Collider2D> ByDistanceToSortOrigin = CompareByDistanceToSortOrigin;

        private ContactFilter2D _targetFilter;
        private IPerkService _perkService;
        private IDealService _deals;
        private IHeroGrowthService _heroGrowth;
        private IRelicService _relicService;
        private HeroRelics _relics;
        private IHealth _ownerHealth;
        private Vengeance _vengeance;
        private IAudioService _audioService;
        private State _state;
        private float _detectionRadius;
        private float _shootRate;
        private float _projectileMaxMoveSpeed;
        private float _damage;

        private ProjectileLauncher _launcher;
        private Transform _aimOrigin;
        private float _shootTimer;
        private float _shotFactor = 1f;
        private Transform _aimTarget;
        private float _aimSearchTimer;
        private int _hittableLayer;
        private int _critChance;
        private float _critRate;
        private ICritDamageService _critDamageService;

        /// <summary>Raised when the arrows leave the bow, with the direction to the nearest target.</summary>
        public event System.Action<Vector2> Shot;

        /// <summary>Raised for every arrow of a usual shot; true = it will miss.</summary>
        public event System.Action<bool> ArrowFired;

        /// <summary>0 = the bow is not being drawn, 1 = the shot is about to go.</summary>
        public float DrawProgress { get; private set; }
        public Vector2 AimDirection { get; private set; } = Vector2.right;

        /// <summary>Multiplier on the pause between shots (a transformation's trade-off).</summary>
        public float CooldownFactor { get; set; } = 1f;

        /// <summary>True while a shot leaves the bow that cannot miss and always crits (the Hawk Feather relic).</summary>
        public bool IsSureShot { get; private set; }

        private float Pause => Cooldown * CooldownFactor * RelicRules.AttackCooldown(_relicService);

        /// <summary>Replaces the flying arrows. Null = the usual shot.</summary>
        public ArrowShotHandler ShotHandler { get; set; }

        /// <summary>Multiplier on the arrow's damage (a transformation's trade-off).</summary>
        public float DirectDamageFactor { get; set; } = 1f;

        /// <summary>What the arrows do after a hit. Null = nothing special.</summary>
        public ProjectileHitHandler HitHandler { get; set; }

        /// <summary>Damage of this run's weapon plus what the hero's level gives. Every hit reads this one.</summary>
        public int AttackDamage => Damage + Mathf.RoundToInt(_heroGrowth.GetValue(HeroGrowthStat.Damage));

        /// <summary>Without the hero's level: this one is stored in the progress.</summary>
        public int Damage
        {
            get => (int)(_state?.ArrowWeaponState.weaponDamage ?? _damage);
            set
            {
                if (_state != null && _state.ArrowWeaponState.weaponDamage != value)
                    _state.ArrowWeaponState.weaponDamage = value;
            }
        }

        public float Cooldown
        {
            get => _state?.ArrowWeaponState.weaponCooldown ?? _shootRate;
            set
            {
                if (_state != null && _state.ArrowWeaponState.weaponCooldown != value)
                    _state.ArrowWeaponState.weaponCooldown = value;
            }
        }

        public void Construct(int damage, float shootRate, float projectileSpeed, float radius, int critChance,
            float critRate, ICritDamageService critDamageService)
        {
            _damage = damage;
            _shootRate = shootRate;
            _projectileMaxMoveSpeed = projectileSpeed;
            _detectionRadius = radius;
            _critChance = critChance;
            _critRate = critRate;
            _critDamageService = critDamageService;
        }

        private void Awake()
        {
            _audioService = AllServices.Container.Single<IAudioService>();
            _perkService = AllServices.Container.Single<IPerkService>();
            _deals = AllServices.Container.Single<IDealService>();
            _relicService = AllServices.Container.Single<IRelicService>();
            _relics = GetComponentInParent<HeroRelics>();
            _heroGrowth = AllServices.Container.Single<IHeroGrowthService>();
            _ownerHealth = GetComponentInParent<IHealth>();
            _vengeance = GetComponentInParent<Vengeance>();
            _launcher = GetComponent<ProjectileLauncher>();
            _hittableLayer = PhysicsLayers.HittableMask;
            _targetFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = _hittableLayer,
                useTriggers = Physics2D.queriesHitTriggers
            };
            _shootTimer = _shootRate;
            // Не від самої зброї: вона в руці, яка рухається разом із натягуванням.
            WeaponAnimator body = GetComponentInParent<WeaponAnimator>();
            _aimOrigin = body != null ? body.transform : transform;
        }

        private void Update()
        {
            _shootTimer -= Time.deltaTime;
            if (_shootTimer > 0f)
            {
                UpdateDraw();
                return;
            }

            DrawProgress = 0f;

            // Перк MultiShot: додаткові стріли летять у наступних за близькістю ворогів.
            int arrows = 1 + ExtraArrows();

            int targetCount = CollectTargets(sortByDistance: arrows > 1);
            if (targetCount == 0)
            {
                // Цілей немає — не скануємо фізику щокадру, а пробуємо знову через короткий інтервал.
                _shootTimer = TargetSearchInterval;
                return;
            }

            _shootTimer = Pause;
            IsSureShot = _relics != null && _relics.TakeSureShot();
            _shotFactor = _vengeance != null ? _vengeance.ConsumeFactor() : 1f;

            if (ShotHandler != null)
            {
                AimAt(ShotHandler.Shoot(TargetBuffer, targetCount, arrows));
            }
            else
            {
                AimAt(TargetBuffer[0].transform.position);

                // Якщо ворогів менше, ніж стріл, зайві стріли йдуть по колу в тих самих ворогів.
                for (int i = 0; i < arrows; i++)
                    ShootAt(TargetBuffer[i % targetCount].transform, i);
            }

            IsSureShot = false;
            TargetBuffer.Clear();
            _audioService?.PlaySfx(AudioClipId.ArrowShoot);
            Shot?.Invoke(AimDirection);
        }

        // Лук натягується наприкінці перезарядки, якщо є в кого стріляти. Сам постріл обирає ціль заново.
        private void UpdateDraw()
        {
            float duration = Mathf.Min(_drawDuration, Pause * _maxDrawFraction);
            if (_shootTimer >= duration)
            {
                DrawProgress = 0f;
                _aimTarget = null;
                _aimSearchTimer = 0f;
                return;
            }

            _aimSearchTimer -= Time.deltaTime;
            if (_aimSearchTimer <= 0f)
            {
                _aimSearchTimer = TargetSearchInterval;
                _aimTarget = CollectTargets(sortByDistance: false) > 0 ? TargetBuffer[0].transform : null;
                TargetBuffer.Clear();
            }

            if (_aimTarget == null)
            {
                DrawProgress = 0f;
                return;
            }

            AimAt(_aimTarget.position);
            DrawProgress = Mathf.Clamp01(1f - _shootTimer / duration);
        }

        private void AimAt(Vector2 point)
        {
            Vector2 direction = point - (Vector2)_aimOrigin.position;
            if (direction.sqrMagnitude > 0.0001f)
                AimDirection = direction.normalized;
        }

        private int ExtraArrows()
        {
            if (_perkService == null) return 0;
            return Mathf.Clamp(_perkService.GetPicks(PerkId.MultiShot), 0, MaxExtraArrows);
        }

        /// <summary>
        /// Damage factor of an arrow of the current shot at this target.
        /// Ask during the shot: a rain lands when the bow may already be on the next one.
        /// </summary>
        /// <param name="index">0 is the usual arrow, the others come from Multishot.</param>
        public float ArrowFactor(int index, Vector2 target)
        {
            float factor = _shotFactor;
            if (index > 0)
                factor *= PerkDamage.ExtraArrowFactor(_perkService);
            if (_perkService != null)
                factor *= PointBlank.Factor(Vector2.Distance(transform.position, target),
                    _perkService.GetValue(PerkId.PointBlank));
            return factor;
        }

        private void ShootAt(Transform target, int index)
        {
            float distance = Vector2.Distance(transform.position, target.position);

            // t = 0 на _guaranteedHitRadius (і ближче), t = 1 на _detectionRadius.
            // Використовуємо його і для шансу промаху, і для того, наскільки сильно
            // відхиляється точка прильоту, якщо промах усе-таки станеться.
            float t = CalculateMissT(distance);
            bool isMiss = RollMiss(t);

            SpawnProjectile(target, isMiss, t, ArrowFactor(index, target.position));
            ArrowFired?.Invoke(isMiss);
        }

        private float CalculateMissT(float distance)
        {
            if (distance <= _guaranteedHitRadius)
                return 0f;

            return Mathf.InverseLerp(_guaranteedHitRadius, _detectionRadius, distance);
        }

        /// <param name="t">See <see cref="CalculateMissT"/>.</param>
        private float MissChance(float t) =>
            IsSureShot ? 0f : t * _maxMissChance * (1f - _heroGrowth.GetValue(HeroGrowthStat.Accuracy) / 100f);

        /// <summary>Miss chance (0..1) of a shot at this point: what a transformation without misses turns into scatter.</summary>
        public float MissShareAt(Vector2 point) =>
            Mathf.Clamp01(MissChance(CalculateMissT(Vector2.Distance(transform.position, point))) / 100f);

        /// <summary>Damage of one hit with perks, a crit roll and DirectDamageFactor.</summary>
        /// <param name="factor">What the shot itself adds (see <see cref="ArrowFactor"/>).</param>
        /// <param name="isSureShot">The hit belongs to a shot that was <see cref="IsSureShot"/>.</param>
        public float RollDamage(out bool isCritical, float factor = 1f, bool isSureShot = false)
        {
            float damage = ApplyCritDamage(isSureShot);
            isCritical = _critDamageService.LastHitWasCritical;
            factor *= DirectDamageFactor;
            return factor == 1f ? damage : EnemyShield.RoundDamage(damage * factor);
        }

        private bool RollMiss(float t)
        {
            float missChance = MissChance(t);
            if (missChance <= 0f)
                return false;

            int randomValue = Random.Range(0, 100);
            // randomValue < missChance -> потрапляємо у "промаховий" діапазон.
            return randomValue < missChance;
        }

        private float ApplyCritDamage(bool isSureShot) =>
            _critDamageService.GetCritDamage(
                _deals.RollDamage(WithRelics(PerkDamage.WithBerserk(AttackDamage, _perkService, _ownerHealth))),
                isSureShot ? 100 : _critChance, _critRate);

        private float WithRelics(float damage) => _relics != null ? _relics.ModifyDamage(damage) : damage;

        private void SpawnProjectile(Transform target, bool isMiss, float missSeverity, float damageFactor)
        {
            // При промаху урон не рахуємо взагалі — Projectile сам покаже "Miss!" через IHealth.Miss()
            // і відхилить точку прильоту (тим сильніше, чим більша missSeverity), замість накладання
            // нульового урону.
            // Крит кидається тут, а влучання станеться пізніше — тому ознаку криту везе сама стріла.
            bool isCritical = false;
            float damage = isMiss ? 0f : RollDamage(out isCritical, damageFactor, IsSureShot);

            _launcher.Launch(target, _projectileMaxMoveSpeed, damage, isMiss, missSeverity, isCritical, HitHandler);
        }

        /// <summary>
        /// Заповнює TargetBuffer ворогами в радіусі та повертає їх кількість. Найближчий завжди на позиції 0;
        /// із sortByDistance увесь буфер відсортовано від найближчого. Викликач має очистити буфер після себе.
        /// </summary>
        private int CollectTargets(bool sortByDistance)
        {
            Vector2 origin = transform.position;
            int count = Physics2D.OverlapCircle(origin, _detectionRadius, _targetFilter, TargetBuffer);
            if (count <= 1) return count;

            if (sortByDistance)
            {
                _sortOrigin = origin;
                TargetBuffer.Sort(ByDistanceToSortOrigin);
                return count;
            }

            int nearestIndex = 0;
            float minSqrDist = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                float sqrDist = ((Vector2)TargetBuffer[i].transform.position - origin).sqrMagnitude;
                if (sqrDist < minSqrDist)
                {
                    minSqrDist = sqrDist;
                    nearestIndex = i;
                }
            }

            if (nearestIndex != 0)
                (TargetBuffer[0], TargetBuffer[nearestIndex]) = (TargetBuffer[nearestIndex], TargetBuffer[0]);

            return count;
        }

        private static int CompareByDistanceToSortOrigin(Collider2D a, Collider2D b)
        {
            float distA = ((Vector2)a.transform.position - _sortOrigin).sqrMagnitude;
            float distB = ((Vector2)b.transform.position - _sortOrigin).sqrMagnitude;
            return distA.CompareTo(distB);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _detectionRadius);

            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, _guaranteedHitRadius);
        }

        public void LoadProgress(PlayerProgress progress)
        {
            _state = progress.playerState;
            if (_state.ArrowWeaponState.weaponDamage == 0 && _damage > 0)
                _state.ArrowWeaponState.weaponDamage = (int)_damage;
            if (_state.ArrowWeaponState.weaponCooldown == 0 && _shootRate > 0)
                _state.ArrowWeaponState.weaponCooldown = _shootRate;
        }

        public void UpdateProgress(PlayerProgress progress)
        {
            progress.playerState.ArrowWeaponState.weaponDamage = Damage;
            progress.playerState.ArrowWeaponState.weaponCooldown = Cooldown;
        }
    }
}