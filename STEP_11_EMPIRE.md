# STEP 11 — EMPIRE, GANGS, PROPERTIES, PET LION
### SHERU BHAI: CITY OF CHAOS — Build Step 11 of 14

## (a) What this step does

- **12 territories** (section 10) across all 8 districts with golden **pillar markers + floating names** (owned = green ★). **Capture** = gang-war mini-mission: walk to unowned pillar, USE → survive **3 escalating rival waves** (grunts → brawler boss on wave 3, red-tinted rivals) → territory yours +25 Lion Coins. Perks: owned **hideout territories** (5 of them) auto-clear wanted heat when you stand in them for 2 s.
- **Fortress upgrades** (section 10): garage, hangar, turrets, training room, casino, aquarium — 6 tracks × 5 levels, tap-to-upgrade in the phone Empire panel, persisted.
- **Gang roster** (section 10): 4 starter members with skill/personality (Guddu the Muscle, Pinku the Hacker, Chotu the Wheelman, Kaju the Charmer); **tap-to-cycle jobs** Idle → Defence → Driver → Recruiter; Defence members materialise as **grey-coat followers** that trail the player; training raises skill level (lv cap 5) + loyalty; loyalty/skill persisted.
- **14 properties** (section 10): apartments, mansions, clubs, shops, islands — all "purchasable" with ∞ money (playful `RegisterSpending` for the section-5 stat); each owned property acts as a **safe house** (standing in it clears heat).
- **Pet lion Simba Jr.** (section 10): procedural lion with golden body + dark mane + tail; **follows** the player (hungry = slower), **attacks** nearby enemies ("GRRR!", damage scales with level), **feed/train/dress** APIs wired to the Empire panel (feed 🦁 = refill hunger, tap = train), **rideable at level 10** (USE near him mounts; USE again dismounts). Hunger drains slowly, persisted.
- **Save slices**: `empire_territory` (territories + fortress), `gang` (roster/jobs/loyalty/skills), `properties` (owned ids), pet level/hunger in the player slice.

## (b) Files delivered (full paths)

```
Assets/_Game/Empire/
├── TerritorySystem.cs    Territories, markers, capture waves, hideouts, fortress, save slice
├── GangSystem.cs         Roster, jobs, followers, training, save slice
├── PropertySystem.cs     14 properties, buy, safe-house heat clear, save slice
├── PetLion.cs            Simba Jr. follow/attack/feed/train/dress/ride
└── Sheru.Empire.asmdef   + Combat, Wanted, Player refs (acyclic)
Assets/_Game/Core/SaveModels.cs  + ownedPropertyIds, fortressLevels, gangMembers, lionPet fields
Assets/_Game/UI/PhoneMenu.cs     Gang + Empire panels now live (tap-roster, fortress, feed/train)
```

## (c) Unity editor setup

1. None — all auto-create. **Sheru → Dev → Build Dev Scene → Play**.
2. Debug travel: territories sit at district hubs — use fast travel (map) to reach them quickly.

## (d) How to test

1. Walk to any golden pillar (e.g. Bazaar Lanes via fast travel) → **USE** → "GANG WAR… survive 3 waves!" → red rivals spawn in rings → kill all 3 waves → "TERRITORY CAPTURED" + green ★ recolour + coins.
2. Stand on the captured hideout pillar 2 s → "HIDEOUT — heat cleared" (test after gaining stars in Step 10).
3. Phone → **GANG** → tap Guddu to cycle Idle→Defence → grey follower appears beside you and trails you; perk line shows defence power.
4. Phone → **EMPIRE** → tap GARAGE to upgrade → "FORTRESS UPGRADE: garage → lv 1"; levels persist after autosave+reload.
5. Empire panel → tap **Simba Jr.** → feed + train toasts; hunger refills (feed again after it drains ~1/minute).
6. At **level 10** (10 taps), walk to Simba → USE → ride him at 11 m/s; USE again to dismount.
7. Phone → SHOP → buy a property? (Properties are bought via `PropertySystem.Instance.Buy("p_flat_bazaar")` — property purchase UI tile lands with the map POI pass; safe-house behaviour testable by teleporting to `p_flat_bazaar` position.)
8. Reload autosave → territories/fortress/gang/jobs/lion level restored.

## (e) Known limitations and next improvements

- **Property purchase UI**: API + save complete; map POI purchase buttons come with the map icon pass (noted for Step 13/14 polish).
- **Territory income trickle** and gang **mission assignments** (send member on a job that completes over time) are progression-hooks (Step 18) — data fields exist.
- **Fortress as a physical location** (garage/hangar interiors) is a handcrafted landmark — reserved cell already skipped by the procedural builder; authored in the content pass.
- **Lion model**: procedural capsule lion; real model swaps into `[SimbaJr]` root.
- **Riding** is camera-relative forward only (no steering while mounted) — full mount controls if the fantasy needs them later.
- Capture waves use generic EnemyAI — no gang-specific tactics yet (group formations are a later AI pass).

**Next: Step 12 — Procedural mission generator and activities.**
