using System;
using UnityEngine;

namespace Sheru.Core
{
    public interface ISettingsService
    {
        SettingsData Data { get; }
        void Save();
        void ResetToDefaults();
        void ApplyGraphicsPreset(GraphicsPreset preset, bool applyQuality);
        void ApplyFpsAndBattery();
    }

    /// <summary>
    /// Settings persistence + application (sections 2, 14).
    /// Stored as one JSON blob in PlayerPrefs ("sheru.settings").
    /// </summary>
    public sealed class SettingsService : ISettingsService, IGameService
    {
        private const string PrefsKey = "sheru.settings";

        public SettingsData Data { get; private set; } = new SettingsData();

        public void Initialize()
        {
            Load();
            ApplyFpsAndBattery();
            ApplyQualityFromSettings();
        }

        public void Save()
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
            EventBus.Publish(new SettingsChangedEvent { Key = "all" });
        }

        public void ResetToDefaults()
        {
            Data = new SettingsData();
            Save();
        }

        private void Load()
        {
            if (!PlayerPrefs.HasKey(PrefsKey)) return;
            try
            {
                var loaded = JsonUtility.FromJson<SettingsData>(PlayerPrefs.GetString(PrefsKey));
                if (loaded != null) Data = loaded;
            }
            catch (Exception ex)
            {
                GLog.Warn($"Settings corrupt, using defaults: {ex.Message}");
                Data = new SettingsData();
            }
        }

        // ------------------------------------------------------ application

        /// <summary>Maps preset → quality level index of the SHERU_* tiers created in Step 1.</summary>
        public void ApplyGraphicsPreset(GraphicsPreset preset, bool applyQuality)
        {
            if (!applyQuality) return;

            // Quality level names created in Step 1C5: SHERU_Low..SHERU_Ultra (indices 0..3).
            int idx = Mathf.Clamp((int)preset, 0, QualitySettings.names.Length - 1);
            // Only switch if the SHERU tiers exist (guard for fresh projects).
            int sheruBase = Array.FindIndex(QualitySettings.names, n => n.StartsWith("SHERU_"));
            if (sheruBase >= 0) idx = Mathf.Clamp(sheruBase + (int)preset, sheruBase, sheruBase + 3);

            QualitySettings.SetQualityLevel(idx, true);

            // Battery saver caps to 30 FPS and disables shadows (section 2).
            bool battery = Data.batterySaver;
            QualitySettings.shadows = battery ? ShadowQuality.Disable : QualitySettings.shadows;
            if (battery) Data.targetFps = 30;

            ApplyFpsAndBattery();
            EventBus.Publish(new SettingsChangedEvent { Key = "graphicsPreset" });
        }

        public void ApplyFpsAndBattery()
        {
            int fps = Data.batterySaver ? Mathf.Min(Data.targetFps, 30) : Data.targetFps;
            Application.targetFrameRate = fps;
            QualitySettings.vSyncCount = 0; // mobile: always use targetFrameRate

            // Thermal-throttle friendly: battery saver drops shadow distance too.
            if (Data.batterySaver) QualitySettings.shadowDistance = 0f;

            EventBus.Publish(new SettingsChangedEvent { Key = "fps" });
        }

        private void ApplyQualityFromSettings()
        {
            if (Data.graphicsPreset >= 0)
                ApplyGraphicsPreset((GraphicsPreset)Data.graphicsPreset, applyQuality: true);
            else
                ApplyGraphicsPreset(DeviceTierDetector.ToPreset(DeviceTierDetector.LastDetected), applyQuality: true);
        }
    }
}
