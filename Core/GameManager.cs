using UnityEngine;

namespace Sheru.Core
{
    /// <summary>
    /// Central game state machine (section 15). Owns time scale, save/load orchestration
    /// and service lifetime. Lives on the Bootstrap scene's GameBootstrap object.
    /// </summary>
    public sealed class GameManager : MonoBehaviour, IGameService
    {
        public GameState State { get; private set; } = GameState.Boot;

        /// <summary>Autosave interval in seconds (section 15: every 2 minutes).</summary>
        public float AutosaveIntervalSeconds { get; set; } = 120f;

        private float _autosaveTimer;
        private bool _subscribed;

        public void Initialize()
        {
            if (_subscribed) return;
            _subscribed = true;
            Application.focusChanged += OnApplicationFocus;
        }

        private void OnDestroy()
        {
            if (_subscribed) Application.focusChanged -= OnApplicationFocus;
        }

        /// <summary>Transitions state and raises GameStateChangedEvent + timeScale side effects.</summary>
        public void SetState(GameState next)
        {
            if (next == State) return;
            var previous = State;
            State = next;

            // Time scale rules
            switch (next)
            {
                case GameState.Paused:
                case GameState.Cutscene:
                    Time.timeScale = 0f;
                    break;
                case GameState.Playing:
                    Time.timeScale = 1f;
                    break;
            }

            EventBus.Publish(new GameStateChangedEvent { Previous = previous, Current = next });
            GLog.Info($"State: {previous} → {next}");
        }

        public void Pause() => SetState(GameState.Paused);
        public void Resume() => SetState(GameState.Playing);

        private void Update()
        {
            // Autosave only during live gameplay (section 15).
            if (State != GameState.Playing) return;

            _autosaveTimer += Time.unscaledDeltaTime;
            if (_autosaveTimer < AutosaveIntervalSeconds) return;
            _autosaveTimer = 0f;

            if (ServiceLocator.TryGet<ISaveService>(out var save))
            {
                if (save.Autosave())
                    EventBus.Publish(new GameSavedEvent { Slot = save.AutosaveSlot, TimestampUtcTicks = DateTimeUtcNow() });
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus || State != GameState.Playing) return;
            // Lost focus mid-game: flush an autosave so nothing is lost (section 15).
            if (ServiceLocator.TryGet<ISaveService>(out var save)) save.Autosave();
        }

        private static long DateTimeUtcNow() => System.DateTime.UtcNow.Ticks;

        /// <summary>Hard shutdown used by tests.</summary>
        public void Shutdown()
        {
            if (_subscribed) { Application.focusChanged -= OnApplicationFocus; _subscribed = false; }
            SetState(GameState.Boot);
        }
    }
}
