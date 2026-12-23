using CodeBase.StaticData.Arena;
using Pathfinding;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CodeBase.Logic.Arena
{
    /// <summary>
    /// Root of an arena layout prefab: playable bounds and hero start. Instantiated by the factory
    /// into the Arena scene; LoadLevelState reads the level data (bounds, hero start) from it. Enemies spawn just off-screen around the hero (EnemySpawner), so the
    /// layout has no fixed spawn points.
    /// </summary>
    public class ArenaLayout : MonoBehaviour
    {
        [SerializeField] private Vector2 size = new Vector2(324f, 180f);
        [Tooltip("Ellipse: the playable area is the ellipse inscribed in the bounds; the border wall fills the corners.")]
        [SerializeField] private ArenaShape shape = ArenaShape.Rectangle;
        [SerializeField] private Transform heroSpawn;
        [SerializeField] private ArenaGround ground;
        [Tooltip("Seeded obstacle placement when no biome is set; empty = no generated obstacles.")]
        [SerializeField] private ArenaDressingStaticData dressing;
        [SerializeField] private Transform obstaclesRoot;

        private ArenaBiomeStaticData _biome;

        public Rect Bounds => new Rect((Vector2)transform.position - size * 0.5f, size);

        public ArenaShape Shape => shape;

        public Vector3 HeroPosition => heroSpawn != null ? heroSpawn.position : transform.position;

        public ArenaDressingStaticData Dressing =>
            _biome != null && _biome.dressing != null ? _biome.dressing : dressing;

        public ArenaBiomeStaticData Biome => _biome;

        public Transform ObstaclesRoot => obstaclesRoot != null ? obstaclesRoot : transform;

        /// <summary>Biome that dresses this arena; set by the factory before the obstacles are placed.</summary>
        public void SetBiome(ArenaBiomeStaticData biome) =>
            _biome = biome;

        /// <summary>
        /// Builds the ground, applies the biome light and fits + rescans the scene's grid graph to the
        /// arena bounds. Call after the obstacles are placed, so the graph sees them.
        /// </summary>
        public void Build()
        {
            if (ground != null)
                ground.Fill(Bounds, _biome != null ? _biome.groundTints : null);

            ApplyAmbientLight();
            ScanNavigation();
        }

        public void UseCustomGround()
        {
            if (ground == null) return;
            ground.gameObject.SetActive(false);
            ground = null;
        }

        private void ApplyAmbientLight()
        {
            if (_biome == null || _biome.ambientIntensity <= 0f)
                return;

            foreach (Light2D light in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            {
                if (light.lightType != Light2D.LightType.Global)
                    continue;
                light.color = _biome.ambientColor;
                light.intensity = _biome.ambientIntensity;
            }
        }

        private void ScanNavigation()
        {
            AstarPath astar = AstarPath.active;
            if (astar == null)
            {
                Debug.LogError("ArenaLayout: no AstarPath in the scene");
                return;
            }

            GridGraph grid = astar.data.gridGraph;
            if (grid != null)
            {
                Rect bounds = Bounds;
                grid.center = new Vector3(bounds.center.x, bounds.center.y, 0f);
                grid.SetDimensions(Mathf.CeilToInt(bounds.width / grid.nodeSize),
                    Mathf.CeilToInt(bounds.height / grid.nodeSize), grid.nodeSize);
            }

            astar.Scan();
        }

        private void OnDrawGizmos()
        {
            Rect bounds = Bounds;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(bounds.center, bounds.size);
            if (shape == ArenaShape.Ellipse)
                DrawEllipseGizmo(bounds);

            if (heroSpawn != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(heroSpawn.position, 0.5f);
            }
        }

        private static void DrawEllipseGizmo(Rect bounds)
        {
            const int segments = 64;
            Vector2 half = bounds.size * 0.5f;
            Vector3 previous = bounds.center + new Vector2(half.x, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                Vector3 point = bounds.center + new Vector2(Mathf.Cos(angle) * half.x, Mathf.Sin(angle) * half.y);
                Gizmos.DrawLine(previous, point);
                previous = point;
            }
        }
    }
}
