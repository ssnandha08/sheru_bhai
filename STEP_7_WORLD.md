# STEP 7 — WORLD
### SHERU BHAI: CITY OF CHAOS — Build Step 7 of 14

## (a) What this step does

- **Chunk streaming** (sections 2, 3): 250 m × 250 m cells load/unload around the player in a radius (diamond cull), never the whole 5 km × 5 km city; unload keeps RAM under the 1.5 GB ceiling. Chunk API is Addressables-ready: `ProceduralChunkBuilder` today, authored Addressables chunks later with no call-site changes.
- **Procedural + handcrafted pipeline** (section 3): per-chunk ground themed by district, **global 50 m road grid** with lane stripes, filler buildings sized by district (skyscrapers in Neon Strip, low lanes in Old Bazaar, sparse in Jungle/Desert), neon billboards (night-lit), street lamps, district dressing (trees/containers/cacti/stalls). Landmarks layer on by id later (Steps 9/12) — reserved cells are skipped.
- **Districts** (section 3): 8 districts mapped from world position (Neon centre + 7 sectors), with display names and palettes.
- **Day/night** (section 3): 24 min = 24 h (GameConfig-adjustable), sun arc + colour ramp, ambient, golden hour, hourly `TimeOfDayChangedEvent`, billboards at night, **nearest-10 street lamps lit** (mobile perf cap).
- **Weather** (section 3): clear/rain/fog/storm/sandstorm with district bias, gradual transitions, procedural precipitation following the camera, exponential fog, random lightning, `WeatherChangedEvent`.
- **Traffic** (section 3): pooled cars on the 50 m grid with right-hand lanes, intersection signal holds, spawn/despawn around player, DeviceTier counts (8/14/20/28).
- **Pedestrians** (section 3): pooled walkers with walk/idle/talk routines, panic-flee from combat and abilities, tier counts (6/12/18/24).
- **Minimap** (section 3): 128–192² ortho RT in the HUD circle, rotates with player, arrow marker, 10 Hz on Low tier.
- **Full map** (section 3): pause-game map screen, drag-pan, zoom buttons, tap-to-place custom waypoint (`WaypointSetEvent`), **fast-travel discovery** (33 discoverable points: 8 district hubs + taxi-stand grid), `FastTravel()` teleport, discovery saved for Step 7/8 save provider.

## (b) Files delivered (full paths)

```
Assets/_Game/Data/
└── DistrictData.cs          DistrictId × 8, world→district mapping, palettes
Assets/_Game/World/
├── ChunkStreamer.cs         250 m grid, load radius, events + ListPool
├── ProceduralChunkBuilder.cs Ground/roads/buildings/lamps/dressing per chunk
├── DayNightCycle.cs         24-min day, sun/ambient, NightLightRegistry (lights+billboards)
├── WeatherSystem.cs         5 weather kinds, transitions, precipitation, lightning
├── TrafficSystem.cs         Pooled grid traffic with signals (+ TrafficCar)
├── PedestrianSystem.cs      Pooled peds, routines, panic (+ Pedestrian)
├── MinimapRenderer.cs       RT camera → HUD RawImage + arrow
└── MapController.cs         Map UI, pan/zoom, waypoints, fast travel (+ MapFeedDrag)
Assets/_Game/Core/GameEvents.cs  + WaypointSetEvent, FastTravelDiscovered/UsedEvent
```

All systems auto-create via `RuntimeInitializeOnLoadMethod` and gate on `GameState.Playing`.

## (c) Unity editor setup

1. Nothing required — press Play in the Dev Scene: chunks stream in, sun moves, traffic/peds spawn, minimap feeds.
2. Optional tuning: `GameConfig` asset → `secondsPerGameDay`, `chunkSizeMeters`, `chunkLoadRadius`.
3. For authored chunks later: create Addressables group `WorldChunks`, place chunk prefabs under `Assets/_Game/Scenes/World/`, swap builder implementation (interface already isolated).

## (d) How to test

1. Play → ground/roads/buildings appear around you; walk 250 m → `ChunkLoadStateChangedEvent` (SHERU_DEV console) for new cells, far cells unload (`LoadedCount` stable ≈ 13–21).
2. Wait/advance `DayNightCycle.Instance.SetHour(21)` → night: billboards on, lamps lit (nearest 10), stars implied by dark ambient.
3. `WeatherSystem.Instance.Force(Rain)` → fog thickens, precipitation follows camera; `Force(Sandstorm)` → orange fog.
4. Traffic: cars drive the 50 m grid, pause at intersections; count matches device tier.
5. Peds walk nearby; fire a ROAR/rocket → peds panic-run.
6. Minimap top-left: world feed + gold arrow rotating with the player.
7. Open map (`MapController.Instance.Open()`) → drag to pan, +/- zoom, tap → "WAYPOINT SET"; walk to a taxi stand → "DISCOVERED"; `FastTravel("ft_neon")` → teleport.

## (e) Known limitations and next improvements

- **Procedural filler only** — handcrafted landmarks (airport, fortress, temple, harbor cranes) are authored in Steps 9/12; district centre points are placeholders for them.
- **Traffic has no pathfinding graph** — grid lanes only; U-turns/avoids not implemented. Burst/Jobs pathing upgrade queued (section 15) once real road graphs exist.
- **Wet roads**: weather broadcasts but material response needs the Step 13 shader (toon shader includes wetness term).
- **Minimap has no fog-of-war or icon layer** (mission/NPC icons come in Step 8 via `ObjectiveUpdatedEvent`).
- **Save integration**: fast-travel discoveries are in-memory until `ISaveSystemProvider` is implemented (next milestone in Step 8/9).
- Addressables chunk swap + runtime NavMesh baking per chunk (AI Navigation package) planned with authored content.

**Next: Step 8 — NPC and dialogue system, mission manager, mission HUD, phone menu.**
