using System.Collections.Generic;
using System.Linq;
using CodeBase.Common;
using CodeBase.Data;
using CodeBase.Enemy;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Audio;
using CodeBase.Infrastructure.Services.CritDamage;
using CodeBase.Infrastructure.Services.Deal;
using CodeBase.Infrastructure.Services.HeroGrowth;
using CodeBase.Infrastructure.Services.Perk;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.Infrastructure.Services.Vfx;
using CodeBase.StaticData.Vfx;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Logic;
using CodeBase.Player;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Perk;
using UnityEngine;

namespace CodeBase.Weapon
{
    public class MeleeWeapon : WeaponBase, IAttackColliderHandler, ISavedProgress
    {
        // Height above the hero's feet at which a swing's effect starts.
        private const float SwingHeight = 0.5f;

        private IAudioService _audioService;
        private IPerkService _perkService;
        private IDealService _deals;
        private IRelicService _relicService;
        private HeroRelics _relics;
        private IHeroGrowthService _heroGrowth;
        private IHealth _ownerHealth;
        private Vengeance _vengeance;
        private MeleeWeaponState _state;
        private Transform _attackOrigin;
        private float _attackAngle = 90f;
        private float _radius = 1.5f;
        private bool _isFullCircle;
        private float _circleRadiusFactor = 1f;

        private WeaponAnimator _animator;
        private float _cooldown;
        private float _currentCooldown;
        private bool _isAttacking;
        private float _swingFactor = 1f;

        private PolygonCollider2D _attackCollider;
        private readonly List<Collider2D> _triggeredTargets = new();
        private readonly List<Collider2D> _hitBuffer = new();
        private float _damage;
        private ICritDamageService _critDamageService;
        private int _critChance;
        private float _critRate;

        /// <summary>
        /// Raised at the moment of the hit, before the damage: where the swing is and the direction to the nearest target.
        /// </summary>
        public event System.Action<Vector2, Vector2> Swung;

        /// <summary>Raised after the blade's own hit, with the number of enemies it hit.</summary>
        public event System.Action<int> SwingLanded;

        /// <summary>Multiplier on the pause between swings (a transformation's trade-off).</summary>
        public float CooldownFactor { get; set; } = 1f;

        /// <summary>Middle of the full circle around the hero (see <see cref="SetFullCircle"/>).</summary>
        public Vector2 CircleCenter => (Vector2)transform.root.position + Vector2.up * SwingHeight;

        /// <summary>Radius of the full circle around the hero, with the Wide Swing perk.</summary>
        public float CircleRadius => FullCircleRadius(_radius * _circleRadiusFactor, WideSwingBonus());

        /// <summary>Multiplier on the blade's own hit (a transformation's trade-off).</summary>
        public float DirectDamageFactor { get; set; } = 1f;

        /// <summary>Damage of this run's weapon plus what the hero's level gives. Every hit reads this one.</summary>
        public int AttackDamage => Damage + Mathf.RoundToInt(_heroGrowth.GetValue(HeroGrowthStat.Damage));

        /// <summary>Without the hero's level: this one is stored in the progress.</summary>
        public int Damage
        {
            get => (int)(_state?.weaponDamage ?? _damage);
            set
            {
                if(_state != null && _state.weaponDamage != value)
                    _state.weaponDamage = value;
            }
        }

        public float Cooldown
        {
            get => _state?.weaponCooldown ?? _cooldown;
            set
            {
                if(_state != null && _state.weaponCooldown != value)
                    _state.weaponCooldown = value;
            }
        }

        public void Construct(int damage, float cooldown, float radius, float attackAngle, int critChance,
            float critRate, ICritDamageService critDamageService)
        {
            _damage = damage;
            _cooldown = cooldown;
            _radius = radius;
            _attackAngle = attackAngle;
            _critChance = critChance;
            _critRate = critRate;
            _critDamageService = critDamageService;

            // Awake (де колайдер створюється з типовими значеннями) спрацьовує раніше за Construct,
            // тому перебудовуємо сектор уже зі справжніми радіусом і кутом зброї.
            GenerateSectorCollider();
        }

        /// <summary>Every swing hits all the way round the hero instead of a sector in front.</summary>
        public void SetFullCircle(float radiusFactor)
        {
            _isFullCircle = true;
            _circleRadiusFactor = radiusFactor;
            GenerateSectorCollider();
        }

        /// <summary>A full circle cannot get wider, so there the Wide Swing degrees add reach: +360 would double it.</summary>
        public static float FullCircleRadius(float radius, float wideSwingDegrees) =>
            radius * (1f + wideSwingDegrees / 360f);

        private void Awake()
        {
            _audioService = AllServices.Container.Single<IAudioService>();
            _perkService = AllServices.Container.Single<IPerkService>();
            _deals = AllServices.Container.Single<IDealService>();
            _relicService = AllServices.Container.Single<IRelicService>();
            _relics = GetComponentInParent<HeroRelics>();
            _heroGrowth = AllServices.Container.Single<IHeroGrowthService>();
            if (_perkService != null)
                _perkService.Changed += GenerateSectorCollider;
            _ownerHealth = GetComponentInParent<IHealth>();
            _vengeance = GetComponentInParent<Vengeance>();
            _animator = GetComponentInParent<WeaponAnimator>();
            if (_animator?.AnimationEvents != null)
            {
                _animator.AnimationEvents.OnCustomEvent -= OnAnimationEvent;
                _animator.AnimationEvents.OnCustomEvent += OnAnimationEvent;
            }
            _attackOrigin = transform.root.GetComponentInChildren<AttackColliderTrigger>().transform;
            var layerMask = PhysicsLayers.HittableMask;

            _attackCollider = _attackOrigin.gameObject.AddComponent<PolygonCollider2D>();
            _attackCollider.isTrigger = true;

            var trigger = _attackOrigin.gameObject.AddComponent<AttackColliderTrigger>();
            trigger.Initialize(this, layerMask);

            GenerateSectorCollider();
        }

        private void Update()
        {
            UpdateCooldown();

            if (CanAttack() && _triggeredTargets.Count > 0)
                StartAttack();
        }

        public void OnTargetEnter(Collider2D other)
        {
            if (!_triggeredTargets.Contains(other))
                _triggeredTargets.Add(other);
        }

        public void OnTargetExited(Collider2D other) =>
            _triggeredTargets.Remove(other);
        

        private void StartAttack()
        {
            _audioService?.PlaySfx(AudioClipId.SwordSwing);
            _animator?.PlayAttack();
            _isAttacking = true;
            _swingFactor = _vengeance != null ? _vengeance.ConsumeFactor() : 1f;
        }

        /// <summary>Damage with the level and the relics, without perks, deals and crits.</summary>
        public float RelicDamage => WithRelics(AttackDamage);

        private float WithRelics(float damage) => _relics != null ? _relics.ModifyDamage(damage) : damage;

        private float ApllyCritDamage() =>
            _critDamageService.GetCritDamage(
                _deals.RollDamage(WithRelics(PerkDamage.WithBerserk(AttackDamage, _perkService, _ownerHealth))), _critChance, _critRate);

        /// <summary>Damage of one hit of the current swing with perks and a crit roll, without DirectDamageFactor.</summary>
        public float RollDamage(out bool isCritical)
        {
            float damage = Scaled(ApllyCritDamage(), _swingFactor);
            isCritical = _critDamageService.LastHitWasCritical;
            return damage;
        }

        private float RollDirectDamage() => Scaled(ApllyCritDamage(), DirectDamageFactor * _swingFactor);

        private static float Scaled(float damage, float factor) =>
            factor == 1f ? damage : EnemyShield.RoundDamage(damage * factor);

        // Call while _hitBuffer is filled.
        private void RaiseSwung()
        {
            if (Swung == null) return;

            // Enemies gather around the hero's pivot (the feet), so the direction is measured from there. From the
            // middle of the body every close enemy would be "below".
            Vector2 pivot = transform.root.position;
            Vector2 direction = _attackOrigin.right;
            float nearest = float.MaxValue;
            foreach (Collider2D target in _hitBuffer)
            {
                if (target == null) continue;

                Vector2 toTarget = (Vector2)target.bounds.center - pivot;
                float distance = toTarget.sqrMagnitude;
                if (distance >= nearest || distance < 0.0001f) continue;

                nearest = distance;
                direction = toTarget;
            }

            Swung.Invoke(pivot + Vector2.up * SwingHeight, direction.normalized);
        }

        private void OnAttackHit()
        {
            if (!_isAttacking) return;
            // Копія в багаторазовий буфер: смерть цілі під час удару змінює _triggeredTargets.
            _hitBuffer.Clear();
            _hitBuffer.AddRange(_triggeredTargets);

            RaiseSwung();

            int targetsHit = 0;

            foreach (Collider2D target in _hitBuffer)
            {
                if (target == null) continue;

                IHealth health = target.GetComponentInParent<IHealth>();
                if (health == null || health.Current <= 0) continue;

                health.TakeDamage(RollDirectDamage());
                targetsHit++;
            }

            _hitBuffer.Clear();

            ApplyVampirism(targetsHit);

            SwingLanded?.Invoke(targetsHit);
        }

        /// <summary>Перк Vampirism: замах, що влучив у двох або більше ворогів, лікує власника.</summary>
        private void ApplyVampirism(int targetsHit)
        {
            if (_ownerHealth == null) return;

            float heal = PerkDamage.VampirismHeal(_perkService, targetsHit);
            if (heal <= 0f || _ownerHealth.Current <= 0f || _ownerHealth.Current >= _ownerHealth.Max) return;

            _ownerHealth.Current = Mathf.Min(_ownerHealth.Current + heal, _ownerHealth.Max);

            IVfxService vfx = AllServices.Container.Single<IVfxService>();
            if (vfx != null)
                vfx.PlayFollowing(VfxId.VampirismHeal, transform.root);
        }

        /// <summary>Кут атаки з урахуванням перку Wide Swing, не більше повного кола.</summary>
        private float EffectiveAttackAngle()
        {
            return _isFullCircle ? 360f : Mathf.Clamp(_attackAngle + WideSwingBonus(), 1f, 360f);
        }

        private float WideSwingBonus() => _perkService != null ? _perkService.GetValue(PerkId.WideSwing) : 0f;

        private void OnAttackEnded()
        {
            _currentCooldown = Cooldown * CooldownFactor * RelicRules.AttackCooldown(_relicService);
            _isAttacking = false;
        }
        

        private void UpdateCooldown()
        {
            if (_currentCooldown > 0f)
                _currentCooldown -= Time.deltaTime;
        }

        private bool CanAttack() => !_isAttacking && _currentCooldown <= 0f;

        private void OnAnimationEvent(string eventName)
        {
            switch (eventName)
            {
                case AnimationEventNames.Hit:       OnAttackHit();   break;
                case AnimationEventNames.AttackEnd: OnAttackEnded(); break;
            }
        }

        private void OnDestroy()
        {
            if (_animator?.AnimationEvents != null)
                _animator.AnimationEvents.OnCustomEvent -= OnAnimationEvent;

            if (_perkService != null)
                _perkService.Changed -= GenerateSectorCollider;
        }

        private void GenerateSectorCollider()
        {
            if (_attackCollider == null) return;

            float angle = EffectiveAttackAngle();
            bool fullCircle = angle >= 360f;
            float radius = _isFullCircle ? CircleRadius : _radius;

            // The attack origin stands in front of the hero; a transformation's circle goes around the hero.
            _attackCollider.offset = _isFullCircle
                ? (Vector2)_attackOrigin.InverseTransformPoint(CircleCenter)
                : Vector2.zero;

            // Більший кут — більше сегментів, щоб дуга лишалась гладкою.
            int segments = Mathf.Max(16, Mathf.CeilToInt(angle / 360f * 32f));
            float halfAngle = angle * 0.5f;
            float angleStep = angle / segments;

            // Сектор — це "віяло" від центру. Повне коло будуємо без центральної точки
            // і без дубля останньої точки, інакше полігон вироджується.
            var points = new List<Vector2>(segments + 2);
            if (!fullCircle)
                points.Add(Vector2.zero);

            int lastIndex = fullCircle ? segments - 1 : segments;
            for (int i = 0; i <= lastIndex; i++)
            {
                float currentAngle = (-halfAngle + angleStep * i) * Mathf.Deg2Rad;
                points.Add(new Vector2(
                    Mathf.Cos(currentAngle) * radius,
                    Mathf.Sin(currentAngle) * radius
                ));
            }

            _attackCollider.points = points.ToArray();
        }

        public void LoadProgress(PlayerProgress progress)
        {
            _state = progress.playerState.MeleeWeaponState;
            if (_state.weaponDamage == 0 && _damage > 0)
                _state.weaponDamage = _damage;
            if (_state.weaponCooldown == 0 && _cooldown > 0)
                _state.weaponCooldown = _cooldown;
        }

        public void UpdateProgress(PlayerProgress progress)
        {
            progress.playerState.MeleeWeaponState.weaponDamage = Damage;
            progress.playerState.MeleeWeaponState.weaponCooldown = Cooldown;
        }
    }
}