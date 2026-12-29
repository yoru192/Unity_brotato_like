using System;
using CodeBase.StaticData.Perk;
using MoreMountains.Feedbacks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI.Elements
{
    public class UpgradeButton : MonoBehaviour
    {
        private static readonly Color TakenColor = new Color(0.88f, 0.85f, 0.92f, 0.7f);

        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private Image background;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI descriptionText;

        [Header("Frame by rarity")]
        [Tooltip("Shown for Epic cards (purple frame, corner decor).")]
        [SerializeField] private GameObject perkFrame;
        [Tooltip("Shown for Common and, tinted blue, for Rare cards (plain grey frame).")]
        [SerializeField] private GameObject statFrame;

        private PerkOffer _offer;
        private Action<PerkOffer> _onClick;
        private MMF_Player _flipPlayer;

        /// <summary>The look of a card, for parts of the screen that are built from code.</summary>
        public Image BackImage => background;
        public Image FrameImage => statFrame.GetComponent<Image>();
        public TMP_Text NameText => nameText;

        private void Awake()
        {
            _flipPlayer = GetComponent<MMF_Player>();
            button.onClick.AddListener(OnClick);
        }

        /// <summary>
        /// Seconds from the flip feedback's autoplay until the flip itself starts: the "card lands" part
        /// (everything before the holding pause that the pause waits for) plus the pause.
        /// </summary>
        public float FlipStartDelay
        {
            get
            {
                if (_flipPlayer == null)
                    return 0f;

                float landing = 0f;
                foreach (MMF_Feedback feedback in _flipPlayer.FeedbacksList)
                {
                    if (feedback is MMF_HoldingPause pause)
                        return landing + pause.PauseDuration;
                    if (!feedback.Active || feedback.Timing.ExcludeFromHoldingPauses)
                        continue;
                    landing = Mathf.Max(landing, feedback.Timing.InitialDelay + feedback.FeedbackDuration);
                }
                return landing;
            }
        }

        /// <summary>
        /// Keeps the card face down longer before it flips: extends the holding pause between the
        /// "card lands" and "card flips" parts of the flip feedback. Call before the player autoplays (Start).
        /// </summary>
        public void DelayFlip(float extraDelay)
        {
            if (_flipPlayer == null || extraDelay <= 0f)
                return;

            foreach (MMF_Feedback feedback in _flipPlayer.FeedbacksList)
            {
                if (feedback is MMF_HoldingPause pause)
                {
                    pause.PauseDuration += extraDelay;
                    return;
                }
            }
        }

        /// <summary>Call once: the parts that the prefab does not have are built here.</summary>
        /// <param name="picks">How many cards of this perk are already taken.</param>
        public void Initialize(PerkOffer offer, int picks, Action<PerkOffer> onClick)
        {
            _offer = offer;
            _onClick = onClick;

            if (background != null && offer.Perk.background != null)
                background.sprite = offer.Perk.background;

            if (icon != null && offer.Perk.icon != null)
                icon.sprite = offer.Perk.icon;

            nameText.text = offer.Perk.upgradeName;
            descriptionText.text = offer.Description;
            RarityLook.Apply(offer.Rarity, statFrame, perkFrame);
            ShowPicks(offer.Perk.maxPicks, picks);
        }

        // The name gives a line to the description, the description one to "Taken 1/3".
        private void ShowPicks(int maxPicks, int picks)
        {
            Place(nameText.rectTransform, -196f, 44f);
            Place(descriptionText.rectTransform, -242f, 88f);
            if (maxPicks <= 0) return;

            RectTransform rect = UiParts.Rect("Taken", nameText.transform.parent, new Vector2(0.5f, 1f),
                new Vector2(0f, -331f), new Vector2(200f, 24f));
            UiParts.Text(rect, descriptionText, $"Taken {picks}/{maxPicks}", 18f, TakenColor, TextAlignmentOptions.Center);
        }

        private static void Place(RectTransform rect, float y, float height)
        {
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
        }

        private void OnClick()
        {
            _onClick?.Invoke(_offer);
        }
    }
}