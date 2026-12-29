using System.Collections.Generic;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Perk;
using CodeBase.StaticData.Enemy;
using CodeBase.StaticData.Perk;
using CodeBase.Weapon;
using UnityEngine;

namespace CodeBase.Player
{
    /// <summary>
    /// The Vengeance perk on the hero: an enemy's hit charges the next attack, and the weapon glows while it is charged.
    /// The price of a deal is not a hit. The weapons ask <see cref="ConsumeFactor"/> once per swing or shot.
    /// </summary>
    [RequireComponent(typeof(PlayerHealth))]
    public class Vengeance : MonoBehaviour
    {
        // Names of the weapon parts in the heroes' puppets.
        private const string SwordPart = "Sword";
        private const string BowPart = "Bow";
        private const float PulsesPerSecond = 3f;
        private static readonly Color Glow = new Color(1f, 0.32f, 0.22f, 1f);

        private readonly VengeanceCharge _charge = new VengeanceCharge();
        private readonly List<SpriteRenderer> _blades = new List<SpriteRenderer>();
        private readonly List<Color> _usualColors = new List<Color>();
        private PlayerHealth _health;
        private IPerkService _perkService;
        private bool _isGlowing;

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _perkService = AllServices.Container.Single<IPerkService>();
        }

        private void OnEnable() => _health.HitTaken += OnHitTaken;

        private void OnDisable() => _health.HitTaken -= OnHitTaken;

        /// <summary>Damage factor of the attack that starts now; the charge is spent.</summary>
        public float ConsumeFactor() =>
            _charge.TryConsume(Time.time) ? 1f + _perkService.GetValue(PerkId.Vengeance) / 100f : 1f;

        private void OnHitTaken(EnemyTypeId attacker, float hpLost)
        {
            if (_perkService.Has(PerkId.Vengeance))
                _charge.OnHit(Time.time);
        }

        private void LateUpdate()
        {
            bool isCharged = _charge.IsCharged(Time.time);
            if (isCharged && !_isGlowing)
                CollectBlades();

            if (isCharged)
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * PulsesPerSecond * 2f * Mathf.PI);
                for (int i = 0; i < _blades.Count; i++)
                    _blades[i].color = Color.Lerp(_usualColors[i], Glow, pulse);
            }
            else if (_isGlowing)
            {
                for (int i = 0; i < _blades.Count; i++)
                    _blades[i].color = _usualColors[i];
            }

            _isGlowing = isCharged;
        }

        private void CollectBlades()
        {
            _blades.Clear();
            _usualColors.Clear();
            foreach (SpriteRenderer part in GetComponentsInChildren<SpriteRenderer>(true))
            {
                // The old art of the hero stays under the new one and is switched off.
                if (part.forceRenderingOff || (part.name != SwordPart && part.name != BowPart)) continue;

                _blades.Add(part);
                _usualColors.Add(part.color);
            }
        }
    }
}
