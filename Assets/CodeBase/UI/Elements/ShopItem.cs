using System;
using System.Globalization;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Audio;
using CodeBase.StaticData;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace CodeBase.UI.Elements
{
    public class ShopItem : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private Image background;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private TextMeshProUGUI price;
        [Tooltip("Coin icon next to the price; hidden once the item is sold.")]
        [SerializeField] private GameObject priceIcon;

        [Header("Price colours")]
        [SerializeField] private Color affordableColor = new Color(0.965f, 0.882f, 0.612f);
        [SerializeField] private Color unaffordableColor = new Color(0.95f, 0.42f, 0.38f);
        [SerializeField] private Color soldColor = new Color(0.6f, 0.6f, 0.6f);

        private ShopItemStaticData _itemData;
        private Action<ShopItem> _onItemClicked;
        private bool _sold;
        private bool _useless;
        private IAudioService _audioService;

        public ShopItemStaticData Data => _itemData;

        private void Awake()
        {
            _audioService = AllServices.Container.Single<IAudioService>();
            button.onClick.AddListener(OnClick);
        }

        public void Initialize(ShopItemStaticData itemData, Action<ShopItem> onItemClicked, int currentBalance)
        {
            _itemData = itemData;
            _useless = false;
            _onItemClicked = onItemClicked;
        
            if (background != null && itemData.itemBackground != null)
                background.sprite = itemData.itemBackground;
        
            if (icon != null && itemData.itemIcon != null)
                icon.sprite = itemData.itemIcon;
        
            if (nameText != null)
                nameText.text = itemData.itemName;
        
            if (descriptionText != null)
                descriptionText.text = itemData.itemDescription;
        
            if (price != null)
                price.text = itemData.itemPrice.ToString();
        
            UpdateAffordability(currentBalance);
        }
        
        public void UpdateAffordability(int currentBalance)
        {
            if (_sold) return;

            bool affordable = currentBalance >= _itemData.itemPrice;
            if (price != null)
                price.color = affordable ? affordableColor : unaffordableColor;
            if (button != null)
                button.interactable = affordable && !_useless;
        }

        /// <summary>The item cannot be bought any more; the note says why.</summary>
        public void ShowUnavailable(string note, int currentBalance)
        {
            if (_sold) return;

            _useless = true;
            ShowNote(note, unaffordableColor);
            UpdateAffordability(currentBalance);
        }

        /// <summary>A heal shows what it really restores now; at full health it cannot be bought.</summary>
        public void ShowHeal(float restored, int currentBalance)
        {
            if (_sold) return;

            _useless = restored <= 0f;
            if (_useless)
                ShowNote("Health is already full", unaffordableColor);
            else
                ShowNote($"Now: +{restored.ToString("0.#", CultureInfo.InvariantCulture)} HP", affordableColor);

            UpdateAffordability(currentBalance);
        }

        private void ShowNote(string note, Color color)
        {
            if (descriptionText != null)
                descriptionText.text =
                    $"{_itemData.itemDescription}\n<color=#{ColorUtility.ToHtmlStringRGB(color)}>{note}</color>";
        }

        /// <summary>Marks the item as bought: disables the button and shows it as sold.</summary>
        public void MarkSold()
        {
            _sold = true;
            if (button != null)
                button.interactable = false;
            if (price != null)
            {
                price.text = "SOLD";
                price.color = soldColor;
            }
            if (priceIcon != null)
                priceIcon.SetActive(false);
        }

        private void OnClick()
        {
            _audioService.PlaySfx(AudioClipId.ShopItemPick);
            _onItemClicked?.Invoke(this);
        }
    }
}