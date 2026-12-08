using System;
using UnityEngine;
using UnityEngine.EventSystems;
using Sheru.Core;

namespace Sheru.UI
{
    /// <summary>
    /// Reusable touch button: pointer down/up callbacks, pressed visual scale,
    /// optional haptics (section 14), hold-state for attack/aim/nitro.
    /// </summary>
    public sealed class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action onDown;
        public Action onUp;

        [Tooltip("While held, TouchInputState.<holdFlag> stays true (edge flags are for taps).")]
        public string holdFlag = "";      // e.g. "AttackHeld", "Aim", "Nitro", "Handbrake"

        [SerializeField] private float pressScale = 0.9f;
        [SerializeField] private bool hapticOnPress = true;

        private RectTransform _rt;
        private Vector3 _baseScale = Vector3.one;
        private bool _held;
        private static bool _hapticsAvailable = true;

        private void Awake()
        {
            _rt = (RectTransform)transform;
            _baseScale = _rt.localScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _held = true;
            _rt.localScale = _baseScale * pressScale;
            onDown?.Invoke();

            if (!string.IsNullOrEmpty(holdFlag)) SetHold(holdFlag, true);

            if (hapticOnPress && _hapticsAvailable &&
                Core.ServiceLocator.TryGet<Core.ISettingsService>(out var s) && s.Data.hapticsEnabled)
            {
                Handheld.Vibrate(); // coarse but free; refined patterns added with gamepad support
            }
        }

        public void OnPointerUp(PointerEventData eventData) => Release();

        public void OnPointerExit(PointerEventData eventData)
        {
            // Finger slid off the button — treat as release (standard mobile behaviour).
            if (_held) Release();
        }

        private void Release()
        {
            if (!_held) return;
            _held = false;
            _rt.localScale = _baseScale;
            onUp?.Invoke();
            if (!string.IsNullOrEmpty(holdFlag)) SetHold(holdFlag, false);
        }

        private static void SetHold(string flag, bool value)
        {
            switch (flag)
            {
                case "AttackHeld": TouchInputState.AttackHeld = value; break;
                case "Aim": TouchInputState.Aim = value; break;
                case "Nitro": TouchInputState.Nitro = value; break;
                case "Handbrake": TouchInputState.Handbrake = value; break;
                // Driving pedals & steer buttons (section 7, buttons mode)
                case "Throttle": TouchInputState.Throttle = value ? 1f : 0f; break;
                case "Brake": TouchInputState.Brake = value ? 1f : 0f; break;
                case "SteerLeft": TouchInputState.Steering = value ? -1f : 0f; break;
                case "SteerRight": TouchInputState.Steering = value ? 1f : 0f; break;
            }
        }
    }
}
