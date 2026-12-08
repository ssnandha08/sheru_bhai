using UnityEngine;
using UnityEngine.EventSystems;
using Sheru.Core;

namespace Sheru.UI
{
    /// <summary>
    /// Floating virtual joystick (section 14): floats to where the thumb first touches
    /// inside its zone, clamps knob travel, writes TouchInputState.Move.
    /// Built entirely from procedural sprites by UiFactory/HudBuilder.
    /// </summary>
    public sealed class FloatingJoystick : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        [SerializeField] private float outerRadius = 110f;   // px, knob travel limit
        [SerializeField] private float deadZone = 0.12f;

        private RectTransform _zone;      // where you may start a touch (left half)
        private RectTransform _baseRt;    // visual base (moves to touch point)
        private RectTransform _knobRt;    // knob (moves within base)
        private bool _dragging;
        private int _pointerId = -1;
        private Canvas _canvas;

        /// <summary>Wired by HudBuilder with the created visuals.</summary>
        public void Init(RectTransform zone, RectTransform baseRt, RectTransform knobRt, Canvas canvas)
        {
            _zone = zone;
            _baseRt = baseRt;
            _knobRt = knobRt;
            _canvas = canvas;
            _baseRt.gameObject.SetActive(false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_dragging) return;
            _dragging = true;
            _pointerId = eventData.pointerId;

            // Float: base jumps to touch point (inside zone, clamped to screen).
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _zone, eventData.position, eventData.pressEventCamera, out var local);
            _baseRt.anchoredPosition = local;
            _baseRt.gameObject.SetActive(true);
            _knobRt.anchoredPosition = Vector2.zero;
            TouchInputState.MarkFrame();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging || eventData.pointerId != _pointerId) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _baseRt, eventData.position, eventData.pressEventCamera, out var local);

            if (local.magnitude > outerRadius) local = local.normalized * outerRadius;
            _knobRt.anchoredPosition = local;

            Vector2 axis = outerRadius > 0f ? local / outerRadius : Vector2.zero;
            if (axis.magnitude < deadZone) axis = Vector2.zero;
            TouchInputState.Move = axis;
            TouchInputState.MarkFrame();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_dragging || eventData.pointerId != _pointerId) return;
            _dragging = false;
            _pointerId = -1;
            TouchInputState.Move = Vector2.zero;
            _knobRt.anchoredPosition = Vector2.zero;
            _baseRt.gameObject.SetActive(false);
        }

        /// <summary>Layout presets (section 14) may reposition the zone at runtime.</summary>
        public void SetZoneAnchors(Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            _zone.anchorMin = anchorMin;
            _zone.anchorMax = anchorMax;
            _zone.offsetMin = offsetMin;
            _zone.offsetMax = offsetMax;
        }
    }
}
