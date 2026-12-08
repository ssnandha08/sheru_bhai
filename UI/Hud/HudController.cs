using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sheru.Core;

namespace Sheru.UI
{
    /// <summary>
    /// HUD runtime: binds EventBus events to on-screen readouts and exposes
    /// health/energy setters for gameplay code (section 14).
    /// </summary>
    public sealed class HudController : MonoBehaviour
    {
        [HideInInspector] public FloatingJoystick joystick;
        [HideInInspector] public Image minimapImage;
        [HideInInspector] public TextMeshProUGUI missionText;
        [HideInInspector] public TextMeshProUGUI wantedText;
        [HideInInspector] public TextMeshProUGUI moneyText;
        [HideInInspector] public TextMeshProUGUI fpsText;
        [HideInInspector] public TextMeshProUGUI toastText;
        [HideInInspector] public RectTransform healthFill;
        [HideInInspector] public RectTransform energyFill;
        public readonly List<GameObject> drivingButtons = new List<GameObject>();

        private readonly List<(Transform t, string id)> _movables = new List<(Transform, string)>();
        private Coroutine _toastRoutine;
        private float _health = 1f, _energy = 1f;
        private bool _inVehicle;

        public void RegisterMovable(Transform t, string id) => _movables.Add((t, id));
        public IReadOnlyList<(Transform, string)> Movables => _movables;

        public void OnBuilt()
        {
            EventBus.Subscribe<PlayerHealthChangedEvent>(OnHealth);
            EventBus.Subscribe<EnergyChangedEvent>(OnEnergy);
            EventBus.Subscribe<WantedLevelChangedEvent>(OnWanted);
            EventBus.Subscribe<ObjectiveUpdatedEvent>(OnObjective);
            EventBus.Subscribe<MoneySpentEvent>(OnMoney);
            EventBus.Subscribe<LionCoinsChangedEvent>(OnCoins);
            EventBus.Subscribe<ToastRequestedEvent>(OnToast);
            EventBus.Subscribe<GameStateChangedEvent>(OnState);

            SetWanted(0);
            SetDriving(false);

            // Reflect the state we're already in (HUD must not show during Boot/MainMenu).
            if (ServiceLocator.TryGet<GameManager>(out var gm))
                SetVisible(gm.State == GameState.Playing || gm.State == GameState.Paused);
        }

        private void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<PlayerHealthChangedEvent>(OnHealth);
            EventBus.Unsubscribe<EnergyChangedEvent>(OnEnergy);
            EventBus.Unsubscribe<WantedLevelChangedEvent>(OnWanted);
            EventBus.Unsubscribe<ObjectiveUpdatedEvent>(OnObjective);
            EventBus.Unsubscribe<MoneySpentEvent>(OnMoney);
            EventBus.Unsubscribe<LionCoinsChangedEvent>(OnCoins);
            EventBus.Unsubscribe<ToastRequestedEvent>(OnToast);
            EventBus.Unsubscribe<GameStateChangedEvent>(OnState);
        }

        // ------------------------------------------------------ event handlers

        private void OnHealth(PlayerHealthChangedEvent e)
        {
            _health = e.Max > 0f ? e.Current / e.Max : 0f;
            ApplyFill(healthFill, _health);
        }

        private void OnEnergy(EnergyChangedEvent e) => ApplyFill(energyFill, e.Max > 0f ? e.Current / e.Max : 0f);

        private void OnWanted(WantedLevelChangedEvent e) => SetWanted(e.NewStars);

        private void OnObjective(ObjectiveUpdatedEvent e)
        {
            if (missionText == null) return;
            missionText.text = e.DistanceMeters >= 0f
                ? $"{e.ObjectiveText}\n<color=#FFD24A>{e.DistanceMeters:0} m</color>"
                : e.ObjectiveText;
        }

        private void OnMoney(MoneySpentEvent e)
        {
            // Section 5: unlimited money shows ∞; Realistic Mode shows the running total.
            bool realistic = ServiceLocator.TryGet<ISettingsService>(out var s) && s.Data.realisticMoneyMode;
            if (moneyText != null)
                moneyText.text = realistic ? $"${e.TotalSpent:N0} spent" : "∞";
        }

        private void OnCoins(LionCoinsChangedEvent e)
        {
            // Coins shown as part of toast when they change.
            ShowToast($"+{e.Delta} Lion Coins (total {e.Balance})", 2f);
        }

        private void OnToast(ToastRequestedEvent e) => ShowToast(e.MessageKey, e.Duration);

        private void OnState(GameStateChangedEvent e)
        {
            // HUD visible only during gameplay/pause; hidden on Boot, MainMenu, Loading, Cutscene
            // (section 14 auto-hide for cinematic play).
            SetVisible(e.Current == GameState.Playing || e.Current == GameState.Paused);
        }

        // ------------------------------------------------------ public API

        public void SetHealth(float current, float max)
        {
            _health = max > 0f ? current / max : 0f;
            ApplyFill(healthFill, _health);
        }

        public void SetEnergy(float current, float max)
        {
            _energy = max > 0f ? current / max : 0f;
            ApplyFill(energyFill, _energy);
        }

        public void SetWanted(int stars)
        {
            if (wantedText == null) return;
            stars = Mathf.Clamp(stars, 0, 5);
            wantedText.text = stars > 0 ? new string('★', stars) : "";
        }

        public void SetMoneyUnlimited(bool unlimited)
        {
            if (moneyText != null) moneyText.text = unlimited ? "∞" : "$0";
        }

        public void SetDriving(bool driving)
        {
            _inVehicle = driving;
            for (int i = 0; i < drivingButtons.Count; i++)
                if (drivingButtons[i] != null) drivingButtons[i].SetActive(driving);
        }

        public void ShowToast(string message, float duration = 2.5f)
        {
            if (toastText == null) return;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine(message, duration));
        }

        public void SetMinimapTexture(Texture2D tex)
        {
            if (minimapImage == null || tex == null) return;
            minimapImage.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f);
        }

        private IEnumerator ToastRoutine(string msg, float duration)
        {
            toastText.text = msg;
            var c = toastText.color;
            c.a = 1f;
            toastText.color = c;
            yield return new WaitForSecondsRealtime(duration);
            // fade 0.5 s
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                c.a = 1f - t / 0.5f;
                toastText.color = c;
                yield return null;
            }
            c.a = 0f;
            toastText.color = c;
        }

        private static void ApplyFill(RectTransform fill, float t)
        {
            if (fill == null) return;
            t = Mathf.Clamp01(t);
            fill.anchorMax = new Vector2(t, fill.anchorMax.y);
        }

        private void ToggleLayoutEditor() => LayoutEditor.Toggle(this);
    }

    /// <summary>Right-side camera drag pad → TouchInputState.Look.</summary>
    public sealed class LookPad : UnityEngine.EventSystems.IPointerDownHandler,
        UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IPointerUpHandler
    {
        private int _id = -1;

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData eventData)
        {
            _id = eventData.pointerId;
            TouchInputState.LookActive = true;
            TouchInputState.MarkFrame();
        }

        public void OnDrag(UnityEngine.EventSystems.PointerEventData eventData)
        {
            if (eventData.pointerId != _id) return;
            TouchInputState.Look += eventData.delta / Screen.dpi * 96f; // normalise to ~1 = full swipe width
            TouchInputState.MarkFrame();
        }

        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData eventData)
        {
            if (eventData.pointerId != _id) return;
            _id = -1;
            TouchInputState.LookActive = false;
        }
    }
}
