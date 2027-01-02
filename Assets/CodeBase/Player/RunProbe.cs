using System;
using System.Collections.Generic;
using CodeBase.Ability;
using CodeBase.Data;
using CodeBase.Enemy;
using CodeBase.Infrastructure.Factory;
using CodeBase.Infrastructure.Services.RunLogging;
using CodeBase.Logic;
using CodeBase.Player.Movement;
using CodeBase.StaticData.Enemy;
using CodeBase.Weapon;
using CodeBase.Weapon.ArrowWeapon;
using UnityEngine;

namespace CodeBase.Player
{
    /// <summary>
    /// Watches the hero in a fight for the run log: how they move, who hits them, whether they are surrounded. Added by
    /// the factory. Only watches, so any error switches it off instead of reaching the game.
    /// </summary>
    public class RunProbe : MonoBehaviour, IRunProbe
    {
        private const float NearRadius = 5f;

        private readonly SurroundTracker _surround = new SurroundTracker();
        private readonly LastSeconds _lastSeconds = new LastSeconds();

        private IRunLogService _log;
        private IGameFactory _gameFactory;
        private PlayerHealth _health;
        private PlayerMovement _movement;
        private PlayerStamina _stamina;
        private AbilityController _abilities;
        private MeleeWeapon[] _swords = Array.Empty<MeleeWeapon>();
        private ArrowAttack[] _bows = Array.Empty<ArrowAttack>();

        private bool _isBroken;
        private bool _wasDashing;
        private float _checkTimer;
        private int _checks;
        private int _nearSum;

        // The stretch without a hit that goes on now, within one wave.
        private WaveLog _wave;
        private float _noHitSeconds;
        private float _noHitDistance;

        /// <summary>Call when the hero already has the weapons and abilities.</summary>
        public void Construct(IRunLogService log, IGameFactory gameFactory, AbilityController abilities)
        {
            if (log == null) return;

            _log = log;
            _gameFactory = gameFactory;
            _abilities = abilities;
            _health = GetComponent<PlayerHealth>();
            _movement = GetComponent<PlayerMovement>();
            _stamina = GetComponent<PlayerStamina>();
            _swords = GetComponentsInChildren<MeleeWeapon>();
            _bows = GetComponentsInChildren<ArrowAttack>();

            _health.HitTaken += OnHitTaken;
            EnemyHealth.AnyHit += OnEnemyHit;
            foreach (MeleeWeapon sword in _swords)
                sword.SwingLanded += OnSwingLanded;
            foreach (ArrowAttack bow in _bows)
            {
                bow.Shot += OnShot;
                bow.ArrowFired += OnArrowFired;
            }

            _log.Attach(this);
        }

        private void OnDestroy()
        {
            if (_log == null) return;

            _log.Detach(this);
            EnemyHealth.AnyHit -= OnEnemyHit;
            if (_health != null)
                _health.HitTaken -= OnHitTaken;
            foreach (MeleeWeapon sword in _swords)
            {
                if (sword != null)
                    sword.SwingLanded -= OnSwingLanded;
            }

            foreach (ArrowAttack bow in _bows)
            {
                if (bow == null) continue;

                bow.Shot -= OnShot;
                bow.ArrowFired -= OnArrowFired;
            }
        }

        private void Update()
        {
            if (_isBroken || _log == null) return;

            try
            {
                FightLog fight = _log.Fight;
                if (fight != null && IsFighting())
                    Watch(fight, Time.deltaTime);
            }
            catch (Exception e)
            {
                Break(e);
            }
        }

        // Pauses, card screens and the loot time after the last wave would all look like standing still.
        private bool IsFighting()
        {
            WaveController waves = _gameFactory.WaveController;
            return _movement.enabled && waves != null && !waves.IsFinished && Time.deltaTime > 0f;
        }

        private void Watch(FightLog fight, float deltaTime)
        {
            _log.CountFrame(Time.unscaledDeltaTime);
            fight.seconds += deltaTime;
            fight.hpMin = Mathf.Min(fight.hpMin, Mathf.Max(0f, _health.Current));
            WatchWave(fight, deltaTime);

            bool isDashing = _movement.IsMovementOverridden;
            if (isDashing)
                fight.dashSeconds += deltaTime;
            else if (_movement.IsStandingStill)
                fight.standSeconds += deltaTime;
            else if (_movement.IsSprinting)
                fight.sprintSeconds += deltaTime;
            else
                fight.walkSeconds += deltaTime;

            if (isDashing && !_wasDashing)
                fight.dashes++;
            _wasDashing = isDashing;

            _checkTimer += deltaTime;
            if (_checkTimer < SurroundTracker.CheckInterval) return;

            LookAround(fight, _checkTimer);
            _checkTimer = 0f;
        }

        private void WatchWave(FightLog fight, float deltaTime)
        {
            if (fight.CurrentWave != _wave)
            {
                _wave = fight.CurrentWave;
                ResetNoHit();
            }

            if (_wave == null)
            {
                fight.secondsBeforeWaves += deltaTime;
                return;
            }

            _wave.seconds += deltaTime;
            _wave.hpEnd = Mathf.Max(0f, _health.Current);
        }

        private void LookAround(FightLog fight, float sinceLastCheck)
        {
            Vector2 hero = transform.position;
            int near = 0;
            int alive = 0;
            float nearest = float.MaxValue;
            EnemySpawner spawner = _gameFactory.EnemySpawner;
            IReadOnlyList<GameObject> enemies = spawner != null ? spawner.Alive : null;
            for (int i = 0; enemies != null && i < enemies.Count; i++)
            {
                GameObject enemy = enemies[i];
                if (enemy == null || !enemy.activeInHierarchy) continue;

                Vector2 offset = (Vector2)enemy.transform.position - hero;
                _surround.Add(offset);
                if (offset.sqrMagnitude <= NearRadius * NearRadius)
                    near++;
                alive++;
                nearest = Mathf.Min(nearest, offset.sqrMagnitude);
            }

            if (alive > 0 && !_gameFactory.WaveController.IsResting)
                AddNoHit(sinceLastCheck, Mathf.Sqrt(nearest), alive);

            _checks++;
            _nearSum += near;
            fight.nearAverage = (float)_nearSum / _checks;

            bool wasSurrounded = _surround.IsSurrounded;
            SurroundExit exit = _surround.Check(hero);
            if (wasSurrounded)
                fight.surroundedSeconds += sinceLastCheck;
            else if (_surround.IsSurrounded)
                fight.surrounded++;

            switch (exit)
            {
                case SurroundExit.Gap: fight.exitsGap++; break;
                case SurroundExit.Through: fight.exitsThrough++; break;
                case SurroundExit.Cleared: fight.exitsCleared++; break;
            }

            _lastSeconds.AddSample(fight.seconds, Mathf.Clamp01(_health.Current / _health.Max), _movement.IsStandingStill);
        }

        private void AddNoHit(float seconds, float nearest, int alive)
        {
            if (_wave == null) return;

            _noHitSeconds += seconds;
            _noHitDistance += nearest * seconds;
            if (_noHitSeconds <= _wave.longestNoHit) return;

            _wave.longestNoHit = _noHitSeconds;
            _wave.noHitNearest = _noHitDistance / _noHitSeconds;
            _wave.noHitAlive = alive;
        }

        private void ResetNoHit()
        {
            _noHitSeconds = 0f;
            _noHitDistance = 0f;
        }

        public void FinishFight(FightLog fight, string result)
        {
            if (_surround.IsSurrounded && result == RunOutcome.Died)
                fight.exitsDied++;
        }

        public void DescribeDeath(DeathLog death)
        {
            death.surrounded = _surround.IsSurrounded;
            death.staminaShare = _stamina != null && _stamina.MaxStamina > 0f
                ? _stamina.CurrentStamina / _stamina.MaxStamina
                : 0f;
            IAbility dash = _abilities != null ? _abilities.GetAbility(0) : null;
            death.dashReady = dash != null && dash.IsReady;
            if (_log.Fight != null)
                _lastSeconds.Describe(death, _log.Fight.seconds);
        }

        private void OnHitTaken(EnemyTypeId attacker, float hpLost)
        {
            FightLog fight = _log.Fight;
            if (_isBroken || fight == null) return;

            try
            {
                string type = attacker.ToString();
                EnemyLog enemy = fight.ForEnemy(type);
                enemy.hits++;
                enemy.hpLost += hpLost;
                if (_movement.IsStandingStill)
                    fight.hpLostStanding += hpLost;
                else
                    fight.hpLostMoving += hpLost;

                fight.hpMin = Mathf.Min(fight.hpMin, Mathf.Max(0f, _health.Current - hpLost));
                _lastSeconds.AddHit(fight.seconds, type, hpLost);
            }
            catch (Exception e)
            {
                Break(e);
            }
        }

        private void OnEnemyHit()
        {
            ResetNoHit();
            WaveLog wave = _log.Fight?.CurrentWave;
            if (wave != null)
                wave.hits++;
        }

        private void OnShot(Vector2 direction)
        {
            FightLog fight = _log.Fight;
            if (fight == null) return;

            fight.shots++;
            if (_movement.IsStandingStill)
                fight.shotsStanding++;
        }

        private void OnArrowFired(bool isMiss)
        {
            FightLog fight = _log.Fight;
            if (fight == null) return;

            fight.arrows++;
            if (isMiss)
                fight.arrowsMissed++;
        }

        private void OnSwingLanded(int targets)
        {
            FightLog fight = _log.Fight;
            if (fight == null) return;

            fight.swings++;
            fight.swingHits += targets;
        }

        private void Break(Exception e)
        {
            _isBroken = true;
            Debug.LogWarning($"Run log: the hero is not watched any more. {e}");
        }
    }
}
