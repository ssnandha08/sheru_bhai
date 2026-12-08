# STEP 12 — PROCEDURAL MISSION GENERATOR AND ACTIVITIES
### SHERU BHAI: CITY OF CHAOS — Build Step 12 of 14

## (a) What this step does

- **ProceduralMissionGenerator** (section 17): template pick (**no back-to-back repeats**) → giver from a 12-NPC pool → destination picked from **tagged world points** (fast-travel hubs + territories) inside the **400–900 m mobile band** (target ~650 m) → vehicle by template (plane/heli/boat/race car/rickshaw…) → **difficulty from player level** (1–5★) → **timer = clamp(dist/700, 3–8 min)** (section 17: 3–8 minute jobs) → **comedic twist** from a 10-line pool ("The package is a live goat." etc.) → rewards scaled by difficulty → registers + marks `Available` immediately. 9 templates: Delivery, Chase, Race, Escort, Collect, Takedown, Flight, BoatRun, ComedyCook.
- **MissionProgressDriver**: generic proximity advance for location-based objectives (GoTo/ReachWaypoint/Deliver/Collect/TalkTo/Photograph — 4.5 m, photo 18 m), kill-driven Eliminate, ability-driven UseAbility — so every generated mission is **playable with zero per-mission code**. Directors (like Biryani's) layer on top without conflict.
- **ActivitiesHub** (sections 11, 18):
  - **Bounty board**: `RefreshBountyBoard(3)` → 3 fresh procedural jobs.
  - **Daily challenge + streak calendar**: rotates 3 goal types (missions / stunt points / deliveries), 15 Lion Coins reward, UTC-day rollover, streak persisted (gap > 1 day resets).
  - **Casino slots**: fake-chips 3-reel minigame (🍒🍋7️⃣🦁💰🌶️) — jackpots pay fake coins only (**section 19: no real gambling**).
  - **Street race activity**: 3-checkpoint sprint with waypoint routing, 90 s limit, **best-time ghost record** (stored for the circuit-race ghost system).
- MissionManager fix: empty `targetId` reports now accepted (generic driver compat).

## (b) Files delivered (full paths)

```
Assets/_Game/Missions/
├── ProceduralMissionGenerator.cs   9 templates, twists, distance/time rules, batch API
├── MissionProgressDriver.cs        Generic objective advance (proximity/kills/abilities)
├── ActivitiesHub.cs                Bounty board, daily+streak, slots, street race
└── Sheru.Missions.asmdef           + Sheru.Empire (tagged-point sources; acyclic)
Assets/_Game/Missions/MissionManager.cs  + targetId filter relaxation
```

## (c) Unity editor setup

1. None — `ActivitiesHub` and `MissionProgressDriver` auto-create.
2. Console (SHERU_DEV) logs every generated mission id/template/★/minutes/twist.

## (d) How to test

1. Play → `ProceduralMissionGenerator.Generate()` (debug console) → console: `Generated mission 'proc_race_1' (Race, 2★, 5.3 min, twist: …)`.
2. Phone → Missions Log → new job listed as Available → tap → dialogue → Accept → waypoint ~650 m away, timer 3–8 min → drive/fly there → auto-advance on arrival → rewards toast. Generate a second immediately → **different template** (no-repeat rule).
3. `ActivitiesHub.Instance.RefreshBountyBoard()` → 3 jobs appear; repeat → different set.
4. Daily: first launch of the day → "Daily (streak 1): Complete missions 0/3" → finish 3 missions → "+15 Lion Coins 🎉".
5. `ActivitiesHub.Instance.SpinSlots()` → row toast; force triple via debugger → "JACKPOT! +50 fake coins".
6. `ActivitiesHub.Instance.StartStreetRace()` → waypoint chain 3 checkpoints → finish toast with time; run again → beat best → "NEW BEST!".
7. Kill enemies during a Takedown-generated mission → Eliminate objective counts via driver.
8. Reload next day (change system clock) → streak logic: consecutive day = +1, gap = reset to 1.

## (e) Known limitations and next improvements

- **Escort/Survive/Investigation** templates produce data-ready missions but their non-proximity progress hooks (escort follows, witness timers) are the next director patterns — one small director each.
- **Ghost racing**: best time is stored; rendering a ghost vehicle replay needs recorded path splines (planned with the circuit race feature).
- **Destination quality**: uses fast-travel/territory points — handcrafted POIs (stunts, landmarks) join the candidate pool in the content pass.
- **Procedural dialogue slots**: generated missions reuse the Hinglish template line ("Twist: …") rather than per-slot line banks — full slot grammar when localization tables land (Step 14/18).
- Daily challenge persistence stores id/streak but progress resets on quit (mid-day resume next on save slice — queued with the retention pass).

**Next: Step 13 — Anime toon shader, outline, effects, audio manager and radio.** ⚠️ Audio assets will be **asked about** before creation per your asset policy (runtime placeholder SFX synthesis will be used instead unless you say otherwise).
