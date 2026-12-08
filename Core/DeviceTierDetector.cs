using UnityEngine;

namespace Sheru.Core
{
    public enum DeviceTier { Low, Medium, High, Ultra }

    /// <summary>
    /// First-launch device classification (section 2: auto-detect tier, apply preset).
    /// Heuristic based on RAM, CPU cores, GPU name and screen resolution.
    /// Results are cached in PlayerPrefs so detection runs once per install.
    /// </summary>
    public static class DeviceTierDetector
    {
        private const string PrefsKey = "sheru.deviceTier";

        public static DeviceTier LastDetected { get; private set; } = DeviceTier.Medium;

        public static DeviceTier Detect(bool force = false)
        {
            if (!force && PlayerPrefs.HasKey(PrefsKey))
            {
                LastDetected = (DeviceTier)PlayerPrefs.GetInt(PrefsKey);
                return LastDetected;
            }

            int ramMb = SystemInfo.systemMemorySize;      // e.g. 3072, 6144, 8192
            int cores = SystemInfo.processorCount;
            int gpuScore = GpuScore(SystemInfo.graphicsDeviceName);

            // Weighted score → tier.
            int score = 0;
            score += ramMb switch { <= 2048 => 0, <= 3072 => 2, <= 4096 => 4, <= 6144 => 6, <= 8192 => 8, _ => 10 };
            score += cores switch { <= 4 => 1, 6 => 2, 8 => 3, _ => 4 };
            score += gpuScore;

            DeviceTier tier = score switch
            {
                <= 5 => DeviceTier.Low,      // 3 GB phones → 30 FPS, no shadows
                <= 9 => DeviceTier.Medium,
                <= 13 => DeviceTier.High,
                _ => DeviceTier.Ultra
            };

            // Never claim Low below the spec minimum (3 GB RAM), never claim Ultra on <4 GB.
            if (ramMb < 3072) tier = DeviceTier.Low;
            if (ramMb < 4096 && tier == DeviceTier.Ultra) tier = DeviceTier.High;

            LastDetected = tier;
            PlayerPrefs.SetInt(PrefsKey, (int)tier);
            PlayerPrefs.Save();
            GLog.Info($"Device tier: {tier} (RAM {ramMb} MB, {cores} cores, GPU '{SystemInfo.graphicsDeviceName}')");
            return tier;
        }

        public static GraphicsPreset ToPreset(DeviceTier tier) => tier switch
        {
            DeviceTier.Low => GraphicsPreset.Low,
            DeviceTier.Medium => GraphicsPreset.Medium,
            DeviceTier.High => GraphicsPreset.High,
            _ => GraphicsPreset.Ultra
        };

        /// <summary>Coarse GPU family ranking from the device name string (0..3).</summary>
        private static int GpuScore(string gpu)
        {
            if (string.IsNullOrEmpty(gpu)) return 1;
            string g = gpu.ToLowerInvariant();

            // Apple
            if (g.Contains("apple")) return SystemInfo.systemMemorySize >= 6144 ? 3 : 2;
            // Qualcomm Adreno generations (rough)
            if (g.Contains("adreno 7")) return 3;
            if (g.Contains("adreno 6")) return 2;
            if (g.Contains("adreno 5")) return 1;
            if (g.Contains("adreno") || g.Contains("mali-g7") || g.Contains("mali-g8")) return 2;
            if (g.Contains("mali-t") || g.Contains("powervr")) return 0;
            return 1;
        }
    }
}
