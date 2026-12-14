# Phase 7 — Complete UI, inventory and save system

Date: 2026-12-14
Status: **Implemented in source/assets and statically tested; Unity/Android save/load & scaling acceptance BLOCKED, NOT marked complete.**

> **Explicit acceptance note:** Per Phase 7 requirements, **this phase is NOT marked complete** until the Save/Load round-trip (including application restart survival), Continue/New Game flows, Inventory UI, Settings persistence, and Android screen-size scaling have been executed and verified in Unity `6000.0.32f1` and on Android.

## 1. Main Menu (`UIManager.cs`, `AboutPanel.cs`)

Styled in a warm Indian dusk-indigo and saffron-gold visual theme inside the existing single safe-area Canvas:
- **PLAY:** Starts a fresh game; if an existing valid save is detected (`GameManager.HasSave()`), displays a clean **Start New Game?** confirmation modal before clearing the previous save and entering `SaanjhValley`.
- **CONTINUE:** Dynamically highlighted and enabled when a valid save file exists; resumes from saved position, rotation, wallet, inventory, missions, time and needs.
- **SETTINGS:** Opens the shared `SettingsPanel`.
- **ABOUT:** Opens `AboutPanel` with version, world summary, feature overview and local privacy notice.
- **EXIT:** Saves active progress and exits cleanly on Android/Desktop (`Application.Quit()`), with an informative message in the Unity Editor.

## 2. Complete In-Game HUD (`MobileHud.cs`, `MiniMapWidget.cs`)

All seven HUD groups scale inside `Screen.safeArea`:
1. **Money (`₹`)** & **In-Game Time (`HH:MM DAY/NIGHT`)** + Energy/Food/Water percentages (top-left).
2. **Functional 2D Mini-Map (`MiniMapWidget.cs`)** showing Saanjh Valley terrain, roads, lanes, irrigation tank, settlement buildings, live rotating player marker, parked motorcycle dot, and live golden mission objective dot (top-right).
3. **Mission Objective Tracker** showing active mission title, reward (`₹`), current objective, distance in meters, and remaining timer (top-center).
4. **Interaction Button (`USE`)** and contextual world prompt.
5. **Player Controls** (mutually exclusive on-foot joystick/sprint/jump and vehicle steer/gas/brake/exit/engine).
6. **Pause (`II`)**, **MISSIONS**, and **BAG** (Inventory) touch buttons (top-right).

## 3. Inventory System (`ItemCatalog.cs`, `PlayerInventory.cs`, `InventoryPanel.cs`)

- **12-slot mobile Inventory Screen** opened from the HUD **BAG** button.
- Each populated slot displays a procedural **Item Icon**, **Item Name**, and **Quantity (`xN`)**.
- Selecting any slot shows its full **Description**, category, quantity, **USE ITEM** button (consumes food/drink/chai/water to restore Energy/Hunger/Thirst), and **REMOVE 1** button (protects active mission parcels/tools from accidental deletion).
- Full `TryAdd`, `TryRemove`, `TryUse`, `Capture`, and `Restore` APIs with `0..99` stack validation.

## 4. Pause Menu & Settings (`UIManager.cs`, `GameSettings.cs`, `SettingsPanel.cs`)

- **Pause Menu:** **RESUME**, **SETTINGS**, **SAVE GAME**, **LOAD SAVE**, and **MAIN MENU**.
- **Settings (`GameSettings.cs` + `SettingsPanel.cs`):** Persisted cleanly in `PlayerPrefs` (zero sensitive data) and accessible from both Main Menu and Pause Menu:
  - **Graphics Quality** (`Low / Medium / High` — sets Unity quality level & mobile shadow distance)
  - **Audio Volume** (`0–100%` — drives `AudioManager.SetVolume`)
  - **Music Volume** (`0–100%` — drives `AudioManager.SetMusicVolume`)
  - **Camera Sensitivity** (`0.30x–3.00x` — drives `InputManager.LookSensitivity`)
  - **Control Sensitivity** (`0.50x–2.00x` — drives `InputManager.ControlSensitivity` on touch joystick & vehicle steering)
  - **Reset Defaults**

## 5. Complete Save & Load System (`SaveManager.cs`, `GameManager.cs`)

- Stored in Android-compatible `Application.persistentDataPath/foundation-save.json` using atomic `.tmp` writes, SHA-256 checksum envelope verification, and automatic `.bak` backup recovery.
- **No sensitive/PII data is ever stored** (only gameplay state).
- **Persisted gameplay state (`SaveData`, backwards-compatible `version = 1`):**
  - **Player position & rotation** (`hasPlayerTransform`, `playerPosition`, `playerYaw`)
  - **Money & economy totals** (`balance`, `totalEarned`, `totalSpent`)
  - **Inventory** (`List<InventorySlotData>`)
  - **Completed missions & active mission progress** (`List<MissionProgress>`, `trackedMissionId`)
  - **In-game time** (`hour`)
  - **World & life progression** (`energy`, `hunger`, `thirst`, `hasBikeTransform`, `bikePosition`, `bikeYaw`, `savedAtUnixSeconds`, unlocked perks derived deterministically from completed missions)
- **Flows implemented:** `SaveGame()`, `LoadGame()` (works both from Pause Menu in-place and across scenes), `ContinueGame()`, `NewGame(bool clearExistingSave)`, `HasSave()`, `DeleteSave()`, and full bounds/finite/checksum validation.

## 6. Tests & Verification Status

| Check | Status |
|---|---|
| `tools/validate_foundation.py` (C# grammar & serialized asset/GUID checks) | PASS — syntax/structure only |
| `tools/validate_world_assets.py` (6 tests) | PASS |
| `tools/validate_vehicle_assets.py` (5 tests) | PASS |
| `tools/validate_npc_life_assets.py` (5 tests) | PASS |
| `tools/validate_missions_economy_assets.py` (4 tests) | PASS |
| `tools/validate_ui_inventory_save.py` (5 tests) | PASS |
| EditMode `SaveInventorySettingsTests` (Inventory add/use/remove/restore, full SaveData round-trip & bounds validation, zero-PII check, GameSettings persistence, ItemCatalog icons) | WRITTEN, NOT RUN |
| PlayMode `Phase7UiInventorySavePlayTests` (Save/Load surviving simulated app restart with exact position/rotation/money/inventory/missions/time restoration, Continue, New Game modal clearing old save, Inventory UI, Main/Pause/About/Settings menus, Android safe-area scaling across 16:9, 19.5:9, 20:9 & 16:10) | WRITTEN, NOT RUN |
| Unity `6000.0.32f1` compilation, Test Runner execution & physical Android restart/scaling verification | **NOT RUN — required before marking Phase 7 complete** |
