using System.Collections;
using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.Infrastructure.Map;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Balance;
using CodeBase.Infrastructure.Services.Map;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.RunLogging;
using CodeBase.Infrastructure.States;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI.Map
{
    /// <summary>
    /// Renders the generated branching map into a scrollable RectTransform: a node view per node,
    /// thin rotated images for the edges, and click handling that launches the chosen run.
    /// Self-wires from the service container like the other scene UIs.
    /// </summary>
    public class MapView : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private RectTransform content;
        [SerializeField] private MapNodeView nodePrefab;
        [SerializeField] private RectTransform edgePrefab;
        [SerializeField] private TextMeshProUGUI coinsLabel;

        [Header("Layout")]
        [SerializeField] private Vector2 nodeSize = new Vector2(104f, 104f);
        [SerializeField] private float columnSpacing = 156f;
        [SerializeField] private float rowSpacing = 168f;
        [SerializeField] private float verticalPadding = 120f;
        [SerializeField] private float edgeThickness = 7f;
        [SerializeField] private float edgeNodePadding = 42f;

        [Header("Auto Scroll")]
        [Tooltip("Where the current row ends up in the viewport: 0 = bottom edge, 1 = top edge.")]
        [Range(0f, 1f)]
        [SerializeField] private float focusViewportFraction = 0.35f;
        [SerializeField] private float scrollToCurrentDuration = 0.5f;

        [Header("Edge Colors")]
        [SerializeField] private Color edgeColor = new Color(0.44f, 0.5f, 0.64f, 0.45f);
        [SerializeField] private Color openEdgeColor = new Color(1f, 0.75f, 0.22f, 1f);
        [SerializeField] private Color completedEdgeColor = new Color(0.35f, 0.9f, 0.58f, 0.9f);

        private IMapService _mapService;
        private IGameStateMachine _stateMachine;
        private IPersistentProgressService _progress;
        private IBalanceService _balanceService;
        private ScrollRect _scrollRect;
        private Coroutine _scrollRoutine;

        private void Awake()
        {
            if (content != null)
                _scrollRect = content.GetComponentInParent<ScrollRect>();

            _mapService = AllServices.Container.Single<IMapService>();
            _stateMachine = AllServices.Container.Single<IGameStateMachine>();
            _progress = AllServices.Container.Single<IPersistentProgressService>();
            _balanceService = AllServices.Container.Single<IBalanceService>();
        }

        private void Start()
        {
            _mapService.EnsureMap();
            Render(_mapService.CurrentMap);

            // Refresh in place when the map changes (e.g. after a shop node, when the scene is not
            // reloaded because we never left it). Subscribed after the first render to avoid a double.
            _mapService.Changed += OnMapChanged;

            _balanceService.OnBalanceChanged += UpdateCoins;
            UpdateCoins();
        }

        private void OnDestroy()
        {
            if (_mapService != null)
                _mapService.Changed -= OnMapChanged;
            if (_balanceService != null)
                _balanceService.OnBalanceChanged -= UpdateCoins;
        }

        private void OnMapChanged() => Render(_mapService.CurrentMap);

        private void UpdateCoins()
        {
            if (coinsLabel != null)
                coinsLabel.text = _balanceService.CurrentBalance.ToString();
        }

        private void Render(GeneratedMap map)
        {
            if (map == null || content == null || nodePrefab == null)
            {
                Debug.LogError("MapView is missing a map or its prefab/content references.");
                return;
            }

            ClearChildren(content);
            ConfigureContent(map);

            Dictionary<MapNode, MapNodeView> views = new Dictionary<MapNode, MapNodeView>();
            foreach (MapNode node in map.AllNodes)
            {
                MapNodeView view = Instantiate(nodePrefab, content);
                SetupChildRect(view.RectTransform);
                view.RectTransform.sizeDelta = nodeSize;
                view.RectTransform.anchoredPosition = PositionOf(node, map);
                view.Construct(node, OnNodeClicked);
                views[node] = view;
            }

            DrawEdges(map, views);
            ScrollToCurrentRow(map);
            RunLog.Current?.ChoiceShown(ChoiceKind.Map, () => RunOptions.Map(_mapService.AvailableNodes), row: CurrentRow(map));
        }

        // Glide the content so the lowest row the player can pick from sits in view,
        // otherwise later rows (the map is taller than the screen) start off-screen.
        private void ScrollToCurrentRow(GeneratedMap map)
        {
            if (_scrollRect == null)
                return;

            RectTransform viewport = _scrollRect.viewport != null
                ? _scrollRect.viewport
                : (RectTransform)_scrollRect.transform;

            Canvas.ForceUpdateCanvases();
            float viewportHeight = viewport.rect.height;
            float maxScroll = Mathf.Max(0f, content.sizeDelta.y - viewportHeight);
            float rowY = HeightOf(CurrentRow(map), map);
            float target = -Mathf.Clamp(rowY - viewportHeight * focusViewportFraction, 0f, maxScroll);

            if (_scrollRoutine != null)
                StopCoroutine(_scrollRoutine);
            _scrollRoutine = StartCoroutine(ScrollContentTo(target));
        }

        private IEnumerator ScrollContentTo(float targetY)
        {
            _scrollRect.StopMovement();
            Vector2 start = content.anchoredPosition;
            Vector2 end = new Vector2(start.x, targetY);

            // Unscaled: the map can be shown while timeScale is 0 (after a paused overlay).
            for (float t = 0f; t < scrollToCurrentDuration; t += Time.unscaledDeltaTime)
            {
                content.anchoredPosition = Vector2.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t / scrollToCurrentDuration));
                yield return null;
            }

            content.anchoredPosition = end;
            _scrollRoutine = null;
        }

        // Lowest row with an available node; when nothing is available, the highest completed row.
        private static int CurrentRow(GeneratedMap map)
        {
            int lowestAvailable = int.MaxValue;
            int highestCompleted = 0;

            foreach (MapNode node in map.AllNodes)
            {
                if (node.State == NodeState.Available && node.Row < lowestAvailable)
                    lowestAvailable = node.Row;
                else if (node.State == NodeState.Completed && node.Row > highestCompleted)
                    highestCompleted = node.Row;
            }

            return lowestAvailable != int.MaxValue ? lowestAvailable : highestCompleted;
        }

        private void DrawEdges(GeneratedMap map, Dictionary<MapNode, MapNodeView> views)
        {
            if (edgePrefab == null)
                return;

            foreach (MapNode node in map.AllNodes)
            foreach (MapNode next in node.Outgoing)
            {
                bool open = node.State == NodeState.Completed && next.State == NodeState.Available;
                bool completed = node.State == NodeState.Completed && next.State == NodeState.Completed;
                DrawEdge(views[node].RectTransform.anchoredPosition,
                    views[next].RectTransform.anchoredPosition,
                    completed ? completedEdgeColor : open ? openEdgeColor : edgeColor);
            }
        }

        private void DrawEdge(Vector2 from, Vector2 to, Color color)
        {
            RectTransform edge = Instantiate(edgePrefab, content);
            SetupChildRect(edge);

            Vector2 delta = to - from;
            float fullLength = delta.magnitude;
            Vector2 direction = fullLength > 0f ? delta / fullLength : Vector2.right;
            Vector2 paddedFrom = from + direction * edgeNodePadding;
            Vector2 paddedTo = to - direction * edgeNodePadding;
            Vector2 paddedDelta = paddedTo - paddedFrom;
            float length = Mathf.Max(0f, paddedDelta.magnitude);

            edge.sizeDelta = new Vector2(length, edgeThickness);
            edge.anchoredPosition = paddedFrom + paddedDelta * 0.5f;
            edge.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(paddedDelta.y, paddedDelta.x) * Mathf.Rad2Deg);

            if (edge.TryGetComponent(out Image image))
            {
                image.color = color;
                image.raycastTarget = false;
            }

            edge.SetAsFirstSibling(); // keep edges behind the node views
        }

        private void OnNodeClicked(MapNode node)
        {
            if (!_mapService.SelectNode(node))
                return;

            RunLog.Current?.ChoiceTaken(ChoiceKind.Map, RunOptions.IndexOf(_mapService.AvailableNodes, node));
            RunLog.Current?.ChoiceClosed(ChoiceKind.Map);

            // The Ancient, shops, campfires, treasure and events are resolved right here; all other nodes launch a combat run.
            if (node.RoomType == NodeType.Shop)
            {
                _stateMachine.Enter<ShopState>();
                return;
            }

            if (node.RoomType == NodeType.Ancient)
            {
                _stateMachine.Enter<AncientState>();
                return;
            }

            if (node.RoomType == NodeType.Campfire)
            {
                _stateMachine.Enter<CampfireState>();
                return;
            }

            if (node.RoomType == NodeType.Treasure)
            {
                _stateMachine.Enter<TreasureState>();
                return;
            }

            if (node.RoomType == NodeType.Event)
            {
                _stateMachine.Enter<EventState>();
                return;
            }

            string gameScene = _progress.Progress.worldData.positionOnLevel.Level;
            _stateMachine.Enter<LoadLevelState, string>(gameScene);
        }

        private Vector2 PositionOf(MapNode node, GeneratedMap map) => new Vector2(
            (node.Column - (map.Columns - 1) / 2f) * columnSpacing,
            HeightOf(node.Row, map));

        // The Ancient stands below row 0.
        private float HeightOf(int row, GeneratedMap map) => (row - map.Ancient.Row) * rowSpacing + verticalPadding;

        // Force the content rect into a fixed-size, bottom-center-anchored frame so node/edge
        // anchoredPositions are absolute and predictable regardless of how the scene was wired.
        private void ConfigureContent(GeneratedMap map)
        {
            DisableLayout(content);

            content.anchorMin = new Vector2(0.5f, 0f);
            content.anchorMax = new Vector2(0.5f, 0f);
            content.pivot = new Vector2(0.5f, 0f);
            content.localScale = Vector3.one;
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(
                map.Columns * columnSpacing,
                (map.Rows - map.Ancient.Row) * rowSpacing + verticalPadding * 2f);
        }

        // Pin every node/edge to the content's bottom-center so PositionOf maps straight to pixels.
        private static void SetupChildRect(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localScale = Vector3.one;
        }

        // A LayoutGroup/ContentSizeFitter on the content would override our manual placement.
        private static void DisableLayout(RectTransform rect)
        {
            if (rect.TryGetComponent(out LayoutGroup group))
                group.enabled = false;
            if (rect.TryGetComponent(out ContentSizeFitter fitter))
                fitter.enabled = false;
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Destroy(parent.GetChild(i).gameObject);
        }
    }
}
