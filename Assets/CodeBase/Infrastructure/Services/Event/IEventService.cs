using CodeBase.Infrastructure.Map;
using CodeBase.StaticData.Event;

namespace CodeBase.Infrastructure.Services.Event
{
    /// <summary>Events behind "?" nodes: which one comes up, what its options cost and give.</summary>
    public interface IEventService : IService
    {
        /// <summary>A random event not seen in this run (all over again when there are no new ones); null if none fits.</summary>
        EventVisit Open(MapNode node);

        /// <summary>Price and gains of the option in numbers of this hero (rich text).</summary>
        string Describe(EventVisit visit, EventOption option);

        int GoldPrice(EventVisit visit, EventOption option);

        /// <summary>Why the option cannot be taken now; null when it can.</summary>
        string WhyBlocked(EventVisit visit, EventOption option);

        /// <summary>Takes the price and gives the result; null (and nothing happens) when the option is blocked.</summary>
        EventOutcome Take(EventVisit visit, EventOption option);
    }
}
