using CodeBase.Infrastructure.Services;
using CodeBase.StaticData;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Weapon;
using UnityEngine;

namespace CodeBase.UI.LoadoutSelect
{
    public class CharacterPanel : MonoBehaviour
    {
        [Header("Hero Info")]
        [SerializeField] private TMPro.TMP_Text heroNameText;
        [SerializeField] private TMPro.TMP_Text heroClassText;
        [SerializeField] private TMPro.TMP_Text descriptionText;
        [SerializeField] private UnityEngine.UI.Image heroImage;
        [SerializeField] private UnityEngine.UI.Image iconImage;

        [Header("Stat Bars")]
        [SerializeField] private StatBar healthBar;
        [SerializeField] private StatBar damageBar;  
        [SerializeField] private StatBar staminaBar;
        [SerializeField] private StatBar staminaRegenBar;
        [SerializeField] private StatBar moveSpeedBar;
        
        [Header("Level Growth")]
        [SerializeField] private GameObject growthRow;
        [SerializeField] private UnityEngine.UI.Image growthIcon;
        [SerializeField] private TMPro.TMP_Text growthLabel;
        [SerializeField] private TMPro.TMP_Text growthValue;

        [Header("Bar Max References")]
        [SerializeField] private float maxHealthRef       = 200f;
        [SerializeField] private float maxDamageRef       = 100f;
        [SerializeField] private float maxStaminaRef      = 100f;
        [SerializeField] private float maxStaminaRegenRef = 10f;
        [SerializeField] private float maxSpeedRef        = 10f;

        private IStaticDataService _staticData;

        private void Awake()
        {
            _staticData = AllServices.Container.Single<IStaticDataService>();
        }

        public void Show(HeroStaticData heroData)
        {
            // --- Info ---
            if (heroNameText)   heroNameText.text   = heroData.HeroName;
            if (heroClassText)  heroClassText.text  = heroData.HeroClass;
            if (descriptionText) descriptionText.text = heroData.Description;
            if (heroImage)      heroImage.sprite    = heroData.HeroImage;
            if (iconImage)      iconImage.sprite    = heroData.Icon;

            // --- Стати героя (смуга відносно еталону + справжнє число) ---
            SetBar(healthBar, heroData.maxHealth, maxHealthRef);
            SetBar(staminaBar, heroData.maxStamina, maxStaminaRef);
            SetBar(staminaRegenBar, heroData.regenRateStamina, maxStaminaRegenRef);
            SetBar(moveSpeedBar, heroData.moveSpeed, maxSpeedRef);

            // --- Дамаг зброї ---
            SetBar(damageBar, GetTotalWeaponDamage(heroData), maxDamageRef);

            ShowGrowth(heroData.growth);
        }

        private void ShowGrowth(HeroGrowth growth)
        {
            growthRow.SetActive(growth.Exists);
            if (!growth.Exists) return;

            growthIcon.sprite = growth.icon;
            growthLabel.text = growth.displayName;
            growthValue.text = $"+{growth.perLevel:0.#}% per level";
        }

        private static void SetBar(StatBar bar, float value, float reference)
        {
            if (bar != null)
                bar.SetValue(value / reference, value.ToString("0.#"));
        }

        private float GetTotalWeaponDamage(HeroStaticData heroData)
        {
            float total = 0f;
            foreach (WeaponTypeId weaponId in heroData.startWeapons)
            {
                WeaponStaticData weaponData = _staticData.ForWeapon(weaponId);
                if (weaponData != null)
                    total += weaponData.damage;
            }
            return total;
        }
    }
}