using CodeBase.Infrastructure.Map;

namespace CodeBase.Infrastructure.Services.Map
{
    /// <summary>Decides what is behind a "?" node of the map.</summary>
    public interface IUnknownRoomService : IService
    {
        /// <summary>
        /// Combat, Shop, Treasure or Event. Rolled when the node is opened for the first time, later calls return the
        /// same room. Every kind that did not come up is more likely in the next "?"; the one that did starts over.
        /// </summary>
        NodeType Open(MapNode node);
    }
}
