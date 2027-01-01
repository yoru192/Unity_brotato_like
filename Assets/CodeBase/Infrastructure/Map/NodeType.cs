namespace CodeBase.Infrastructure.Map
{
    public enum NodeType
    {
        Combat = 0,
        Elite = 1,
        Shop = 2,
        Boss = 3,
        Campfire = 4,
        Treasure = 5,
        /// <summary>The "?" node.</summary>
        Unknown = 6,
        /// <summary>Only what a "?" node can turn into, never on the map itself.</summary>
        Event = 7,
        /// <summary>The start of the map, below the first row.</summary>
        Ancient = 8,
    }
}
