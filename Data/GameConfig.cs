using UnityEngine;

namespace Sheru.Data
{
    /// <summary>
    /// Global tunable constants as a ScriptableObject (section 15: designers edit data, not code).
    /// Create via Create → Sheru → Game Config and place in Assets/_Game/Data/.
    /// A runtime fallback instance is created if none is assigned, so the game always boots.
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Sheru/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Header("World")]
        [Tooltip("Real seconds for a full 24 h in-game day (section 3: 1440 = 24 min).")]
        public float secondsPerGameDay = 1440f;
        public float chunkSizeMeters = 250f;
        public int chunkLoadRadius = 2;          // chunks kept around player

        [Header("Economy (section 5)")]
        public bool unlimitedMoneyByDefault = true;
        public int lionCoinsForMainMission = 25;

        [Header("Performance (section 2)")]
        public int lowEndTargetFps = 30;
        public int midEndTargetFps = 60;
        [Tooltip("In-play RAM ceiling; world streaming evicts harder above this (MB).")]
        public int ramSoftCapMb = 1500;

        [Header("Monetization master flags (sections 5, 19)")]
        [Tooltip("Single flag that removes ALL ads and IAP code paths when false.")]
        public bool monetizationEnabled;
        public bool analyticsEnabled;
        public bool cloudSaveEnabled;

        [Header("Safety (section 19)")]
        public bool childSafeModeByDefault;

        private static GameConfig _runtime;

        /// <summary>Project-wide config. Falls back to a generated instance so boot never fails.</summary>
        public static GameConfig Instance
        {
            get
            {
                if (_runtime != null) return _runtime;
                // Prefer an asset in a Resources folder if the team adds one later.
                _runtime = Resources.Load<GameConfig>("GameConfig");
                if (_runtime == null)
                {
                    _runtime = CreateInstance<GameConfig>();
                    _runtime.name = "GameConfig (runtime fallback)";
                }
                return _runtime;
            }
        }
    }
}
