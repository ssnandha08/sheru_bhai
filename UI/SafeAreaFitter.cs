using UnityEngine;

namespace Sheru.UI
{
    /// <summary>
    /// Keeps a RectTransform inside the device safe area (notches/punch-holes, section 2).
    /// Attach to the HUD root canvas child that should be inset.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rt;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreen;

        private void Awake() => _rt = (RectTransform)transform;

        private void OnEnable() => Apply();

        private void Update()
        {
            // Re-apply only when something actually changed (cheap check).
            if (Screen.safeArea != _lastSafeArea || new Vector2Int(Screen.width, Screen.height) != _lastScreen)
                Apply();
        }

        private void Apply()
        {
            _lastSafeArea = Screen.safeArea;
            _lastScreen = new Vector2Int(Screen.width, Screen.height);

            var sa = Screen.safeArea;
            var anchorMin = sa.position;
            var anchorMax = sa.position + sa.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            _rt.anchorMin = anchorMin;
            _rt.anchorMax = anchorMax;
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }
}
