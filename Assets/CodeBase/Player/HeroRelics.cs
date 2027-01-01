using System.Collections.Generic;
using CodeBase.Ability.Concrete;
using CodeBase.Enemy;
using CodeBase.Infrastructure.Factory;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Balance;
using CodeBase.Infrastructure.Services.Deal;
using CodeBase.Infrastructure.Services.ProgressService;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.Infrastructure.Services.Vfx;
using CodeBase.Logic;
using CodeBase.StaticData.Enemy;
using CodeBase.StaticData.Relic;
using CodeBase.StaticData.Vfx;
using UnityEngine;

namespace CodeBase.Player
{
    /// <summary>
    /// Relics that need to know what happens in the fight: the wave, the dash, kills and hits. Added to the hero by the
    /// factory before the weapons, which ask it for their damage.
    /// </summary>
    public class HeroRelics : MonoBehaviour
    {
        // Enemy colliders lie on different layers, so the query takes all of them and filters by component.
        private static readonly List<Collider2D> QueryBuffer = new List<Collider2D>(64);
        private static readonly ContactFilter2D Solid = new ContactFilter2D { useTriggers = false };

        private IRelicService _relics;
        private IDealService _deals;
        private IBalanceService _balance;
        private IProgressService _progress;
        private IVfxService _vfx;
        private IGameFactory _gameFactory;
        private PlayerHealth _health;
        private DashAbility _dash;

        private int _wave;
        private float _waveSeconds;
        private bool _canBlockHit;
        private bool _isSureShotReady;
        private float _boostTimeLeft;

        /// <summary>Multiplier on the hero's speed for a while after a dash.</summary>
        public float SpeedFactor => _boostTimeLeft > 0f ? 1f + _relics.GetValue(RelicId.OldBoots) / 100f : 1f;

        private void Awake()
        {
            _relics = AllServices.Container.Single<IRelicService>();
            _deals = AllServices.Container.Single<IDealService>();
            _balance = AllServices.Container.Single<IBalanceService>();
            _progress = AllServices.Container.Single<IProgressService>();
            _vfx = AllServices.Container.Single<IVfxService>();
            _health = GetComponent<PlayerHealth>();

            _health.HitTaken += OnHitTaken;
            _progress.OnLevelUp += OnLevelUp;
        }

        public void Construct(IGameFactory gameFactory) => _gameFactory = gameFactory;

        public void Attach(DashAbility dash)
        {
            _dash = dash;
            _dash.Finished += OnDashFinished;
        }

        private void OnDestroy()
        {
            _health.HitTaken -= OnHitTaken;
            _progress.OnLevelUp -= OnLevelUp;
            if (_dash != null)
                _dash.Finished -= OnDashFinished;
        }

        private void Update()
        {
            _waveSeconds += Time.deltaTime;
            _boostTimeLeft -= Time.deltaTime;

            WaveController waves = _gameFactory.WaveController;
            if (waves == null || waves.currentWave == _wave) return;

            _wave = waves.currentWave;
            _waveSeconds = 0f;
            _canBlockHit = true;
        }

        /// <summary>The weapon's damage with the relics, before the deals and the crit.</summary>
        public float ModifyDamage(float damage) =>
            RelicRules.Damage(damage, _relics, _deals.TakenCount, _waveSeconds);

        /// <summary>The first hit of a wave is blocked by the crest.</summary>
        public bool TryBlockHit()
        {
            if (!_canBlockHit || !_relics.Has(RelicId.MoonCrest)) return false;

            _canBlockHit = false;
            _vfx?.Play(VfxId.ShieldBlock, transform.position + Vector3.up);
            return true;
        }

        /// <summary>The shot leaving the bow now cannot miss and is a crit; true once after every dash.</summary>
        public bool TakeSureShot()
        {
            bool isReady = _isSureShotReady;
            _isSureShotReady = false;
            return isReady;
        }

        /// <param name="wasCrit">The killing hit was critical.</param>
        public void OnEnemyKilled(bool isChampion, bool wasCrit)
        {
            CountForCoin();

            if (isChampion)
                Heal(_relics.GetValue(RelicId.BoneCharm));
            if (wasCrit && _dash != null)
                _dash.ReduceCooldown(_relics.GetValue(RelicId.HourglassShard));
        }

        private void CountForCoin()
        {
            if (!_relics.Has(RelicId.LuckyCoin)) return;

            int kills = _relics.GetCounter(RelicId.LuckyCoin) + 1;
            if (kills >= _relics.GetSecondValue(RelicId.LuckyCoin))
            {
                kills = 0;
                _balance.AddBalance(Mathf.RoundToInt(_relics.GetValue(RelicId.LuckyCoin)));
            }

            _relics.SetCounter(RelicId.LuckyCoin, kills);
        }

        private void OnDashFinished()
        {
            _isSureShotReady = _relics.Has(RelicId.HawkFeather);
            _boostTimeLeft = _relics.GetSecondValue(RelicId.OldBoots);
        }

        private void OnLevelUp(int level) => Heal(_relics.GetValue(RelicId.ScholarsQuill));

        private void OnHitTaken(EnemyTypeId attacker, float damage)
        {
            float duration = _relics.GetValue(RelicId.FrozenTear);
            if (duration <= 0f) return;

            int count = Physics2D.OverlapCircle(transform.position, _relics.GetSecondValue(RelicId.FrozenTear), Solid,
                QueryBuffer);
            for (int i = 0; i < count; i++)
            {
                EnemyStatusEffects enemy = QueryBuffer[i].GetComponentInParent<EnemyStatusEffects>();
                if (enemy != null)
                    enemy.Slow(duration);
            }

            QueryBuffer.Clear();
        }

        private void Heal(float amount)
        {
            if (amount <= 0f || _health.Current <= 0f || _health.Current >= _health.Max) return;

            _health.Current = Mathf.Min(_health.Current + amount, _health.Max);
            _vfx?.PlayFollowing(VfxId.VampirismHeal, transform);
        }
    }
}
