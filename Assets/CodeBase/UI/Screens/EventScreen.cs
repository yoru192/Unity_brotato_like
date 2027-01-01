using System;
using System.Collections.Generic;
using CodeBase.UI.Elements;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI.Screens
{
    /// <summary>A story with answers to choose from, then its result. Treasure shows only the result.</summary>
    public class EventScreen : MonoBehaviour
    {
        public struct Answer
        {
            public string Label;
            public string Details;

            /// <summary>Why it cannot be taken; null when it can.</summary>
            public string Blocked;
        }

        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI storyText;
        [Tooltip("Gains and losses on the result page.")]
        [SerializeField] private TextMeshProUGUI detailsText;
        [SerializeField] private Transform answersRoot;
        [SerializeField] private EventOptionView answerPrefab;
        [SerializeField] private Button continueButton;
        [Tooltip("The icon of a treasure node.")]
        [SerializeField] private Sprite treasureIcon;

        private Action _onContinue;

        private void Awake() => continueButton.onClick.AddListener(OnContinueClicked);

        private void OnDestroy() => continueButton.onClick.RemoveListener(OnContinueClicked);

        public void ShowStory(string title, string story, Sprite picture, List<Answer> answers, Action<int> onAnswer)
        {
            SetPage(title, story, picture, isResult: false);
            for (int i = 0; i < answers.Count; i++)
            {
                int index = i;
                EventOptionView view = Instantiate(answerPrefab, answersRoot);
                view.Construct(answers[i].Label, answers[i].Details, answers[i].Blocked, () => onAnswer(index));
            }
        }

        public void ShowResult(string title, string story, Sprite picture, string details, Action onContinue)
        {
            SetPage(title, story, picture, isResult: true);
            detailsText.text = details;
            _onContinue = onContinue;
        }

        public void ShowTreasure(string details, Action onContinue) =>
            ShowResult("Treasure", "The chest was waiting for someone to find it.", treasureIcon, details, onContinue);

        private void SetPage(string title, string story, Sprite picture, bool isResult)
        {
            titleText.text = title;
            storyText.text = story;
            icon.sprite = picture;
            answersRoot.gameObject.SetActive(!isResult);
            detailsText.gameObject.SetActive(isResult);
            continueButton.gameObject.SetActive(isResult);
        }

        private void OnContinueClicked() => _onContinue?.Invoke();
    }
}
