using System;
using CodeBase.StaticData.Relic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CodeBase.UI.Elements
{
    /// <summary>One relic in the row: its picture, its counter and the hover that opens the tooltip.</summary>
    public class RelicIcon : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI counterText;

        private Action<RelicIcon> _onEnter;
        private Action _onExit;

        public RelicStaticData Relic { get; private set; }

        public void Construct(RelicStaticData relic, Action<RelicIcon> onEnter, Action onExit)
        {
            Relic = relic;
            _onEnter = onEnter;
            _onExit = onExit;
            icon.sprite = relic.icon;
        }

        public void ShowCounter(int counter)
        {
            counterText.gameObject.SetActive(counter > 0);
            if (counter > 0)
                counterText.SetText("{0}", counter);
        }

        public void OnPointerEnter(PointerEventData eventData) => _onEnter?.Invoke(this);

        public void OnPointerExit(PointerEventData eventData) => _onExit?.Invoke();
    }
}
