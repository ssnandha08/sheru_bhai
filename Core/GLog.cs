using UnityEngine;

namespace Sheru.Core
{
    /// <summary>Lightweight conditional logger. Allocates nothing when logging is off.</summary>
    public static class GLog
    {
        /// <summary>Master switch — false in release builds unless SHERU_DEV is defined.</summary>
#if SHERU_DEV
        public static bool Enabled = true;
#else
        public static bool Enabled = false;
#endif

        public static void Info(string msg)
        {
            if (Enabled) Debug.Log($"[SHERU] {msg}");
        }

        public static void Warn(string msg)
        {
            if (Enabled) Debug.LogWarning($"[SHERU] {msg}");
        }

        public static void Error(string msg)
        {
            // Errors always log — they indicate real bugs.
            Debug.LogError($"[SHERU] {msg}");
        }
    }
}
