using System.Globalization;
using CodeBase.Data;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.StaticData;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Weapon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI
{
    /// <summary>The hero's current stats on the pause screen. The game is stopped, so they are filled once on open.</summary>
    public class PauseStatsPanel : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _meleeDamage;
        [SerializeField] private TextMeshProUGUI _meleeCooldown;
        [SerializeField] private TextMeshProUGUI _rangedDamage;
        [SerializeField] private TextMeshProUGUI _rangedCooldown;
        [SerializeField] private TextMeshProUGUI _staminaRegen;
        [SerializeField] private TextMeshProUGUI _moveSpeed;

        [Header("Level growth")]
        [SerializeField] private GameObject _growthRow;
        [SerializeField] private Image _growthIcon;
        [SerializeField] private TextMeshProUGUI _growthLabel;
        [SerializeField] private TextMeshProUGUI _growthValue;

        private void Awake()
        {
            var staticData = AllServices.Container.Single<IStaticDataService>();
            PlayerProgress progress = AllServices.Container.Single<IPersistentProgressService>().Progress;
            State state = progress.playerState;
            HeroStaticData hero = staticData.ForHero(progress.worldData.selectedHero);
            WeaponStaticData melee = staticData.ForWeapon(WeaponTypeId.Melee);
            WeaponStaticData ranged = staticData.ForWeapon(WeaponTypeId.Arrow);

            _meleeDamage.text = Format(state.MeleeWeaponState.weaponDamage, melee.damage);
            _meleeCooldown.text = Format(state.MeleeWeaponState.weaponCooldown, melee.cooldown) + " s";
            _rangedDamage.text = Format(state.ArrowWeaponState.weaponDamage, ranged.damage);
            _rangedCooldown.text = Format(state.ArrowWeaponState.weaponCooldown, ranged.cooldown) + " s";
            _staminaRegen.text = Format(state.regenRateStamina, hero.regenRateStamina);
            _moveSpeed.text = Format(state.moveSpeed, hero.moveSpeed);
            ShowGrowth(hero.growth, state.currentLevel);
        }

        private void ShowGrowth(HeroGrowth growth, int level)
        {
            _growthRow.SetActive(growth.Exists);
            if (!growth.Exists) return;

            _growthIcon.sprite = growth.icon;
            _growthLabel.text = growth.displayName;
            _growthValue.text = growth.ValueAt(level).ToString("0.#", CultureInfo.InvariantCulture) + "%";
        }

        /// <summary>A stat that is still 0 was not seeded for this run yet, so its base value applies.</summary>
        public static string Format(float value, float baseValue) =>
            (value == 0f ? baseValue : value).ToString("0.##", CultureInfo.InvariantCulture);
    }
}
