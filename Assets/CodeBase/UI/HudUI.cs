using CodeBase.Ability;
using CodeBase.Data;
using CodeBase.Infrastructure.Services.Balance;
using CodeBase.Infrastructure.Services.Buff;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.ProgressService;
using CodeBase.Infrastructure.Services.Upgrade;
using CodeBase.Logic;
using CodeBase.Player;
using CodeBase.StaticData.Ability;
using CodeBase.StaticData.Weapon;

namespace CodeBase.UI
{
    public class HudUI : MonoBehaviour, ISavedProgressReader
    {
        [Header("HP")]
        [SerializeField] private Image _hpBarFill;
        [SerializeField] private TextMeshProUGUI _hpAmount;
        [Tooltip("Heart icon: beats while health is low.")]
        [SerializeField] private RectTransform _hpIcon;
        [Tooltip("Below this share of max health the HP bar pulses.")]
        [Range(0f, 1f)] [SerializeField] private float _lowHealthFraction = 0.3f;
        [SerializeField] private Color _lowHealthColor = new Color(1f, 0.72f, 0.66f, 1f);
        [Tooltip("Pulses per second.")]
        [SerializeField] private float _lowHealthPulseRate = 1.6f;
        [SerializeField] private float _lowHealthIconScale = 1.25f;
        [Tooltip("The heart beats once, weakly, for every HP regenerated.")]
        [SerializeField] private float _regenIconScale = 1.12f;
        [SerializeField] private float _regenBeatDuration = 0.45f;
        [Header("XP")]
        [SerializeField] private TextMeshProUGUI _levelText;
        [SerializeField] private Slider _xpBar;
        [SerializeField] private TextMeshProUGUI _xpAmount;
        [Header("Stamina")]
        [SerializeField] private Image _staminaBarFill;
        [SerializeField] private TextMeshProUGUI _staminaAmount;
        [Tooltip("Fill colour while the player is exhausted (sprint locked until stamina is full again).")]
        [SerializeField] private Color _staminaExhaustedColor = new Color(0.55f, 0.3f, 0.3f, 1f);
        [Header("Balance")]
        [SerializeField] private TextMeshProUGUI _balanceAmount;
        [Header("Wave")]
        [SerializeField] private TextMeshProUGUI _waveText;
        [Tooltip("Плашка з лічильником хвиль; ховається в бою з босом, на її місці — смуга HP боса.")]
        [SerializeField] private GameObject _wavePanel;
        [Tooltip("Colour of the wave objective (\"Kills 7/20\") after the wave number.")]
        [SerializeField] private Color _objectiveColor = new Color(0.85f, 0.7f, 0.42f);
        [Header("Boss")]
        [SerializeField] private CodeBase.UI.Elements.BossHealthBar _bossHealthBar;
        [SerializeField] private CodeBase.UI.Elements.BossIntroBanner _bossIntroBanner;
        [Header("Ability")]
        [SerializeField] private Image _abilityIcon;
        [SerializeField] private Slider _abilitySlider;
        [SerializeField] private TextMeshProUGUI _abilityTextTime;
        [SerializeField] private Color _abilityReadyColor = Color.white;
        [SerializeField] private Color _abilityCooldownColor = new Color(0.5f, 0.5f, 0.5f, 1f);

        private IProgressService _progressService;
        private IPersistentProgressService _persistentProgressService;
        private PlayerStamina _playerStamina;
        private IBalanceService _balanceService;
        private PlayerHealth _health;
        private WeaponStaticData _meleeWeaponData;
        private IUpgradeService _upgradeService;
        private IBuffService _buffService;
        private WaveController _waveController;
        private AbilityController _abilityController;
        private IAbility _currentAbility;
        private Canvas _canvas;
        private Color _staminaNormalColor;
        private Color _hpNormalColor;
        private bool _isHealthLow;
        private float _regenBeatLeft;
        private int _shownSecondsToLeave;

        public void Construct( IBalanceService balanceService, IProgressService progressService, 
            IPersistentProgressService persistentProgressService, 
            PlayerStamina playerStamina,
            PlayerHealth health,
            WeaponStaticData meleeWeaponData,
            IUpgradeService upgradeService,
            IBuffService buffService,
            AbilityController abilityController)
        {
            _balanceService = balanceService;
            _playerStamina = playerStamina;
            _progressService = progressService;
            _persistentProgressService = persistentProgressService;
            _meleeWeaponData = meleeWeaponData;
            _upgradeService = upgradeService;
            _health = health;
            _buffService = buffService;
            _abilityController = abilityController;
            
            if (_hpBarFill != null)
                _hpNormalColor = _hpBarFill.color;
            if (_staminaBarFill != null)
                _staminaNormalColor = _staminaBarFill.color;
            
            Subscribe();
            UpdateBalanceAmount();
            UpdateLevel();
            UpdateXpBar();
            UpdateStamina();
        }

        /// <summary>
        /// Hides/shows the HUD under full-screen overlays (pause, win, game over). Only the Canvas is
        /// toggled, so components on this object (e.g. PauseInputHandler) keep running.
        /// </summary>
        public void SetVisible(bool visible)
        {
            if (_canvas == null)
                _canvas = GetComponent<Canvas>();
            if (_canvas != null)
                _canvas.enabled = visible;
        }

        private void Update()
        {
            UpdateAbilityUI();
            UpdateLeaveTimer();
            if (_isHealthLow)
                PulseHealth((1f - Mathf.Cos(Time.time * _lowHealthPulseRate * 2f * Mathf.PI)) * 0.5f);
            else if (_regenBeatLeft > 0f)
                BeatRegen();
        }

        private void OnHealed() => _regenBeatLeft = _regenBeatDuration;

        private void BeatRegen()
        {
            _regenBeatLeft = Mathf.Max(0f, _regenBeatLeft - Time.deltaTime);
            if (_hpIcon != null)
                _hpIcon.localScale = Vector3.one *
                    Mathf.Lerp(1f, _regenIconScale, Mathf.Sin(_regenBeatLeft / _regenBeatDuration * Mathf.PI));
        }

        /// <param name="amount">0 = normal look, 1 = peak of the pulse.</param>
        private void PulseHealth(float amount)
        {
            _hpBarFill.color = Color.Lerp(_hpNormalColor, _lowHealthColor, amount);
            if (_hpIcon != null)
                _hpIcon.localScale = Vector3.one * Mathf.Lerp(1f, _lowHealthIconScale, amount);
        }

        public static bool IsHealthLow(float current, float max, float lowFraction) =>
            current > 0f && max > 0f && current / max < lowFraction;

        private void UpdateAbilityUI()
        {
            if (_abilityController == null || _abilityController.AbilityCount == 0)
                return;

            IAbility ability = _abilityController.GetAbility(0);
            if (ability == null)
                return;

            if (ability != _currentAbility)
            {
                _currentAbility = ability;
                if (_abilityIcon != null)
                    _abilityIcon.sprite = ability.Icon;
            }

            bool isReady = ability.IsReady;
            float cooldownProgress = ability.Cooldown > 0f
                ? Mathf.Clamp01(ability.RemainingCooldown / ability.Cooldown)
                : 0f;

            if (_abilitySlider != null)
                _abilitySlider.value = cooldownProgress;

            if (_abilityTextTime != null)
                _abilityTextTime.text = isReady ? string.Empty : Mathf.CeilToInt(ability.RemainingCooldown).ToString();

            if (_abilityIcon != null)
                _abilityIcon.color = isReady ? _abilityReadyColor : _abilityCooldownColor;
        }
        public void SetWaveController(WaveController waveController)
        {
            _waveController = waveController;
            _waveController.OnWaveCompleted += UpdateWaveText;
            _waveController.OnObjectiveProgress += UpdateWaveText;
            _waveController.OnBossSpawned += OnBossSpawned;
            UpdateWaveText();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            if (_waveController != null)
            {
                _waveController.OnWaveCompleted -= UpdateWaveText;
                _waveController.OnObjectiveProgress -= UpdateWaveText;
                _waveController.OnBossSpawned -= OnBossSpawned;
            }
        }

        private void OnBossSpawned(GameObject boss)
        {
            if (_bossHealthBar != null)
                _bossHealthBar.Show(boss);

            CodeBase.Enemy.BossBrain brain = boss.GetComponent<CodeBase.Enemy.BossBrain>();
            if (_bossIntroBanner != null && brain != null && brain.Data != null)
                _bossIntroBanner.Play(brain.Data.displayName);
        }

        private void Subscribe()
        {
            _balanceService.OnBalanceChanged += OnBalanceGained;
            _progressService.OnLevelUp += OnLevelUp;
            _progressService.OnXpGained += OnXpGained;
            _playerStamina.OnStaminaChanged += UpdateStamina;
            _health.HealthChanged += UpdateHpBar;
            _health.Healed += OnHealed;
            _upgradeService.OnUpgradeHP += UpdateHpBar;
            _buffService.OnHealthBuffChanged += UpdateHpBar;
        }

        private void Unsubscribe()
        {
            _balanceService.OnBalanceChanged -= OnBalanceGained;
            _progressService.OnLevelUp -= OnLevelUp;
            _progressService.OnXpGained -= OnXpGained;
            _playerStamina.OnStaminaChanged -= UpdateStamina;
            _health.HealthChanged -= UpdateHpBar;
            _health.Healed -= OnHealed;
            _upgradeService.OnUpgradeHP -= UpdateHpBar;
            _buffService.OnHealthBuffChanged -= UpdateHpBar;
        }

        private void UpdateHpBar()
        {
            if (_health != null && _hpBarFill != null)
            {
                SetFill(_hpBarFill, _health.Current / _health.Max);

                bool isLow = IsHealthLow(_health.Current, _health.Max, _lowHealthFraction);
                if (_isHealthLow && !isLow)
                    PulseHealth(0f);
                _isHealthLow = isLow;

                if (_hpAmount != null)
                {
                    _hpAmount.text = $"{Mathf.CeilToInt(_health.Current)}/{_health.Max}";
                }
            }
        }

        private void UpdateStamina()
        {
            SetFill(_staminaBarFill, _playerStamina.CurrentStamina / _playerStamina.MaxStamina);
            _staminaBarFill.color = _playerStamina.IsExhausted ? _staminaExhaustedColor : _staminaNormalColor;
            
            if (_staminaAmount != null)
            {
                _staminaAmount.text = $"{Mathf.CeilToInt(_playerStamina.CurrentStamina)}/{_playerStamina.MaxStamina}";
            }
        }

        // The text is rebuilt once a second, not every frame.
        private void UpdateLeaveTimer()
        {
            if (_waveController == null || !_waveController.IsFinished) return;
            if (Mathf.CeilToInt(_waveController.SecondsToLeave) != _shownSecondsToLeave)
                UpdateWaveText();
        }

        private void UpdateWaveText()
        {
            if (_waveText == null || _waveController == null) return;

            // У бою з босом хвилі лише фон — лічильник нічого не означає, замість нього смуга HP боса.
            if (_wavePanel != null)
                _wavePanel.SetActive(!_waveController.IsBossFight);
            if (_waveController.IsBossFight)
                return;

            if (_waveController.IsFinished)
            {
                _shownSecondsToLeave = Mathf.CeilToInt(_waveController.SecondsToLeave);
                _waveText.text = LeaveText(_shownSecondsToLeave, _objectiveColor);
                return;
            }

            int displayed = Mathf.Max(1, _waveController.currentWave);
            string objective = _waveController.Objective != null
                ? $"  <size=70%><color=#{ColorUtility.ToHtmlStringRGB(_objectiveColor)}>Kills {_waveController.Objective.ProgressText}</color></size>"
                : string.Empty;
            _waveText.text = $"Wave {displayed}/{_waveController.MaxWaves}{objective}";
        }

        /// <summary>After the last wave: the fight is won, and how long the loot can still be collected.</summary>
        public static string LeaveText(int seconds, Color color) =>
            $"Cleared!  <size=70%><color=#{ColorUtility.ToHtmlStringRGB(color)}>Leaving in {seconds}s</color></size>";

        // Bar fills are 9-sliced (rounded ends), which Image.fillAmount ignores — resize via anchors instead.
        private static void SetFill(Image fill, float ratio)
        {
            // NaN-safe: max can still be 0 when the HUD is constructed, and a NaN anchor sticks in the RectTransform.
            ratio = ratio > 0f ? Mathf.Min(ratio, 1f) : 0f;
            RectTransform rect = fill.rectTransform;
            rect.anchorMax = new Vector2(ratio, rect.anchorMax.y);
            fill.enabled = ratio > 0f;
        }

        private void OnXpGained(int amount)
        {
            UpdateXpBar();
        }

        private void OnLevelUp(int level)
        {
            UpdateLevel();
            UpdateXpBar();
        }

        private void UpdateXpBar()
        {
            int currentXp = _persistentProgressService.Progress.playerState.currentXp;
            int requiredXp = _progressService.CalculateXpForNextLevel();
            _xpBar.value = (float)currentXp / requiredXp;
            if (_xpAmount != null)
            {
                _xpAmount.text = $"{Mathf.CeilToInt(currentXp)}/{requiredXp}";
            }
        }

        private void UpdateLevel()
        {
            _levelText.text = $"Lv {_persistentProgressService.Progress.playerState.currentLevel}";
        }

        private void OnBalanceGained()
        {
            UpdateBalanceAmount();
        }

        private void UpdateBalanceAmount()
        {
            _balanceAmount.text = _persistentProgressService.Progress.playerState.currentBalance.ToString();
        }

        public void LoadProgress(PlayerProgress progress)
        {
            var melee = progress.playerState.MeleeWeaponState;
            if (melee.weaponDamage == 0 && _meleeWeaponData.damage > 0)
                melee.weaponDamage = _meleeWeaponData.damage;
            if (melee.weaponCooldown == 0 && _meleeWeaponData.cooldown > 0)
                melee.weaponCooldown = _meleeWeaponData.cooldown;
        }

    }
}
