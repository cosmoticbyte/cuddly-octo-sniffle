# Phase 6 — Missions, economy and progression

Date: 2026-12-14
Status: **Implemented in source/assets and statically tested; Unity/Android acceptance BLOCKED, not claimed complete.**

## Scope and integration

Phase 6 implements three complete original multi-step playable missions configured as `MissionDefinition` ScriptableObjects, an expanded single-payout `MissionManager` with objective tracking, 3D world markers, failure/retry rules and mission history, an Indian Rupee (`₹`) `EconomyManager` with transaction auditing and reward calculation, a `ProgressionManager` with player ranks, statistics and unlockable activities, and Android touch UI (Mission List, Current Objective Tracker, Reward Display, Money HUD and Mission Completed Screen).

All systems integrate with the existing single `GameManager`, `UIManager`, `InputManager`, `SaveManager`, `WorldBootstrap`, and Phase 5 NPC/Shop systems with zero duplicate managers or singletons.

Because Unity Editor (`6000.0.32f1`) and an Android device are unavailable in this sandbox, static C# parsing, YAML/GUID validation and data checks do **not** verify Unity compilation, PlayMode execution or Android device touch behavior.

## 1. Three original playable missions (`Assets/Game/Resources/Missions/`)

| Mission | ID | Giver NPC | Objectives | Reward & Unlock |
|---|---|---|---|---|
| **Mission 1 — Village Delivery** (`VillageDelivery.asset`) | `saanjh.mission.village_delivery` | **Ramesh Kirana** (Shopkeeper) | Accept ration sack (`delivery_ration_pack`) → travel to **Neem House 3** porch (`16.8, -69`) → deliver ration sack *(10 in-game hour delivery window; fails cleanly on timeout & supports retry)* | **₹180** · Unlocks **Peepalgaon Regular (10% Kirana Discount)** |
| **Mission 2 — Mechanic Job** (`MechanicJob.asset`) | `saanjh.mission.mechanic_job` | **Ustad Rafiq** (Mechanic, Raahi Garage) | 1. Collect **Clutch & Spanner Crate** near Saanjh Bus Stop lane (`20.5, 58`) → 2. Complete bike service at **Raahi Garage Repair Bay** (`45.2, 68.2`) | **₹260** · Unlocks **Raahi Express Tuning (+10% Bike Acceleration)** |
| **Mission 3 — Town Errand** (`TownErrand.asset`) | `saanjh.mission.town_errand` | **Kamla Chachi** (Village Resident) | 1. Travel north to **Saanjh Haat** spice stall (`-19.6, 87.6`) & collect spice parcel → 2. Return to **Kamla Chachi** in Peepalgaon & hand over parcel | **₹220** · Unlocks **Saanjh Trusted Courier (+₹25 Job Bonus)** |

Existing Phase 1–5 missions (`ControlsPractice`, `VillageTownRoute`, `CommunityCheck`) remain registered and untouched for full backwards compatibility.

## 2. Mission manager & 3D markers

- **ScriptableObject configuration (`MissionDefinition.cs`):** Defines `category`, `giverNpcId`, `reward`, `bonusReward`, `timeLimitGameHours`, `startGrantItemId`, `unlockActivityId`/`unlockActivityTitle`, and ordered `MissionObjectiveDefinition[]` entries (objective ID, description, marker position, optional `targetNpcId`, required/granted/consumed inventory items).
- **Mission manager (`MissionManager.cs`):** Supports activation (`Start`), ordered idempotent objective completion (`TryCompleteObjective`), active mission tracking (`TrackedMissionId` / `Track`), timed failure (`Tick` / `Fail`), safe retry of failed missions (`Retry`), completion history (`History`), and strict single-payout protection (`completed` + `rewardPaid` persisted across saves).
- **3D Mission Marker (`MissionMarkerHost.cs`):** Spawns a golden vertical beacon, ground ring and rotating diamond at the active tracked objective's coordinates—and dynamically tracks the live `NpcController` position when returning to an NPC (such as Kamla Chachi in Mission 3).
- **World Objectives (`MissionObjectiveInteractable.cs`):** Activates only when its exact `missionId` and `objectiveId` match the active step, preventing premature or repeated triggers.

## 3. Economy system (`EconomyManager.cs`, `ShopCatalog.cs`)

- Formats all HUD, Shop, Mission and Completion currency displays in **Indian Rupees (`₹`)** via `EconomyManager.FormatRupees`.
- Tracks `Balance`, `TotalEarned`, `TotalSpent`, and a bounded transaction audit log (`Transactions`), with purchase validation (`CanAfford`, `TrySpend`) and overflow-safe reward calculation (`CalculateReward`).
- `SaveData` persists `balance`, `totalEarned`, `totalSpent`, and full `MissionProgress` fields (`status`, `rewardPaid`, `paidReward`, `elapsedGameHours`, `attemptCount`) while keeping `version = 1` backwards-compatible.

## 4. Progression system (`ProgressionManager.cs`)

- Tracks `CompletedCount`, `CoreMissionsCompleted` (`/3`), `ActiveCount`, `FailedCount`, `TotalMissionRewardsEarned`, `OverallProgress` (`0..1`), and player ranks (**Lv 1 Newcomer → Lv 2 Village Helper → Lv 3 Reliable Rider → Lv 4 Saanjh Trusted → Lv 5 Valley Legend**).
- Unlocks real gameplay perks on completion:
  1. **Peepalgaon Regular:** 10% automatic discount in `ShopPanel` at Peepalgaon Kirana.
  2. **Raahi Express Tuning:** +10% forward acceleration multiplier applied in `MotorcycleController.SimulatePhysics`.
  3. **Saanjh Trusted Courier:** +₹25 automatic bonus calculated on subsequent delivery/mechanic/errand rewards.

## 5. UI (`MobileHud.cs`, `MissionPanel.cs`, `MissionCompletePanel.cs`, `DialoguePanel.cs`)

- **Money HUD & Current Objective Tracker (`MobileHud`):** Top-left displays `₹` wallet + clock + needs; top-center displays tracked mission title, reward (`₹`), current objective, live meter distance to marker, and remaining time when timed; top-right adds a **MISSIONS** touch button beside Pause.
- **Mission List & Progression Panel (`MissionPanel`):** Shows player rank/progress, wallet/earned/spent totals, unlocked perks, and a sorted mission list with status badges (`TRACKING`, `ACTIVE`, `AVAILABLE`, `FAILED`, `COMPLETED`), objectives, rewards, and **TRACK** buttons.
- **Mission Completed Screen (`MissionCompletePanel`):** Displays mission title, `+₹` reward earned, updated wallet balance, rank/progress, unlocked activity highlight, and a touch **CONTINUE** button (queues gracefully behind Dialogue if completed mid-conversation).
- **Dual-Action Dialogue (`DialoguePanel`):** Shopkeeper and Mechanic NPCs display both **OPEN SHOP** and **ACCEPT / RETRY MISSION** buttons cleanly inside the safe area.

## 6. Tests and verification status

| Check | Actual result here |
|---|---|
| `tools/validate_foundation.py` (C# syntax & serialized asset/GUID checks) | PASS — syntax/structure only |
| `tools/validate_world_assets.py` (6 tests) | PASS |
| `tools/validate_vehicle_assets.py` (5 tests) | PASS |
| `tools/validate_npc_life_assets.py` (5 tests) | PASS |
| `tools/validate_missions_economy_assets.py` (4 tests) | PASS |
| EditMode `MissionEconomyProgressionTests` (3 missions validate, `₹` wallet/totals/ledger/reward calc, strict ordered objectives & single payout, timeout failure & retry, progression ranks/discount/tuning/courier bonus, save round-trip single payout) | WRITTEN, NOT RUN |
| PlayMode `Phase6MissionsPlayTests` (complete all 3 missions start-to-finish via NPCs & world points, verify single payout & repeated-interaction money integrity, Kirana discount, Bike tuning, Mission/Completed UI, delivery timeout failure & retry) | WRITTEN, NOT RUN |
| Unity `6000.0.32f1` compilation & Test Runner execution | NOT RUN — blocker |
| Physical Android touch UI & mission playthrough profiling | NOT RUN — blocker |
