using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.Enemy
{
    public class CooldownIndicator : MonoBehaviour
    {
        private Animator _animator;
        private IAttackWithCooldown _attack;
        private Image _image;
        private ISettingsService _settings;

        private void Awake()
        {
            _animator = GetComponentInChildren<Animator>();
            _image = GetComponent<Image>();
            _settings = AllServices.Container.Single<ISettingsService>();
            
            // Any attack of the enemy (melee, ranger, charger) reports its cooldown through the interface.
            _attack = GetComponentInParent<IAttackWithCooldown>();
        }

        private void OnEnable()
        {
            _settings.Changed += ApplyVisibility;
            ApplyVisibility();

            if (_attack == null) return;
            _attack.OnCooldownStarted += OnCooldownStarted;
            _attack.OnCooldownEnded += OnCooldownEnded;
        }

        private void OnDisable()
        {
            _settings.Changed -= ApplyVisibility;

            if (_attack == null) return;
            _attack.OnCooldownStarted -= OnCooldownStarted;
            _attack.OnCooldownEnded -= OnCooldownEnded;
        }

        /// <summary>Only the picture is hidden: the animator keeps the state for when it is switched on again.</summary>
        private void ApplyVisibility() => _image.enabled = _settings.CooldownIndicators;

        private void OnCooldownStarted() => _animator.SetBool("IsCooldown", false);
        private void OnCooldownEnded() => _animator.SetBool("IsCooldown", true);
    }
}