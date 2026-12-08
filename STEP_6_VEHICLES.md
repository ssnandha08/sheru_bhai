# STEP 6 — VEHICLES
### SHERU BHAI: CITY OF CHAOS — Build Step 6 of 14

## (a) What this step does

- **150+ vehicle catalogue** (section 7) generated in code — all ORIGINAL names, zero real brands: 68 cars (hatch→hyper, service, art-cars, hover cars), 20 bikes, 15 boats (incl. submarine), 12 helicopters, 20 planes, 7 fun extras (tank, jetpack, hoverboard, rocket car, mech, magic carpet, drivable train).
- **CarController**: WheelColliders (runtime-built), speed-sensitive steering, rear-biased AWD, **drift mode** (handbrake cuts rear lateral stiffness), nitro, downforce, air-control flips with **stunt scoring** (`StuntScoreEvent`), crash damage + camera shake, **hover mode** for flying cars.
- **BikeController**: two-wheel physics, automatic lean, wheelie on full throttle, low centre of mass stability.
- **BoatController**: buoyancy spring at waterline, waves bob, rudder steering, submarine dive variant.
- **HeliController**: joystick Y = collective, joystick X = yaw, right-drag = pitch/roll tilt-to-fly.
- **PlaneController**: thrust + lift curve with **stall**, runway takeoff/landing with quality feedback ("SMOOTH LANDING!"/"HARD LANDING!"), auto-stabilize easy mode, Aim = auto-level, CAM = landing gear, altitude ceiling.
- **Enter/exit flow**: USE near vehicle → player parents to seat, camera retargets, driving cluster HUD appears (GAS/STOP/steer ◀▶ pedals added), USE again exits.
- **Garage** (section 7): ownership, favourites, paint, engine/nitro/tyre/suspension upgrades (+8 % speed/level), plates, neon underglow, **summon menu** (spawn owned vehicle 12 m ahead; 30 s cooldown only in Realistic Money mode).
- **VehicleFactory**: builds placeholder chassis + canopy + neon + correct controller per class — real models drop into `Chassis` later.

## (b) Files delivered (full paths)

```
Assets/_Game/Data/
├── VehicleData.cs       VehicleData SO (stats, flight, garage upgrades) + Get()
└── VehicleCatalog.cs    150+ code-defined original vehicles (section 7)
Assets/_Game/Vehicles/
├── VehicleBase.cs       Enter/exit, focus handoff, damage/repair, drive-input mapping
├── CarController.cs     WheelCollider arcade physics + drift/nitro/stunts/hover
├── BikeController.cs    Lean + wheelie bike physics
├── BoatController.cs    Buoyancy + rudder + dive
├── HeliController.cs    Collective/yaw/cyclic heli flight
├── PlaneController.cs   Lift/stall/takeoff/landing arcade flight
├── VehicleFactory.cs    Runtime vehicle construction per class
└── Garage.cs            Ownership, upgrades, paint, summon with cooldown
Assets/_Game/Player/PlayerController.cs   + Interact → TryEnterNearbyVehicle
Assets/_Game/UI/TouchButton.cs            + pedal/steer hold flags
Assets/_Game/UI/Hud/HudBuilder.cs         + GAS/STOP/◀/▶ driving cluster
Assets/_Game/Editor/DevSceneBuilder.cs    + Spawn Test Vehicles, Switch Avatar menus
Assets/_Game/Player/Sheru.Player.asmdef   + Sheru.Vehicles reference (no cycles)
```

## (c) Unity editor setup

1. Rerun **Sheru → Dev → Build Dev Scene** (adds nothing new automatically; vehicles are spawned in Play mode).
2. Optional layers: create `Vehicle` and `Environment` layers, assign in Project Settings → Tags and Layers; then set `VehicleFactory` root layer (currently Default — fine for dev).
3. Physics: default collision matrix is fine; no changes required.

## (d) How to test

1. Play → **Sheru → Dev → Spawn Test Vehicles** → 6 vehicles appear ahead of the player.
2. Walk to a car, **USE** → driver seat, HUD shows GAS/STOP/◀/▶ + NOS/BRK/HON/CAM.
3. GAS (or joystick up) accelerates; ◀▶ steer; BRK + steer = **drift**; NOS = nitro burst.
4. Jump off the ramp → flips in air → landing gives `STUNT +500` toast.
5. Crash hard → health bar of vehicle drops (status toast), wreck → "VEHICLE WRECKED" + auto-exit.
6. **USE** again → exit on foot, camera returns to player.
7. Bike: lean + wheelie at full throttle. Boat: sits at waterline, bobs, turns.
8. Heli: joystick up = climb, X = yaw, right-drag = pitch/roll. Plane: hold GAS to roll down runway, pull back (drag down on right) at ~90 kph → "WHEELS UP!"; land gently → "SMOOTH LANDING!".
9. Hover car (`car_62+`): drives on land, levels out and floats.
10. Debug: `Garage.Instance.Summon("heli_0", playerPos, forward)` → heli appears ahead; second call in Realistic Money mode shows cooldown toast.
11. **Sheru → Dev → Switch Avatar** cycles all 7 avatars with theme colours.

## (e) Known limitations and next improvements

- **Placeholder chassis** (box + canopy): art pass will supply 150+ models; logic binds to `Chassis` child by name.
- **Wheel visuals** on bikes don't spin yet (pose sync stubbed); cars sync correctly.
- **Tilt steering** works via `Input.acceleration` (enable in settings); on-screen **steering wheel** drag control is queued with the Settings UI (joystick-X already covers wheel-style play).
- **Damage is visual-only numbers** — smoke/dent VFX arrive in Step 13; no deformation mesh system planned for mobile.
- **Traffic AI, trains, and boats with waves** connect to the World system in Step 7 (this step's boats assume water at y = 0).
- Radio stations: hooks exist (`radioStationId`) — actual audio in Step 13.
- Garage **UI panel** comes with the phone menu (Step 8); `Garage` API is complete.

**Next: Step 7 — World (chunk streaming, day/night, weather, traffic, pedestrians, minimap and map).**
