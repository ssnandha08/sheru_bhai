# STEP 5 — COMBAT AND AI
### SHERU BHAI: CITY OF CHAOS — Build Step 5 of 14

## (a) What this step does

- **Health**: central damage/heal/stun for player + enemies, anime outcomes only — enemies **poof** (shrink+spin despawn), never gore (sections 1/19). Child-Safe Mode forces cheerful outcomes. Static registry for O(n) target lookups (no `FindObjectsOfType` in hot paths — section 15).
- **Melee combos** (section 8): 3-hit light chain → heavy → launcher (air-juggle) → finisher ("K.O.!"), auto-facing aim assist for touch, dodge (Jump+Aim dash), hit-stop (`Time.timeScale` 45–70 ms, respect *reduce motion*), comic popups ("POW!", "BAM!").
- **Weapons** (section 8): 11 code-defined cartoon weapons (fists, bat, tawa, claws, popper, chatter, blaster, long staren, rocket, chili bomb…), magazine + auto-reload, hitscan with spread, **aim assist cone** that bends shots to the nearest enemy (touch tuning), pooled arcing projectiles with explosion falloff.
- **Enemy AI** (section 8): state machine (Idle/Patrol/Chase/Melee/Ranged/Cover/Stunned/Flee/Dead), NavMeshAgent with steering fallback for un-baked dev scenes, line-of-sight vision, lose-interest timer, group-agnostic cover logic, **multi-phase bosses** (thresholds × speed/damage bonuses + "PHASE 2!" popup), stun reactions to `AreaAbilityEvent`.
- **EnemyFactory**: runtime spawns archetype enemies as anime capsule placeholders with colour-coded bodies.
- **Comic FX**: world-space TMP popups ("POOF!", "BOOM!", "ZIP!") — zero assets, pooled behaviour via auto-destroy.

## (b) Files delivered (full paths)

```
Assets/_Game/Data/
├── WeaponData.cs       11 weapons + stats (section 8)
└── EnemyData.cs        7 archetypes incl. 2 multi-phase bosses
Assets/_Game/Combat/
├── Health.cs           Damage/death/poof + static registry + FindNearestEnemy
├── MeleeSystem.cs      Combos, dodge, launcher, finisher, cone targeting
├── WeaponSystem.cs     Fire/reload/hitscan/aim-assist/projectile dispatch
├── Projectile.cs       Pooled ballistic projectiles → Explode()
├── HitFx.cs            Hit-stop driver + comic popup spawner
├── EnemyAI.cs          Full state machine + phases + NavMesh
└── EnemyFactory.cs     Runtime spawn of archetype enemies
Assets/_Game/Core/
├── MergedInput.cs      InputFrame shared by Combat/Vehicles/Player (no cross-refs)
├── MonoPool.cs         Generic component pool (bullets, popups, projectiles)
└── GameEvents.cs       + EnemyDiedEvent, EnemyStunnedEvent, CameraShakeEvent
```

Architecture fix included: input flows `Touch/Gamepad → PlayerInputHandler → Core.MergedInput`,
camera shakes via `CameraShakeEvent` — so **Combat never references Player** (graph stays acyclic).

## (c) Unity editor setup

1. Add **Health**, **MeleeSystem**, **WeaponSystem** to the Player rig (DevSceneBuilder does this — rerun *Sheru → Dev → Build Dev Scene* or add `MeleeSystem` + `WeaponSystem` components manually).
2. For NavMesh enemies: *Window → AI → Navigation → Bake* a NavMesh on the ground (optional — steering fallback works without it).
3. No prefabs/assets needed.

## (d) How to test

1. Build Dev Scene → Play → menu **Sheru → Dev → Spawn Training Enemies** (3 grunts + 1 brawler).
2. Walk up, tap **HIT** → 3-hit combo with "POW!" popups;4th hit as heavy → finisher → "K.O.!" + poof.
3. Equip pistol via `GetComponent<WeaponSystem>().Equip("pistol")` (debug) → fire with HIT; crosshair-less aim assist should bend shots at enemies in front.
4. Rocket → explosion radial damage + "BOOM!" + camera shake.
5. Enemies chase you (NavMesh or fallback), melee hit → your health bar drops; kill → `EnemyDiedEvent` in console (SHERU_DEV).
6. `EnemyAI.OnAreaAbility` → ROAR near enemies → they stun ("stunned" state, stop moving).
7. Boss: spawn `panther_boss` → at 60 % / 30 % HP → "PHASE 2!" popup + speed up.
8. Child-Safe Mode ON → outcomes stay cheerful poofs; *Reduce Motion* disables hit-stop.

## (e) Known limitations and next improvements

- **Melee animation**: procedural timing only — real attack animations/slides come with the art pass (Animator hooks reserved).
- **Gun VFX**: muzzle flash/tracers are comic popups only until Step 13 VFX pass.
- **Enemy models**: placeholder capsules; `EnemyFactory` is the single swap point for real models.
- **Group tactics**: aggro is per-enemy; coordinated flanks/riot formations planned with territory wars (Step 11).
- **Vehicle-mounted enemies (Driver archetype)** run on foot for now — full chase-AI inside traffic arrives with Step 6/10.
- **Performance**: one pooled popup pool pending; currently popups self-destroy (acceptable for low rates).

**Next: Step 6 — Vehicles (car, bike, boat, helicopter, plane, garage, spawn menu).**
