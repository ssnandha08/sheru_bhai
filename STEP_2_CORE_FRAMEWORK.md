# STEP 2 — CORE FRAMEWORK
### SHERU BHAI: CITY OF CHAOS — Build Step 2 of 14

## (a) What this step does

The runtime backbone every other system plugs into:

- **ServiceLocator** — DI-lite service registry (section 15).
- **EventBus** — zero-alloc typed pub/sub; the only cross-system communication channel (section 15).
- **GameEvents** — shared struct events (state, health, missions, wanted, chunks, weather, money, audio).
- **GameManager** — state machine (Boot/MainMenu/Loading/Playing/Paused/Cutscene), time-scale ownership, 2-minute autosave + focus-loss save (section 15).
- **GameBootstrap** — boots services in dependency order, `DontDestroyOnLoad`, publishes `BootCompletedEvent`.
- **SaveService** — JSON + AES encryption, 3 manual slots + slot 9 autosave, atomic writes, migration hook, hidden "spent" counter (section 5).
- **SettingsService** — full `SettingsData` (graphics/FPS/battery/audio/input/accessibility/money & police toggles/privacy flags), JSON in PlayerPrefs, applies quality + `Application.targetFrameRate`.
- **DeviceTierDetector** — RAM/CPU/GPU heuristic → Low/Medium/High/Ultra, cached in PlayerPrefs, maps to `SHERU_*` quality tiers (section 2).
- **GameConfig** — ScriptableObject tunables (day length, chunk size, monetization master flags, RAM soft cap) with runtime fallback.

## (b) Files delivered (full paths)

```
Assets/_Game/Core/
├── ServiceLocator.cs        Registry: Register<T>/Get<T>/TryGet<T>/Clear
├── EventBus.cs              Publish reuses per-type buffer (no GC after warm-up)
├── GameEvents.cs            All shared event structs + WeatherKind enum
├── GameState.cs             Boot/MainMenu/Loading/Playing/Paused/Cutscene
├── GameManager.cs           State machine + autosave orchestration
├── GameBootstrap.cs         Service boot order + BootCompletedEvent
├── GLog.cs                  Conditional logger (SHERU_DEV define)
├── IGameService.cs          Initialize() contract
├── SaveModels.cs            SaveData DTOs, MissionSaveState, envelope, vector DTO
├── SaveService.cs           ISaveService: AES, atomic write, slots, migration, spending
├── SettingsData.cs          All settings fields + enums (section 2/5/9/14/19 flags)
├── SettingsService.cs       ISettingsService: load/save/apply preset/FPS/battery
└── DeviceTierDetector.cs    Heuristic tier detection + preset mapping
Assets/_Game/Data/
└── GameConfig.cs            Global tunables SO (monetization flags OFF by default)
```

Also fixed: `Sheru.Player/UI/World.asmdef` now explicitly reference package assemblies
(`Unity.InputSystem`, `UnityEngine.UI`, `Unity.TextMeshPro`, Burst/Collections/Addressables).

## (c) Unity editor setup

1. Ensure **SHERU_DEV** is in *Project Settings → Player → Scripting Define Symbols* (Editor).
2. Optional: `Assets/_Game/Data/ → Create → Sheru → Game Config` for designer tuning (runtime fallback exists without it).
3. Nothing else to wire — `GameBootstrap` auto-creates services in `Awake`. For Step 1's empty `Bootstrap` scene: create empty GameObject → add component **GameBootstrap** → press Play.

## (d) How to test

1. Press **Play** in `Bootstrap.unity` → Console (with SHERU_DEV) shows `Boot complete. Services registered.`
2. No compile errors; `ServiceLocator.Get<GameManager>()` resolves.
3. Edit Mode tests: `Window → General → Test Runner → Run All` (SaveSystem tests ship in a later batch of this build).
4. Verify autosave: play 2+ minutes → `Application.persistentDataPath/saves/slot9.json` appears; file content is encrypted base64 when `saveEncryption` is on.
5. Settings: change `targetFps` at runtime → `Application.targetFrameRate` follows; DeviceTier log line appears once per install.
6. Corrupt-save resilience: hand-edit `slot9.json` to garbage → Load returns false, game does not crash.

## (e) Known limitations and next improvements

- **GameManager does not yet switch scenes** (MainMenu/Loading flows arrive with UI Step 3 and missions Step 8).
- **ISaveSystemProvider** is defined but not implemented yet — until a world exists, `Autosave()` reuses its last snapshot (empty). Implemented in Step 7/8 by the world owner.
- **Settings quality apply** expects the `SHERU_*` quality tiers from Step 1C5; without them it clamps gracefully but tiers won't differ.
- Cloud save, analytics, crash reporting: interfaces only (flags exist in SettingsData/GameConfig) — wired in Step 14, default OFF.
- Next improvements queued: save-file integrity hash (checksum), per-slot thumbnails, iCloud/Play Games sync.

**Say `next` (or nothing — auto-continuing) for Step 3 — Mobile input and HUD.**
