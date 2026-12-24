using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Serialization;

namespace CodeBase.StaticData.Arena
{
    /// <summary>
    /// How an arena layout is dressed with obstacles. Placement is generated from a seed by
    /// ArenaDressingGenerator, so the same map node always gets the same arena.
    /// Two layers: clusters (solid rock formations / ridges grown from a centre, with clearings
    /// between them) and loose scatter (partly around the clusters).
    /// </summary>
    [CreateAssetMenu(fileName = "ArenaDressing", menuName = "StaticData/Arena/Dressing")]
    public class ArenaDressingStaticData : ScriptableObject
    {
        public List<ObstacleEntry> obstacles = new List<ObstacleEntry>();

        [Header("Spacing")]
        [Tooltip("Minimum free gap between two obstacles that don't belong to the same formation, so no passage is narrower and no pocket is closed.")]
        [Min(0f)] public float minPassage = 4f;

        [Tooltip("No obstacles within this distance of the hero start.")]
        [Min(0f)] public float heroClearRadius = 12f;

        [Tooltip("Keep obstacles this far from the arena walls, so the edge stays walkable.")]
        [Min(0f)] public float edgeInset = 4f;

        [Tooltip("Random positions tried per obstacle before it is skipped.")]
        [Min(1)] public int attemptsPerObstacle = 30;

        [Header("Clusters (formations)")]
        [Min(0)] public int clusterCount = 20;

        [Tooltip("Minimum distance between cluster centres; the space between them stays open.")]
        [Min(0f)] public float clusterMinSpacing = 30f;

        [Min(1)] public int clusterMinMembers = 3;
        [Min(1)] public int clusterMaxMembers = 7;

        [Tooltip("Chance that a formation grows along one axis (a ridge) instead of in all directions.")]
        [Range(0f, 1f)] public float ridgeChance = 0.5f;

        [Header("Border wall")]
        [Tooltip("Obstacles packed along the arena edge so the boundary is visible. Their footprints stay within borderDepth from the edge; keep edgeInset >= borderDepth + minPassage so no narrow gap appears between the wall and the inner obstacles.")]
        public List<BorderEntry> border = new List<BorderEntry>();

        [Min(0f)] public float borderDepth = 4f;

        [Header("Decor (no collision)")]
        [Tooltip("Walk-through props (bushes, grass, bones): placed after the obstacles, never on top of them.")]
        public List<DecorEntry> decor = new List<DecorEntry>();

        [Tooltip("Chance that a decor prop is placed near a cluster instead of anywhere.")]
        [Range(0f, 1f)] public float decorNearClusterChance = 0.5f;

        [Header("Landmarks")]
        [Tooltip("Big props with a fixed place (the Brood Queen's nest). Obstacles keep minPassage from them, decor stays off them.")]
        public List<LandmarkEntry> landmarks = new List<LandmarkEntry>();

        [Header("Scatter")]
        [Tooltip("Chance that a loose obstacle is placed near a cluster instead of anywhere.")]
        [Range(0f, 1f)] public float scatterNearClusterChance = 0.6f;

        [Tooltip("How far from a cluster centre 'near a cluster' scatter can land.")]
        [Min(0f)] public float scatterNearClusterRadius = 14f;

        [Serializable]
        public class ObstacleEntry
        {
            public AssetReferenceGameObject prefab;

            [Tooltip("Footprint radius used for spacing (match the prefab's collider).")]
            [Min(0.1f)] public float radius = 1f;

            [Tooltip("Relative chance to be a formation member; 0 = never in formations.")]
            [Min(0f)] public float clusterWeight = 1f;

            [Tooltip("Loose obstacles of this kind placed after the clusters.")]
            [FormerlySerializedAs("count")]
            [Min(0)] public int scatterCount = 10;
        }

        [Serializable]
        public class BorderEntry
        {
            public AssetReferenceGameObject prefab;

            [Tooltip("Footprint radius (match the prefab's collider).")]
            [Min(0.1f)] public float radius = 2f;

            [Tooltip("Relative chance to be picked for the next piece of the wall.")]
            [Min(0f)] public float weight = 1f;
        }

        [Serializable]
        public class LandmarkEntry
        {
            public AssetReferenceGameObject prefab;

            [Tooltip("Where the prefab goes, from the centre of the arena.")]
            public Vector2 position;

            [Tooltip("Solid area from the prefab's origin (match the prefab's collider).")]
            public Rect footprint;

            /// <summary>Distance from a point to the solid area (0 inside).</summary>
            public float Distance(Vector2 arenaCentre, Vector2 point)
            {
                Vector2 local = point - arenaCentre - position;
                float x = Mathf.Max(footprint.xMin - local.x, 0f, local.x - footprint.xMax);
                float y = Mathf.Max(footprint.yMin - local.y, 0f, local.y - footprint.yMax);
                return Mathf.Sqrt(x * x + y * y);
            }
        }

        [Serializable]
        public class DecorEntry
        {
            public AssetReferenceGameObject prefab;

            [Tooltip("Visual radius; decor never overlaps obstacles or other decor.")]
            [Min(0.1f)] public float radius = 1f;

            [Min(0)] public int count = 20;
        }
    }
}
