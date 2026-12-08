using Sheru.Core;
using TMPro;
using UnityEngine;

namespace Sheru.UI
{
    /// <summary>
    /// HUD waypoint arrow + distance (section 6): points at the active objective /
    /// custom waypoint, rotates with camera yaw, shows metres. Auto-attaches to HUD.
    /// </summary>
    public sealed class WaypointArrow : MonoBehaviour
    {
        public static WaypointArrow Instance { get; private set; }

        private RectTransform _arrow;
        private TextMeshProUGUI _dist;
        private Vector3? _target;
        private float _showUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[WaypointArrow]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<WaypointArrow>();
        }

        private void Awake()
        {
            EventBus.Subscribe<WaypointSetEvent>(OnWaypoint);
            _attachTimer = 1f;
        }

        private void OnDestroy() => EventBus.Unsubscribe<WaypointSetEvent>(OnWaypoint);

        private void OnWaypoint(WaypointSetEvent e)
        {
            _target = e.Cleared ? (Vector3?)null : e.Position;
            if (!e.Cleared) _showUntil = Time.unscaledTime + 15f; // auto-hide after 15 s idle
        }

        private float _attachTimer;

        private void TryAttach()
        {
            var canvas = GameObject.Find("HUD_Canvas");
            if (canvas == null) return;
            var root = canvas.transform.Find("SafeArea");
            if (root == null) return;

            var arrowGo = new GameObject("WpArrow", typeof(RectTransform));
            arrowGo.transform.SetParent(root, false);
            _arrow = (RectTransform)arrowGo.transform;
            _arrow.anchorMin = _arrow.anchorMax = new Vector2(0.5f, 1f);
            _arrow.pivot = new Vector2(0.5f, 1f);
            _arrow.anchoredPosition = new Vector2(0f, -110f);
            _arrow.sizeDelta = new Vector2(46f, 46f);
            var img = arrowGo.AddComponent<UnityEngine.UI.Image>();
            img.sprite = UiFactory.Circle;
            img.color = new Color(1f, 0.85f, 0.2f, 0.95f);
            img.raycastTarget = false;

            var tipGo = new GameObject("Tip", typeof(RectTransform));
            tipGo.transform.SetParent(_arrow, false);
            var tip = (RectTransform)tipGo.transform;
            tip.sizeDelta = new Vector2(16f, 20f);
            tip.anchoredPosition = new Vector2(0f, 8f);
            var tipImg = tipGo.AddComponent<UnityEngine.UI.Image>();
            tipImg.color = Color.black;
            tipImg.raycastTarget = false;

            var distGo = new GameObject("Dist", typeof(RectTransform));
            distGo.transform.SetParent(root, false);
            _dist = distGo.AddComponent<TextMeshProUGUI>();
            var drt = (RectTransform)distGo.transform;
            drt.anchorMin = drt.anchorMax = new Vector2(0.5f, 1f);
            drt.pivot = new Vector2(0.5f, 1f);
            drt.anchoredPosition = new Vector2(0f, -160f);
            drt.sizeDelta = new Vector2(220f, 40f);
            _dist.fontSize = 26f;
            _dist.alignment = TextAlignmentOptions.Center;
            _dist.raycastTarget = false;

            Hide();
        }

        private void Hide()
        {
            if (_arrow != null) _arrow.gameObject.SetActive(false);
            if (_dist != null) _dist.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_arrow == null)
            {
                _attachTimer -= Time.deltaTime;
                if (_attachTimer <= 0f) { _attachTimer = 2f; TryAttach(); }
                return;
            }

            bool show = _target.HasValue &&
                        (Time.unscaledTime < _showUntil || MissionPinnedActive());
            if (!show) { Hide(); return; }

            var cam = Camera.main;
            var focus = FocusTarget.Current;
            if (cam == null || focus == null) return;

            _arrow.gameObject.SetActive(true);
            _dist.gameObject.SetActive(true);

            Vector3 to = _target.Value - focus.position;
            float flatAngle = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float camYaw = cam.transform.eulerAngles.y;
            // Arrow tip points "up" when target is ahead of camera.
            _arrow.localRotation = Quaternion.Euler(0f, 0f, -(flatAngle - camYaw));

            _dist.text = to.magnitude >= 1000f ? $"{to.magnitude / 1000f:0.0} km" : $"{to.magnitude:0} m";
        }

        private static bool MissionPinnedActive()
        {
            var mm = Missions.MissionManager.Instance;
            return mm != null && !string.IsNullOrEmpty(mm.ActiveMissionId);
        }
    }
}
