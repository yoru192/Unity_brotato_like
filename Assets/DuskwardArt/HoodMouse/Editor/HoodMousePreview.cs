using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Duskward.Editor
{
    public sealed class HoodMousePreview : EditorWindow
    {
        private const string Folder = "Assets/DuskwardArt/HoodMouse/";
        private static readonly string[] Modes = { "Idle", "Run", "Bite" };
        private Scene _scene;
        private GameObject _hero;
        private Camera _camera;
        private RenderTexture _target;
        private AnimationClip _clip;
        private double _start;
        private int _mode;

        [MenuItem("Tools/Duskward/HoodMouse Preview")]
        public static void Open()
        {
            GetWindow<HoodMousePreview>("HoodMouse").minSize = new Vector2(360, 360);
        }

        private void OnEnable()
        {
            _scene = EditorSceneManager.NewPreviewScene();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "HoodMouse.prefab");
            _hero = (GameObject)PrefabUtility.InstantiatePrefab(prefab, _scene);
            _hero.GetComponent<Animator>().enabled = false;
            var rig = new GameObject("HoodMouse preview camera");
            SceneManager.MoveGameObjectToScene(rig, _scene);
            _camera = rig.AddComponent<Camera>();
            _camera.scene = _scene;
            _camera.enabled = false;
            _camera.orthographic = true;
            _camera.orthographicSize = 2.55f;
            rig.transform.position = new Vector3(.04f, 1.24f, -10);
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(.28f, .16f, .26f);
            _target = new RenderTexture(768, 672, 24);
            _camera.targetTexture = _target;
            SelectClip(0);
        }

        private void SelectClip(int mode)
        {
            _mode = mode;
            _clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder + Modes[mode] + ".anim");
            _start = EditorApplication.timeSinceStartup;
        }

        private void Update()
        {
            if (focusedWindow == this && !EditorApplication.isPlaying) Repaint();
        }

        private void OnGUI()
        {
            int next = GUILayout.Toolbar(_mode, Modes);
            if (next != _mode) SelectClip(next);
            if (!_clip || !_hero || Event.current.type != EventType.Repaint) return;
            float time = (float)(EditorApplication.timeSinceStartup - _start);
            float period = _clip.length + (_mode == 2 ? .45f : 0);
            _clip.SampleAnimation(_hero, Mathf.Min(time % period, _clip.length));
            var previous = RenderTexture.active;
            try { _camera.Render(); }
            finally { RenderTexture.active = previous; }
            GUI.DrawTexture(new Rect(0, 24, position.width, position.height - 24), _target, ScaleMode.ScaleToFit);
        }

        private void OnDisable()
        {
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
            if (_target) DestroyImmediate(_target);
        }
    }
}
