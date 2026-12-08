# 🦁 SHERU BHAI: CITY OF CHAOS

**Open-world anime sandbox crime simulator** — Unity 2022.3 LTS / C# / URP / IL2CPP / ARM64
9-district procedural city · 6 playable avatars · 150+ vehicles · missions · wanted system · empire + pet lion · fully runtime-built HUD (zero art required to run).

---

## Requirements

| Tool | Version |
|------|---------|
| Unity Editor | **2022.3 LTS** (project: 2022.3.20f1) — with **Android Build Support + OpenJDK + Android SDK/NDK** modules |
| OS | Windows / macOS / Linux |
| Disk | ~10 GB for editor + Android modules (one time) |
| Phone | Android 7.0+ (arm64), for testing the APK |

> The project does **not** open in Unity 6 (6000.x) — install the 2022.3 LTS editor via Unity Hub.

## Open the project

1. Unity Hub → **Add** → select this folder (the one containing `Assets/`)
2. Open with **2022.3.20f1** (first import: 1–3 min)
3. Console must show **0 red errors**

## Build the APK — pick ONE of these

### Option A — Cloud build (NO Unity install needed) ⭐ easiest
Follow **`CLOUD_BUILD.md`**: push to GitHub → add 3 license secrets →
click the **Step 2 - Build Android APK** action → download **`SheruBhai-APK`** artifact.
First build ~20–40 min on GitHub's servers, later builds ~5–15 min.

### Option B — Local build (with the editor installed)
1. Menu **`Sheru → Build → Android APK (configured)`** — one click, does everything:
   applies IL2CPP/ARM64/minSdk settings, ensures URP + Dev scene, builds the APK
2. Result: **`build/Android/SheruBhai.apk`** → copy to phone → install → **▶ NEW GAME**

(Manual alternative: `Sheru → Dev → Build Dev Scene` → Ctrl+S → File → Build Settings → Android → Switch Platform → Build — but use Option B's menu instead so player settings are applied.)

Either way the config is: IL2CPP · ARMv7+ARM64 · min Android 7.0 · portrait · Gamma · `com.sherugames.cityofchaos`.

## Run the tests

**Window → General → Test Runner → EditMode → Run All** → 25 tests green
(+ 2 PlayMode smoke tests).

## Project layout

```
Assets/
├── _Game/
│   ├── Core/        ServiceLocator, EventBus, GameEvents, GameManager, saves, settings, watchdog
│   ├── Data/        ScriptableObjects: avatars, abilities, weapons, vehicles (150+), missions, NPCs
│   ├── Player/      input, controller, camera, avatar switcher, abilities, skill tree, progression
│   ├── Combat/      health, melee, ranged, projectiles, enemy AI, comic hit FX
│   ├── Vehicles/    car/bike/plane/heli/boat controllers, factory, garage, rewards, engine audio
│   ├── World/       chunk streaming, procedural city, day/night, weather, traffic, peds, map
│   ├── Missions/    mission manager, dialogue (EN + Hinglish), NPC givers, biryani director,
│   │                procedural generator, activities (daily/bounty/race/casino)
│   ├── Wanted/      heat/stars, police units, cruisers, helicopters, arrest/bribe/hideouts
│   ├── Empire/      12 territories, gangs, 14 properties, fortress, pet lion
│   ├── Audio/       buses, procedural SFX synth, 3-layer music, 5-station radio, engine sound
│   ├── UI/          runtime HUD, phone menu, map, waypoint arrow, anime FX (speed lines)
│   ├── Shaders/     URP toon (cel bands + outline + night rim + wet roads)
│   └── Editor/      one-click Dev scene tools + mission JSON importer
├── _Tests/          EditMode (25) + PlayMode (2) test suites
Content/             shipped mission JSON (import via Sheru → Import Mission JSON)
STEP_1..14_*.md      full build documentation (a–e per step) + QA + store checklists
```

## How to play (in-game)

- **Left joystick** move · **right side** look · **HIT / JUMP / USE / ROAR / CAR** buttons
- ☎ **Phone** (top-right): map, missions log, contacts, garage, settings, gang, empire, music (radio)
- Story starts with **Mama Rani** ("!") → *Mama Rani's Biryani Run* demo mission
- Gaining heat → police response up to 5★ · territories → capture for your empire · feed/train your lion

## Documentation index

| Doc | Contents |
|-----|----------|
| `STEP_1_PROJECT_SETUP.md` … `STEP_14_OPTIMIZATION_RELEASE.md` | Every build step: what it does, code paths, Unity setup, testing, limitations |
| `STEP_14_OPTIMIZATION_RELEASE.md` | **24-item QA checklist** + Play Store / App Store release checklists |
| `CLOUD_BUILD.md` | **No-Unity-install APK build** via GitHub Actions (step-by-step) |
| `STORE_SUBMISSION.md` | Ready-to-paste store listing copy, ratings, data-safety answers |
| `StoreAssets/` | App icon + feature graphic (placeholder art — replace with final art anytime) |

## Known limitations (honest list)

- All audio is **synthesized in code** (no audio files) — swap in real tracks any time
- Escort/Survive mission types are data-ready but need their progress directors (next content pass)
- Ghost-race replays, full localization tables, and real store screenshots are post-launch items
- Firebase/ads/IAP intentionally absent (spec §7: no real-money systems)

## Asset policy

Everything shipped here was generated as part of the build (code, shaders, procedural audio,
placeholder store art). No third-party assets, no licences to clear.
