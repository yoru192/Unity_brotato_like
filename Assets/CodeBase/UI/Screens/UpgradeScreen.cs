using System;
using System.Collections.Generic;
using CodeBase.StaticData;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Perk;
using CodeBase.UI.Elements;
using MoreMountains.Feedbacks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CodeBase.UI.Screens
{
    /// <summary>A level-up: first a perk card, then, under the cards, a stat.</summary>
    public class UpgradeScreen : MonoBehaviour
    {
        private const float GrowthWidth = 1500f;

        // Under the cards (450 high, in the middle of the screen), where the reroll button was.
        private const float StatTitleY = -262f;
        private const float StatRowY = -350f;
        private const float StatGap = 28f;

        [SerializeField] private UpgradeButton upgradeButtonPrefab;
        [SerializeField] private Transform[] upgradesContainers;

        [Tooltip("Cards land face down together, then flip one by one from left to right this many seconds apart.")]
        [SerializeField] private float flipInterval = 0.65f;

        [Tooltip("Extra time the first card stays face down after landing (room for the deal-in and the pre-flip wobble).")]
        [SerializeField] private float firstFlipDelay = 0.3f;

        [Tooltip("Delay between the cards' deal-in animations, left to right.")]
        [SerializeField] private float dealStagger = 0.05f;

        [Tooltip("What the hero's own stats gained with this level.")]
        [SerializeField] private TextMeshProUGUI growthText;

        [Header("Reroll")]
        [SerializeField] private Button rerollButton;
        [SerializeField] private TextMeshProUGUI rerollCostText;

        private List<UpgradeButton> _activeButtons = new List<UpgradeButton>();
        private readonly List<UpgradeCardAnimator> _activeCards = new List<UpgradeCardAnimator>();
        private Func<UpgradeStaticData, int> _picksOf;
        private Action<PerkOffer> _onPerkSelected;
        private Action _onReroll;
        private Action<int> _onStatSelected;
        private int _statCount;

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

        /// <param name="picksOf">How many cards of a perk are already taken.</param>
        public void Construct(List<PerkOffer> perks, Func<UpgradeStaticData, int> picksOf, Action<PerkOffer> onPerkSelected,
            Action onReroll)
        {
            _picksOf = picksOf;
            _onPerkSelected = onPerkSelected;
            _onReroll = onReroll;
            ShowOptions(perks);
        }

        /// <summary>Shows what the new level gave the hero's own stats; hidden when there was nothing to gain.</summary>
        /// <param name="damageNow">Damage of the hero's weapon now, the new level included.</param>
        public void ShowGrowth(IReadOnlyList<HeroGrowth> growths, int level, int damageNow)
        {
            string text = GrowthLine(growths, level, damageNow);
            growthText.gameObject.SetActive(text.Length > 0);
            growthText.text = text;
            // Two stats are longer than the one the prefab was made for.
            growthText.rectTransform.sizeDelta = new Vector2(GrowthWidth, growthText.rectTransform.sizeDelta.y);
        }

        /// <summary>"Level 2:  Armor +4% (4% now)    Damage +1 (4 now)"; empty when nothing has grown.</summary>
        public static string GrowthLine(IReadOnlyList<HeroGrowth> growths, int level, int damageNow)
        {
            var gains = new List<string>();
            foreach (HeroGrowth growth in growths)
            {
                float gained = growth.ValueAt(level) - growth.ValueAt(level - 1);
                if (gained <= 0f) continue;

                // The player knows the damage of the hits, not the part of it that the level gives.
                float now = growth.stat == HeroGrowthStat.Damage ? damageNow : growth.ValueAt(level);
                gains.Add($"{growth.displayName} +{growth.Format(gained)} ({growth.Format(now)} now)");
            }

            return gains.Count > 0 ? $"Level {level}:  {string.Join("    ", gains)}" : string.Empty;
        }

        /// <summary>Rebuilds the option buttons. Called on first show and after every reroll.</summary>
        public void ShowOptions(List<PerkOffer> perks)
        {
            ClearButtons();

            int count = Mathf.Min(perks.Count, upgradesContainers.Length);
            for (int i = 0; i < count; i++)
            {
                // The card sits inside a rig: the card's Feel flip animates the card itself, the rig adds deal-in,
                // wobble, reveal punch and hover on top without fighting it.
                var rig = new GameObject("CardRig", typeof(RectTransform), typeof(CanvasGroup), typeof(UpgradeCardAnimator));
                rig.layer = upgradesContainers[i].gameObject.layer;
                rig.transform.SetParent(upgradesContainers[i], false);

                UpgradeButton button = Instantiate(upgradeButtonPrefab, rig.transform);
                button.Initialize(perks[i], _picksOf(perks[i].Perk), OnButtonClicked);
                button.DelayFlip(firstFlipDelay + i * flipInterval);
                _activeButtons.Add(button);

                var card = rig.GetComponent<UpgradeCardAnimator>();
                card.Construct(button, i * dealStagger, button.FlipStartDelay, perks[i].Rarity, OnCardHoverChanged);
                _activeCards.Add(card);
            }
        }

        /// <summary>The second step: the taken card stays bright, the others fade, the stats appear under them.</summary>
        /// <param name="takenCard">Index of the card, -1 when there was none to take.</param>
        /// <param name="onStatSelected">Called once with the index of the stat.</param>
        public void ShowStats(List<StatPreview> stats, int takenCard, Action<int> onStatSelected)
        {
            for (int i = 0; i < _activeCards.Count; i++)
                _activeCards[i].Freeze(i == takenCard);
            if (rerollButton != null)
                rerollButton.gameObject.SetActive(false);

            var middle = new Vector2(0.5f, 0.5f);
            UiParts.Text(UiParts.Rect("StatTitle", transform, middle, new Vector2(0f, StatTitleY), new Vector2(700f, 40f)),
                upgradeButtonPrefab.NameText, "Now pick a stat", 28f, UiParts.Pale, TextAlignmentOptions.Center);

            float step = StatButton.Size.x + StatGap;
            for (int i = 0; i < stats.Count; i++)
            {
                int index = i;
                var position = new Vector2((i - (stats.Count - 1) * 0.5f) * step, StatRowY);
                StatButton.Create(transform, position, stats[i], i + 1, upgradeButtonPrefab, () => SelectStat(index));
            }

            _statCount = stats.Count;
            _onStatSelected = onStatSelected;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (_onStatSelected == null || keyboard == null) return;

            if (keyboard.digit1Key.wasPressedThisFrame) SelectStat(0);
            else if (keyboard.digit2Key.wasPressedThisFrame) SelectStat(1);
            else if (keyboard.digit3Key.wasPressedThisFrame) SelectStat(2);
        }

        private void SelectStat(int index)
        {
            if (_onStatSelected == null || index >= _statCount) return;

            Action<int> onSelected = _onStatSelected;
            _onStatSelected = null;
            onSelected(index);
        }

        /// <summary>Updates the reroll button label with the current cost and disables it when unaffordable.</summary>
        public void SetRerollState(int cost, bool affordable)
        {
            if (rerollCostText != null)
                rerollCostText.text = cost.ToString();

            if (rerollButton != null)
                rerollButton.interactable = affordable;
        }

        private void OnButtonClicked(PerkOffer perk)
        {
            _onPerkSelected?.Invoke(perk);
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
