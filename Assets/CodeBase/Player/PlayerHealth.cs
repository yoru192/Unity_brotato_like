using System;
using CodeBase.Data;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Deal;
using CodeBase.Infrastructure.Services.HeroGrowth;
using CodeBase.Infrastructure.Services.Perk;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.Infrastructure.Services.Vfx;
using CodeBase.StaticData.Vfx;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Logic;
using CodeBase.StaticData;
using CodeBase.StaticData.Enemy;
using CodeBase.StaticData.Perk;
using CodeBase.StaticData.Hero;
using UnityEngine;

namespace CodeBase.Player
{
    public class PlayerHealth : MonoBehaviour, ISavedProgress, IHealth
    {
        public event Action HealthChanged;

        /// <summary>
        /// An enemy hit the hero and takes this much HP. Raised before the health changes: a deadly hit ends the run
        /// at once, and the run log would miss it.
        /// </summary>
        public event Action<EnemyTypeId, float> HitTaken;

        /// <summary><see cref="Heal"/> restored something.</summary>
        public event Action Healed;

        private HeroStaticData _playerData;
        private IPersistentProgressService _persistentProgressService;
        private IPerkService _perkService;
        private IHeroGrowthService _heroGrowth;
        private IDealService _deals;
        private IRelicService _relicService;
        private HeroRelics _relics;

        private void Awake()
        {
            _perkService = AllServices.Container.Single<IPerkService>();
            _heroGrowth = AllServices.Container.Single<IHeroGrowthService>();
            _deals = AllServices.Container.Single<IDealService>();
            _relicService = AllServices.Container.Single<IRelicService>();
        }

        public float Current
        {
            // Raw stored value: 0 means dead, not "uninitialized". Initial full health is set up
            // in LoadProgress for fresh progress, so 0 here never silently reads back as max.
            get => _persistentProgressService.Progress.playerState.currentHealth;
            set
            {
                if(!Mathf.Approximately(_persistentProgressService.Progress.playerState.currentHealth, value))
                {
                    _persistentProgressService.Progress.playerState.currentHealth = value;
                    HealthChanged?.Invoke();
                }
            }
        }
        public float Max
        {
            get => _persistentProgressService.Progress.playerState.maxHealth == 0 ? _playerData.maxHealth : _persistentProgressService.Progress.playerState.maxHealth;
            set => _persistentProgressService.Progress.playerState.maxHealth = value;
        }
        public void Construct(HeroStaticData playerData, IPersistentProgressService persistentProgressService)
        {
            _playerData = playerData;
            _persistentProgressService = persistentProgressService;
            _relics = GetComponent<HeroRelics>();
        }

        public void LoadProgress(PlayerProgress progress)
        {
            var state = progress.playerState;

            // Fresh progress (max never set) starts at full health. Otherwise keep the stored
            // values so a player who hit 0 stays dead instead of being revived to full.
            if (state.maxHealth <= 0f)
            {
                state.maxHealth = _playerData.maxHealth;
                state.currentHealth = _playerData.maxHealth;
            }

            HealthChanged?.Invoke();
        }

        public void UpdateProgress(PlayerProgress progress)
        {
            progress.playerState.currentHealth = Current;
            progress.playerState.maxHealth = Max;
        }
        
        

        /// <summary>
        /// Multiplier on all damage the hero takes (enemies are the only source): grows with the map row
        /// (<see cref="Infrastructure.Map.MapDifficulty"/>), set by the factory when the level's spawner is created.
        /// </summary>
        public float IncomingDamageMultiplier { get; set; } = 1f;

        /// <summary>A hit from a known enemy: the Game Over screen names the last one.</summary>
        public void TakeDamage(float damage, EnemyTypeId attacker)
        {
            if (Current <= 0)
                return;
            if (_relics != null && _relics.TryBlockHit())
                return;

            _persistentProgressService.Progress.runStats.RecordAttacker(attacker);
            HitTaken?.Invoke(attacker, Mathf.Min(Current, Incoming(damage)));
            TakeDamage(damage);
        }

        public void TakeDamage(float damage)
        {
            if(Current <= 0)
                return;

            damage = Incoming(damage);

            if (Current - damage <= 0 && TryUseSecondChance())
                return;

            Current -= damage;
            HealthChanged?.Invoke();
        }

        /// <summary>Healing in a fight. Never revives. Returns the HP really restored.</summary>
        public float Heal(float amount)
        {
            State state = _persistentProgressService.Progress.playerState;
            float before = state.currentHealth;
            if (before <= 0f || amount <= 0f) return 0f;

            state.Heal(amount);
            float restored = state.currentHealth - before;
            if (restored <= 0f) return 0f;

            HealthChanged?.Invoke();
            Healed?.Invoke();
            return restored;
        }

        /// <summary>What is left of a hit after the map row, the deals, the relics and the hero's armour.</summary>
        private float Incoming(float damage) =>
            damage * IncomingDamageMultiplier * _deals.IncomingDamageFactor *
            RelicRules.IncomingDamage(_relicService, Current / Max) * (1f - _heroGrowth.GetValue(HeroGrowthStat.Armor) / 100f);

        /// <summary>
        /// Перк Second Chance: смертельний удар не вбиває, а лишає частину здоров'я. Перк при цьому витрачається.
        /// </summary>
        private bool TryUseSecondChance()
        {
            if (_perkService == null) return false;

            float healthPercent = _perkService.GetValue(PerkId.SecondChance);
            if (healthPercent <= 0f) return false;

            _perkService.Remove(PerkId.SecondChance);

            Current = Mathf.Max(1f, Max * Mathf.Clamp01(healthPercent / 100f));
            HealthChanged?.Invoke();

            IVfxService vfx = AllServices.Container.Single<IVfxService>();
            if (vfx != null)
                vfx.PlayFollowing(VfxId.SecondChance, transform);
            return true;
        }

        /// <summary>Для гравця крит наразі нічим не відрізняється від звичайного урону.</summary>
        public void TakeDamage(float damage, bool isCritical) => TakeDamage(damage);

        /// <summary>Ворог цілився в гравця, але промазав. Наразі без візуалізації — метод потрібен для IHealth.</summary>
        public void Miss()
        {
        }
        
    }
}