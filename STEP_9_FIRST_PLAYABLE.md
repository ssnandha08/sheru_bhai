# STEP 9 — FIRST PLAYABLE: "MAMA RANI'S BIRYANI RUN"
### SHERU BHAI: CITY OF CHAOS — Build Step 9 of 14 (mission per section 21)

## (a) What this step does

Delivers the complete first playable mission end-to-end:

- **BiryaniMissionDirector**: builds the mission set on start — summoned rickshaw, **3 customers** (2+2+1 = **5 boxes**) with bouncing 📦 markers and names, **8 destructible market stalls** ("SMASH!" when rammed), and a **rival-gang ambush** (2 grunts + 1 brawler) near Customer 2. Drives `Deliver`/`EnterVehicle` progress, reacts to death (`player_down` fail), and poofs the whole set away on end.
- **4:00 timer** (pause-safe), **checkpoints** after every objective, **Retry** restores position + objective.
- **Twist** (section 21): last customer reveals himself as **Chief Rao** → toast + chains `rao_disguise_contact`.
- **Rewards wired through the live pipeline**: +30 Lion Coins, **Golden Rickshaw** unlock toast, Old Bazaar fast travel discovered, 150 XP + skill point, **+1 relationship** (30 pts = one full level → "Mama Rani: Friend!"), next mission unlocks.
- **Full JSON content** (`Content/mama_rani_biryani_run.json`): section-16 field set + **EN & Hinglish dialogue scripts**, **cutscene panel scripts** (2 cutscenes), and the 14-point test checklist. Importable via **Sheru → Import Mission JSON…** which produces a `MissionData` .asset.
- **Supporting systems completed this step**: `RewardReceiver` (garage unlocks + garage save slice), `PlayerProgression` (XP/levels/skill points/Lion Coins + player save slice incl. position & avatar), fast-travel reward hook in MapController.

## (b) Files delivered (full paths)

```
Assets/_Game/Missions/
├── BiryaniMissionDirector.cs   Mission set builder + objective driver (+ DestructibleProp)
├── MissionManager.cs           + ObjectiveAdvancedEvent publishing
└── Sheru.Missions.asmdef       + Sheru.Combat, Sheru.Vehicles refs (acyclic)
Assets/_Game/Vehicles/
└── RewardReceiver.cs           Vehicle unlocks + "garage" save slice
Assets/_Game/Player/
└── PlayerProgression.cs        XP→level 100, skill points, Lion Coins, "player" save slice
Assets/_Game/World/MapController.cs  + MissionRewardGrantedEvent → fast-travel unlock
Assets/_Game/Core/GameEvents.cs      + ObjectiveAdvancedEvent
Assets/_Game/Editor/MissionJsonImporter.cs  JSON → MissionData asset
Content/mama_rani_biryani_run.json   Full mission + dialogue (EN/हिं) + cutscenes + checklist
Assets/_Game/Data/MissionData.cs     Biryani objectives/rewards aligned to section 21
```

## (c) Unity editor setup

1. **Sheru → Dev → Build Dev Scene** → Play → **Sheru → Dev → Spawn Mission Givers**.
2. Optional JSON path: **Sheru → Import Mission JSON…** → select `Content/mama_rani_biryani_run.json` → creates `Assets/_Game/Data/Missions/mama_biryani_run.asset` (code default already works without this).
3. No prefabs/audio needed (sfx ids in cutscene script are hooks for Step 13).

## (d) How test (copy of the JSON test checklist)

1. Green/available "!" over Mama Rani → **USE** → EN dialogue; **EN/हिं** toggle shows Hinglish.
2. **Accept** → HUD: objective + arrow + **4:00** countdown starts.
3. Rickshaw appears ~12 m ahead → enter → objective advances.
4. Customer 1 in range ~2 s → 2 box reports → advances (1/3).
5. Ambush triggers near Customer 2: gang attacks; stalls smash when rammed.
6. Customer 2 → (2/3); Customer 3 → last box → **"Surprise! It's me — Chief Rao!"** → MISSION COMPLETE.
7. Reward toasts fire in order: coins, golden rickshaw, fast travel, XP/level, relationship "Friend!".
8. `rao_disguise_contact` now available (blue marker over Chief Rao).
9. Failure paths: let timer expire → Retry works; die to gang → `player_down` fail.
10. Autosave after 2 min → reload → same active objective restored.

## (e) Known limitations and next improvements

- **Cutscenes are data scripts only** — panel playback needs Timeline + comic transitions (art pass, section 12); `cutsceneBefore/After` ids already bound.
- **Voice**: text + typewriter only; placeholder TTS will be **requested from you** before any audio is generated (asset policy).
- **Box visuals**: markers only — actual carry model/rack for the rickshaw comes with vehicle art; roof-crate placeholder is one mesh away.
- Customer dialogue (in-mission chatter) uses toasts; full barks later with audio.
- Route line on minimap for the delivery path → Step 13 renderer.
- The director is the **template**: other missions get similar lightweight directors or pure objective-location missions via JSON.

**Next: Step 10 — Wanted system and police AI.**
