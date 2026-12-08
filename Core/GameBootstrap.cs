using UnityEngine;

namespace Sheru.Core
{
    /// <summary>
    /// Boot entry point. Lives on a GameObject in Bootstrap.unity and survives scene loads.
    /// Creates core services in dependency order, registers them, then raises BootCompletedEvent.
    /// Safe to place in any scene during development: duplicates are destroyed.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap Instance { get; private set; }

        [SerializeField] private bool dontDestroyOnLoad = true;
        [SerializeField] private bool autoCreateServices = true;

        [Tooltip("Dev convenience: jump straight to Playing after boot (menus arrive in Step 8).")]
        [SerializeField] private bool autoStartPlaying = true;

        private bool _booted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (dontDestroyOnLoad) DontDestroyOnLoad(gameObject);

            if (!_booted && autoCreateServices) Boot();
        }

        private void Boot()
        {
            _booted = true;
            ServiceLocator.Clear();

            // --- Order matters: settings & device tier first (they feed quality) ---
            var settings = new SettingsService();
            ServiceLocator.Register<ISettingsService>(settings);
            ((IGameService)settings).Initialize();

            var tier = DeviceTierDetector.Detect();
            settings.ApplyGraphicsPreset(settings.Data.EffectivePreset, applyQuality: true);
            EventBus.Publish(new DeviceTierDetectedEvent { Tier = tier });

            var save = new SaveService(settings);
            ServiceLocator.Register<ISaveService>(save);
            ((IGameService)save).Initialize();

            var gameManager = gameObject.AddComponent<GameManager>();
            ServiceLocator.Register<GameManager>(gameManager);
            gameManager.Initialize();

            GLog.Info("Boot complete. Services registered.");
            EventBus.Publish(new BootCompletedEvent());

            // Dev shortcut (until the Main Menu exists, Step 8): go straight to gameplay.
            if (autoStartPlaying) gameManager.SetState(GameState.Playing);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }

    /// <summary>Raised once when all core services are live. Systems may now resolve services.</summary>
    public struct BootCompletedEvent { }
}
