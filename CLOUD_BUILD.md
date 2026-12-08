# ☁️ CLOUD BUILD — Get your APK without installing Unity

The APK is compiled on **GitHub's servers** using the official GameCI pipeline.
Your machine only needs a browser + Unity Hub (which you already have).
**Total effort: ~15 minutes of clicks → APK download.**

```
YOUR BROWSER                          GITHUB SERVERS
─────────────                         ──────────────────────────────────
1. Push project to a repo      ──►   project lives in repo
2. Add 3 license secrets       ──►   encrypted, used only for Unity license
3. Click "Step 2" workflow     ──►   Unity 2022.3 + IL2CPP builds the APK
4. Download SheruBhai-APK      ◄──   artifact (the APK file)
```

---

## Step A — Put the project on GitHub (once)

1. Create a free account at github.com (skip if you have one).
2. Click **+ → New repository** → name it `sheru-bhai` → choose **Public**
   (public repos get **unlimited free** Actions minutes; private gets 2000/month — both fine)
   → **Create repository**.
3. Upload the project. Pick ONE method:

   **Method 1 — git (recommended, no limits):**
   ```bash
   cd SHERU_BHAI_CITY_OF_CHAOS          # the unzipped project folder
   git init
   git add .
   git commit -m "SHERU BHAI initial"
   git branch -M main
   git remote add origin https://github.com/<your-username>/sheru-bhai.git
   git push -u origin main
   ```

   **Method 2 — browser upload:**
   On your repo page → **Add file → Upload files** → drag the *contents* of the
   project folder (Assets, Packages, ProjectSettings, .github, …). If GitHub
   complains about too many files, upload `Assets` first, commit, then the rest.
   (`.gitignore` already excludes junk — the repo stays ~2 MB.)

## Step B — Unity license secrets (once)

You need a **free Personal license file** (`.ulf`). Two ways:

### Path B1 — via Unity Hub (easiest, you already have Hub)
1. Open **Unity Hub → Preferences (⚙) → Licenses → Add → "Get a free personal license"**.
   Complete the activation (it's free, no editor install needed).
2. Find the license file (Linux; show hidden files with **Ctrl+H**):
   ```
   ~/.local/share/unity3d/Unity/Unity_lic.ulf
   ```
   (Windows: `C:\ProgramData\Unity\Unity_lic.ulf` · macOS: `/Library/Application Support/Unity/Unity_lic.ulf`)
3. **Sign out of Unity Hub** afterwards — this releases your personal seat so the
   cloud build can use it (you can sign back in any time).

### Path B2 — via GitHub (if you can't find the file)
1. GitHub → your repo → **Actions** → **Step 1 - Request Unity Activation File** → **Run workflow**.
2. When it finishes (~3 min), download the `unity-activation-file` artifact → you get a `.alf`.
3. Go to **https://license.unity3d.com/manual** → upload the `.alf` → download **`Unity_lic.ulf`**.

### Add the 3 secrets (both paths)
GitHub → your repo → **Settings → Secrets and variables → Actions → New repository secret**:

| Secret | Value |
|--------|-------|
| `UNITY_LICENSE` | The **full contents** of `Unity_lic.ulf` (open in a text editor → Select All → Copy) |
| `UNITY_EMAIL` | Your Unity account email |
| `UNITY_PASSWORD` | Your Unity account password |

> 🔒 These live only in GitHub's encrypted secrets, used by the build step to
> activate Unity. They are never shared with me or anyone else. (GameCI notes:
> passwords containing special characters can occasionally fail — if the license
> step errors and yours has symbols, that's the cause.)

## Step C — Build the APK (every time)

1. GitHub → your repo → **Actions** (left sidebar) →
   **Step 2 - Build Android APK** → **Run workflow** → **Run workflow** (green button).
2. Wait:
   - **First run: ~20–40 min** (downloads a ~8 GB Unity docker image + full IL2CPP compile)
   - **Later runs: ~5–15 min** (Library cache is reused)
3. When the run turns **green** → scroll to **Artifacts** → download **`SheruBhai-APK`**
   → inside is **`SheruBhai.apk`** → copy to your phone → install → 🦁

## Troubleshooting

| Symptom | Fix |
|---|---|
| License step fails: "seat already in use" | You're signed in to Unity Hub with an active license → **sign out** of Hub (Path B1 step 3), re-run |
| License step fails: password error | Password has special characters → re-add `UNITY_PASSWORD`, or retry (flaky logins happen) |
| Workflow not visible in Actions tab | `.github/workflows/` didn't upload — verify the folder is in the repo root |
| Build fails with compile error | Open the failed run log, screenshot the **first red error** (file + line) and send it to me |
| `build/**/*.apk` artifact missing | Build failed earlier — same as above, the log has the reason |
| Run queued a long time | Free runners sometimes queue 5–10 min — normal |

## What the build produces

- **`SheruBhai.apk`** — signed with Unity's debug key → **sideload-installable** on any Android 7+ phone (enable "Install unknown apps" for your file manager)
- Config: IL2CPP · ARMv7+ARM64 · minSdk 22 · Gamma · portrait · `com.sherugames.cityofchaos`
- Includes the auto-generated Dev scene (ground, player, camera, HUD, full boot flow)
- For **Play Store** upload later you'll switch to a release keystore + AAB (documented in `STORE_SUBMISSION.md`)

## Alternative (still no cloud): build on any friend's PC

Unzip → install Unity 2022.3 LTS (with Android modules) → open project →
menu **`Sheru → Build → Android APK (configured)`** → APK lands in `build/Android/`.
(The menu applies all the same settings as the cloud build.)
