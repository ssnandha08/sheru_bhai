# STEP 13 — TOON SHADER, EFFECTS, AUDIO AND RADIO
### SHERU BHAI: CITY OF CHAOS — Build Step 13 of 14

## (a) What this step does

- **`Sheru/ToonLit` URP shader** (section 12): two-pass — **cel surface** (half-lambert → quantised light bands with soft edges, shadow-aware via URP main light, hemisphere ambient, **rim light**, emission boost at night, **wet-road darkening**) + **inverted-hull outline** (view-space width, camera pull-in). SRP-batcher friendly (UnityPerMaterial CBUFFER), property-block ready (`_BaseColor`), falls back to Simple Lit.
- **Game → shader globals**: `DayNightCycle` sets `_SheruNight` (night rim/emission), `WeatherSystem` sets `_SheruWetness` (rain/storm wet roads) — sections 3+12 wired together.
- **Anime VFX** (`AnimeVFX`, section 12): **speed lines** (10 radial flickering white lines above 18 m/s, alpha by speed, disabled under *Reduce Motion*), **impact frame** (white flash on big abilities), **sakura petals** particle ambience inside Sakura Heights (14/s, camera-following box emitter).
- **AudioManager** (section 13): 4 buses (Music/Sfx/Voice/Vehicle) bound to Settings volumes, 12-source pool (no runtime growth — section 15), 2D/3D playback with linear rolloff, **procedural SFX synthesizer** (12 placeholder sounds: click, coin, whoosh, punch, explosion, **roar**, crash, siren, horn, level-up…) — **zero audio asset files**; every synth id maps 1:1 to a future recorded file.
- **MusicLayerSystem** (section 13): 3 **synthesized loop layers** — calm (4-chord pad), chase (arp + kick), combat (stabs + hats) — crossfading on Wanted stars, melee spikes (6 s), `MusicLayerEvent`, pause/mute on non-Playing states; master volume from Settings.
- **RadioSystem** (section 13): **5 fictional stations** (Radio Sheru / Bazaar Beats / Neon FM / Desi Drift / Lion Gold) with genre + 3 original track titles each, per-station **synthesized jingle loops** (different scales/tempos), cycle ON → 5 → OFF via phone **MUSIC** tile, `RadioStationChangedEvent`.
- **EngineSound** (section 13): every factory-built vehicle gets a pooled, pitch-shifted engine loop (0.55→1.9 pitch by speed), distance-gated (55 m), vehicle-bus volume.
- **Combat SFX hooks**: melee swings ("punch"/"whoosh"), gunshots, rocket "explosion" — all routed through AudioManager.

**Asset policy note:** all audio here is *generated at runtime by code* (synth placeholders, clearly labelled) — no audio files were created or sourced. When you want real music/SFX, say the word and I'll either wire files you provide or generate options for your approval.

## (b) Files delivered (full paths)

```
Assets/_Game/Shaders/
└── SheruToonLit.shader        Cel + outline URP shader (2 passes)
Assets/_Game/Audio/
├── AudioManager.cs            Buses, pooling, SFX synth, engine loop builder
├── MusicLayerSystem.cs        3-layer dynamic soundtrack (synth loops)
└── RadioSystem.cs             5 stations + jingles (+ EngineSound component)
Assets/_Game/UI/AnimeVFX.cs    Speed lines, impact flash, sakura petals
Assets/_Game/World/WeatherSystem.cs    + _SheruWetness global
Assets/_Game/World/DayNightCycle.cs    + _SheruNight global
Assets/_Game/Combat/…          + Audio ref, swing/shot/explosion SFX hooks
Assets/_Game/Vehicles/…        + Audio ref, VehicleFactory adds EngineSound
Assets/_Game/UI/PhoneMenu.cs   MUSIC tile → RadioSystem.Cycle()
```

## (c) Unity editor setup

1. Assign **Sheru/ToonLit** to materials you create (procedural world materials still use URP/Lit for speed; swap to Toon for characters/hero props: create Material → shader Sheru/ToonLit).
2. Optional: import real audio later into `Assets/_Game/AudioAssets/Clips/` and replace `Synthesize()` calls with `AudioClip` references in `SfxTable`.
3. TMP UGUI + URP Particles shaders must be imported (TMP essentials from Step 3; URP Particles is included with URP).

## (d) How to test

1. Create a material with **Sheru/ToonLit**, put it on a capsule → visible cel bands + black outline.
2. `DayNightCycle.Instance.SetHour(22)` → `_SheruNight` → rim/emission boost visible on toon materials; `WeatherSystem.Instance.Force(Rain)` → surfaces darken (wetness global).
3. Drive >18 m/s → speed lines flicker around screen edges; ROAR → white impact flash.
4. Fast travel to Sakura district → pink petals drift around camera.
5. Any SFX: punch an enemy → "punch" synth blip; explode rocket → "explosion"; level up → chime. Change Sfx volume slider → loudness follows instantly.
6. Music: calm loop plays in gameplay; gain 2★ → chase layer fades in; fight → combat layer spikes then fades.
7. Phone → MUSIC → "📻 Radio Sheru…" toast + jingle; tap again → 5 stations → OFF.
8. Enter any vehicle → engine pitch rises with speed, quieter >55 m away.

## (e) Known limitations and next improvements

- **Procedural audio is placeholder-grade** — functional but lo-fi; replacing with licensed/original tracks + recorded SFX is the obvious upgrade (I'll ask before generating/sourcing any).
- Toon shader has **no cast shadows yet** (shadow receive only via main-light attenuation) — cast-shadow pass queued with the character art pass; blob shadows as mobile alternative.
- Speed lines are UI Images — a fullscreen distortion/line shader would look richer (post-process impact frames need a renderer feature; listed for the polish pass).
- Engine sound has no gear-shift modelling; radio has no track-progress UI (metadata toast only).
- No audio ducking during dialogue/cutscenes yet (Voice bus exists).
- Music mood doesn't yet read mission type — `MusicLayerEvent` API exists for missions to push "chase music now".

**Final step: Step 14 — Optimization pass, graphics presets, Battery Saver, build & release checklist.**
