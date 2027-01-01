using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI.Elements
{
    /// <summary>One answer on the event screen: what the hero does, and what it costs and gives.</summary>
    public class EventOptionView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TextMeshProUGUI labelText;
        [SerializeField] private TextMeshProUGUI detailsText;
        [Range(0f, 1f)]
        [SerializeField] private float blockedAlpha = 0.55f;

        private Action _onClicked;

        private void Awake() => button.onClick.AddListener(OnClicked);

        private void OnDestroy() => button.onClick.RemoveListener(OnClicked);

        /// <param name="blocked">Why it cannot be taken; null when it can.</param>
        public void Construct(string label, string details, string blocked, Action onClicked)
        {
            _onClicked = onClicked;
            labelText.text = label;
            detailsText.text = blocked == null ? details : $"{details}   ({blocked})";
            detailsText.gameObject.SetActive(!string.IsNullOrEmpty(detailsText.text));
            button.interactable = blocked == null;
            group.alpha = blocked == null ? 1f : blockedAlpha;
        }

        private void OnClicked() => _onClicked?.Invoke();
    }
}
