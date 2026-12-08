using System;

namespace Sheru.Core
{
    public enum GraphicsPreset { Low, Medium, High, Ultra }
    public enum SteeringMode { Wheel, Tilt, Buttons }
    public enum TextSizePreset { Small, Medium, Large, ExtraLarge }
    public enum ColorBlindMode { None, Deuteranopia, Protanopia, Tritanopia }

    /// <summary>All user-facing settings (sections 2, 5, 9, 14). Persisted as JSON in PlayerPrefs.</summary>
    [Serializable]
    public class SettingsData
    {
        // --- Graphics / performance (section 2) ---
        public int graphicsPreset = -1;          // -1 = auto (device tier), else GraphicsPreset index
        public int targetFps = 60;               // 30 = battery saver
        public bool batterySaver;
        public bool showFpsCounter;
        public bool reduceMotion;                // disables zoom/slow-mo drama (section 12 "skip option")

        // --- Audio (section 13) ---
        public float volumeMusic = 0.8f;
        public float volumeSfx = 1f;
        public float volumeVoice = 1f;
        public float volumeVehicle = 0.9f;

        // --- Input (sections 2, 7, 14) ---
        public int steeringMode = (int)SteeringMode.Wheel;
        public bool hapticsEnabled = true;
        public bool autoHideHud;

        // --- Accessibility (section 14) ---
        public bool subtitlesEnabled = true;
        public int textSize = (int)TextSizePreset.Medium;
        public int colorBlindMode = (int)ColorBlindMode.None;

        // --- Gameplay toggles (sections 5, 9) ---
        public bool realisticMoneyMode;          // default OFF = unlimited money
        public bool peacefulMode;                // police off
        public bool chaosMode;                   // hyper-aggressive police
        public bool childSafeMode;               // section 19 reduced violence

        // --- Privacy / monetization flags (sections 5, 19) — ALL OFF by default ---
        public bool adsEnabled;
        public bool iapEnabled;
        public bool analyticsEnabled;
        public bool cloudSaveEnabled;
        public bool adsConsentGiven;
        public bool analyticsConsentGiven;

        // --- HUD layout (section 14) ---
        public string activeLayoutPreset = "Default"; // Default | LeftHanded | Compact | Large

        public GraphicsPreset EffectivePreset =>
            graphicsPreset >= 0 ? (GraphicsPreset)graphicsPreset : GraphicsPreset.Medium;
    }
}
