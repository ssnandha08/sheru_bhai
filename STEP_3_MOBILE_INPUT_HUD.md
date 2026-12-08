# STEP 3 — MOBILE INPUT AND HUD
### SHERU BHAI: CITY OF CHAOS — Build Step 3 of 14

## (a) What this step does

- **Floating joystick** (left): floats to thumb-touch point, dead-zone, clamps travel, writes `TouchInputState.Move`.
- **Look pad** (right): drag anywhere on the right side to orbit the camera.
- **Action buttons**: HIT (hold = continuous attack), JUMP, USE, AIM, ROAR, CAR + driving cluster (NOS, BRK, HON, CAM) that appears only in vehicles.
- **HUD chrome**: minimap frame (texture bound in Step 7), mission tracker with distance, 5 wanted stars, health + energy bars, `∞` money readout (section 5), toast popups, FPS counter (section 2 toggle), auto-hide on cutscenes.
- **Safe-area handler**: notch/punch-hole insets (section 2).
- **Layout editor**: tap `L` → drag controls → tap `L` saves to PlayerPrefs; presets Default/LeftHanded/Compact/Large (section 14).
- **Zero assets**: every sprite is generated procedurally at runtime (circles, rounded rects) — nothing to import, nothing to approve.

Data flow: `TouchButton/FloatingJoystick → TouchInputState (Core) → PlayerInputHandler (Step 4) → PlayerController`.
Gamepad/keyboard merge arrives with Step 4 via the Input System package.

## (b) Files delivered (full paths)

```
Assets/_Game/Core/
└── TouchInputState.cs              Shared touch state + frame-end reset (auto-created driver)
Assets/_Game/UI/
├── UiFactory.cs                    Procedural sprites + panel/text/button builders
├── SafeAreaFitter.cs               Screen.safeArea → RectTransform anchors
├── FloatingJoystick.cs             Floating thumbstick
├── TouchButton.cs                  Press visuals, hold flags, haptics
└── Hud/
    ├── HudBuilder.cs               Auto-spawn Canvas + full control layout
    ├── HudController.cs            EventBus → HUD bindings, toasts, driving cluster, LookPad
    ├── FpsCounter.cs               0.5 s update, colour thresholds
    └── LayoutEditor.cs             Edit mode, drag, persist, presets
```

## (c) Unity editor setup

1. **Import TMP essentials**: Window → TextMeshPro → *Import TMP Essential Resources* (one-time, required by all TMP text).
2. Ensure *Active Input Handling* = **Input System Package (New)** (Player settings) — the EventSystem uses `InputSystemUIInputModule`.
3. Nothing to place in scenes: HUD auto-spawns `AfterSceneLoad` and persists (`DontDestroyOnLoad`). To suppress it (e.g., menus later), call `HudBuilder.Spawn()` manually after `GameManager.SetState(GameState.Playing)` — the HUD hides itself outside Playing/Paused anyway.
4. Optional: *Project Settings → Quality* FPS toggles live under Settings (debug): `settings.Data.showFpsCounter = true`.

## (d) How to test

1. Press Play in any scene → HUD appears (joystick bottom-left, gold buttons right).
2. **Joystick**: touch-drag left half → knob follows, releases → recentres; `TouchInputState.Move` (visible in a debugger or Step 4) updates.
3. **Buttons**: tap HIT → `Attack` edge flag for one frame + `AttackHeld` while held.
4. **Layout edit**: tap `L` → drag Minimap somewhere → tap `L` → toast "Layout saved" → restart Play → position restored.
5. **Presets**: run `LayoutEditor.SetPreset("LeftHanded")` from any console/debug → controls mirror.
6. **Safe area**: on a notched device/emulator, HUD stays clear of the notch.
7. **FPS**: enable `showFpsCounter` → counter top-of-ramp colours by threshold.
8. **Cutscene hide**: `GameManager.SetState(Cutscene)` → HUD disappears; back to Playing → reappears.

## (e) Known limitations and next improvements

- Buttons use flat procedural sprites — final art pass can swap visuals without code changes (find by name under `HUD_Canvas`).
- Haptics currently `Handheld.Vibrate()` (coarse); refined patterns (light/medium/heavy) ship with gamepad support.
- Look-pad sensitivity uses screen DPI; per-device calibration slider queued with Settings UI (Step 8 phone menu).
- No separate "auto-hide during free roam idle" yet — only state-based hiding (section 14's optional mode).
- Weapon wheel & quick-menu button: arrive in Step 5 (weapons) and Step 8 (phone).

**Next: Step 4 — Player and avatars (movement, camera, avatar switching, abilities, avatar creator).**
