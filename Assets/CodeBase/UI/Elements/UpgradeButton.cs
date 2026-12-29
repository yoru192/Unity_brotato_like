using System;
using CodeBase.StaticData;
using MoreMountains.Feedbacks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI.Elements
{
    public class UpgradeButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private Image background;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI descriptionText;

        [Header("Frame by kind")]
        [Tooltip("Shown for perks (purple frame, corner decor, PERK tag).")]
        [SerializeField] private GameObject perkFrame;
        [Tooltip("Shown for stat upgrades (plain grey frame).")]
        [SerializeField] private GameObject statFrame;

        private UpgradeStaticData _upgradeData;
        private Action<UpgradeStaticData> _onClick;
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

        public void Initialize(UpgradeStaticData upgradeData, Action<UpgradeStaticData> onClick)
        {
            _upgradeData = upgradeData;
            _onClick = onClick;
            
            if (background != null && upgradeData.background != null)
                background.sprite = upgradeData.background;
            
            if (icon != null && upgradeData.icon != null)
                icon.sprite = upgradeData.icon;
        
            if (nameText != null)
                nameText.text = upgradeData.upgradeName;
        
            if (descriptionText != null)
                descriptionText.text = upgradeData.description;

            bool isPerk = upgradeData.kind == UpgradeKind.Perk;
            if (perkFrame != null)
                perkFrame.SetActive(isPerk);
            if (statFrame != null)
                statFrame.SetActive(!isPerk);
        }
        private void OnClick()
        {
            _onClick?.Invoke(_upgradeData);
        }
    }
}