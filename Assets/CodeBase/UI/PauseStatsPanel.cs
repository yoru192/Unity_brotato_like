using System.Collections.Generic;
using System.Globalization;
using CodeBase.Data;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.StaticData;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Weapon;
using CodeBase.UI.Elements;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI
{
    /// <summary>The hero's current stats, perks and transformations on the pause screen. The game is stopped, so they are filled once on open.</summary>
    public class PauseStatsPanel : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _meleeDamage;
        [SerializeField] private TextMeshProUGUI _meleeCooldown;
        [SerializeField] private TextMeshProUGUI _rangedDamage;
        [SerializeField] private TextMeshProUGUI _rangedCooldown;
        [SerializeField] private TextMeshProUGUI _staminaRegen;
        [SerializeField] private TextMeshProUGUI _moveSpeed;

        [Header("Rows shown only with the weapon")]
        [SerializeField] private GameObject[] _meleeRows;
        [SerializeField] private GameObject[] _rangedRows;

        [Header("Perks and transformations")]
        [SerializeField] private RectTransform _buildContainer;
        [Tooltip("Inactive child copied for every entry.")]
        [SerializeField] private BuildEntryView _buildEntryTemplate;
        [SerializeField] private GameObject _buildEmptyText;

        [Header("Level growth")]
        [SerializeField] private GameObject _growthRow;
        [SerializeField] private Image _growthIcon;
        [SerializeField] private TextMeshProUGUI _growthLabel;
        [SerializeField] private TextMeshProUGUI _growthValue;

        private StatRows _rows;

        private void Awake()
        {
            var staticData = AllServices.Container.Single<IStaticDataService>();
            PlayerProgress progress = AllServices.Container.Single<IPersistentProgressService>().Progress;
            State state = progress.playerState;
            HeroStaticData hero = staticData.ForHero(progress.worldData.selectedHero);
            WeaponStaticData melee = staticData.ForWeapon(WeaponTypeId.Melee);
            WeaponStaticData ranged = staticData.ForWeapon(WeaponTypeId.Arrow);

            float levelDamage = LevelDamage(hero.growths, state.currentLevel);
            _meleeDamage.text = Format(state.MeleeWeaponState.weaponDamage, melee.damage, levelDamage);
            _meleeCooldown.text = Format(state.MeleeWeaponState.weaponCooldown, melee.cooldown) + " s";
            _rangedDamage.text = Format(state.ArrowWeaponState.weaponDamage, ranged.damage, levelDamage);
            _rangedCooldown.text = Format(state.ArrowWeaponState.weaponCooldown, ranged.cooldown) + " s";
            _staminaRegen.text = Format(state.regenRateStamina, hero.regenRateStamina);
            _moveSpeed.text = Format(state.moveSpeed, hero.moveSpeed);
            ShowGrowth(hero.growths, state.currentLevel);
            ShowRegen(state.hpRegenPerMinute, staticData);

            SetRowsVisible(_meleeRows, state.OwnedWeapons.Contains(WeaponTypeId.Melee));
            SetRowsVisible(_rangedRows, state.OwnedWeapons.Contains(WeaponTypeId.Arrow));
            ShowBuild(BuildEntry.Collect(state, staticData));
        }

        private static void SetRowsVisible(GameObject[] rows, bool visible)
        {
            foreach (GameObject row in rows)
                row.SetActive(visible);
        }

        private void ShowBuild(List<BuildEntry> entries)
        {
            _buildEmptyText.SetActive(entries.Count == 0);
            foreach (BuildEntry entry in entries)
            {
                BuildEntryView view = Instantiate(_buildEntryTemplate, _buildContainer);
                view.Show(entry);
                view.gameObject.SetActive(true);
            }
        }

        // Damage from the level is already in the damage of the weapons.
        private void ShowGrowth(List<HeroGrowth> growths, int level)
        {
            _rows = new StatRows(_growthRow, _growthIcon, _growthLabel, _growthValue);
            _rows.Clear();
            foreach (HeroGrowth growth in growths)
                _rows.Add(growth.icon, growth.isPercent ? growth.displayName : $"{growth.displayName} from level",
                    (growth.isPercent ? string.Empty : "+") + growth.Format(growth.ValueAt(level)));
        }

        private void ShowRegen(float perMinute, IStaticDataService staticData)
        {
            UpgradeStaticData stat = staticData.GetAllUpgrades().Find(upgrade =>
                upgrade.kind == UpgradeKind.Stat && upgrade.modifierType == StatModifierType.HpRegen);
            if (stat != null)
                _rows.Add(stat.icon, stat.upgradeName, perMinute.ToString("0.#", CultureInfo.InvariantCulture) + " / min");
        }

        private static float LevelDamage(List<HeroGrowth> growths, int level)
        {
            HeroGrowth damage = growths.Find(growth => growth.stat == HeroGrowthStat.Damage);
            return damage != null ? damage.ValueAt(level) : 0f;
        }

        /// <summary>A stat that is still 0 was not seeded for this run yet, so its base value applies.</summary>
        /// <param name="bonus">What the hero's level adds.</param>
        public static string Format(float value, float baseValue, float bonus = 0f) =>
            ((value == 0f ? baseValue : value) + bonus).ToString("0.##", CultureInfo.InvariantCulture);
    }
}
