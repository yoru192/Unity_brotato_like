using UnityEngine;

namespace CodeBase.Weapon.ArrowWeapon
{
    public class ProjectileVisual : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _sprite;
        [SerializeField] private Transform _shadow;

        [Header("Shadow")]
        [Tooltip("Масштаб тіні коли снаряд на землі (t=0 або t=1).")]
        [SerializeField] private float _shadowMaxScale = 1f;
        [Tooltip("Масштаб тіні на піку дуги (t=0.5).")]
        [SerializeField] private float _shadowMinScale = 0.3f;

        private TrailRenderer[] _trails;
        private float _arcHeight;
        private Vector3 _lastRealPosition;
        public void Initialize(float arcHeight, Vector3 flightDirection, bool clearTrails = true)
        {
            _arcHeight = arcHeight;
            _lastRealPosition = transform.position;
            // Снаряд із пулу: інакше слід тягнеться від місця, де він влучив минулого разу.
            _trails ??= GetComponentsInChildren<TrailRenderer>(true);
            if (clearTrails)
            {
                foreach (TrailRenderer trail in _trails)
                    trail.Clear();
            }

            // Перший кадр малюється ще до UpdateArc: без цього стріла на мить дивиться праворуч.
            Face(flightDirection);
        }
        public void UpdateArc(float t, Vector3 realPosition, Vector3 flightDirection)
        {
            float arcOffset = Mathf.Sin(t * Mathf.PI) * _arcHeight;
            
            _sprite.position = realPosition + new Vector3(0f, arcOffset, 0f);

            _shadow.position = realPosition;
            
            Vector3 horizontalDelta = realPosition - _lastRealPosition;
            Face(horizontalDelta);
            
            float shadowScale = Mathf.Lerp(_shadowMaxScale, _shadowMinScale, Mathf.Sin(t * Mathf.PI));
            _shadow.localScale = new Vector3(shadowScale, shadowScale, 1f);

            _lastRealPosition = realPosition;
        }

        private void Face(Vector3 direction)
        {
            if (direction.sqrMagnitude <= 0.00001f) return;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            _sprite.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}