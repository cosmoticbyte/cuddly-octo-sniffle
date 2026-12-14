# Phase 5 — NPC AI and life simulation

Date: 2026-12-14
Status: **Implemented in source/assets and statically tested; Unity/Android acceptance BLOCKED, not claimed complete.**

## Scope and integration

Phase 5 adds five original Indian NPCs with distinct roles and daily schedules, runtime native Unity NavMesh pathfinding and obstacle avoidance, a reusable Android-friendly Dialogue UI (including mission-giving dialogue), a configurable Life Simulation system (in-game clock, day/night, sleep & home interactions, energy, hunger, thirst), and a full Shop UI with multiple shops and purchase confirmation.

All systems integrate cleanly with the single existing `GameManager`, `UIManager`, `InputManager`, `EconomyManager`, `MissionManager`, `WorldManager`, `SaveManager`, single `Main Camera`/`AudioListener` and single `EventSystem`. No duplicate managers or singletons were added.

Because Unity Editor (`6000.0.32f1`) and an Android device are unavailable in this sandbox, static C# parsing, YAML/GUID validation and data tests do **not** verify Unity compilation, runtime NavMesh generation, PlayMode execution or Android touch behavior.

## 1. Five original NPCs (`Assets/Game/Resources/NPCs/`)

All five NPCs are configured as validated `NpcDefinition` ScriptableObjects wired into `Resources/World/SaanjhValley.asset`:

| NPC Name | ID | Role | Daily Routine Highlights | Special Interaction |
|---|---|---|---|---|
| **Ramesh Kirana** | `npc.shopkeeper.ramesh` | Shopkeeper | Morning/evening at Peepalgaon Kirana (`31.5, -112`), midday village lane break (`14, -95`), night rest by porch | Dialogue + **Open Shop** (`Peepalgaon Kirana`) + advances `Gaon Ki Baatcheet` |
| **Ustad Rafiq** | `npc.mechanic.rafiq` | Mechanic | Morning/afternoon at Raahi Garage bay (`33.5, 65`), midday walk toward Saanjh Bus Stop (`17, 56`), evening rest by workshop | Dialogue + **Open Shop** (`Raahi Garage Supplies`) |
| **Kamla Chachi** | `npc.resident.kamla` | Village Resident | Morning/evening Saanjh Mandir visits (`-36, -118`), mid-morning Panchayat Well water fetch (`13, -87`), afternoon courtyard chat (`-14, -108`), night home rest | Day & night village life dialogue |
| **Hariram Kisan** | `npc.farmer.hariram` | Farmer | Morning east crop row patrol (`45, -63`), midday shade rest (`27, -95`), afternoon west field plots (`-45, -63`), night rest near Neem House | Farming dialogue + advances `Gaon Ki Baatcheet` |
| **Sarpanch Meera Devi** | `npc.mission.sarpanch` | Mission Giver | Morning rounds near Peepalgaon spawn (`-6.5, -107`), midday village lane check (`-9, -96`), evening briefing (`-6.5, -114`), night courtyard rest | Mission-giving dialogue (**Accept Mission** for `Gaon Ki Baatcheet`, reward ₹150) |

Each NPC has a unique ID, name, configurable `interactionRange` (honored by `PlayerInteractor`), custom articulated visual palette (`NpcVisual.cs`), day/night multi-line dialogue and distinct schedule waypoints kept clear of the central road.

## 2. NPC AI behaviour & NavMesh movement

- **Runtime NavMesh (`WorldNavMesh.cs`):** Built natively in `WorldBootstrap.Awake()` using `UnityEngine.AI.NavMeshBuilder.CollectSources` (`PhysicsColliders` over Terrain, roads, lanes, buildings and fences) + `BuildNavMeshData` + `NavMesh.AddNavMeshData`. Dynamic motorcycles are excluded from the static bake and carry a carving `NavMeshObstacle` (`carveOnlyStationary = true`) so walking NPCs smoothly steer around parked bikes.
- **NavMeshAgent (`NpcController.cs`):** Uses `ObstacleAvoidanceType.HighQualityObstacleAvoidance`, snaps onto the NavMesh via `NavMesh.SamplePosition`, follows time-of-day slots via `NpcSchedule.ResolveSlot` (including overnight wrap-around slots), and patrols locally within each slot's `wanderRadius`.
- **Implemented states (`NpcBehaviorState`):**
  - `Idle` — relaxed stance and breathing
  - `Walking` — `NavMeshAgent` pathfinding + procedural walk stride
  - `Standing` — facing activity direction while tending counter/bay/courtyard
  - `LookingAround` — periodic left/right head scanning
  - `Talking` — immediately halts movement, rotates toward the player, plays talking gestures until Dialogue (and any handed-off Shop panel) closes
- Freezes cleanly whenever `GameManager.State != GameState.Playing`.

## 3. Reusable Dialogue UI (`DialogueSession.cs`, `DialoguePanel.cs`)

- Integrated into `UIManager`'s existing safe-area Canvas and single `EventSystem`.
- Displays NPC name, role & current activity badge, wrapped multi-line dialogue text, line progress (`1 / 3`), touch **CONTINUE / FINISH** button, **CLOSE** button, and contextual **ACTION** button (**ACCEPT MISSION** or **OPEN SHOP**).
- Opening Dialogue sets `InputManager.SetUiOverlayOpen(true)` and hides touch movement/driving controls cleanly so taps never bleed into gameplay. Pressing `Esc` closes the open overlay first.

## 4. Life simulation (`LifeSimulationSettings.cs`, `PlayerNeeds.cs`, `HomeBedInteractable.cs`)

- **Configurable asset:** `Assets/Game/Resources/LifeSimulationSettings.asset` tunes starting Energy/Hunger/Thirst (`100 / 85 / 85`), drain per in-game hour, sprint extra energy drain, sleep duration (`7` hours), sleep restoration, overnight hunger/thirst cost and low-energy speed scaling (`0.72×` below `20%` energy).
- **Clock & Day/Night:** Driven by existing `WorldManager` and `WorldEnvironment`; HUD now displays `HH:MM DAY/NIGHT` alongside `EN % · FD % · WT %`.
- **Home & Sleep interactions:** **Peepal Courtyard 1** (`village.house.w0`, labeled **Sheru's Home**) now contains:
  - **Home Charpai (Bed):** advances the clock by 7 hours (wrapping cleanly across midnight), restores Energy to 100%, immediately refreshes `WorldEnvironment` day/night lighting/sky/ambience, and saves progress.
  - **Home Water Matka:** free home freshen-up restoring Water (`+35`) and Energy (`+10`).
- **Persistence:** `SaveData` stores `energy`, `hunger` and `thirst` (bounded `0..100`) while remaining backwards-compatible with `version = 1`.

## 5. Shop system (`ShopCatalog.cs`, `ShopPanel.cs`, `ShopCatalogInteractable.cs`)

- Two validated `ShopCatalog` ScriptableObjects:
  - `Resources/Shops/KiranaShop.asset` (*Peepalgaon Kirana*: Masala Chai ₹10, Masala Biscuits ₹15, Drinking Water ₹20, Poha Plate ₹25, Rice Sack ₹45)
  - `Resources/Shops/GarageShop.asset` (*Raahi Garage Supplies*: Workshop Chai ₹10, Rider Water Bottle ₹20, Spare Headlight Bulb ₹60, Puncture Repair Kit ₹90, 4T Engine Oil ₹120)
- Accessible both from **Ramesh Kirana** / **Ustad Rafiq** via Dialogue (**OPEN SHOP**) and directly from the Kirana shop counters inside Peepalgaon Kirana and Amaltas Kirana.
- Displays shop title, live current money (`Money: Rs X`), item rows with descriptions/boosts/prices, touch **BUY** buttons (visually dimmed when unaffordable, rejecting insufficient funds cleanly), live **Purchase Confirmation** banner, and **CLOSE** button. Consumable purchases credit `PlayerInventory` and restore Energy/Food/Water immediately.

## 6. Tests and verification status

| Check | Actual result here |
|---|---|
| 73 C# files grammar parsed (`tools/validate_foundation.py`) | PASS — syntax only, not Unity compilation |
| 49 serialized files & 1010 source/asset/GUID/reference checks | PASS |
| 6 world asset/layout checks (`tools/validate_world_assets.py`) | PASS |
| 5 vehicle asset/prefab/audio/spawn checks (`tools/validate_vehicle_assets.py`) | PASS |
| 5 NPC/dialogue/shop/life-simulation asset checks (`tools/validate_npc_life_assets.py`) | PASS |
| EditMode `NpcAndLifeSimulationTests` (5 roles & distinct schedules, wrap-around clock slots, multi-line dialogue session, needs drain/sleep/tiredness, shop transactions, UI overlay input lock) | WRITTEN, NOT RUN |
| PlayMode `NpcLifeSimulationPlayTests` (runtime NavMesh + all 5 NPCs interactable, schedule-driven NavMesh walking, Sarpanch mission accept & one-time completion via Ramesh & Hariram, Shop UI purchase & insufficient funds, Home sleep & freshen-up) | WRITTEN, NOT RUN |
| Unity 6000.0.32f1 compilation & Test Runner execution | NOT RUN — blocker |
| Physical Android touch UI, NPC navigation & FPS profiling | NOT RUN — blocker |

## 7. Required Unity / Android acceptance steps

1. Open the project in **Unity 6000.0.32f1**, let packages resolve and confirm zero Console compile errors.
2. Run **EditMode → Run All** (`NpcAndLifeSimulationTests` + Phases 1–4) and **PlayMode → Run All** (`NpcLifeSimulationPlayTests` + Phases 1–4).
3. Play `Bootstrap → New Game`:
   - Talk to **Sarpanch Meera Devi** near village spawn, tap **CONTINUE** through lines and tap **ACCEPT MISSION** (`Gaon Ki Baatcheet`).
   - Talk to **Ramesh Kirana**, open **Peepalgaon Kirana Shop**, verify money readout, buy an affordable item, confirm inventory/needs/balance update and confirmation message, then close.
   - Visit **Hariram Kisan** near the fields and **Kamla Chachi** around the temple/well/courtyard; ride the **Raahi 125** north to **Raahi Garage** and talk to **Ustad Rafiq** + open **Garage Supplies**.
   - Use **World → Play Mode QA → Sunrise / Noon / Midnight** to watch NPCs walk between scheduled routines on the NavMesh and avoid obstacles/parked bike.
   - Enter **Sheru's Home** (`village.house.w0`), interact with the **Charpai Bed** to sleep 7 hours and verify clock, day/night sky and Energy restore to 100%.
4. Build and install the development APK on Android and verify Dialogue & Shop touch buttons inside the screen safe area.
