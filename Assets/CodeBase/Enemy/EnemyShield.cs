using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Vfx;
using CodeBase.Logic;
using CodeBase.StaticData.Enemy;
using CodeBase.StaticData.Vfx;
using UnityEngine;

namespace CodeBase.Enemy
{
    /// <summary>
    /// Front shield (the Shielded enemy). The shield turns toward the player at a limited speed, so the
    /// player can get round it; hits coming from inside its arc are reduced by <see cref="_blockFraction"/>.
    /// The shield is lowered while the enemy swings its own attack. Status damage (burn) ignores it,
    /// because <see cref="EnemyHealth.TakeStatusDamage"/> does not ask the shield.
    /// The hit direction is taken from the player's position: every hit that can be blocked comes from
    /// the player (sword, dash, arrows).
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyShield : MonoBehaviour, IPoolable
    {
        private const int ArcSegments = 16;

        [Tooltip("Unlit sprite material, so the arc on the ground is visible in the dark arena.")]
        [SerializeField] private Material _arcMaterial;
        [Tooltip("Inner and outer radius of the arc drawn on the ground.")]
        [SerializeField] private float _arcInnerRadius = 1.1f;
        [SerializeField] private float _arcOuterRadius = 1.6f;
        [Tooltip("Offset of the arc centre above the transform.")]
        [SerializeField] private float _arcHeight = 0f;

        private Transform _player;
        private float _arc;
        private float _turnSpeed;
        private float _blockFraction;
        private Color _color;

        private float _facingDeg;
        private EnemyAttack _attack;
        private EnemyHealth _health;
        private EnemyGFX _gfx;
        private IVfxService _vfx;
        private Transform _arcTransform;
        private MeshRenderer _arcRenderer;
        private Mesh _arcMesh;

        public float FacingDeg => _facingDeg;
        public bool IsRaised => (_attack == null || !_attack.IsAttacking) && (_health == null || _health.Current > 0f);

        public void Construct(Transform player, EnemyStaticData data)
        {
            _player = player;
            _arc = data.shieldArc;
            _turnSpeed = data.shieldTurnSpeed;
            _blockFraction = data.shieldBlockFraction;
            _color = data.shieldColor;

            BuildArc();
            FacePlayerInstantly();
        }

        private void Awake()
        {
            _attack = GetComponent<EnemyAttack>();
            _health = GetComponent<EnemyHealth>();
            _gfx = GetComponentInChildren<EnemyGFX>(true);
            _vfx = AllServices.Container.Single<IVfxService>();
        }

        private void Update()
        {
            if (_player == null) return;

            Vector2 toPlayer = _player.position - transform.position;
            if (toPlayer.sqrMagnitude > 0.0001f)
                _facingDeg = TurnTowards(_facingDeg, toPlayer, _turnSpeed * Time.deltaTime);

            if (_gfx != null)
                _gfx.SetFacingOverride(FacingSign(_facingDeg));

            UpdateArcVisual();
        }

        /// <summary>
        /// Called by <see cref="EnemyHealth"/> before a hit lands. Returns the damage that gets through
        /// and whether the shield took the hit.
        /// </summary>
        public float Filter(float damage, out bool blocked)
        {
            blocked = false;
            if (_player == null || !IsRaised) return damage;

            Vector2 toSource = _player.position - transform.position;
            if (!IsInArc(_facingDeg, toSource, _arc)) return damage;

            blocked = true;
            if (_vfx != null)
                _vfx.Play(VfxId.ShieldBlock, transform.position + (Vector3)(Direction(_facingDeg) * _arcInnerRadius)
                                             + Vector3.up * _arcHeight);

            return RoundDamage(damage * (1f - _blockFraction));
        }

        // ---------- Pure helpers (covered by EnemyShieldTests) ----------

        /// <summary>Turns the facing angle toward <paramref name="toTarget"/> by at most <paramref name="maxStepDeg"/>.</summary>
        public static float TurnTowards(float facingDeg, Vector2 toTarget, float maxStepDeg)
        {
            float targetDeg = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
            return Mathf.MoveTowardsAngle(facingDeg, targetDeg, maxStepDeg);
        }

        /// <summary>Whether a source in direction <paramref name="toSource"/> is inside the shield's arc (full width in degrees).</summary>
        public static bool IsInArc(float facingDeg, Vector2 toSource, float arcDeg)
        {
            if (toSource.sqrMagnitude < 0.0001f) return true;

            float sourceDeg = Mathf.Atan2(toSource.y, toSource.x) * Mathf.Rad2Deg;
            return Mathf.Abs(Mathf.DeltaAngle(facingDeg, sourceDeg)) <= arcDeg * 0.5f;
        }

        /// <summary>One decimal, so a blocked hit shows "-0.6" rather than "-0.6000001".</summary>
        public static float RoundDamage(float damage) => Mathf.Round(damage * 10f) / 10f;

        private static Vector2 Direction(float deg) =>
            new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

        private static int FacingSign(float deg) => Mathf.Cos(deg * Mathf.Deg2Rad) >= 0f ? 1 : -1;

        // ---------- Arc on the ground ----------

        private void FacePlayerInstantly()
        {
            if (_player == null) return;

            Vector2 toPlayer = _player.position - transform.position;
            if (toPlayer.sqrMagnitude > 0.0001f)
                _facingDeg = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
        }

        private void BuildArc()
        {
            if (_arcTransform == null)
            {
                var arcObject = new GameObject("ShieldArc");
                arcObject.transform.SetParent(transform, false);
                _arcTransform = arcObject.transform;
                arcObject.AddComponent<MeshFilter>().sharedMesh = _arcMesh = new Mesh { name = "ShieldArc" };
                _arcRenderer = arcObject.AddComponent<MeshRenderer>();
                if (_arcMaterial != null)
                    _arcRenderer.sharedMaterial = _arcMaterial;
                _arcRenderer.sortingOrder = 0;
            }

            FillArcMesh(_arcMesh, _arc, _arcInnerRadius, _arcOuterRadius, _color);
        }

        // An annular sector pointing along +X; the transform rotates it. Vertex colours carry the tint
        // (the outer edge brighter) because the sprite shader multiplies them in.
        private static void FillArcMesh(Mesh mesh, float arcDeg, float inner, float outer, Color color)
        {
            var vertices = new Vector3[(ArcSegments + 1) * 2];
            var colors = new Color[vertices.Length];
            var triangles = new int[ArcSegments * 6];

            Color innerColor = color;
            innerColor.a *= 0.35f;

            for (int i = 0; i <= ArcSegments; i++)
            {
                float deg = -arcDeg * 0.5f + arcDeg * i / ArcSegments;
                Vector3 dir = Direction(deg);
                vertices[i * 2] = dir * inner;
                vertices[i * 2 + 1] = dir * outer;
                colors[i * 2] = innerColor;
                colors[i * 2 + 1] = color;
            }

            for (int i = 0; i < ArcSegments; i++)
            {
                int v = i * 2;
                int t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 3;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 3;
                triangles[t + 5] = v + 2;
            }

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
        }

        private void UpdateArcVisual()
        {
            if (_arcTransform == null) return;

            bool raised = IsRaised;
            if (_arcRenderer.enabled != raised)
                _arcRenderer.enabled = raised;

            _arcTransform.localPosition = new Vector3(0f, _arcHeight, 0f);
            _arcTransform.localRotation = Quaternion.Euler(0f, 0f, _facingDeg);
        }

        public void OnSpawn()
        {
            FacePlayerInstantly();
            if (_arcRenderer != null)
                _arcRenderer.enabled = true;
        }

        public void OnDespawn()
        {
            if (_gfx != null)
                _gfx.SetFacingOverride(0);
        }

        private void OnDestroy()
        {
            if (_arcMesh != null)
                Destroy(_arcMesh);
        }
    }
}
