# STORE SUBMISSION PACK — SHERU BHAI: CITY OF CHAOS
Copy-paste ready for Google Play Console and App Store Connect. (§7: no IAP, no ads, no data collection.)

---

## Google Play — listing copy

**App name (≤30 chars):**
```
SHERU BHAI: City of Chaos
```

**Short description (≤80 chars):**
```
Open-world anime crime sandbox: drive, fight, build your empire with your pet lion!
```

**Full description:**
```
Welcome to the city of chaos — an open-world anime sandbox where YOU set the rules.

🏃 RUN THE STREETS as one of 6 unique avatars, each with their own abilities and skill tree.
🚗 DRIVE 150+ VEHICLES — rickshaws, superbikes, sports cars, planes, helicopters and boats.
🐕🦁 KEEP A PET LION — feed him, train him, dress his mane, and ride him into battle.
👮 DODGE THE COPS — heat system from street chases to 5-star manhunts with SWAT and helicopters.
🗺️ EXPLORE 9 DISTRICTS — neon strips, bazaars, sakura heights, harbor, airport and more.
📈 BUILD AN EMPIRE — capture 12 territories, recruit gang members, upgrade your fortress, buy 14 properties.
🍛 PLAY THE STORY — help Mama Rani deliver biryani, meet Chief Rao, and uncover the twist.
🎲 ENDLESS JOBS — procedural missions, bounty board, daily challenges, street races and casino fun.
📱 FULL PHONE UI — map, contacts, garage, missions, music radio with 5 stations.
👆 BUILT FOR TOUCH — customizable HUD, left or right handed, reduce-motion support.

No ads. No in-app purchases. No account. Works offline.
Anime-style action with cartoon violence. Free to play.
```

**Category:** Action > Open World (fallback: Adventure)
**Tags:** open world, sandbox, anime, crime, racing, action

### Data safety form (§7 compliance)
| Question | Answer |
|----------|--------|
| Does your app collect or share any user data? | **No** |
| Does your app use the Internet? | **No** (fully offline) |
| Account creation required? | **No** |
| Ads? | **No** |
| In-app purchases? | **No** |

### Content rating questionnaire (expected answers)
- Violence → **Cartoon/fantasy violence**, mild → fits **Teen (13+)** / PEGI 16-ish band
- User interaction → none online
- Real-money gambling → **No** (casino minigame uses fake in-game coins only)
- User-generated content → none
- Location → approximate location **not** requested (game world is fictional)

### Screenshots & graphics (prepare after first APK build)
- **Feature graphic 1024×500** → `StoreAssets/feature_graphic_1024x500.png` (placeholder shipped; overlay the title text yourself or ask me to finalize)
- **App icon 512×512** → `StoreAssets/app_icon_512.png` (placeholder shipped)
- **≥4 phone screenshots** (16:9 or 9:16): take real captures from your build — title screen, HUD gameplay, 5★ chase, empire/lion
- Store listing language: English (India) recommended; can add हिंदी translation later

---

## App Store (iOS) — key fields

**Name:** `SHERU BHAI: City of Chaos`
**Subtitle:** `Open-world anime sandbox`
**Category:** Primary **Action**, Secondary **Adventure**
**Age rating:** **16+** (Cartoon or Fantasy Violence)
**Privacy label:** **Data Not Collected** (no analytics, no tracking, no account)
**Price:** Free

**Review notes (paste into App Review Notes):**
```
Offline single-player touch game. No IAP, no ads, no accounts, no external links.
Main menu → NEW GAME boots straight into gameplay. Demo mission "Mama Rani's Biryani Run"
shows the core loop. Built with Unity 2022.3 LTS, IL2CPP, portrait touch controls.
```

**What's New (first version):**
```
Initial release — 9-district open world, 6 avatars, 150+ vehicles, story missions,
wanted system, empire building, pet lion, and a fully customizable touch HUD.
```

---

## Release checklist (mirror of STEP_14)

1. ✅ Build passes QA checklist (24 items in `STEP_14_OPTIMIZATION_RELEASE.md`)
2. ✅ Test Runner 25/25 green
3. Play Console: create app → upload **AAB** (switch build target to Gradle for AAB) → internal testing → 2 devices smoke-test → production
4. iOS: Apple Developer account ($99/yr) → Xcode archive → TestFlight → App Review
5. Post-launch: monitor crash-free sessions ≥ 99.5 %; balance patches via config values

> Note: Google Play now **requires AAB** for new apps — in Build Settings choose
> *Build App Bundle (project-level setting)* or switch platform export to Gradle project,
> then upload `SheruBhai.aab`. Keep the APK for direct sideload testing.
