using System.Collections.Generic;
using System.Linq;

namespace CodeBase.Infrastructure.Map
{
    /// <summary>
    /// A fully built branching map. Reconstructable from <see cref="Seed"/> alone, so only the
    /// seed (plus the chosen path) needs to be persisted in player progress.
    /// </summary>
    public class GeneratedMap
    {
        public readonly int Seed;
        public readonly int Rows;
        public readonly int Columns;

        /// <summary>Nodes grouped by row, bottom (0) to top (Rows - 1), without the Ancient. Inner list is sorted by column.</summary>
        public readonly List<List<MapNode>> NodesByRow;

        /// <summary>The start of every route: leads to all entrances.</summary>
        public readonly MapNode Ancient;

        public GeneratedMap(int seed, int rows, int columns, List<List<MapNode>> nodesByRow)
        {
            Seed = seed;
            Rows = rows;
            Columns = columns;
            NodesByRow = nodesByRow;
            Ancient = CreateAncient();
        }

        public IEnumerable<MapNode> AllNodes => NodesByRow.SelectMany(row => row).Prepend(Ancient);

        public IReadOnlyList<MapNode> Entrances => NodesByRow.Count > 0 ? NodesByRow[0] : new List<MapNode>();

        private MapNode CreateAncient()
        {
            var ancient = new MapNode(-1, Columns / 2) { Id = MapNode.AncientId, Type = NodeType.Ancient };
            ancient.Outgoing.AddRange(Entrances);
            return ancient;
        }

        public MapNode NodeById(int id) => AllNodes.FirstOrDefault(node => node.Id == id);
    }
}
