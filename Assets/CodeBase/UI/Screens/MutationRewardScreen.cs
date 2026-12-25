using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI.Screens
{
    /// <summary>
    /// What a beaten elite's chest gave: gold, a heal, a level-up card, or a weapon transformation or its awakening.
    /// The name stays from when it showed only transformations, so the prefab keeps its script reference.
    /// </summary>
    public class MutationRewardScreen : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private Button continueButton;

        private Action _onContinue;

        public void Construct(Sprite rewardIcon, string title, string description, Action onContinue)
        {
            icon.sprite = rewardIcon;
            icon.enabled = rewardIcon != null;
            nameText.text = title;
            descriptionText.text = description;
            _onContinue = onContinue;
            continueButton.onClick.AddListener(OnContinueClicked);
        }

        private void OnDestroy() => continueButton.onClick.RemoveListener(OnContinueClicked);

        private void OnContinueClicked() => _onContinue?.Invoke();
    }
}
