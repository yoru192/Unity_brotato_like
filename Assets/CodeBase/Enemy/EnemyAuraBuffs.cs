using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.Logic;
using CodeBase.StaticData.Enemy;
using Pathfinding;
using UnityEngine;

namespace CodeBase.Enemy
{
    /// <summary>
    /// Buffs an enemy gets from champion auras around it (added by the factory). Each aura refreshes the buff a few
    /// times a second; it runs out <see cref="Linger"/> seconds after the enemy leaves the aura or the champion dies.
    /// Speed is applied as a multiplier on <see cref="IAstarAI.maxSpeed"/> (and removed the same way), damage taken
    /// through <see cref="EnemyHealth.DamageTakenMultiplier"/>, attack speed is read by the attacks themselves
    /// (<see cref="AttackSpeed"/>).
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyAuraBuffs : MonoBehaviour, IPoolable
    {
        public const float Linger = 0.5f;

        private EnemyHealth _health;
        private IAstarAI _ai;

        private float _hasteTime;
        private float _armorTime;
        private float _furyTime;
        private float _hasteMultiplier = 1f;
        private float _armorReduction;
        private float _furyMultiplier = 1f;
        private float _appliedSpeedMultiplier = 1f;
        private float _relicSpeedMultiplier = 1f;

        /// <summary>Multiplier for attack cooldown ticks (1 without the Fury aura).</summary>
        public float AttackSpeedMultiplier => _furyTime > 0f ? _furyMultiplier : 1f;

        public bool HasAny => _hasteTime > 0f || _armorTime > 0f || _furyTime > 0f;

        /// <summary>Cooldown seconds to subtract this frame for an enemy that may carry buffs.</summary>
        public static float AttackSpeed(EnemyAuraBuffs buffs) =>
            buffs != null ? Time.deltaTime * buffs.AttackSpeedMultiplier : Time.deltaTime;

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();
            _ai = GetComponent<IAstarAI>();
        }

        /// <summary>Called by a champion aura: keeps the buff for <see cref="Linger"/> more seconds.</summary>
        public void Refresh(ChampionAuraKind kind, ChampionStaticData data)
        {
            switch (kind)
            {
                case ChampionAuraKind.Haste:
                    _hasteMultiplier = data.hasteSpeedMultiplier;
                    _hasteTime = Linger;
                    break;
                case ChampionAuraKind.Armor:
                    _armorReduction = data.armorDamageReduction;
                    _armorTime = Linger;
                    break;
                case ChampionAuraKind.Fury:
                    _furyMultiplier = data.furyAttackSpeedMultiplier;
                    _furyTime = Linger;
                    break;
            }
            Apply();
        }

        private void Update()
        {
            if (!HasAny) return;

            _hasteTime -= Time.deltaTime;
            _armorTime -= Time.deltaTime;
            _furyTime -= Time.deltaTime;
            Apply();
        }

        private void Apply()
        {
            _health.DamageTakenMultiplier = _armorTime > 0f ? 1f - _armorReduction : 1f;
            SetSpeedMultiplier((_hasteTime > 0f ? _hasteMultiplier : 1f) * _relicSpeedMultiplier);
        }

        // Relative, so it stacks with the Frost slow (also relative) in any order.
        private void SetSpeedMultiplier(float multiplier)
        {
            if (Mathf.Approximately(multiplier, _appliedSpeedMultiplier)) return;

            if (_ai != null)
                _ai.maxSpeed *= multiplier / _appliedSpeedMultiplier;
            _appliedSpeedMultiplier = multiplier;
        }

        private void Clear()
        {
            _hasteTime = 0f;
            _armorTime = 0f;
            _furyTime = 0f;
            if (_health != null)
                _health.DamageTakenMultiplier = 1f;
            SetSpeedMultiplier(_relicSpeedMultiplier);
        }

        private void OnDisable() => Clear();

        public void OnSpawn()
        {
            // A boss sets its own speed (BossBrain).
            if (GetComponent<BossBrain>() == null)
                _relicSpeedMultiplier = RelicRules.EnemySpeed(AllServices.Container.Single<IRelicService>());
            Clear();
        }

        public void OnDespawn() => Clear();
    }
}
