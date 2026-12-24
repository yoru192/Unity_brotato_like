using System.Collections.Generic;
using CodeBase.Enemy;
using CodeBase.Logic;
using CodeBase.Player;
using CodeBase.StaticData.Enemy;
using UnityEngine;

namespace CodeBase.Weapon.ArrowWeapon
{
    public enum ProjectileTrackingMode
    {
        /// <summary>
        /// Летить у точку де ціль була на момент пострілу.
        /// </summary>
        FixedPoint,

        /// <summary>
        /// Наводиться на ціль протягом homingDuration секунд, потім летить прямо.
        /// </summary>
        HomingThenStraight,

        /// <summary>
        /// Tabletop-style: розраховує де буде ціль через flightDuration секунд
        /// і стріляє туди. Гравець може відійти — але якщо рухається рівномірно,
        /// снаряд влучить точно. Відчуття "розумного" ворога.
        /// </summary>
        PredictiveShot,
    }
    
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private ProjectileVisual _projectileVisual;

        [Header("Arc")]
        [Tooltip("Висота дуги у world units. 1-2 для малих снарядів, 3-5 для навісних.")]
        [SerializeField] private float _arcHeight = 2f;

        [Header("Tracking")]
        [SerializeField] private ProjectileTrackingMode _trackingMode = ProjectileTrackingMode.FixedPoint;

        [Tooltip("Тільки для HomingThenStraight: скільки секунд снаряд наводиться на ціль.")]
        [SerializeField] private float _homingDuration = 0.4f;

        [Tooltip("Тільки для PredictiveShot: кількість ітерацій уточнення передбачення. " +
                 "2-3 достатньо, більше — точніше але дорожче.")]
        [SerializeField] private int _predictionIterations = 3;

        [Header("Hit")]
        [Tooltip("Радіус спрацювання колізії (по реальній позиції / тіні).")]
        [SerializeField] private float _hitRadius = 0.5f;

        [Header("Miss")]
        [Tooltip("Радіус відхилення точки прильоту при промаху на мінімальній тяжкості промаху (missSeverity = 0).")]
        [SerializeField] private float _missOffsetMin = 0.6f;
        [Tooltip("Радіус відхилення точки прильоту при промаху на максимальній тяжкості промаху (missSeverity = 1).")]
        [SerializeField] private float _missOffsetMax = 2.2f;
        [Tooltip("Розкид (у частках від розрахованого радіусу), щоб відхил не був ідеально передбачуваним.")]
        [Range(0f, 0.5f)]
        [SerializeField] private float _missOffsetJitter = 0.15f;
        
        [Header("Bounce")]
        [Tooltip("Arc of a redirected projectile as a share of the shot's arc: bounces are short.")]
        [Range(0f, 1f)]
        [SerializeField] private float _bounceArcFactor = 0.35f;

        private readonly List<IHealth> _hitTargets = new List<IHealth>();
        private Transform _target;
        private float _damage;
        private float _maxSpeed;
        private bool _isMiss;
        private bool _isCritical;
        private Vector3 _missOffset;
        
        private Vector3 _startPoint;
        private Vector3 _fixedTargetPosition;
        private float _t;
        private float _flightDuration;
        
        private float _homingTimer;
        private bool _isHoming;
        
        private AnimationCurve _speedCurve;
        
        private Vector3 _targetVelocityAtShot;
        
        /// <summary>How many enemies this projectile has already hit.</summary>
        public int HitCount => _hitTargets.Count;

        public bool HasHit(IHealth target) => _hitTargets.Contains(target);

        /// <summary>Set after InitializeProjectile, which clears it.</summary>
        public ProjectileHitHandler HitHandler { get; set; }

        /// <summary>The enemy that fired it; null for the hero's arrows. Set after InitializeProjectile, which clears it.</summary>
        public EnemyTypeId? Attacker { get; set; }

        public void Launch() => Launch(_arcHeight, clearTrails: true);

        /// <summary>Sends the projectile on from where it is. A redirected projectile never misses.</summary>
        public void Redirect(Transform target, float damageFactor)
        {
            _target = target;
            _damage = EnemyShield.RoundDamage(_damage * damageFactor);
            _missOffset = Vector3.zero;
            _targetVelocityAtShot = VelocityOf(target);
            Launch(_arcHeight * _bounceArcFactor, clearTrails: false);
        }

        private void Launch(float arcHeight, bool clearTrails)
        {
            _t = 0f;
            _startPoint = transform.position;

            switch (_trackingMode)
            {
                case ProjectileTrackingMode.FixedPoint:
                    _fixedTargetPosition = _target != null ? _target.position + _missOffset : transform.position;
                    break;

                case ProjectileTrackingMode.HomingThenStraight:
                    _fixedTargetPosition = _target != null ? _target.position + _missOffset : transform.position;
                    _homingTimer = _homingDuration;
                    _isHoming = true;
                    break;

                case ProjectileTrackingMode.PredictiveShot:
                    _fixedTargetPosition = CalculatePredictedPosition();
                    break;
            }

            RecalculateFlightDuration();
            _projectileVisual.Initialize(arcHeight, _fixedTargetPosition - _startPoint, clearTrails);
        }

        private void Update()
        {
            UpdateHoming();
            AdvanceT();
            UpdateRealPosition();
            CheckArrival();
        }
        
        private Vector3 CalculatePredictedPosition()
        {
            if (_target == null) return transform.position;

            Vector3 predictedPosition = _target.position + _missOffset;

            for (int i = 0; i < _predictionIterations; i++)
            {
                float dist = Vector3.Distance(_startPoint, predictedPosition);
                float flightTime = dist / Mathf.Max(_maxSpeed, 0.001f);

                predictedPosition = _target.position + _targetVelocityAtShot * flightTime + _missOffset;
            }

            return predictedPosition;
        }
        
        private void UpdateHoming()
        {
            if (_trackingMode != ProjectileTrackingMode.HomingThenStraight) return;
            if (!_isHoming) return;

            _homingTimer -= Time.deltaTime;

            if (_target != null)
                _fixedTargetPosition = _target.position + _missOffset;

            if (_homingTimer <= 0f)
            {
                _isHoming = false;
                _fixedTargetPosition = _target != null ? _target.position + _missOffset : _fixedTargetPosition;

                _startPoint = transform.position;
                _t = 0f;
                RecalculateFlightDuration();
            }
        }
        
        private void AdvanceT()
        {
            float localSpeed = _speedCurve != null ? _speedCurve.Evaluate(_t) : 1f;
            _t += (localSpeed / _flightDuration) * Time.deltaTime;
            _t = Mathf.Clamp01(_t);
        }

        private void UpdateRealPosition()
        {
            Vector3 realPosition = Vector3.Lerp(_startPoint, _fixedTargetPosition, _t);
            transform.position = realPosition;
            _projectileVisual.UpdateArc(_t, realPosition, _fixedTargetPosition - _startPoint);
        }

        private void CheckArrival()
        {
            if (_t >= 1f ||
                Vector3.Distance(transform.position, _fixedTargetPosition) < _hitRadius)
            {
                if (ResolveImpact()) return;
                ObjectPoolManager.ReturnObjectToPool(gameObject, ObjectPoolManager.PoolType.Projectile);
            }
        }

        /// <summary>
        /// Наносить урон або, якщо цей постріл був промахом, показує "Miss!" без зміни HP.
        /// Для промаху дистанцію до реальної позиції цілі не перевіряємо — снаряд летів у зміщену
        /// точку саме для того, щоб не влучити, тож така перевірка тут недоречна.
        /// Повертає true, якщо снаряд полетів далі (HitHandler його перенаправив).
        /// </summary>
        private bool ResolveImpact()
        {
            if (_target == null) return false;

            IHealth health = _target.GetComponentInParent<IHealth>();
            if (health == null) return false;

            if (_isMiss)
            {
                health.Miss();
                return false;
            }

            if (Vector3.Distance(transform.position, _target.position) >= _hitRadius * 2f) return false;

            // A target that died on the way does not count as a hit, so the arrow does not bounce off a corpse.
            bool wasAlive = health.Current > 0f;
            if (Attacker.HasValue && health is PlayerHealth player)
                player.TakeDamage(_damage, Attacker.Value);
            else
                health.TakeDamage(_damage, _isCritical);
            if (!wasAlive || HitHandler == null) return false;

            _hitTargets.Add(health);
            return HitHandler.OnHit(this, health);
        }
        
        private void RecalculateFlightDuration()
        {
            float distance = Vector3.Distance(_startPoint, _fixedTargetPosition);
            if (distance < 0.001f) { _flightDuration = 0.01f; return; }

            float avgSpeed = 0f;
            const int samples = 10;
            for (int i = 0; i < samples; i++)
            {
                float s = i / (float)(samples - 1);
                avgSpeed += _speedCurve != null ? _speedCurve.Evaluate(s) : 1f;
            }
            avgSpeed = (avgSpeed / samples) * _maxSpeed;
            _flightDuration = avgSpeed > 0f ? distance / avgSpeed : 1f;
        }
        
        /// <param name="missSeverity">
        /// 0..1: наскільки "глибоко" постріл потрапив у зону промаху (0 — щойно за межею гарантованого
        /// влучання, 1 — на максимальній дистанції виявлення цілі). Впливає лише на радіус відхилення
        /// точки прильоту при <paramref name="isMiss"/> == true; на сам факт промаху не впливає.
        /// </param>
        public void InitializeProjectile(Transform target, float maxSpeed, float arcHeight, float damage,
            bool isMiss = false, float missSeverity = 0f, bool isCritical = false)
        {
            _hitTargets.Clear();
            HitHandler = null;
            Attacker = null;
            _isCritical = isCritical && !isMiss;
            _target = target;
            _maxSpeed = maxSpeed;
            _arcHeight = arcHeight;
            _damage = damage;
            _isMiss = isMiss;
            _missOffset = isMiss ? CalculateMissOffset(missSeverity) : Vector3.zero;
            _fixedTargetPosition = target.position + _missOffset;
            _speedCurve = null;
            
            _targetVelocityAtShot = VelocityOf(target);
        }

        private static Vector3 VelocityOf(Transform target)
        {
            Rigidbody2D body = target.GetComponentInParent<Rigidbody2D>();
            return body != null ? (Vector3)body.linearVelocity : Vector3.zero;
        }

        /// <summary>
        /// Випадковий зсув точки прильоту при промаху: кут — довільний, радіус росте разом із
        /// <paramref name="missSeverity"/> (далекі промахи "розлітаються" сильніше за близькі), плюс
        /// невеликий джиттер, щоб два постріли з однаковою severity не мазали однаково.
        /// </summary>
        private Vector3 CalculateMissOffset(float missSeverity)
        {
            float severity = Mathf.Clamp01(missSeverity);
            float baseRadius = Mathf.Lerp(_missOffsetMin, _missOffsetMax, severity);
            float radius = baseRadius * UnityEngine.Random.Range(1f - _missOffsetJitter, 1f + _missOffsetJitter);

            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            return new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
        }

        public void InitializeSpeedCurve(AnimationCurve speedCurve)
        {
            _speedCurve = speedCurve;
        }

        /// <summary>
        /// Летіти в точку цілі + зсув (віяло снарядів боса). На відміну від промаху, урон усе одно
        /// наноситься, якщо ціль опинилась у точці приземлення. Викликати між InitializeProjectile і Launch.
        /// </summary>
        public void SetAimOffset(Vector3 offset)
        {
            if (_isMiss) return;

            _missOffset = offset;
            _fixedTargetPosition = _target.position + offset;
        }
    }
}