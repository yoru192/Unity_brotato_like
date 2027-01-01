using System;
using System.Collections.Generic;
using CodeBase.Infrastructure.Map;
using CodeBase.StaticData.Event;

namespace CodeBase.Data
{
    /// <summary>
    /// Persisted state of the procedural level map. The map itself is rebuilt from <see cref="seed"/>,
    /// so only the seed and the player's path through it are stored.
    /// </summary>
    [Serializable]
    public class MapProgress
    {
        public bool hasMap;
        public int version;
        public int seed;

        /// <summary>Node ids completed so far, in completion order. The last one defines the frontier.</summary>
        public List<int> completedNodeIds = new List<int>();

        /// <summary>Node currently selected and being played; -1 when the player is back at the map.</summary>
        public int currentNodeId = -1;

        /// <summary>"?" nodes opened so far and what they turned out to be.</summary>
        public List<OpenedRoom> openedRooms = new List<OpenedRoom>();

        /// <summary>How many "?" in a row were not a fight / shop / treasure: each one raises that chance.</summary>
        public int unknownWithoutFight;
        public int unknownWithoutShop;
        public int unknownWithoutTreasure;

        public List<EventId> seenEvents = new List<EventId>();

        /// <summary>A new map: nothing on it was visited yet.</summary>
        public void Reset(int newVersion, int newSeed)
        {
            hasMap = true;
            version = newVersion;
            seed = newSeed;
            completedNodeIds.Clear();
            currentNodeId = -1;
            openedRooms.Clear();
            unknownWithoutFight = 0;
            unknownWithoutShop = 0;
            unknownWithoutTreasure = 0;
            seenEvents.Clear();
        }
    }

    [Serializable]
    public struct OpenedRoom
    {
        public int nodeId;
        public NodeType type;
    }
}
