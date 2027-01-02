using System;
using Assets.HeroEditor.Common.Scripts.CharacterScripts;
using CodeBase.Data;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.Infrastructure.Services.Upgrade;
using CodeBase.Player.Movement;
using CodeBase.StaticData.Hero;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CodeBase.Player
{
    public class PlayerStamina : MonoBehaviour, ISavedProgress
    {
        public event Action OnStaminaChanged;
        private IPersistentProgressService _persistentProgressService;
        private PlayerMovement _playerMovement;
        private Rigidbody2D _rigidbody;
        private PlayerControls _controls;
        private Character _character;
        private bool _isSprinting;
        private bool _isExhausted;

        private float _currentStamina;
        private float _maxStamina;
        [SerializeField] private float sprintMultiplier = 1.5f;
        private float _staminaRegenRate;
        private float _staminaUnregenRate = 10f;
        private IUpgradeService _upgradeService;
        private HeroStaticData _heroData;
        private IRelicService _relics;

        public float CurrentStamina => _currentStamina;
        public float MaxStamina => _maxStamina;

        /// <summary>
        /// Sprint drained stamina to 0: sprinting is locked until stamina regenerates to full
        /// (with the Runner's Heart relic: to a part of it).
        /// Changes only together with the stamina value, so <see cref="OnStaminaChanged"/> covers it.
        /// </summary>
        public bool IsExhausted => _isExhausted;

        public void Construct(IPersistentProgressService persistentProgressService, IUpgradeService upgradeService, HeroStaticData heroStaticData)
        {
            _persistentProgressService = persistentProgressService;
            _upgradeService = upgradeService;
            _heroData = heroStaticData;
            _upgradeService.OnUpgradeStamina += UpgradeStamina;
        }

        private void Awake()
        {
            _relics = AllServices.Container.Single<IRelicService>();
            _playerMovement = GetComponent<PlayerMovement>();
            _rigidbody = GetComponent<Rigidbody2D>();
            _character = GetComponent<Character>();
            _controls = new PlayerControls();
            _controls.Player.Sprint.performed += OnSprintPerformed;
            _controls.Player.Sprint.canceled += OnSprintCanceled;
        }

        private void OnEnable()
        {
            _controls.Enable();
        }

        private void OnDisable()
        {
            _controls.Disable();
        }

        private void OnDestroy()
        {
            _controls.Player.Sprint.performed -= OnSprintPerformed;
            _controls.Player.Sprint.canceled -= OnSprintCanceled;
            _controls.Dispose();

            if (_upgradeService != null)
                _upgradeService.OnUpgradeStamina -= UpgradeStamina;
        }

        private void OnSprintPerformed(InputAction.CallbackContext context) => _isSprinting = true;

        private void OnSprintCanceled(InputAction.CallbackContext context) => _isSprinting = false;

        private void Update()
        {
            bool isMoving = _rigidbody.linearVelocity.sqrMagnitude > 0.01f;
            float previousStamina = _currentStamina;

            if (_isSprinting && isMoving && !_isExhausted && _currentStamina > 0f)
            {
                _currentStamina -= _staminaUnregenRate * Time.deltaTime;
                if (_currentStamina <= 0f)
                {
                    _currentStamina = 0f;
                    _isExhausted = true;
                }

                _playerMovement.SpeedMultiplier = sprintMultiplier;
                _playerMovement.IsSprinting = true;
                _character.SetState(CharacterState.Run);
            }
            else
            {
                _playerMovement.SpeedMultiplier = 1f;
                _playerMovement.IsSprinting = false;
                if (_currentStamina < _maxStamina)
                {
                    _currentStamina += _staminaRegenRate * Time.deltaTime;
                    _currentStamina = Mathf.Min(_maxStamina, _currentStamina);
                }

                if (_isExhausted && _currentStamina >= _maxStamina * RelicRules.SprintUnlockShare(_relics))
                    _isExhausted = false;
            }

            if (!Mathf.Approximately(previousStamina, _currentStamina))
                OnStaminaChanged?.Invoke();
        }

        private void UpgradeStamina()
        {
            _maxStamina = _persistentProgressService.Progress.playerState.maxStamina;
            _staminaRegenRate = _persistentProgressService.Progress.playerState.regenRateStamina;
        }

        public void LoadProgress(PlayerProgress progress)
        {
            if (progress.playerState.maxStamina == 0)
            {
                progress.playerState.maxStamina = _heroData.maxStamina;
                progress.playerState.currentStamina = _heroData.maxStamina;
            }

            _maxStamina = progress.playerState.maxStamina;
            _currentStamina = progress.playerState.currentStamina;
            // A level that ended mid-exhaustion starts the next one still exhausted (stamina carries over).
            _isExhausted = _currentStamina <= 0f;
            if (progress.playerState.regenRateStamina == 0)
                progress.playerState.regenRateStamina = _heroData.regenRateStamina;
            _staminaRegenRate = progress.playerState.regenRateStamina;
            OnStaminaChanged?.Invoke();
        }

        public void UpdateProgress(PlayerProgress progress)
        {
            progress.playerState.currentStamina = _currentStamina;
            progress.playerState.maxStamina = _maxStamina;
            progress.playerState.regenRateStamina = _staminaRegenRate;
        }
    }
}
