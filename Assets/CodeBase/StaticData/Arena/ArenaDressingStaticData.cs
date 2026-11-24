using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace CodeBase.StaticData.Arena
{
    /// <summary>
    /// How an arena layout is dressed with obstacles. Placement is generated from a seed by
    /// ArenaDressingGenerator, so the same map node always gets the same arena.
    /// </summary>
    [CreateAssetMenu(fileName = "ArenaDressing", menuName = "StaticData/Arena/Dressing")]
    public class ArenaDressingStaticData : ScriptableObject
    {
        [Tooltip("Obstacle kinds; bigger ones are placed first.")]
        public List<ObstacleEntry> obstacles = new List<ObstacleEntry>();

        [Tooltip("Minimum free gap between two obstacles, so no passage is narrower and no pocket is closed.")]
        [Min(0f)] public float minPassage = 4f;

        [Tooltip("No obstacles within this distance of the hero start.")]
        [Min(0f)] public float heroClearRadius = 12f;

        [Tooltip("Keep obstacles this far from the arena walls, so the edge stays walkable.")]
        [Min(0f)] public float edgeInset = 4f;

        [Tooltip("Random positions tried per obstacle before it is skipped.")]
        [Min(1)] public int attemptsPerObstacle = 30;

        [Serializable]
        public class ObstacleEntry
        {
            public AssetReferenceGameObject prefab;

            [Tooltip("Footprint radius used for spacing (match the prefab's collider).")]
            [Min(0.1f)] public float radius = 1f;

            [Min(0)] public int count = 10;
        }
    }
}
