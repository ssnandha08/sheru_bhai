# STEP 10 — WANTED SYSTEM AND POLICE AI
### SHERU BHAI: CITY OF CHAOS — Build Step 10 of 14

## (a) What this step does

- **5-star Wanted** (section 9): heat meter (0–100, star = ceil(heat/20)); crimes add heat (kill +35, **police takedown +50**), decays after a 6 s grace (4.5/s; 14/s while hiding); vehicle changes shave −8 (section 9 "change car"); stars publish `WantedLevelChangedEvent` → HUD stars.
- **Escalating response table**: 1★ = 2 constables → 2★ = +cruiser → 3★ = +SWAT + **roadblock** (2 cruisers across the road ahead, "⚠ ROADBLOCK AHEAD!") → 4★ = +helicopter with spotlight → 5★ = **anime special agents** (fast) + second heli. Units spawn on a 45–70 m ring (ground-snapped), reconcile every 2.5 s, despawn at heat 0.
- **Police units**: blue-tinted officers (knockout = poof, no gore), **non-lethal arrest**: close for 1.6 s → **"BUSTED!"** → teleported to nearest district hub, heat cleared, comic toast — never a harsh game-over. Cruisers chase kinematically with alternating red/blue sirens and ram player vehicles; helicopters orbit with spotlight + "SURRENDER, SHERU!" popups.
- **Escape tools** (section 9): **bribe** (free under unlimited money, fun "spent" counter bump, 30 s cooldown), **hideout** instant clear, changing cars, outrunning on foot/vehicle.
- **Settings hooks**: **Peaceful Mode** = police never spawn, heat pinned to 0; **Chaos Mode** = +50 % heat gain. Both already live in the phone Settings panel.
- **Save slice**: `wantedLevel` persists (restores stars on load).

## (b) Files delivered (full paths)

```
Assets/_Game/Wanted/
├── WantedSystem.cs     Heat/stars, response table, arrest, bribe, hideout, save slice
├── PoliceUnit.cs       Foot-cop arrest behaviour (+ PoliceCarAI chase, + PoliceHeliAI orbit)
Assets/_Game/Data/EnemyData.cs   + police_officer, swat, special_agent archetypes
```

Architecturally: police reuse `EnemyFactory`/`EnemyAI` (Combat) and `VehicleFactory` (Vehicles) — Wanted asmdef already references both; outcomes flow through Core events only.

## (c) Unity editor setup

1. None — `WantedSystem` auto-creates.
2. Optional: bake NavMesh for smarter foot pursuit (fallback steering works without it).

## (d) How to test

1. Play → spawn enemies → kill one → +35 heat → **1★** appears on HUD → 2 constables run at you.
2. Keep fighting → 2★ cruiser arrives with sirens; 3★ roadblock spawns ahead with warning toast; 4★ heli spotlight sweeps; 5★ special agents sprint + "SURRENDER!" popups.
3. On foot, let a constable stay within 2.2 m for ~1.6 s → **BUSTED!** → teleported to a hub, stars cleared.
4. Enter a vehicle → no arrest; cruiser rams (vehicle % drops); drive away for 6 s → decay starts; change vehicles → −8 heat instantly.
5. Phone → Settings → **Peaceful Mode ON** → next crime adds no heat; existing cops despawn within 2.5 s.
6. **Chaos Mode ON** → heat jumps 1.5×.
7. `WantedSystem.Instance.Bribe()` (debug) → −40 heat, cooldown toast on second call within 30 s.
8. Reload autosave → stars restored from `wantedLevel`.

## (e) Known limitations and next improvements

- **Police drivers don't use NavMesh** — kinematic steering can clip complex geometry; upgrade to NavMeshAgent + road graph with the traffic pathing pass.
- **Undercover/law-side missions** (Chief Rao) don't yet suppress wanted — hook exists via Peaceful Mode.
- **Change-clothes escape** needs the wardrobe UI (phone Outfits panel) — mechanic placeholder is the vehicle-change bonus.
- **Siren audio** requested in Step 13 (audio pass — will ask before creating any sound).
- Helicopter rope-drop SWAT not implemented (spawn ring only).
- Bribes scale with stars in Realistic Money mode later (currently fixed −40).

**Next: Step 11 — Empire, gangs, properties, pet lion.**
