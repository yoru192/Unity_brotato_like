using System;
using CodeBase.StaticData.Weapon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI.Screens
{
    /// <summary>What a beaten elite gave: a weapon transformation or its awakening.</summary>
    public class MutationRewardScreen : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private Button continueButton;

        private Action _onContinue;

        /// <param name="level">1-based level that was given.</param>
        public void Construct(WeaponMutationStaticData mutation, int level, Action onContinue)
        {
            icon.sprite = mutation.icon;
            nameText.text = mutation.TitleFor(level);
            descriptionText.text = mutation.ForLevel(level).description;
            _onContinue = onContinue;
            continueButton.onClick.AddListener(OnContinueClicked);
        }

        private void OnDestroy() => continueButton.onClick.RemoveListener(OnContinueClicked);

        private void OnContinueClicked() => _onContinue?.Invoke();
    }
}
