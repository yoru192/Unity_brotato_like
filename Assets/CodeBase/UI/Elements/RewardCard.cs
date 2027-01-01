using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI.Elements
{
    public class RewardCard : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI kindText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private Button takeButton;

        private Action _onTaken;

        private void Awake() => takeButton.onClick.AddListener(OnTakeClicked);

        private void OnDestroy() => takeButton.onClick.RemoveListener(OnTakeClicked);

        public void Construct(Reward reward, Action onTaken)
        {
            _onTaken = onTaken;
            icon.sprite = reward.Icon;
            nameText.text = reward.Name;
            kindText.text = reward.Kind;
            descriptionText.text = reward.Description;
        }

        private void OnTakeClicked() => _onTaken?.Invoke();
    }
}
