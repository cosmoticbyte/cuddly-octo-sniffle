# APNA SHEHAR — Build APK & Release Guide

> This project **cannot be built inside a cloud sandbox** — building an APK needs
> Unity 6 LTS + Android Build Support installed on your machine (or a CI runner
> with a Unity license). This guide is the exact path from checkout to a
> Play-Store-distributable build.

---

## Part 1 — Build a test APK (your machine, ~10 minutes)

### Prerequisites
1. **Unity Hub** → install **Unity 6000.0 LTS** with modules:
   *Android Build Support + Android SDK & NDK + OpenJDK*.
2. Clone this repository and open it in Unity (let the first import finish).

### Build steps
1. Menu **`Apna Shehar → Step 1 - Configure Android and Input`**
   - Sets input handling, app id `com.apnashehar.game`, IL2CPP, ARM64+ARMv7, landscape.
   - If keyboard/touch is dead afterwards → restart the Unity Editor once.
2. Menu **`Apna Shehar → Step 2 - Build Test Scene`**
   - If the console warns about a missing **URP pipeline asset**, follow the
     3-step prompt (Create → Rendering → URP Pipeline Asset; assign in
     Project Settings → Graphics) and re-run Step 2.
3. **File → Build Settings** → platform **Android** → confirm
   `TestArea` scene is in *Scenes In Build* → *Switch Platform* if needed.
4. For a quick test build: **Development Build** ☑
   → **Build** → choose e.g. `Builds/Android/ApnaShehar-dev.apk`.

### Install & smoke test
```bash
adb install -r Builds/Android/ApnaShehar-dev.apk
```
Checklist: move/look works · **jump only works on the ground** · camera never
clips into the player or walls · touch joystick/buttons respond · steady 30 FPS.

> `Builds/` and `*.apk` are git-ignored. Never commit APKs or keystores.

---

## Part 2 — Release build (signed, for distribution)

1. **Create a release keystore** (once):
   *Project Settings → Publishing Settings → Keystore Manager →
   Create new keystore* → save it **outside the repo** (e.g. `~/keys/`).
   Record alias + passwords in a password manager — losing them means you can
   never update the app on Play.
2. **Use a release keystore, not the debug key.** Debug-signed APKs are exactly
   what Play Protect flags as risky; a release signature is required for any
   real distribution.
3. **Switch APK → AAB** for Play Store:
   *Project Settings → Publishing Settings → Build App Bundle*
   (Step 1 intentionally leaves dev builds as APK).
4. **Target API level**: Play requires new apps/updates to target a recent
   Android API (Android 14/15, API 34/35 — check the current Play Console
   requirement for the submission date). Set
   *Player Settings → Other Settings → Target API Level* to the required
   version; Unity 6 may need a bump from its default.
5. **Build** → produces `.aab` → upload to Play Console.

---

## Part 3 — Play Protect: what's true and what isn't

| Claim | Reality |
|---|---|
| "Get my APK Play-Protect-approved" | ❌ **No such process exists for sideloaded APKs.** There is no API, form, or pre-approval for third-party APKs. Play Protect scans **at install time, on the user's device**. |
| "Play Protect certified" | That phrase applies to **devices** (GMS certification), not to your app. |
| Warning-free installs | ✅ Only via **Google Play**: apps installed from the Play Store are scanned by Play Protect and install without the "unsafe app" wall after passing Google's review. |
| Sideloading my own APK | Play Protect will still show *"Play Protect found this app harmful"* / *"unsafe app"* prompts for unsigned/unknown apps. A **release-signed** APK reduces (but does not eliminate) these prompts. Users can bypass per-install via *More details → Install anyway* — do not build your distribution around this. |

### The legitimate "approval" path (Google Play)
1. Google Play Console account — **$25 one-time**, created with *your* Google
   account (never share credentials with anyone, including AI agents).
2. Complete the console checklist for the app:
   - **Store listing** (title, description, screenshots, icon — 512×512).
   - **Content rating** questionnaire (age rating for a life-sim game).
   - **Data safety form** — APNA SHEHAR is offline & collects no data; declare
     accordingly (be truthful: no data collection = no collection declared).
   - **Privacy policy URL** — Play requires one even for apps that collect
     nothing; a simple hosted page stating "no data is collected" satisfies it.
   - **Target API compliance** (see Part 2 step 4).
   - **App signing**: let Google manage the app signing key (recommended).
3. Upload the **AAB** → internal/closed testing → production review.
   Passing review = installs from Play are Play-Protect-clean.

### If you only want to share a test APK with friends
- Sign it with your **release keystore** (not debug).
- Recipients: Play Protect may still warn ("unknown developer") — that prompt is
  Google's by design; the options are *Install anyway* (their choice), or
  distributing through Play. Turning Play Protect off device-wide
  (Play Store → Play Protect → toggle) is possible but **not recommended** and
  not something to instruct end users to do at scale.

---

## Part 4 — Why the sandbox couldn't do this for you

| Requirement | This sandbox |
|---|---|
| Unity Editor 6 + Android license | ❌ not installed; download hosts not on the allowed network list |
| Android SDK / NDK / JDK | ❌ not installed |
| GUI for Unity | ❌ headless Linux container |
| Google Play Console / Play Protect API | ❌ requires your Google account & payment; no such API exists anyway |

Everything up to the build gate **is** done: project, player prototype,
Android/IL2CPP/ARM64 configuration (Step 1), test scene (Step 2), review fixes.
Run Part 1 on your machine and you'll have the APK in minutes.
