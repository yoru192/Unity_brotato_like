using System.Collections.Generic;
using CodeBase.Logic;
using CodeBase.Weapon;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Duskward.Hero3D
{
    // Experiment: show the hero as a 3D model drawn in the flat 2D style.
    //
    // A private orthographic camera, far away from the arena, renders the model with a cel shader
    // (Duskward/Hero3D/Toon) into a render texture. A quad on the player shows that texture like a
    // sprite (Duskward/Hero3D/Canvas), inside a SortingGroup at the hero's feet, so Y-sorting with
    // enemies and props works as for the 2D skin. The 3D model never meets the arena's sprites in
    // one depth buffer, so it can't cut through them.
    //
    // Off by default. Turn it on with Tools > Duskward > 3D hero preview, then start a run as usual.
    // In Play mode F8 swaps between the 2D skin and the 3D hero. Only visuals change: colliders,
    // weapons, animation events and combat stay on the original rig.
    public sealed class Hero3DPreview : MonoBehaviour
    {
        public const string EnabledKey = "Duskward.Hero3DPreview";
        // Drop a model (FBX or prefab) here to try it instead of the placeholder.
        public const string ModelResource = "Hero3D/HeroModel";
        private const string ToonShader = "Duskward/Hero3D/Toon";
        private const string CanvasShader = "Duskward/Hero3D/Canvas";
        private static readonly Vector3 StageOrigin = new Vector3(-6000f, -6000f, 0f);
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");
        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int ShadeColorId = Shader.PropertyToID("_ShadeColor");
        private static readonly int LightDirId = Shader.PropertyToID("_LightDir");
        private static readonly int AmbientId = Shader.PropertyToID("_Ambient");
        private static int _stageSlots;

        public static bool Enabled
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.EditorPrefs.GetBool(EnabledKey, false);
#else
                return false;
#endif
            }
        }

        [Header("Size and camera")]
        [Tooltip("Hero height in world units. The 2D heroes are about 2.2.")]
        public float targetHeight = 2.2f;
        [Tooltip("How far the camera looks down at the model, in degrees.")]
        [Range(0f, 60f)] public float cameraPitch = 15f;
        [Tooltip("Turn of the model towards the side it faces. 0 is straight at the camera, 90 is a side view.")]
        [Range(0f, 90f)] public float facingYaw = 50f;
        [Tooltip("Render texture size in pixels. Higher is sharper; 2x the on-screen size is plenty.")]
        public int resolution = 256;
        [Tooltip("Turn applied to a dropped-in model. Unity models usually face +Z, the camera looks from -Z.")]
        public float customModelYaw = 180f;

        [Header("Look")]
        public float outlineWidth = .05f;
        public Color outlineColor = Hero3DPlaceholder.Ink;
        public Color shadowMultiplier = new Color(.62f, .5f, .66f, 1f);
        public Vector3 lightDirection = new Vector3(-.45f, .75f, -.5f);
        [Tooltip("Tint the hero with the arena's global 2D light, like the sprites around it.")]
        public bool matchAmbientLight = true;

        [Header("Motion")]
        public float strideSpeed = 11f;
        public float strideAngle = 38f;
        public float bobHeight = .07f;

        private readonly List<Renderer> _hiddenSkin = new List<Renderer>();
        private readonly List<Material> _toonMaterials = new List<Material>();
        private Animator _skin;
        private IHealth _health;
        private WeaponAnimator _weapon;
        private GameObject _stage;
        private Transform _model, _turn, _view, _quad;
        private Hero3DPlaceholder _placeholder;
        private Camera _camera;
        private RenderTexture _texture;
        private Material _canvas;
        private MeshRenderer _quadRenderer;
        private SpriteRenderer _shadow;
        private Light2D _ambient;
        private Vector3 _previous;
        private float _yaw, _stride, _swing, _fall, _ambientLookup, _modelScale = 1f;
        private bool _show3D = true;

        public static Hero3DPreview TryAttach(GameObject player, DuskwardActor actor, DuskwardStyle style)
        {
            if (!Enabled || player == null) return null;
            var preview = player.AddComponent<Hero3DPreview>();
            if (!preview.Setup(actor ? actor.Skin : null, style))
            {
                Destroy(preview);
                return null;
            }
            return preview;
        }

        private bool Setup(Animator skin, DuskwardStyle style)
        {
            Shader toon = Shader.Find(ToonShader);
            Shader canvas = Shader.Find(CanvasShader);
            if (toon == null || canvas == null)
            {
                Debug.LogError($"Hero3DPreview: shader {(toon == null ? ToonShader : CanvasShader)} not found, keeping the 2D hero.");
                return false;
            }

            _skin = skin;
            _health = GetComponent<IHealth>();
            _weapon = GetComponentInChildren<WeaponAnimator>();
            if (_weapon) _weapon.SwingStarted += OnSwing;

            BuildStage(toon);
            BuildView(canvas, style);
            _previous = transform.position;
            _yaw = Facing() * facingYaw;
            Apply(true);
            Debug.Log("Hero3DPreview: 3D hero is on. F8 swaps it with the 2D skin.");
            return true;
        }

        private void BuildStage(Shader toon)
        {
            _stage = new GameObject("Hero3D stage");
            _stage.transform.position = StageOrigin + Vector3.left * (60f * _stageSlots++);

            _turn = new GameObject("Turn").transform;
            _turn.SetParent(_stage.transform, false);

            var template = new Material(toon) { name = "Hero3D toon" };
            _toonMaterials.Add(template);
            var custom = Resources.Load<GameObject>(ModelResource);
            if (custom != null)
            {
                _model = Instantiate(custom, _turn).transform;
                _model.name = "Hero model";
                _model.localRotation = Quaternion.Euler(0f, customModelYaw, 0f) * _model.localRotation;
                ConvertMaterials(_model, template);
            }
            else
            {
                _placeholder = Hero3DPlaceholder.Build(_turn, template);
                _model = _placeholder.Root;
                foreach (var r in _model.GetComponentsInChildren<Renderer>())
                    _toonMaterials.Add(r.sharedMaterial);
            }

            // Fit the model to the hero's height with its feet at the stage origin.
            Bounds bounds = ModelBounds();
            if (bounds.size.y > .001f)
            {
                _modelScale = targetHeight / bounds.size.y;
                _model.localScale *= _modelScale;
                bounds = ModelBounds();
                _model.position += new Vector3(_turn.position.x - bounds.center.x, _turn.position.y - bounds.min.y, _turn.position.z - bounds.center.z);
            }

            _texture = new RenderTexture(resolution, resolution, 24, RenderTextureFormat.ARGB32)
            {
                name = "Hero3D view", filterMode = FilterMode.Bilinear, antiAliasing = 1, useMipMap = false
            };
            _texture.Create();

            _camera = new GameObject("Hero3D camera").AddComponent<Camera>();
            _camera.transform.SetParent(_stage.transform, false);
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _camera.targetTexture = _texture;
            _camera.allowHDR = false;
            _camera.allowMSAA = false;
            _camera.useOcclusionCulling = false;
            _camera.nearClipPlane = .1f;
            _camera.farClipPlane = 40f;
            _camera.depth = -50f;
            var data = _camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
            data.renderShadows = false;
        }

        private void BuildView(Shader canvas, DuskwardStyle style)
        {
            _view = new GameObject("Hero3D view").transform;
            _view.SetParent(transform, false);
            var group = _view.gameObject.AddComponent<SortingGroup>();
            SortingGroup skinGroup = _skin ? _skin.GetComponent<SortingGroup>() : null;
            group.sortingLayerID = skinGroup ? skinGroup.sortingLayerID : 0;
            group.sortingOrder = skinGroup ? skinGroup.sortingOrder : 100;

            _quad = new GameObject("Hero3D quad").transform;
            _quad.SetParent(_view, false);
            _quad.gameObject.AddComponent<MeshFilter>().sharedMesh = QuadMesh();
            _quadRenderer = _quad.gameObject.AddComponent<MeshRenderer>();
            _canvas = new Material(canvas) { name = "Hero3D canvas", mainTexture = _texture };
            _quadRenderer.sharedMaterial = _canvas;
            _quadRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _quadRenderer.receiveShadows = false;

            if (style && style.shadow)
            {
                _shadow = new GameObject("Contact shadow").AddComponent<SpriteRenderer>();
                _shadow.transform.SetParent(_view, false);
                _shadow.sprite = style.shadow;
                _shadow.color = new Color(.08f, .02f, .09f, .7f);
                _shadow.transform.localScale = new Vector3(.62f, .12f, 1f);
                _shadow.sortingOrder = -1;
            }
        }

        private void LateUpdate()
        {
            if (!_stage) return;
            if (Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame)
                Apply(!_show3D);
            if (!_show3D || Time.deltaTime <= 0f) return;

            FrameCamera();
            UpdateMaterials();
            Animate();
            // The player root flips its X scale to face left; keep the picture itself unmirrored
            // and turn the model instead.
            float flip = Mathf.Sign(transform.lossyScale.x);
            _view.localScale = new Vector3(flip, 1f, 1f);
        }

        private void FrameCamera()
        {
            float half = targetHeight * .62f;
            float center = targetHeight * .5f;
            Vector3 target = _stage.transform.position + Vector3.up * center;
            Quaternion look = Quaternion.Euler(cameraPitch, 0f, 0f);
            _camera.orthographicSize = half;
            _camera.transform.SetPositionAndRotation(target - look * Vector3.forward * 15f, look);

            // The feet sit center * cos(pitch) below the middle of the picture.
            float size = half * 2f;
            _quad.localPosition = new Vector3(0f, center * Mathf.Cos(cameraPitch * Mathf.Deg2Rad), 0f);
            _quad.localScale = new Vector3(size, size, 1f);

            if (_texture.width != resolution && resolution >= 32)
            {
                _camera.targetTexture = null;
                _texture.Release();
                _texture.width = _texture.height = resolution;
                _texture.Create();
                _camera.targetTexture = _texture;
                _canvas.mainTexture = _texture;
            }
        }

        private void UpdateMaterials()
        {
            Vector4 light = lightDirection.normalized;
            foreach (Material m in _toonMaterials)
            {
                if (!m) continue;
                if (m.GetFloat(OutlineWidthId) > 0f) m.SetFloat(OutlineWidthId, outlineWidth);
                m.SetColor(OutlineColorId, outlineColor);
                m.SetColor(ShadeColorId, shadowMultiplier);
                m.SetVector(LightDirId, light);
            }

            if (Time.unscaledTime >= _ambientLookup)
            {
                _ambientLookup = Time.unscaledTime + 1f;
                _ambient = null;
                foreach (Light2D l in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
                    if (l.lightType == Light2D.LightType.Global && l.isActiveAndEnabled) { _ambient = l; break; }
            }
            Color ambient = matchAmbientLight && _ambient ? _ambient.color * _ambient.intensity : Color.white;
            ambient.a = 1f;
            _canvas.SetColor(AmbientId, ambient);
        }

        private void Animate()
        {
            float dt = Time.deltaTime;
            Vector3 pos = transform.position;
            bool running = (pos - _previous).sqrMagnitude > .000003f;
            _previous = pos;
            bool dead = _health != null && _health.Current <= 0f;

            _yaw = Mathf.MoveTowardsAngle(_yaw, Facing() * facingYaw, 720f * dt);
            _fall = dead ? Mathf.Min(1f, _fall + dt * 4f) : 0f;
            // Falls backwards, away from the side it faces (+Z tips the top to the left on screen).
            _turn.localRotation = Quaternion.Euler(0f, 0f, _fall * 75f * Facing()) * Quaternion.Euler(0f, -_yaw, 0f);

            _stride = running && !dead ? _stride + dt * strideSpeed : Mathf.MoveTowards(_stride, Mathf.Round(_stride / Mathf.PI) * Mathf.PI, dt * strideSpeed);
            float s = Mathf.Sin(_stride);
            float bob = Mathf.Abs(s) * bobHeight;
            float breathe = 1f + Mathf.Sin(Time.time * 2.2f) * .015f;

            _swing = Mathf.Max(0f, _swing - dt / .18f);
            float squash = Mathf.Sin(_swing * Mathf.PI) * .08f;
            _turn.localScale = new Vector3(1f + squash, (1f - squash) * (running ? 1f : breathe), 1f + squash);
            _turn.localPosition = Vector3.up * bob;

            if (_placeholder == null) return;
            _placeholder.LeftLeg.localRotation = Quaternion.Euler(s * strideAngle, 0f, 0f);
            _placeholder.RightLeg.localRotation = Quaternion.Euler(-s * strideAngle, 0f, 0f);
            _placeholder.LeftArm.localRotation = Quaternion.Euler(-s * strideAngle * .8f, 0f, -6f);
            // The right arm swings the weapon forward on an attack.
            _placeholder.RightArm.localRotation = Quaternion.Euler(s * strideAngle * .8f - Mathf.Sin(_swing * Mathf.PI) * 110f, 0f, 6f);
            _placeholder.Body.localRotation = Quaternion.Euler(running ? -8f : 0f, 0f, 0f);
            _placeholder.Cape.localRotation = Quaternion.Euler(running ? 22f + s * 6f : 4f, 0f, 0f);
            _placeholder.Head.localRotation = Quaternion.Euler(running ? 6f : Mathf.Sin(Time.time * 1.3f) * 2f, 0f, 0f);
        }

        private float Facing() => transform.lossyScale.x < 0f ? -1f : 1f;

        private void OnSwing() => _swing = 1f;

        private void Apply(bool show3D)
        {
            _show3D = show3D;
            if (_skin)
            {
                _hiddenSkin.Clear();
                _skin.GetComponentsInChildren(true, _hiddenSkin);
                foreach (Renderer r in _hiddenSkin)
                    r.forceRenderingOff = show3D;
            }
            _view.gameObject.SetActive(show3D);
            _camera.enabled = show3D;
        }

        private void OnDestroy()
        {
            if (_weapon) _weapon.SwingStarted -= OnSwing;
            if (_camera) _camera.targetTexture = null;
            if (_texture) { _texture.Release(); Destroy(_texture); }
            if (_stage) Destroy(_stage);
            if (_canvas) Destroy(_canvas);
            foreach (Material m in _toonMaterials)
                if (m) Destroy(m);
        }

        private Bounds ModelBounds()
        {
            Renderer[] renderers = _model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(_model.position, Vector3.zero);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        // A dropped-in model keeps its colours and textures but gets the cel shader and outline.
        private void ConvertMaterials(Transform model, Material template)
        {
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var toon = new Material(template) { name = mats[i] ? mats[i].name + " (toon)" : "Toon" };
                    if (mats[i])
                    {
                        if (mats[i].HasProperty(BaseColorId)) toon.SetColor(BaseColorId, mats[i].GetColor(BaseColorId));
                        else if (mats[i].HasProperty("_Color")) toon.SetColor(BaseColorId, mats[i].GetColor("_Color"));
                        Texture tex = mats[i].HasProperty(BaseMapId) ? mats[i].GetTexture(BaseMapId)
                            : mats[i].HasProperty("_MainTex") ? mats[i].GetTexture("_MainTex") : null;
                        if (tex) toon.SetTexture(BaseMapId, tex);
                    }
                    mats[i] = toon;
                    _toonMaterials.Add(toon);
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        private static Mesh _quadMesh;

        private static Mesh QuadMesh()
        {
            if (_quadMesh) return _quadMesh;
            _quadMesh = new Mesh { name = "Hero3D quad" };
            _quadMesh.vertices = new[]
            {
                new Vector3(-.5f, -.5f, 0f), new Vector3(.5f, -.5f, 0f),
                new Vector3(-.5f, .5f, 0f), new Vector3(.5f, .5f, 0f)
            };
            _quadMesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            _quadMesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            _quadMesh.RecalculateBounds();
            return _quadMesh;
        }
    }
}
