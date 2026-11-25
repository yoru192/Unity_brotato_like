using System.Collections.Generic;
using UnityEngine;

namespace CodeBase.StaticData.Arena
{
    /// <summary>
    /// Biomes in map order (e.g. forest → swamp → hive): the map rows are split evenly between them,
    /// so the arena changes as the player climbs. Boss nodes always get <see cref="boss"/> if it is set.
    /// </summary>
    [CreateAssetMenu(fileName = "ArenaBiomeLibrary", menuName = "StaticData/Arena/Biome Library")]
    public class ArenaBiomeLibrary : ScriptableObject
    {
        public List<ArenaBiomeStaticData> byMapProgress = new List<ArenaBiomeStaticData>();
        public ArenaBiomeStaticData boss;

        /// <param name="row">Row of the node on the map (0 = bottom); negative when the run was started outside the map.</param>
        /// <param name="rows">Total rows of the map.</param>
        public ArenaBiomeStaticData ForNode(int row, int rows, bool isBoss)
        {
            if (isBoss && boss != null)
                return boss;

            if (byMapProgress.Count == 0)
                return null;

            if (row < 0 || rows <= 0)
                return byMapProgress[0];

            int index = Mathf.Clamp(row * byMapProgress.Count / rows, 0, byMapProgress.Count - 1);
            return byMapProgress[index];
        }
    }
}
