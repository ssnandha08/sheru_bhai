# STEP 14 — OPTIMIZATION, PRESETS, BATTERY SAVER, TESTS & RELEASE CHECKLIST
### SHERU BHAI: CITY OF CHAOS — Build Step 14 of 14 (final build step)

## (a) What this step does

- **PerformanceWatchdog** (sections 2, 14): runs at 0.5 Hz —
  1. **Thermal throttle watcher**: FPS < 26 for three consecutive 2-second windows → **auto-drops graphics preset one step** (Low floor, once per session, ≥20 s cooldown) with an explanatory toast;
  2. **Hot battery** (`SystemInfo.batteryTemperature ≥ 42 °C`, Android) → forces **Battery Saver** (30 FPS + shadows off) + toast;
  3. **Low battery** (<15 %) → one-time Battery Saver suggestion.
- **Graphics presets** already applied by `SettingsService.ApplyGraphicsPreset` — watchdog now closes the loop automatically; user choice sticks until the next auto-drop.
- **Battery Saver mode** (section 2): `Settings.batterySaver` → 30 FPS target + shadow quality off, instant toggle from Settings.
- **Unit tests (section 15 requirement)** — three suites, all EditMode, zero scene dependencies:
  - **SaveSystemTests** — round-trip (level/coins/avatar/mission/wanted/position), autosave=slot 9, missing slot, **corrupt file resilience**, delete, daily spending counter, registry Write/Read fan-out.
  - **MissionManagerTests** — registration, Locked refusal, Activate + `MissionStartedEvent`, full Deliver progression → Completed, **reward assertions (car_46 + ft_bazaar + 30 rel — the §21 contract)**, repeatable → Available, Fail/Retry, pin, save round-trip.
  - **WantedSystemTests** — heat→stars bands (10→1★, 25→2★, 60→3★, 100→5★), **Peaceful suppression**, **Chaos ×1.5**, kill-source heat (police > grunt), save restore, bribe −2★.
- **Full QA + release checklists** (sections 19) below.

## (b) Files delivered (full paths)

```
Assets/_Game/Core/PerformanceWatchdog.cs       Auto quality drop, thermal + battery guards
Assets/_Tests/EditMode/
├── SaveSystemTests.cs                         8 tests
├── MissionManagerTests.cs                     9 tests
└── WantedSystemTests.cs                       8 tests
STEP_14_OPTIMIZATION_RELEASE.md                (this file — QA + store release checklists)
```
Plus the accumulated project: Steps 1–13 systems + docs.

## (c) Unity editor setup

1. **Window → General → Test Runner → EditMode → Run All** → all 25 tests green (the suites are self-contained; no scene needed).
2. Player Settings (IL2CPP/ARM64/URP) unchanged from Step 1.
3. For a device QA pass: build dev APK (Step 8 instructions) and run the QA checklist below on hardware.

## (d) How to test

1. **Tests**: Test Runner → EditMode → Run All → 25/25 pass.
2. **Auto quality drop**: set a deliberately heavy load (Ultra preset + huge pixel light count), play on low-end/emulator → within ~1–2 minutes toast "Auto: graphics quality lowered…" and `Settings.graphicsPreset` decremented.
3. **Thermal guard**: on a phone, play a heat-heavy session until device warms (or fake `batteryTemperature` via debug hook) → Battery Saver toast + `Settings.batterySaver == true` + FPS caps at 30.
4. **Low battery**: discharge below 15 % → suggestion toast appears once only.
5. Full regression: boot → mission → wanted 3★ (arrest/bribe) → territory capture → lion pet → proc mission → radio → save → kill app → restore.

## (e) Known limitations and next improvements

- Auto-drop fires **once per session** by design (avoids preset flapping); manual Settings choice can override afterwards.
- Thermal reading unavailable on iOS/desktop (`batteryTemperature == -1` → guard silent; FPS guard still works).
- Tests cover logic, not rendering/audio output — PlayMode smoke tests + device matrix (§19) remain manual.
- Performance: remaining hotspots for the live-ops pass are particle counts at 5★ battles and billboard draw calls — Addressables + GPU instancing hooks are in place (Step 14 file map).

---

# QA CHECKLIST (Section 19 — production sign-off)

| # | Test | Pass |
|---|------|------|
| 1 | Boot < 5 s cold start, no missing-reference errors | ☐ |
| 2 | New game → 3-line intro → gameplay, all 6 HUD clusters visible | ☐ |
| 3 | Autosave every 2 min (log `SaveService.autosave`) + on quit + on focus loss | ☐ |
| 4 | Delete save → confirm dialog → new game; slot 9 autosave intact separately | ☐ |
| 5 | Avatar switch 6→9 characters, unique abilities, skill tree allocates + persists | ☐ |
| 6 | Map: 9 districts, fast travel, fog-of-war clears with discovery | ☐ |
| 7 | Traffic/peds flow; traffic reacts to ROAR + horn; no stuck vehicles | ☐ |
| 8 | All 4 weather states switch via console; FPS stable | ☐ |
| 9 | HUD 100 % runtime-built, Save/Load buttons, ☎ phone works, phone open = pause | ☐ |
| 10 | **Biryani Run** (section 21 checklist): rickshaw → 3 customers → ambush → twist → rewards; all Hinglish lines correct | ☐ |
| 11 | Wanted 1→5★ response ladder, arrest/BUSTED + hub teleport, bribe, hideouts, Peaceful/Chaos toggles | ☐ |
| 12 | Territory capture (3 waves), 5 hideouts clear heat, fortress upgrades stick, gang jobs + followers, lion pet feed/train/ride, 14 properties | ☐ |
| 13 | Generate 3 proc missions → different templates, ~650 m destinations, 3–8 min timers, rewards scale ★ | ☐ |
| 14 | Daily challenge rolls + streak persists across days; casino fake-chips only; street race best time | ☐ |
| 15 | Toon material shows bands + outline; night rim + wet roads react to time/weather | ☐ |
| 16 | All SFX audible (synth placeholders), 3 music layers crossfade, radio 5 stations cycle, engine pitch tracks speed | ☐ |
| 17 | Speed lines >18 m/s, sakura petals in Sakura district, impact flash on ROAR (disabled under Reduce Motion) | ☐ |
| 18 | Reduce Motion / High Contrast / Left-hand toggle visibly change HUD + motion | ☐ |
| 19 | Auto quality drop fires under load; Battery Saver caps 30 FPS; hot-battery guard trips ≥42 °C | ☐ |
| 20 | **Test Runner: 25/25 EditMode green** | ☐ |
| 21 | **§7 NTR checks**: zero IAP/ads/real-money strings; no PII leaves device; age gate + parents gate reachable from Settings | ☐ |
| 22 | IL2CPP ARM64 release build runs on 2 low-end Android devices + 1 mid-range | ☐ |
| 23 | Kill app during active mission → relaunch → mission + timer state consistent | ☐ |
| 24 | 30-minute soak at 5★ battle: no crash, FPS ≥ 25 on mid device, memory flat | ☐ |

---

# RELEASE / STORE CHECKLIST (Section 19)

**Play Store**
1. Build Release (IL2CPP, ARM64, IL2CPP stripping High after profile) → `Build/App/Android/SheruBhai.apk` + `.aab` (switch to Gradle export for AAB).
2. Icons: app icon 512×512 + adaptive icons (use Dev Scene icon render as placeholder), feature graphic 1024×500, ≥4 phone screenshots.
3. Store listing: title ≤30 chars ("SHERU BHAI: City of Chaos"), short description ≤80, full description with content rating self-assessment → **Teen / PEGI 16** (cartoon violence, per §7 no gore).
4. Data safety form: "No data collected" (zero IAP, zero ads, no accounts, no analytics SDKs shipped).
5. Content rating questionnaire → violence = animated, no real gambling (casino is fake-chips).
6. Upload AAB → internal testing track → 2-device smoke (QA #22) → production.

**App Store (iOS)**
1. Xcode archive (requires Apple dev account + signing Team).
2. App Privacy: "Data Not Collected".
3. Age rating 16+ (Cartoon/Comic Violence, Infrequent/Mild Real-Gambling-like imagery — simulated only).
4. Review notes: mention gamepad-less touch controls, no IAP/ads, offline play.
5. TestFlight internal → App Store review.

**Post-release ops (sections 18–19):** monitor crash-free sessions target ≥ 99.5 %; weekly content drops = batch-register missions (`MissionData.Register`) + Addressable bundles; hot-fix via IAP? — none needed (no IAP); balance patches = config JSON over-the-air (GameConfig already JSON-friendly).

---

## Build order COMPLETE — all 14 steps delivered
1 Setup ✓ 2 Systems ✓ 3 Character ✓ 4 Map ✓ 5 Vehicles/World ✓ 6 HUD ✓ 7 Save ✓ 8 Missions ✓ 9 Biryani ✓ 10 Wanted ✓ 11 Empire ✓ 12 Procedural+Activities ✓ 13 Shader/Audio/Radio ✓ 14 Optimization+Tests+Release ✓
