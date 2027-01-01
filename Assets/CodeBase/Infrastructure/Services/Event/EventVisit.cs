using CodeBase.StaticData.Deal;
using CodeBase.StaticData.Event;

namespace CodeBase.Infrastructure.Services.Event
{
    /// <summary>An event the hero came to, with what was picked for this visit.</summary>
    public class EventVisit
    {
        public readonly EventStaticData Event;

        /// <summary>The deal on offer; null when the event offers none.</summary>
        public readonly DealStaticData Deal;

        public EventVisit(EventStaticData eventData, DealStaticData deal)
        {
            Event = eventData;
            Deal = deal;
        }
    }

    /// <summary>What an option led to.</summary>
    public class EventOutcome
    {
        public string Text;

        /// <summary>Gains and losses, one per line (rich text).</summary>
        public string Details;
        public int GoldPaid;
    }
}
