using Assets.HeroEditor.Common.Scripts.CharacterScripts;
using CodeBase.Data;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Audio;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.Vfx;
using CodeBase.Logic;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Vfx;
using UnityEngine;

namespace CodeBase.Player.Movement
{
    public class PlayerMovement : MonoBehaviour, ISavedProgress
    {
        private const float FacingInputDeadzone = 0.1f;

        private Rigidbody2D _rb;
        private Character _character;
        private PlayerControls _controls;
        private Vector2 _moveInput;
        private HeroStaticData _heroData;
        private State _state;
        private IAudioService _audioService;
        private IVfxService _vfx;
        private AudioClipId? _currentMovementClip;
        private readonly SlowEffect _slow = new SlowEffect();
        private GameObject _slowVfx;
        private HeroRelics _relics;

        public void Construct(HeroStaticData heroData)
        {
            _heroData = heroData;
            _relics = GetComponent<HeroRelics>();
            _audioService = AllServices.Container.Single<IAudioService>();
            _vfx = AllServices.Container.Single<IVfxService>();
        }

        public bool IsSprinting { get; set; }

        /// <summary>Owned by the sprint (PlayerStamina), which rewrites it every frame. Slows go through ApplySlow.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        public bool IsSlowed => _slow.IsActive;

        /// <summary>
        /// Slows the hero by <paramref name="fraction"/> (0.45 = 45% slower) for <paramref name="duration"/> seconds.
        /// Slows do not stack: the strongest wins, a new one extends the time. The dash ignores slows.
        /// </summary>
        public void ApplySlow(float fraction, float duration)
        {
            _slow.Apply(fraction, duration);

            if (_slow.IsActive && _slowVfx == null && _vfx != null)
                _slowVfx = _vfx.PlayFollowing(VfxId.Chilled, transform);
        }

        /// <summary>
        /// Рухом тимчасово керує здібність (ривок): введення не застосовується, звук ходьби мовчить.
        /// Окремо від enabled, бо enabled належить станам гри (пауза, екран апгрейдів, смерть) —
        /// здібність не повинна вмикати керування, яке вимкнув стан.
        /// </summary>
        public bool IsMovementOverridden { get; set; }

        /// <summary>The player does not press movement and is not dashing.</summary>
        public bool IsStandingStill => !IsMovementOverridden && _moveInput == Vector2.zero;

        private float RelicSpeedFactor => _relics != null ? _relics.SpeedFactor : 1f;

        private float BaseMoveSpeed => _state?.moveSpeed > 0 ? _state.moveSpeed : _heroData?.moveSpeed > 0 ? _heroData.moveSpeed : 1f;


        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _character = GetComponent<Character>();
            
            _controls = new PlayerControls();
            _controls.Player.Move.performed += ctx => _moveInput = ctx.ReadValue<Vector2>();
            _controls.Player.Move.canceled += ctx => _moveInput = Vector2.zero;
        }

        private void OnEnable()
        {
            _controls.Enable();
        }

        private void OnDisable()
        {
            _controls.Disable();
            StopMovementSound();
        }

        private void OnDestroy() => StopSlowVfx();

        private void FixedUpdate()
        {
            if (IsMovementOverridden) return;

            Vector2 movement = _moveInput.normalized;
            _rb.linearVelocity = movement * (BaseMoveSpeed * SpeedMultiplier * _slow.Multiplier * RelicSpeedFactor);
        }

        private void Update()
        {
            if (_slow.Tick(Time.deltaTime))
                StopSlowVfx();

            UpdateCharacterState();
            UpdateDirection();
            UpdateMovementSound();
        }

        private void UpdateCharacterState()
        {
            if (_character == null) return;
            if (_character.GetState() >= CharacterState.DeathB) return;
            if (IsSprinting) return;

            if (_rb.linearVelocity.magnitude > 0.1f)
                _character.SetState(CharacterState.Walk);
            else
                _character.SetState(CharacterState.Idle);
        }

        private void UpdateDirection()
        {
            // Дивимось туди, куди гравець тисне, а не куди реально рухається тіло: при зіткненні
            // з ворогом фізика на мить дає швидкість у зворотний бік, і персонаж розвертався.
            if (IsMovementOverridden) return;

            if (Mathf.Abs(_moveInput.x) > FacingInputDeadzone)
            {
                int facingDirection = _moveInput.x > 0 ? 1 : -1;
                transform.localScale = new Vector3(facingDirection, 1, 1);
            }
        }

        private void UpdateMovementSound()
        {
            if (_audioService == null) return;

            bool isDead = _character != null && _character.GetState() >= CharacterState.DeathB;
            bool isMoving = !isDead && !IsMovementOverridden && _rb.linearVelocity.magnitude > 0.1f;

            if (!isMoving)
            {
                StopMovementSound();
                return;
            }

            AudioClipId desiredClip = IsSprinting ? AudioClipId.Run : AudioClipId.Walk;
            if (_currentMovementClip == desiredClip) return;

            StopMovementSound();
            _audioService.PlayLoop(desiredClip);
            _currentMovementClip = desiredClip;
        }

        private void StopSlowVfx()
        {
            if (_slowVfx == null) return;

            if (_vfx != null)
                _vfx.Stop(_slowVfx);
            _slowVfx = null;
        }

        private void StopMovementSound()
        {
            if (_currentMovementClip == null) return;

            _audioService.StopLoop(_currentMovementClip.Value);
            _currentMovementClip = null;
        }

        public void LoadProgress(PlayerProgress progress)
        {
            _state = progress.playerState;
            if (_state.moveSpeed == 0 && _heroData.moveSpeed > 0)
                _state.moveSpeed = _heroData.moveSpeed;
        }

        public void UpdateProgress(PlayerProgress progress)
        {
            progress.playerState.moveSpeed = BaseMoveSpeed;
        }
    }
}