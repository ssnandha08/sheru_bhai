using System.Collections.Generic;
using Sheru.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sheru.World
{
    /// <summary>
    /// Full map + fast travel + waypoints (section 3): pinch/zoom+pan map rendered
    /// from a second top-down camera, discovered fast-travel points (taxi stands,
    /// train stations, airports), tap-to-place custom waypoints, district labels.
    /// Opened by the phone menu (Step 8) via <see cref="Open"/>.
    /// </summary>
    public sealed class MapController : MonoBehaviour
    {
        public static MapController Instance { get; private set; }

        public bool IsOpen { get; private set; }

        private Camera _cam;
        private RenderTexture _rt;
        private GameObject _panel;
        private RawImage _feed;
        private float _zoom = 220f;
        private Vector2 _panOffset;
        private Vector3? _waypoint;

        // Fast travel: static grid of candidate points + discovered set (persisted in save).
        public static readonly List<FastTravelPoint> Points = new List<FastTravelPoint>();
        private static bool _pointsBuilt;

        public struct FastTravelPoint
        {
            public string Id;
            public string Name;
            public Vector3 Position;
            public bool Discovered;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[MapController]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<MapController>();
        }

        private void Awake()
        {
            BuildFastTravelPoints();
            BuildUi();
            EventBus.Subscribe<MissionRewardGrantedEvent>(OnReward);
        }

        /// <summary>Mission rewards can unlock fast-travel points by id (section 6).</summary>
        private void OnReward(MissionRewardGrantedEvent e)
        {
            if (string.IsNullOrEmpty(e.UnlockFastTravelId)) return;
            for (int i = 0; i < Points.Count; i++)
            {
                var p = Points[i];
                if (p.Id != e.UnlockFastTravelId || p.Discovered) continue;
                p.Discovered = true;
                Points[i] = p;
                EventBus.Publish(new FastTravelDiscoveredEvent { PointId = p.Id, DisplayName = p.Name });
                EventBus.Publish(new ToastRequestedEvent { MessageKey = $"FAST TRAVEL: {p.Name}", Duration = 3f });
                return;
            }
        }

        private static void BuildFastTravelPoints()
        {
            if (_pointsBuilt) return;
            _pointsBuilt = true;

            // District centres + grid stands every ~800 m (section 3 discoverables).
            void Add(string id, string name, Vector3 p) =>
                Points.Add(new FastTravelPoint { Id = id, Name = name, Position = p });

            Add("ft_neon", "Neon Strip Station", new Vector3(0f, 0f, 0f));
            Add("ft_bazaar", "Old Bazaar Stand", new Vector3(1400f, 0f, 900f));
            Add("ft_harbor", "Harbor Pier", new Vector3(1800f, 0f, -400f));
            Add("ft_sakura", "Sakura Hilltop", new Vector3(-900f, 0f, 1600f));
            Add("ft_desert", "Desert Fuel Stop", new Vector3(-1700f, 0f, -900f));
            Add("ft_jungle", "Jungle Trailhead", new Vector3(500f, 0f, -1800f));
            Add("ft_airport", "Airport Terminal", new Vector3(1900f, 0f, 1700f));
            Add("ft_fortress", "Sheru Fortress Gate", new Vector3(-1900f, 0f, 1900f));

            for (int x = -2; x <= 2; x++)
            for (int z = -2; z <= 2; z++)
            {
                if (x == 0 && z == 0) continue;
                Add($"ft_grid_{x}_{z}", $"Taxi Stand {x + 3}{z + 3}",
                    new Vector3(x * 800f + 250f, 0f, z * 800f + 250f));
            }
        }

        // ------------------------------------------------------------ discovery (section 3)

        private void Update()
        {
            if (!IsOpen && ServiceLocator.TryGet<GameManager>(out var gm) && gm.State == GameState.Playing)
            {
                var focus = FocusTarget.Current;
                if (focus != null)
                {
                    for (int i = 0; i < Points.Count; i++)
                    {
                        var p = Points[i];
                        if (p.Discovered) continue;
                        if ((p.Position - focus.position).sqrMagnitude < 30f * 30f)
                        {
                            p.Discovered = true;
                            Points[i] = p;
                            EventBus.Publish(new FastTravelDiscoveredEvent { PointId = p.Id, DisplayName = p.Name });
                            EventBus.Publish(new ToastRequestedEvent { MessageKey = $"DISCOVERED: {p.Name}", Duration = 3f });
                        }
                    }
                }
            }

            if (IsOpen) TickMapInput();
        }

        // ------------------------------------------------------------ UI (built at runtime, zero assets)

        private void BuildUi()
        {
            _panel = new GameObject("MapPanel", typeof(RectTransform));
            var rt = (RectTransform)_panel.transform;
            rt.SetParent(null);
            Stretch(rt);
            DontDestroyOnLoad(_panel);
            _panel.SetActive(false);

            var bg = new GameObject("BG", typeof(RectTransform));
            bg.transform.SetParent(_panel.transform, false);
            Stretch((RectTransform)bg.transform);
            var img = bg.AddComponent<Image>();
            img.color = new Color(0.03f, 0.04f, 0.06f, 0.94f);
            img.raycastTarget = true;

            // Map feed
            var feedGo = new GameObject("Feed", typeof(RectTransform));
            feedGo.transform.SetParent(_panel.transform, false);
            var frt = (RectTransform)feedGo.transform;
            frt.anchorMin = new Vector2(0.06f, 0.1f);
            frt.anchorMax = new Vector2(0.94f, 0.92f);
            frt.offsetMin = frt.offsetMax = Vector2.zero;
            _feed = feedGo.AddComponent<RawImage>();

            _cam = new GameObject("MapCamera").AddComponent<Camera>();
            _cam.transform.SetParent(transform, false);
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.1f, 0.11f, 0.13f);
            _cam.enabled = false;
            _rt = new RenderTexture(768, 512, 16);
            _cam.targetTexture = _rt;
            _feed.texture = _rt;

            // Drag-to-pan / tap-to-waypoint via uGUI events (works with Input System UI module).
            _feed.raycastTarget = true;
            _feed.gameObject.AddComponent<MapFeedDrag>();

            // Title + district name
            var title = MakeText(_panel.transform, "Title", "CITY MAP", new Vector2(0f, -34f), 40f);
            title.alignment = TextAlignmentOptions.Center;

            // Zoom buttons + close + waypoint clear
            MakeButton(_panel.transform, "ZoomIn", "+", new Vector2(0.88f, 0.86f), () => _zoom = Mathf.Max(60f, _zoom * 0.8f));
            MakeButton(_panel.transform, "ZoomOut", "−", new Vector2(0.88f, 0.76f), () => _zoom = Mathf.Min(600f, _zoom * 1.25f));
            MakeButton(_panel.transform, "Close", "X", new Vector2(0.94f, 0.95f), Close);
            MakeButton(_panel.transform, "ClearWp", "CLR", new Vector2(0.9f, 0.14f), () =>
            {
                _waypoint = null;
                EventBus.Publish(new WaypointSetEvent { Cleared = true });
            });
        }

        private static TextMeshProUGUI MakeText(Transform parent, string name, string content, Vector2 pos, float size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(700f, 60f);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void MakeButton(Transform parent, string name, string label, Vector2 anchor, System.Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = new Vector2(84f, 84f);
            var img = go.AddComponent<Image>();
            img.color = new Color(1f, 0.85f, 0.2f, 0.85f);
            img.raycastTarget = true;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            var t = MakeText(rt, "L", label, Vector2.zero, 34f);
            t.transform.SetParent(rt, false);
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // ------------------------------------------------------------ open/close/input

        public void Open()
        {
            if (_panel == null) BuildUi();
            _panel.SetActive(true);
            IsOpen = true;
            if (ServiceLocator.TryGet<GameManager>(out var gm)) gm.Pause();
        }

        public void Close()
        {
            if (_panel != null) _panel.SetActive(false);
            IsOpen = false;
            if (ServiceLocator.TryGet<GameManager>(out var gm)) gm.Resume();
        }

        public void Toggle() => IsOpen ? Close() : Open();

        private void TickMapInput()
        {
            // Render top-down at current zoom/pan every frame while open.
            var focus = FocusTarget.Current;
            Vector3 center = focus != null ? focus.position : Vector3.zero;

            Vector3 camPos = new Vector3(center.x + _panOffset.x, 400f, center.z + _panOffset.y);
            _cam.transform.position = camPos;
            _cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _cam.orthographicSize = _zoom;
            _cam.Render();
        }

        /// <summary>Called by MapFeedDrag on drag (uGUI pointer events, Input-System safe).</summary>
        public void PanScreenDelta(Vector2 screenDelta)
        {
            float worldPerPixel = (2f * _zoom * _cam.aspect) / Mathf.Max(1f, _feed.rectTransform.rect.width);
            _panOffset += new Vector2(screenDelta.x, screenDelta.y) * worldPerPixel;
        }

        /// <summary>Called by MapFeedDrag on clean tap — places the custom waypoint.</summary>
        public void PlaceWaypointAt(Vector2 screenPos)
        {
            var rt = _feed.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPos, null, out var local)) return;
            Rect r = rt.rect;
            Vector2 norm = new Vector2(
                Mathf.Clamp01((local.x - r.xMin) / r.width),
                Mathf.Clamp01((local.y - r.yMin) / r.height));

            float halfH = _zoom;
            float halfW = _zoom * _cam.aspect;
            var focus = FocusTarget.Current;
            Vector3 center = focus != null ? focus.position : Vector3.zero;

            Vector3 world = new Vector3(
                center.x + _panOffset.x + (norm.x - 0.5f) * 2f * halfW, 0f,
                center.z + _panOffset.y + (norm.y - 0.5f) * 2f * halfH);

            _waypoint = world;
            EventBus.Publish(new WaypointSetEvent { Position = world, Cleared = false });
            EventBus.Publish(new ToastRequestedEvent { MessageKey = "WAYPOINT SET", Duration = 1.2f });
        }

        public Vector3? CurrentWaypoint => _waypoint;

        // ------------------------------------------------------------ fast travel

        public bool FastTravel(string pointId)
        {
            int idx = Points.FindIndex(p => p.Id == pointId && p.Discovered);
            if (idx < 0) return false;
            var p = Points[idx];

            var focus = FocusTarget.Current;
            if (focus == null) return false;

            // If in a vehicle, bring it too (teleport the driver root).
            Transform root = focus.root;
            root.position = p.Position + Vector3.up * 1.5f;
            root.rotation = Quaternion.identity;

            EventBus.Publish(new FastTravelUsedEvent { PointId = p.Id });
            EventBus.Publish(new ToastRequestedEvent { MessageKey = $"TRAVELLED TO {p.Name}", Duration = 2.5f });
            Close();
            return true;
        }

        public IReadOnlyList<FastTravelPoint> DiscoveredPoints()
        {
            var list = new List<FastTravelPoint>();
            foreach (var p in Points) if (p.Discovered) list.Add(p);
            return list;
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<MissionRewardGrantedEvent>(OnReward);
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            if (_cam != null) Destroy(_cam.gameObject);
            if (Instance == this) Instance = null;
        }
    }

    /// <summary>uGUI drag/tap handler on the map feed (pan + waypoint, Input-System safe).</summary>
    public sealed class MapFeedDrag : UnityEngine.EventSystems.IPointerDownHandler,
        UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IPointerUpHandler
    {
        private Vector2 _last;
        private bool _dragged;

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData eventData)
        {
            _last = eventData.position;
            _dragged = false;
        }

        public void OnDrag(UnityEngine.EventSystems.PointerEventData eventData)
        {
            Vector2 delta = eventData.position - _last;
            _last = eventData.position;
            if (delta.sqrMagnitude > 4f) _dragged = true;
            MapController.Instance?.PanScreenDelta(delta);
        }

        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData eventData)
        {
            if (!_dragged) MapController.Instance?.PlaceWaypointAt(eventData.position);
        }
    }
}
