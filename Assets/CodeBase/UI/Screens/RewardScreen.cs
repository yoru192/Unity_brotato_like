using System;
using System.Collections.Generic;
using CodeBase.UI.Elements;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI.Screens
{
    /// <summary>Rewards to take one of: a weapon transformation or relics.</summary>
    public class RewardScreen : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private Transform cardsRoot;
        [SerializeField] private RewardCard cardPrefab;
        [SerializeField] private Button skipButton;

        private Action<int> _onTaken;
        private Action _onSkipped;
        private bool _isAnswered;

        private void Awake() => skipButton.onClick.AddListener(OnSkipClicked);

        private void OnDestroy() => skipButton.onClick.RemoveListener(OnSkipClicked);

        /// <param name="onTaken">Gets the index of the reward.</param>
        /// <param name="onSkipped">null = the player has to take one.</param>
        public void Construct(string title, List<Reward> rewards, Action<int> onTaken, Action onSkipped = null)
        {
            titleText.text = title;
            _onTaken = onTaken;
            _onSkipped = onSkipped;
            skipButton.gameObject.SetActive(onSkipped != null);

            for (int i = 0; i < rewards.Count; i++)
            {
                int index = i;
                Instantiate(cardPrefab, cardsRoot).Construct(rewards[i], () => OnCardTaken(index));
            }
        }

        private void OnCardTaken(int index)
        {
            if (TryAnswer())
                _onTaken?.Invoke(index);
        }

        private void OnSkipClicked()
        {
            if (TryAnswer())
                _onSkipped?.Invoke();
        }

        // A second click before the screen is gone must not give a second reward.
        private bool TryAnswer()
        {
            if (_isAnswered) return false;
            _isAnswered = true;
            return true;
        }
    }
}
