using System;
using System.Collections.Generic;
using CodeBase.StaticData;
using CodeBase.StaticData.Hero;
using CodeBase.UI.Elements;
using MoreMountains.Feedbacks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI.Screens
{
    public class UpgradeScreen : MonoBehaviour
    {
        [SerializeField] private UpgradeButton upgradeButtonPrefab;
        [SerializeField] private Transform[] upgradesContainers;

        [Tooltip("Cards land face down together, then flip one by one from left to right this many seconds apart.")]
        [SerializeField] private float flipInterval = 0.65f;

        [Tooltip("Extra time the first card stays face down after landing (room for the deal-in and the pre-flip wobble).")]
        [SerializeField] private float firstFlipDelay = 0.3f;

        [Tooltip("Delay between the cards' deal-in animations, left to right.")]
        [SerializeField] private float dealStagger = 0.05f;

        [Tooltip("What the hero's own stat gained with this level.")]
        [SerializeField] private TextMeshProUGUI growthText;

        [Header("Reroll")]
        [SerializeField] private Button rerollButton;
        [SerializeField] private TextMeshProUGUI rerollCostText;

        private List<UpgradeButton> _activeButtons = new List<UpgradeButton>();
        private readonly List<UpgradeCardAnimator> _activeCards = new List<UpgradeCardAnimator>();
        private Action<UpgradeStaticData> _onUpgradeSelected;
        private Action _onReroll;

        /// <summary>Seconds until the last card starts to turn over: before that the player cannot compare them.</summary>
        public float RevealSeconds => firstFlipDelay + Mathf.Max(0, _activeButtons.Count - 1) * flipInterval;

        private void Awake()
        {
            foreach (MMF_Player player in GetComponentsInChildren<MMF_Player>(true))
            {
                player.ForceTimescaleMode = true;
                player.ForcedTimescaleMode = TimescaleModes.Unscaled;
            }

            if (rerollButton != null)
                rerollButton.onClick.AddListener(OnRerollClicked);
        }

        private void OnDestroy()
        {
            if (rerollButton != null)
                rerollButton.onClick.RemoveListener(OnRerollClicked);
        }

        public void Construct(List<UpgradeStaticData> upgrades, Action<UpgradeStaticData> onUpgradeSelected,
            Action onReroll)
        {
            _onUpgradeSelected = onUpgradeSelected;
            _onReroll = onReroll;
            ShowOptions(upgrades);
        }

        /// <summary>Shows what the new level gave the hero's own stat; hidden when there was nothing to gain.</summary>
        public void ShowGrowth(HeroGrowth growth, int level)
        {
            float gained = growth != null ? growth.ValueAt(level) - growth.ValueAt(level - 1) : 0f;
            growthText.gameObject.SetActive(gained > 0f);
            if (gained > 0f)
                growthText.text = $"Level {level}:  {growth.displayName} +{gained:0.#}%  ({growth.ValueAt(level):0.#}% now)";
        }

        /// <summary>Rebuilds the option buttons. Called on first show and after every reroll.</summary>
        public void ShowOptions(List<UpgradeStaticData> upgrades)
        {
            ClearButtons();

            int count = Mathf.Min(upgrades.Count, upgradesContainers.Length);
            for (int i = 0; i < count; i++)
            {
                // The card sits inside a rig: the card's Feel flip animates the card itself, the rig adds deal-in,
                // wobble, reveal punch and hover on top without fighting it.
                var rig = new GameObject("CardRig", typeof(RectTransform), typeof(CanvasGroup), typeof(UpgradeCardAnimator));
                rig.layer = upgradesContainers[i].gameObject.layer;
                rig.transform.SetParent(upgradesContainers[i], false);

                UpgradeButton button = Instantiate(upgradeButtonPrefab, rig.transform);
                button.Initialize(upgrades[i], OnButtonClicked);
                button.DelayFlip(firstFlipDelay + i * flipInterval);
                _activeButtons.Add(button);

                var card = rig.GetComponent<UpgradeCardAnimator>();
                card.Construct(button, i * dealStagger, button.FlipStartDelay, upgrades[i].kind == UpgradeKind.Perk,
                    OnCardHoverChanged);
                _activeCards.Add(card);
            }
        }

        /// <summary>Updates the reroll button label with the current cost and disables it when unaffordable.</summary>
        public void SetRerollState(int cost, bool affordable)
        {
            if (rerollCostText != null)
                rerollCostText.text = cost.ToString();

            if (rerollButton != null)
                rerollButton.interactable = affordable;
        }

        private void OnButtonClicked(UpgradeStaticData upgrade)
        {
            _onUpgradeSelected?.Invoke(upgrade);
        }

        private void OnRerollClicked()
        {
            _onReroll?.Invoke();
        }

        private void OnCardHoverChanged(UpgradeCardAnimator hoveredCard, bool hovered)
        {
            foreach (UpgradeCardAnimator card in _activeCards)
            {
                if (card != null && card != hoveredCard)
                    card.SetDimmed(hovered);
            }
        }

        private void ClearButtons()
        {
            // Destroying the rig takes its card with it.
            foreach (UpgradeCardAnimator card in _activeCards)
            {
                if (card != null)
                    Destroy(card.gameObject);
            }
            _activeCards.Clear();
            _activeButtons.Clear();
        }
    }
}
