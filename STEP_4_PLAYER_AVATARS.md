# STEP 4 — PLAYER AND AVATARS
### SHERU BHAI: CITY OF CHAOS — Build Step 4 of 14

## (a) What this step does

- **Movement** (section 8 parkour): walk/run/sprint, jump, double-jump (Chhota Sheru), slide (flick stick down while sprinting), wall-run (wall-run avatars), automatic vault/climb over ≤1.1 m obstacles, gravity, knockback hook.
- **Camera**: third-person orbit (touch look-pad / right stick), 3 modes (Chase/Far/Shoulder), wall collision pull-in, punch-zoom (section 12 finishers/crashes), screen shake, follows `FocusTarget` so it works on vehicles and cutscenes with zero coupling.
- **Input merge**: `PlayerInputHandler` ORs touch HUD state with code-defined Input Actions (keyboard/mouse + Bluetooth gamepad, section 2).
- **Avatars** (section 4): all 7 playable avatars — Sheru Bhai, Chhota Sheru, Tiger Didi, Professor Bhai, Bulldozer, Shadow Billi, Captain Wings — as code-defined `AvatarData` (speeds, double-jump/wall-run flags, primary ability, theme colours), switchable at runtime with procedural visuals + `AvatarChangedEvent`.
- **Abilities** (section 8): energy bar charged by melee combos, cooldowns reduced by skill tree, 9 default abilities (Sheru Roar, Lion Dash, Claw Storm, Golden Aura, Hack Pulse, Ground Slam, Shadow Cloak, Wing Glide, Summon Gang) publishing `AreaAbilityEvent` for Combat to consume.
- **Skill tree**: 100 nodes (5 branches × 20, tiers with prerequisites), live stat bonuses, save export/import.
- **Avatar creator**: body scale, 50 hair styles, hair/eye/outfit colours, auras (procedural particles), unlimited free presets (section 5) in PlayerPrefs.

## (b) Files delivered (full paths)

```
Assets/_Game/Data/
├── AvatarData.cs            AvatarData SO + AvatarRegistry (7 avatars, code-defined)
├── AbilityData.cs           AbilityData SO + 9 default abilities
└── SkillTreeData.cs         100-node tree generator + StatModifier
Assets/_Game/Player/
├── Input/SheruInputActions.cs    Code-built InputActionMap (keyboard + gamepad)
├── Input/PlayerInputHandler.cs   Touch + gamepad merge → PlayerInputFrame
├── PlayerController.cs           Locomotion + parkour (CharacterController)
├── PlayerCamera.cs               Orbit/collision/zoom/shake camera
├── AvatarSwitcher.cs             Runtime switching + procedural visual theme
├── AbilitySystem.cs              Energy/cooldowns → AreaAbilityEvent
├── SkillTreeService.cs           Unlock logic + stat bonuses + save IO
└── AvatarCreator.cs              Customization + unlimited presets + auras
Assets/_Game/Core/
├── FocusTarget.cs           Camera follow target (set by player/vehicles)
└── GameEvents.cs            + MeleeHitEvent, AreaAbilityEvent, EnergyChangedEvent,
                              VehicleStateChangedEvent, StuntScoreEvent
Assets/_Game/Editor/
└── DevSceneBuilder.cs       Menu: Sheru → Dev → Build Dev Scene
```

## (c) Unity editor setup

1. **Menu → Sheru → Dev → Build Dev Scene** — creates ground, vault boxes, ramp, sun, GameBootstrap, Player (CharacterController + AvatarSwitcher + PlayerController + AbilitySystem), Main Camera + PlayerCamera.
2. Tag `Player` must exist (Unity default — present).
3. Optional: press Play directly in an empty scene — HUD and input auto-spawn, but you need the player rig from step 1 to move.

## (d) How to test

1. Build Dev Scene → **Play** → HUD shows, state = Playing (auto-start flag).
2. **WASD/left stick** moves camera-relative; **Space/gamepad South** jumps; double-jump as Chhota Sheru (`SwitchTo("chhota")` in code or debugger).
3. **Sprint full-stick down** → slide (capsule shrinks, speed boost).
4. Run at a 1 m box + Jump → vault arc over it.
5. As Chhota Sheru, jump at a wall while airborne → wall-run.
6. **ROAR button / R / gamepad RT** with ≥40 energy → `AreaAbilityEvent` (watch console), cooldown starts, camera punch.
7. Attack something (Step 5 adds targets) → combo adds energy.
8. `AvatarSwitcher.SwitchTo("tiger_didi")` → colours change + `AvatarChangedEvent`.
9. Camera: right-stick/mouse orbit, CAM/C button cycles Chase → Far → Shoulder.

## (e) Known limitations and next improvements

- **Placeholder visuals**: procedural capsule/mane/coat — real anime models drop into `AvatarVisual` child without logic changes.
- **Slide gesture** (stick-down while sprinting) may need a dedicated button — evaluate on device, will add to layout editor if thumbs can't reach.
- **Vault** is a scripted arc (not physics-driven); fine for 1 m obstacles, won't handle weird geometry — upgrade to AnimationCurve-driven parkour later.
- **Gun aiming/reticle** not here — comes with weapons in Step 5.
- **Level-up → skill points** hook exists (`GrantPoints`) but XP source arrives with Step 18 progression.
- Avatar creator UI panel (sliders on screen) arrives with the phone menu in Step 8; `AvatarCreator.Apply` is ready.

**Next: Step 5 — Combat and AI (melee, weapons, enemy AI, health, hit effects).**
