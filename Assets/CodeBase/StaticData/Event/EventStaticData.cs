using System;
using System.Collections.Generic;
using UnityEngine;

namespace CodeBase.StaticData.Event
{
    /// <summary>
    /// An event behind a "?" node (Resources/StaticData/Events). The lines with prices and gains are written by the game
    /// from the effects, so the texts must not repeat numbers. "Leave" is added to every event.
    /// </summary>
    [CreateAssetMenu(fileName = "Event", menuName = "StaticData/Event")]
    public class EventStaticData : ScriptableObject
    {
        public EventId id;
        public string title;
        [TextArea(2, 5)] public string text;
        public Sprite icon;
        public List<EventOption> options = new List<EventOption>();

        [Tooltip("The button that walks away.")]
        public string leaveLabel = "Leave";

        public bool OffersDeal => options.Exists(option => option.effects.Exists(effect => effect.kind == EventEffectKind.Deal));
    }

    [Serializable]
    public class EventOption
    {
        public string label;

        [Tooltip("Always happen: the price and the sure gains.")]
        public List<EventEffect> effects = new List<EventEffect>();

        [Tooltip("Happen with the chance below, on top of the effects above.")]
        public List<EventEffect> luckyEffects = new List<EventEffect>();
        [Range(0f, 1f)] public float luckyChance;

        [TextArea(1, 4)] public string result;
        [Tooltip("Shown instead of the result when the lucky effects did not happen.")]
        [TextArea(1, 4)] public string unluckyResult;

        public bool IsGamble => luckyEffects.Count > 0;
    }
}
