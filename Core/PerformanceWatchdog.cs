using Sheru.Core;
using UnityEngine;

namespace Sheru.Core
{
    /// <summary>
    /// Performance guard rails (sections 2, 14, 19):
    /// - sustained low FPS → automatic one-step quality drop (thermal throttle watcher),
    /// - hot battery (Android) → force Battery Saver (30 FPS, shadows off),
    /// - low battery → one-time suggestion toast.
    /// All checks run at 0.5 Hz — zero per-frame cost (section 15).
    /// </summary>
    public sealed class PerformanceWatchdog : MonoBehaviour
    {
        public static PerformanceWatchdog Instance { get; private set; }

        private float _checkTimer;
        private float _fpsAccum;
        private int _fpsFrames;
        private int _lowWindows;
        private bool _droppedForSession;
        private bool _suggestedBatterySaver;
        private float _lastDropAt = -99f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[PerformanceWatchdog]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<PerformanceWatchdog>();
        }

        private void Update()
        {
            _checkTimer += Time.unscaledDeltaTime;
            _fpsAccum += Time.unscaledDeltaTime > 0f ? 1f / Time.unscaledDeltaTime : 60f;
            _fpsFrames++;

            if (_checkTimer < 2f) return;
            float avgFps = _fpsAccum / Mathf.Max(1, _fpsFrames);
            _checkTimer = 0f;
            _fpsAccum = 0f;
            _fpsFrames = 0;

            if (!ServiceLocator.TryGet<ISettingsService>(out var settings)) return;
            var data = settings.Data;

            // --- thermal / sustained load: drop quality after 3 consecutive bad windows (6 s) ---
            if (avgFps < 26f && !_droppedForSession && Time.unscaledTime - _lastDropAt > 20f)
            {
                _lowWindows++;
                if (_lowWindows >= 3)
                {
                    _lowWindows = 0;
                    _droppedForSession = true;
                    _lastDropAt = Time.unscaledTime;

                    int preset = data.graphicsPreset >= 0 ? (int)data.graphicsPreset
                        : (int)DeviceTierDetector.ToPreset(DeviceTierDetector.LastDetected);
                    int next = Mathf.Max(0, preset - 1);
                    data.graphicsPreset = next;
                    settings.ApplyGraphicsPreset((GraphicsPreset)next, applyQuality: true);
                    settings.Save();
                    EventBus.Publish(new ToastRequestedEvent
                    { MessageKey = "Auto: graphics quality lowered to keep FPS smooth", Duration = 3.5f });
                }
            }
            else _lowWindows = 0;

            // --- hot battery → Battery Saver (section 2 thermal-throttle watcher) ---
            float tempC = SystemInfo.batteryTemperature; // -1 on unsupported platforms
            if (tempC >= 42f && !data.batterySaver)
            {
                data.batterySaver = true;
                settings.ApplyFpsAndBattery();
                settings.Save();
                EventBus.Publish(new ToastRequestedEvent
                { MessageKey = "Device is warm — Battery Saver ON (30 FPS)", Duration = 4f });
            }

            // --- low battery suggestion (once per session) ---
            float level = SystemInfo.batteryLevel; // 0..1, -1 unknown
            if (level >= 0f && level < 0.15f && !data.batterySaver && !_suggestedBatterySaver)
            {
                _suggestedBatterySaver = true;
                EventBus.Publish(new ToastRequestedEvent
                { MessageKey = "Battery low — enable Battery Saver in Settings?", Duration = 4f });
            }
        }
    }
}
