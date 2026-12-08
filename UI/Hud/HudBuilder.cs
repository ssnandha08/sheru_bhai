using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Sheru.Core;

namespace Sheru.UI
{
    /// <summary>
    /// Builds the entire touch HUD at runtime from procedural sprites (section 14):
    /// floating joystick, action buttons, minimap frame, mission tracker, health/energy,
    /// wanted stars, money readout, FPS counter, layout-edit button.
    /// Auto-spawns after the first scene loads; survives scene changes.
    /// </summary>
    public static class HudBuilder
    {
        public static HudController Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoSpawn()
        {
            if (Current != null) return;
            if (Object.FindObjectOfType<HudController>() is HudController existing) { Current = existing; return; }
            Spawn();
        }

        public static HudController Spawn()
        {
            // --- EventSystem (Input System UI module) ---
            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem", typeof(EventSystem));
                esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
                Object.DontDestroyOnLoad(esGo);
            }

            // --- Canvas ---
            var canvasGo = new GameObject("HUD_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Object.DontDestroyOnLoad(canvasGo);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f); // landscape (section 2)
            scaler.matchWidthOrHeight = 0.5f;

            // --- Safe-area root ---
            var rootGo = new GameObject("SafeArea", typeof(RectTransform));
            var root = (RectTransform)rootGo.transform;
            root.SetParent(canvasGo.transform, false);
            Stretch(root);
            rootGo.AddComponent<SafeAreaFitter>();

            var hud = canvasGo.AddComponent<HudController>();
            BuildControls(root, canvas, hud);
            Current = hud;
            hud.OnBuilt();
            return hud;
        }

        private static void BuildControls(Transform root, Canvas canvas, HudController hud)
        {
            var settings = Core.ServiceLocator.TryGet<Core.ISettingsService>(out var s) ? s.Data : null;

            // ============ LEFT: joystick zone (bottom-left) ============
            var joyZone = UiFactory.Panel(root, "JoyZone", new Color(0, 0, 0, 0.001f), Vector2.zero, Vector2.zero);
            Stretch(joyZone);
            joyZone.anchorMin = new Vector2(0f, 0f);
            joyZone.anchorMax = new Vector2(0.45f, 0.62f);
            joyZone.offsetMin = Vector2.zero;
            joyZone.offsetMax = Vector2.zero;
            joyZone.GetComponent<Image>().raycastTarget = true;

            var joyBase = UiFactory.CircleImage(joyZone, "JoyBase", new Color(1f, 0.85f, 0.2f, 0.25f), Vector2.zero, 220f);
            var joyKnob = UiFactory.CircleImage(joyBase, "JoyKnob", new Color(1f, 0.85f, 0.2f, 0.85f), Vector2.zero, 90f);
            joyKnob.SetAsLastSibling();

            var joystick = joyZone.gameObject.AddComponent<FloatingJoystick>();
            joystick.Init(joyZone, joyBase, joyKnob, canvas);
            hud.joystick = joystick;

            // ============ RIGHT: look-drag area (under buttons) ============
            var lookZone = UiFactory.Panel(root, "LookZone", new Color(0, 0, 0, 0.001f), Vector2.zero, Vector2.zero);
            Stretch(lookZone);
            lookZone.anchorMin = new Vector2(0.45f, 0f);
            lookZone.anchorMax = new Vector2(1f, 1f);
            lookZone.offsetMin = Vector2.zero;
            lookZone.offsetMax = Vector2.zero;
            lookZone.GetComponent<Image>().raycastTarget = true;
            lookZone.gameObject.AddComponent<LookPad>();

            // ============ RIGHT: action buttons (thumb arc) ============
            // Spec (section 14): Attack, Jump, Interact, Aim, Roar, Vehicle Enter + driving extras.
            var B = new Color(1f, 0.75f, 0.1f, 0.55f);      // gold
            var R = new Color(1f, 0.35f, 0.3f, 0.55f);      // attack
            var G = new Color(0.35f, 0.9f, 0.5f, 0.55f);    // interact
            var C = new Color(0.4f, 0.75f, 1f, 0.55f);      // utility

            TouchButton btn;
            btn = UiFactory.Button(root, "BtnAttack", "HIT", new Vector2(-150f, 130f), 150f, R,
                onDown: () => { TouchInputState.Attack = true; TouchInputState.AttackHeld = true; TouchInputState.MarkFrame(); },
                onUp: () => TouchInputState.AttackHeld = false, fontSize: 26);
            hud.RegisterMovable(btn.transform, "BtnAttack");

            btn = UiFactory.Button(root, "BtnJump", "JUMP", new Vector2(-330f, 70f), 110f, B,
                onDown: () => { TouchInputState.Jump = true; TouchInputState.MarkFrame(); });
            hud.RegisterMovable(btn.transform, "BtnJump");

            btn = UiFactory.Button(root, "BtnInteract", "USE", new Vector2(-150f, 320f), 100f, G,
                onDown: () => { TouchInputState.Interact = true; TouchInputState.MarkFrame(); });
            hud.RegisterMovable(btn.transform, "BtnInteract");

            btn = UiFactory.Button(root, "BtnAim", "AIM", new Vector2(-480f, 190f), 100f, C,
                onDown: () => { TouchInputState.Aim = true; TouchInputState.MarkFrame(); },
                onUp: () => TouchInputState.Aim = false);
            hud.RegisterMovable(btn.transform, "BtnAim");

            btn = UiFactory.Button(root, "BtnRoar", "ROAR", new Vector2(-330f, 300f), 100f, B,
                onDown: () => { TouchInputState.Roar = true; TouchInputState.MarkFrame(); });
            hud.RegisterMovable(btn.transform, "BtnRoar");

            btn = UiFactory.Button(root, "BtnVehicle", "CAR", new Vector2(-30f, 300f), 90f, C,
                onDown: () => { TouchInputState.EnterVehicle = true; TouchInputState.MarkFrame(); });
            hud.RegisterMovable(btn.transform, "BtnVehicle");

            // Driving cluster (activated when entering a vehicle)
            btn = UiFactory.Button(root, "BtnNitro", "NOS", new Vector2(-480f, 330f), 90f, R,
                onDown: () => TouchInputState.Nitro = true, onUp: () => TouchInputState.Nitro = false);
            hud.RegisterMovable(btn.transform, "BtnNitro");
            hud.drivingButtons.Add(btn.gameObject);

            btn = UiFactory.Button(root, "BtnHandbrake", "BRK", new Vector2(-500f, 60f), 90f, C,
                onDown: () => TouchInputState.Handbrake = true, onUp: () => TouchInputState.Handbrake = false);
            hud.RegisterMovable(btn.transform, "BtnHandbrake");
            hud.drivingButtons.Add(btn.gameObject);

            btn = UiFactory.Button(root, "BtnHorn", "HON", new Vector2(-250f, 430f), 80f, C,
                onDown: () => { TouchInputState.Horn = true; TouchInputState.MarkFrame(); });
            hud.RegisterMovable(btn.transform, "BtnHorn");
            hud.drivingButtons.Add(btn.gameObject);

            btn = UiFactory.Button(root, "BtnCamera", "CAM", new Vector2(-60f, 450f), 80f, C,
                onDown: () => { TouchInputState.CameraSwitch = true; TouchInputState.MarkFrame(); });
            hud.RegisterMovable(btn.transform, "BtnCamera");
            hud.drivingButtons.Add(btn.gameObject);

            // Pedals + steer buttons (section 7 buttons mode; joystick Y/X also drives)
            btn = UiFactory.Button(root, "BtnGas", "GAS", new Vector2(-100f, 120f), 120f, G,
                onDown: () => TouchInputState.Throttle = 1f, onUp: () => TouchInputState.Throttle = 0f, fontSize: 24);
            hud.RegisterMovable(btn.transform, "BtnGas");
            hud.drivingButtons.Add(btn.gameObject);

            btn = UiFactory.Button(root, "BtnBrakePedal", "STOP", new Vector2(-260f, 160f), 110f, R,
                onDown: () => TouchInputState.Brake = 1f, onUp: () => TouchInputState.Brake = 0f, fontSize: 22);
            hud.RegisterMovable(btn.transform, "BtnBrakePedal");
            hud.drivingButtons.Add(btn.gameObject);

            btn = UiFactory.Button(root, "BtnSteerL", "◀", new Vector2(-140f, 240f), 95f, C,
                onDown: () => TouchInputState.Steering = -1f, onUp: () => TouchInputState.Steering = 0f, fontSize: 34);
            hud.RegisterMovable(btn.transform, "BtnSteerL");
            hud.drivingButtons.Add(btn.gameObject);

            btn = UiFactory.Button(root, "BtnSteerR", "▶", new Vector2(-40f, 240f), 95f, C,
                onDown: () => TouchInputState.Steering = 1f, onUp: () => TouchInputState.Steering = 0f, fontSize: 34);
            hud.RegisterMovable(btn.transform, "BtnSteerR");
            hud.drivingButtons.Add(btn.gameObject);

            // ============ TOP-LEFT: minimap frame (texture bound by Step 7) ============
            var mapFrame = UiFactory.CircleImage(root, "Minimap", new Color(0.1f, 0.1f, 0.12f, 0.85f), new Vector2(130f, -130f), 220f);
            mapFrame.anchorMin = mapFrame.anchorMax = new Vector2(0f, 1f);
            mapFrame.pivot = new Vector2(0f, 1f);
            mapFrame.anchoredPosition = new Vector2(24f, -24f);
            hud.minimapImage = mapFrame.GetComponent<Image>();
            hud.RegisterMovable(mapFrame, "Minimap");

            // ============ TOP-RIGHT: mission tracker ============
            var missionPanel = UiFactory.Panel(root, "MissionTracker", new Color(0f, 0f, 0f, 0.45f), Vector2.zero, new Vector2(520f, 96f));
            missionPanel.anchorMin = missionPanel.anchorMax = new Vector2(1f, 1f);
            missionPanel.pivot = new Vector2(1f, 1f);
            missionPanel.anchoredPosition = new Vector2(-24f, -24f);
            hud.missionText = UiFactory.Text(missionPanel, "Objective", "Free Roam — find a mission giver", Vector2.zero,
                new Vector2(500f, 88f), 26f, TextAlignmentOptions.TopRight);
            hud.RegisterMovable(missionPanel, "MissionTracker");

            // ============ TOP-CENTER: wanted stars ============
            var stars = UiFactory.Text(root, "WantedStars", "", new Vector2(0f, -40f), new Vector2(500f, 60f), 44f);
            stars.anchorMin = stars.anchorMax = new Vector2(0.5f, 1f);
            stars.color = new Color(1f, 0.85f, 0.2f, 1f);
            hud.wantedText = stars;

            // ============ BOTTOM-CENTER: health + energy bars ============
            var barBg = UiFactory.Panel(root, "HealthBg", new Color(0f, 0f, 0f, 0.55f), new Vector2(0f, 34f), new Vector2(360f, 22f));
            barBg.anchorMin = barBg.anchorMax = new Vector2(0.5f, 0f);
            hud.healthFill = UiFactory.Panel(barBg, "Fill", new Color(0.95f, 0.3f, 0.25f, 0.95f), Vector2.zero, new Vector2(360f, 22f));
            hud.healthFill.anchorMin = new Vector2(0f, 0f);
            hud.healthFill.anchorMax = new Vector2(1f, 1f);
            hud.healthFill.offsetMin = Vector2.zero;
            hud.healthFill.offsetMax = Vector2.zero;
            hud.healthFill.pivot = new Vector2(0f, 0.5f);

            var energyBg = UiFactory.Panel(root, "EnergyBg", new Color(0f, 0f, 0f, 0.55f), new Vector2(0f, 12f), new Vector2(360f, 12f));
            energyBg.anchorMin = energyBg.anchorMax = new Vector2(0.5f, 0f);
            hud.energyFill = UiFactory.Panel(energyBg, "Fill", new Color(1f, 0.85f, 0.2f, 0.95f), Vector2.zero, new Vector2(360f, 12f));
            hud.energyFill.anchorMin = new Vector2(0f, 0f);
            hud.energyFill.anchorMax = new Vector2(1f, 1f);
            hud.energyFill.offsetMin = Vector2.zero;
            hud.energyFill.offsetMax = Vector2.zero;
            hud.energyFill.pivot = new Vector2(0f, 0.5f);

            // ============ BOTTOM-RIGHT corner: money + FPS + layout-edit ============
            hud.moneyText = UiFactory.Text(root, "Money", "∞", new Vector2(-40f, 40f), new Vector2(220f, 46f), 40f, TextAlignmentOptions.BottomRight);
            hud.moneyText.anchorMin = hud.moneyText.anchorMax = new Vector2(1f, 0f);
            hud.moneyText.pivot = new Vector2(1f, 0f);
            hud.moneyText.color = new Color(0.4f, 1f, 0.5f);

            hud.fpsText = UiFactory.Text(root, "Fps", "", new Vector2(-40f, 92f), new Vector2(160f, 34f), 24f, TextAlignmentOptions.BottomRight);
            hud.fpsText.anchorMin = hud.fpsText.anchorMax = new Vector2(1f, 0f);
            hud.fpsText.pivot = new Vector2(1f, 0f);
            hud.fpsText.color = Color.white;
            hud.gameObject.AddComponent<FpsCounter>().Bind(hud.fpsText);

            // Phone menu button (section 14) — top-right under mission tracker
            var phoneBtn = UiFactory.Button(root, "BtnPhone", "☎", new Vector2(-140f, -150f), 90f, G,
                onDown: () => PhoneMenu.Instance?.Toggle(), fontSize: 40);
            phoneBtn.transform.anchorMin = phoneBtn.transform.anchorMax = new Vector2(1f, 1f);
            ((RectTransform)phoneBtn.transform).pivot = new Vector2(1f, 1f);
            ((RectTransform)phoneBtn.transform).anchoredPosition = new Vector2(-24f, -140f);
            hud.RegisterMovable(phoneBtn.transform, "BtnPhone");

            // Layout edit toggle (section 14)
            var editBtn = UiFactory.Button(root, "BtnLayoutEdit", "L", new Vector2(-40f, 150f), 70f, C,
                onDown: () => hud.ToggleLayoutEditor());
            editBtn.transform.anchorMin = editBtn.transform.anchorMax = new Vector2(1f, 0f);
            editBtn.transform.pivot = new Vector2(1f, 0f);
            ((RectTransform)editBtn.transform).anchoredPosition = new Vector2(-40f, 150f);

            // ============ TOAST (bottom-center popup) ============
            hud.toastText = UiFactory.Text(root, "Toast", "", new Vector2(0f, 90f), new Vector2(900f, 60f), 34f);
            hud.toastText.anchorMin = hud.toastText.anchorMax = new Vector2(0.5f, 0f);
            hud.toastText.color = new Color(1f, 0.95f, 0.6f, 0f);

            // Apply saved layout / preset
            if (settings != null) LayoutEditor.ApplyPresetByName(settings.activeLayoutPreset);
            LayoutEditor.LoadPositions(hud);
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
