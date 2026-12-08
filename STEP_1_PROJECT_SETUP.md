# STEP 1 — PROJECT SETUP
### SHERU BHAI: CITY OF CHAOS — Build Step 1 of 14 (per section 20)

---

## (a) What this step does

This step locks the technical foundation before a single line of gameplay code is written:

1. **Engine** — Unity **2022.3 LTS** (pinned `2022.3.20f1`; any 2022.3.x patch works), C#, **URP**, IL2CPP, ARM64.
2. **Packages** — full `Packages/manifest.json`: URP, Input System, Cinemachine, Addressables, Burst/Collections (Jobs crowd sim), Timeline (cutscenes), Localization (9 languages), Test Framework, Newtonsoft JSON (save system).
3. **Build settings** — Android 8+ (API 26) / iOS 14+, landscape only, IL2CPP, ARM64-only, linear colour space, minimal permissions (offline-first game).
4. **Folder structure** — the exact `Assets/_Game/` tree from section 15.
5. **Assembly definitions** — 14 `.asmdef` files with an **acyclic dependency graph**, so systems compile in isolation, iteration stays fast, and UI is the only "hub" assembly.

Nothing in this step touches the vision: no gameplay, no assets, no monetization.

---

## (b) Files delivered (full paths)

```
SHERU_BHAI_CITY_OF_CHAOS/
├── .gitignore                                   ← Unity-standard ignore rules
├── STEP_1_PROJECT_SETUP.md                      ← this document
├── Packages/
│   └── manifest.json                            ← pinned package list
├── ProjectSettings/
│   └── ProjectVersion.txt                       ← pins editor 2022.3.20f1
└── Assets/
    ├── _Game/
    │   ├── README.md                            ← asset folder rules
    │   ├── Data/Sheru.Data.asmdef               ← ScriptableObject definitions (no refs)
    │   ├── Core/Sheru.Core.asmdef               ← GameManager, ServiceLocator, EventBus, Save, Settings
    │   ├── Player/Sheru.Player.asmdef           ← refs Core, Data, Combat
    │   ├── Combat/Sheru.Combat.asmdef           ← refs Core, Data
    │   ├── Vehicles/Sheru.Vehicles.asmdef       ← refs Core, Data
    │   ├── World/Sheru.World.asmdef             ← refs Core, Data
    │   ├── Missions/Sheru.Missions.asmdef       ← refs Core, Data, World
    │   ├── Wanted/Sheru.Wanted.asmdef           ← refs Core, Data, World, Vehicles, Combat
    │   ├── Empire/Sheru.Empire.asmdef           ← refs Core, Data
    │   ├── Audio/Sheru.Audio.asmdef             ← refs Core, Data  (code only)
    │   ├── UI/Sheru.UI.asmdef                   ← refs everything (single hub)
    │   ├── Editor/Sheru.Editor.asmdef           ← Editor-only, refs all gameplay asmdefs
    │   └── (Art/ AudioAssets/ Prefabs/ Scenes/ Shaders/ Addressables/ — created in Editor, see README)
    └── _Tests/
        ├── EditMode/Sheru.Tests.EditMode.asmdef ← refs Core, Data, Missions, Wanted (+ nunit)
        └── PlayMode/Sheru.Tests.PlayMode.asmdef ← refs Core, Data (+ nunit)
```

### Assembly dependency graph (acyclic — no circular references)

```
Sheru.Data        (leaf: ScriptableObjects only)
   ↑
Sheru.Core        (ServiceLocator, EventBus, Save, Settings, DeviceTier)
   ↑
Sheru.Combat ──┐
Sheru.Vehicles ┤
Sheru.World ───┤
Sheru.Audio ───┤
Sheru.Empire ──┤
Sheru.Player ──┼── (Player also refs Combat)
Sheru.Missions ┘  (Missions also refs World)
   ↑
Sheru.Wanted      (refs World, Vehicles, Combat)
   ↑
Sheru.UI          (the only hub: refs Player, Missions, Vehicles, Wanted, Empire, Audio, World)
   ↑
Sheru.Editor      (editor-only; refs all)
Sheru.Tests.*     (test-only; UNITY_INCLUDE_TESTS constraint)
```

**Rule enforced by this graph:** gameplay assemblies never reference `Sheru.UI` or `Sheru.Editor`. Cross-system communication at runtime goes through the **EventBus** (Step 2), not hard references.

### `Packages/manifest.json` (delivered in full at the path above)

Key packages and why:

| Package | Version | Purpose |
|---|---|---|
| `com.unity.render-pipelines.universal` | 14.0.11 | URP toon look, mobile performance |
| `com.unity.inputsystem` | 1.7.0 | Touch + Bluetooth gamepad (section 2) |
| `com.unity.cinemachine` | 2.9.7 | Cameras, finisher zoom, cutscenes |
| `com.unity.addressables` | 1.21.21 | Chunk streaming + on-demand DLC (sections 2, 3) |
| `com.unity.burst` + `com.unity.collections` | 1.8.17 / 2.1.4 | Jobs+Burst traffic & crowd (section 15) |
| `com.unity.timeline` | 1.7.6 | Cutscenes with comic-panel transitions |
| `com.unity.localization` | 1.4.5 | 9-language tables (section 14) |
| `com.unity.nuget.newtonsoft-json` | 3.2.1 | Save/import JSON (sections 15, 16) |
| `com.unity.test-framework` | 1.1.33 | Unit tests for MissionManager, SaveSystem, WantedSystem |
| `com.unity.textmeshpro` | 3.0.6 | HUD, comic-font popups |

Firebase / ads / IAP are **intentionally absent** — they arrive in Step 14 behind interfaces, off by default, removable by one config flag (sections 5, 19).

---

## (c) Unity editor setup instructions

### C1. Install

1. Install **Unity Hub** → install **2022.3.20f1** (or any 2022.3.x LTS) with:
   - **Android Build Support** (SDK, NDK, OpenJDK — tick all three)
   - **iOS Build Support**
2. Create a new project with the **3D (URP)** template (or an empty 3D project — `manifest.json` adds URP anyway), name it `SheruBhaiCityOfChaos`.
3. **Delete** the template's `Assets/` and `Packages/manifest.json` content, then copy in this workspace's `Assets/_Game`, `Assets/_Tests`, `Packages/manifest.json`, `ProjectSettings/ProjectVersion.txt`, `.gitignore`.
4. Open the project; let the Package Manager resolve (first import ~2–5 min). Accept any API-updater prompts.

### C2. Project settings (Edit → Project Settings)

| Setting | Value | Where |
|---|---|---|
| Colour Space | **Linear** | Player → Other Settings |
| Orientation | **Default: Landscape Left**, Portrait off, Auto-Rotation off | Player → Resolution and Presentation |
| Scripting Backend | **IL2CPP** (per platform when switched) | Player → Other Settings |
| Api Compatibility | **.NET Standard 2.1** | Player → Other Settings |
| Active Input Handling | **Input System Package (New)** (use "Both" only if legacy UI breaks) | Player → Other Settings |
| Scripting Define Symbols | `SHERU_DEV` on Editor | Player → Other Settings |
| Managed Stripping | **Low** (raise later in Step 14) | Player → Other Settings |
| Splash | Customizable; keep Unity logo while on Personal license | Player → Splash Image |

### C3. Android platform (File → Build Settings → Android → Switch Platform)

| Setting | Value |
|---|---|
| Minimum API Level | **26** (Android 8.0) |
| Target API Level | **34** (auto-highest) |
| Scripting Backend | **IL2CPP** |
| Target Architectures | **ARM64 only** (uncheck ARMv7) |
| Graphics APIs | **Vulkan** first, OpenGLES3 second (remove Auto) |
| Install Mode | Automatic |
| Internet Access | **Force Not Required** (offline-first) |
| Permissions | none extra (no storage/camera/location — request later only if a feature needs it) |

### C4. iOS platform (requires macOS + Xcode later)

| Setting | Value |
|---|---|
| Target minimum iOS version | **14.0** |
| Architecture | ARM64 |
| Graphics API | Metal only |
| Scripting Backend | IL2CPP (forced) |
| Target Device | iPhone + iPad |
| Orientation | Landscape Left only |

### C5. Quality tiers (Edit → Project Settings → Quality)

Create exactly 4 levels, top to bottom: **`SHERU_Low`, `SHERU_Medium`, `SHERU_High`, `SHERU_Ultra`**.
Set Low as default for the editor now. (Per-tier URP assets + DeviceTier auto-selection are wired in Step 2/14 — you just create the empty tiers now so names are stable.)

### C6. URP assets

1. `Assets/_Game/Art/Settings/` → right-click → **Create → Rendering → URP Asset (with Universal Renderer)**, name them `URP_SHERU_Low` … `URP_SHERU_Ultra`.
2. Assign each to its quality tier (Quality → SHERU_* → Rendering → Scriptable Render Pipeline Settings).
3. Base toggles now: Low = no shadows, MSAA 2x; Medium = shadow off/low; High = soft shadows on; Ultra = soft shadows + higher resolution. Full tuning is Step 14.

### C7. Scenes

1. `File → New Scene` → save as `Assets/_Game/Scenes/Bootstrap.unity`.
2. `File → Build Settings` → add **only** `Bootstrap` to Scenes In Build. (Main menu and world scenes are added in later steps.)

### C8. Tests

`Window → General → Test Runner` should list `Sheru.Tests.EditMode` and `Sheru.Tests.PlayMode` assemblies (empty for now).

---

## (d) How to test

1. **Clean import** — open the project; Console shows **0 errors, 0 warnings** after import completes.
2. **Structure check** — Project window shows every folder/asmdef from (b). Each `.asmdef` has a matching `.meta` (Unity generated it).
3. **Graph check** — deliberately confirm acyclicity: no asmdef references `Sheru.UI` except `Sheru.Editor`. (Any circular-reference error appears in Console as `Assembly for ... will not be compiled, because it has cyclic references` — if you see one, a reference was added wrongly.)
4. **Test Runner** — both tabs open, "0 tests", no assembly load failures.
5. **Android switch** — Build Settings → Android → Switch Platform → verify C3 values stuck in Player Settings.
6. **Toolchain smoke build (optional but recommended)** — with `Bootstrap` scene open, press **Build** to produce a test APK. If it installs and shows an empty camera view, your Android toolchain (SDK/NDK/JDK, IL2CPP, ARM64) is proven. Delete the APK afterwards.
7. **Package check** — Package Manager shows no yellow warning icons (incompatible versions).

---

## (e) Known limitations and next improvements

**Known limitations of Step 1:**

- **No gameplay code yet** — that is Step 2 (GameManager, ServiceLocator, EventBus, SaveSystem, Settings, DeviceTier).
- **URP/quality `.asset` files are not shipped** — they are created in-editor per C5/C6 (YAML asset files are fragile to hand-author; setup is 5 minutes).
- **No scenes beyond an empty `Bootstrap`** — no menus, no world.
- **Package versions are pinned to 2022.3.20f1** — if you use a newer 2022.3.x patch, let Package Manager "update" any package that flags incompatible; behaviour is identical.
- **This workspace cannot run Unity** — validation here is static (JSON validity, folder/asmdef completeness, dependency-graph review). Editor and build tests are yours to run per (d).
- **Firebase/Ads/IAP not present** — intentional (Step 14, behind flags, off by default).
- **Input System set to "New" only** — if uGUI events misbehave in Step 3, switch Active Input Handling to "Both".

**Planned improvements queued for later steps:**

- Step 2: DeviceTier detector writes back into the 4 quality tiers + Graphics Preset override.
- Step 7: Addressables groups replace the plain scene list; chunk scenes stream from `Assets/_Game/Scenes/World/`.
- Step 14: managed stripping → Medium, per-tier URP asset tuning, thermal-throttle watcher, Battery Saver, store-release checklist.
- Add `com.unity.mobile.android-logcat` when debugging on-device in Step 3.

---

### 📌 Asset policy (acknowledged)

No audio, art, fonts, or other assets were created in this step. From here on, **whenever a step needs an asset (music track, SFX, font, placeholder TTS voice, texture), I will ask you first** and list the options before generating or sourcing anything.

---

**Step 1 complete. Say `next` to begin Step 2 — Core framework: GameManager, ServiceLocator, EventBus, SaveSystem, Settings, DeviceTier detector.**
