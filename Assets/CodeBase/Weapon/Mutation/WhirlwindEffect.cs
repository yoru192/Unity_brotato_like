using CodeBase.Logic;
using UnityEngine;

namespace CodeBase.Weapon.Mutation
{
    /// <summary>Spinning blades around the hero (pooled). Only a visual: the damage belongs to the sword.</summary>
    public class WhirlwindEffect : MonoBehaviour
    {
        private static readonly int StrengthId = Shader.PropertyToID("_Strength");

        [SerializeField] private SpriteRenderer _blades;
        [SerializeField] private float _openDuration = 0.1f;
        [SerializeField] private float _closeDuration = 0.2f;

        private MaterialPropertyBlock _properties;
        private MeleeWeapon _sword;
        private float _duration;
        private float _elapsed;

        private void Awake() => _properties = new MaterialPropertyBlock();

        public void Play(MeleeWeapon sword, float duration)
        {
            _sword = sword;
            _duration = duration;
            _elapsed = 0f;
            Refresh();
        }

        // After the hero has moved this frame.
        private void LateUpdate()
        {
            _elapsed += Time.deltaTime;
            if (_sword == null || _elapsed >= _duration)
            {
                _sword = null;
                ObjectPoolManager.ReturnObjectToPool(gameObject, ObjectPoolManager.PoolType.Projectile);
                return;
            }

            Refresh();
        }

        private void Refresh()
        {
            float open = Mathf.Clamp01(_elapsed / _openDuration);
            float close = Mathf.Clamp01((_duration - _elapsed) / _closeDuration);

            transform.position = _sword.CircleCenter;
            float size = _sword.CircleRadius * 2f * Mathf.Lerp(0.6f, 1f, open) / _blades.sprite.bounds.size.x;
            _blades.transform.localScale = new Vector3(size, size, 1f);
            _properties.SetFloat(StrengthId, close);
            _blades.SetPropertyBlock(_properties);
        }
    }
}
