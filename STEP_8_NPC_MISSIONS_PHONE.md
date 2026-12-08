# STEP 8 — NPC, DIALOGUE, MISSIONS, MISSION HUD, PHONE
### SHERU BHAI: CITY OF CHAOS — Build Step 8 of 14

## (a) What this step does

- **25 named NPC givers** (section 6): Don Kapoor, Mama Rani, Hacker Pinky, Chief Rao, Captain Sky, Gudda, Babu, Sensei Ryu, Madam Mirchi, Dr. Khopdi + 15 more (Chachi Munni, Tai Kamala, Prof. Chanda, Bhaiya Lal, Zoya, Inspector Kadam, Kabir, Mali Master, Rukiya, Havaldar Singh, Chef Baburao, Pilot Amrita, Vikram the underboss, Toto, Hadhad, Queen Beauty) — each with role, portrait colour, Hinglish greeting, tagline.
- **World NPCs**: capsule visuals, **floating "!" colour-coded** (yellow story / blue side / green repeatable / red boss), "?" while a mission is active, name plates, proximity **USE → talk**, gentle idle bob.
- **Phone calls** (section 6): 55 % chance an NPC phones when a new mission unlocks → incoming-call panel with **ANSWER / IGNORE** → dialogue.
- **Dialogue system**: portrait + name + **typewriter** text (tap to skip), **EN ⇄ हिं (Hinglish)** toggle, choices **Accept / Decline / Tell me more**, cutscene state while talking (HUD hides).
- **MissionManager**: full state machine Locked → Available → Active → Completed/Failed (section 16), objective advance with runtime remaining-counts (never mutates assets), **timers** (pause-safe), **checkpoints + Retry**, fail conditions, pin-to-HUD, prerequisite & relationship gating, repeatable missions, chain `nextMissionId`, rewards via primitive `MissionRewardGrantedEvent` (every system reacts without cross-references: Garage unlocks vehicles, World unlocks fast travel, Player grants XP/skills), relationship points → Stranger/Friend/Partner/Family.
- **Mission HUD**: objective text + live countdown + distance, waypoint arrow (rotates with camera, metres/km), `WaypointSetEvent` routing — HUD already binds these events.
- **Phone menu** (section 14): ☎ button (or P) → 13 tiles — **Map** (opens full map), **Mission Log** (colour-grouped, tap to pin/reopen dialogue), **Contacts** (relationship levels), **Garage/Vehicles** (owned list, tap = summon), **Outfits** (presets), **Shop** (buy any vehicle — free ∞), **Settings** (Battery Saver, FPS, Realistic Money, Peaceful/Chaos, Child-Safe, Reduce Motion, Haptics, Subtitles, Graphics preset cycle), plus Gang/Empire/Photos/Music/Awards tiles (live in Steps 11/13/18).
- **Save integration**: `ISaveContributor` slices (section 15) — mission states, active/pinned, relationships; SaveService now writes/reads all registered contributors.

## (b) Files delivered (full paths)

```
Assets/_Game/Data/
├── NPCData.cs          25 givers + registry (roles, colours, Hinglish lines)
└── MissionData.cs      Full section-16 field set + 2 code-default missions
Assets/_Game/Core/
├── SaveRegistry.cs     ISaveContributor slices (write/read all on save/load)
├── SaveService.cs      + SaveRegistry.WriteAll/ReadAll hooks
└── GameEvents.cs       + MissionStarted/Completed/Failed/RewardGranted,
                         DialogueRequest, RelationshipChanged, PhoneCall(→exists)
Assets/_Game/Missions/
├── MissionManager.cs   State machine, objectives, timers, checkpoints, save slice
├── RelationshipService.cs  4-tier relationships + persistence export
├── DialogueSystem.cs   Typewriter UI, choices, EN/Hinglish, runtime-built
└── NPCGiver.cs         World NPC, "!" markers, proximity talk, phone calls
Assets/_Game/UI/
├── PhoneMenu.cs        13-tile phone + call panel + live sub-panels
├── WaypointArrow.cs    HUD arrow + distance auto-attach
└── Hud/​HudBuilder.cs   + ☎ phone button
Assets/_Game/Editor/DevSceneBuilder.cs  + Spawn Mission Givers menu
```

## (c) Unity editor setup

1. Nothing to wire — all systems auto-create.
2. Test content: **Sheru → Dev → Spawn Mission Givers** (ring of 10 givers around spawn).
3. Optional: author missions as assets later via *Create → Sheru → Mission* (or JSON in Step 9) — code defaults always register first.

## (d) How to test

1. Play → spawn givers → yellow "!" over Mama Rani, "?" markers on active NPCs.
2. Walk to her, **USE** → dialogue: typewriter, tap to skip, **EN/हिं** toggle shows Hinglish brief, **Accept** → HUD shows objective + countdown 4:00 + gold waypoint arrow with metres.
3. **Decline** → she stays available. **Tell me more** → hint + rewards.
4. Timer ticks; pause (map/phone) freezes it; expiry → "MISSION FAILED: Time up!" → Mission Log → tap to Retry (restores checkpoint).
5. Phone: wait for a new mission to unlock → "☎ INCOMING CALL" → ANSWER jumps into dialogue; IGNORE dismisses.
6. Phone ☎ tile → Mission Log grouping (Active green / Available blue / Failed red / Completed), tap Active = pin, tap Available = reopens dialogue.
7. Contacts shows live relationship points; complete a mission → toast "Mama Rani: Friend!" at threshold.
8. Settings toggles persist (PlayerPrefs) — Battery Saver caps 30 FPS instantly.
9. Shop: buy any of 150+ vehicles (free), Garage lists them, tap = summoned ahead of you.
10. Save/load: autosave includes mission states (check `slot9.json` after 2 min, SHERU_DEV).

## (e) Known limitations and next improvements

- **No authored cutscenes yet** — `cutsceneBefore/After` ids are data-only; Timeline integration in the art pass (section 12).
- **Voice lines**: text-only (placeholder TTS allowed by spec — will ask before generating any audio, per your asset policy).
- **Escort/detective objective types** are data-ready but need Step 9/12 mission content exercising them.
- **Phone tiles** Gang/Empire/Photos/Music/Awards show "coming online soon" — wired in Steps 11/13/18 as planned.
- **Relationship rewards** (discounts/special vehicles) data hooks exist (`unlockableMissionIds`); grant logic completes with Step 11/18.
- Mission **route line on roads** (section 6) needs a path renderer — queued with the toon-shader pass (Step 13).

**Next: Step 9 — First playable mission: "Mama Rani's Biryani Run" (full data, dialogue, cutscene script, objectives, rewards, test steps).**
