using CodeBase.Logic;
using UnityEngine;

namespace CodeBase.Enemy
{
    /// <summary>
    /// The Brood Queen's egg dropping onto its warning circle. Only a visual: <see cref="BossBrain"/> deals the
    /// damage when the warning ends. Returns to the pool by itself on landing.
    /// </summary>
    public class FallingEggVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _egg;
        [Tooltip("How long the fall is visible; before that the egg waits out of sight.")]
        [SerializeField] private float _fallDuration = 0.55f;
        [SerializeField] private float _fallHeight = 11f;
        [SerializeField] private float _spin = 50f;

        private float _timeLeft;

        /// <summary>Lands on this object's position after <paramref name="delay"/> seconds.</summary>
        public void Drop(float delay)
        {
            _timeLeft = delay;
            Pose();
        }

        /// <summary>Removes the egg early (the boss died before it landed).</summary>
        public void Hide()
        {
            if (gameObject.activeInHierarchy)
                ObjectPoolManager.ReturnObjectToPool(gameObject, ObjectPoolManager.PoolType.Projectile);
        }

        private void Update()
        {
            _timeLeft -= Time.deltaTime;
            if (_timeLeft <= 0f)
                Hide();
            else
                Pose();
        }

        private void Pose()
        {
            float left = _timeLeft / _fallDuration;
            _egg.enabled = left <= 1f;
            // Accelerates toward the ground.
            float height = Height(left) * _fallHeight;
            _egg.transform.localPosition = new Vector3(0f, height, 0f);
            _egg.transform.localRotation = Quaternion.Euler(0f, 0f, _spin * left);
        }

        /// <summary>Height as a fraction of the full fall, for the fraction of the fall that is <paramref name="left"/>.</summary>
        public static float Height(float left)
        {
            float passed = 1f - Mathf.Clamp01(left);
            return 1f - passed * passed;
        }
    }
}
