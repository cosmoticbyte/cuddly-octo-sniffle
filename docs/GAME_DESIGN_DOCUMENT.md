# SHERU BHAI: APNA SHEHAR — Game Design Document

Version: Phase 0 audit baseline (2026-12-15)
Status: Living document. Describes the **intended game** and maps each feature to what is **actually implemented** in this repository today. Nothing in the “Implemented” column is a claim of Unity/Android runtime verification.

## 1. Vision

| Item | Decision |
|---|---|
| Title | **Sheru Bhai: Apna Shehar** (project/product name in `ProjectSettings`: *Sheru Bhai*) |
| Platform | Android (arm64, API 26+, landscape-only) |
| Engine | Unity 6 LTS `6000.0.32f1`, URP `17.0.3`, C# |
| Genre | Third-person open-world life simulation (offline, single-player) |
| World | Fictional Indian town-and-village slice, **Saanjh Valley** (village **Peepalgaon** + **Saanjh Bazaar**) |
| Camera | Third person, orbit with obstruction handling; dedicated bike camera |
| Controls | Mobile touch (dual-zone joystick + look + action buttons) with desktop keyboard/mouse fallback |
| Languages | **Hindi and English** (vision). Current build: English + Roman-Hindi copy only — see §9 |
| Art direction | “Realistic 3D” target; **current build uses original procedural primitive placeholders** |
| Team | Solo developer + AI assistance, free/low-cost tooling only |

### Design pillars
1. **Ghar jaisa sheher** — a small, dense, readable Indian world you can learn by walking, not a giant empty map.
2. **Ek din, ek kahani** — a day/night clock and needs (energy/food/water) give every ride a purpose.
3. **Kaam aur izzat** — missions, honest ₹ prices and small reputation unlocks drive progression.
4. **Ride the Raahi** — the original 125cc motorcycle is a first-class verb, not an accessory.
5. **Sab kuch offline** — no account, no server, no permissions, no telemetry.

## 2. Setting: Saanjh Valley

Bounded 320 × 320 m Terrain on one map. A single road runs north–south connecting Peepalgaon (south, z < −45) to Saanjh Bazaar (north, z > 45); the middle band is labelled “Village–town road” (`WorldDefinition.RegionAt`). Spawn is in Peepalgaon at `(0, 0.22, −112)`; the **Raahi 125** is parked at `(2.7, 0.09, −106.5)`.

### Locations (18 sites in `Resources/World/SaanjhValley.asset`)

| Area | Site ID | Label | Purpose in design | Implemented |
|---|---|---|---|---|
| Village | `village.house.w0` | Peepal Courtyard 1 (**Sheru’s Home**) | Player home: charpai bed (sleep +7 h, full energy), matka (freshen up) | ✅ enterable, sleep/freshen work. ❌ no ownership/purchase |
| Village | `village.house.e0` | Neem House 1 | Enterable house shell | ✅ enterable |
| Village | `village.house.w1` | Peepal Courtyard 2 | Enterable house shell | ✅ enterable |
| Village | `village.house.e1` | Neem House 2 | Enterable house shell | ✅ enterable |
| Village | `village.house.w2` | Peepal Courtyard 3 | Enterable house shell | ✅ enterable |
| Village | `village.house.e2` | Neem House 3 | Porch delivery point for *Village Delivery* | ✅ mission objective |
| Village | `village.tea` | Babli Chai | Route-board mission starter; tea counter (₹10) | ✅ |
| Village | `village.kirana` | Peepalgaon Kirana | Ramesh Kirana’s shop (`peepalgaon.kirana`), mission giver | ✅ |
| Village | `village.temple` | Saanjh Mandir | Landmark, exterior only | ✅ exterior geometry |
| Village | `village.well` | Panchayat water point | Free drinking-water refill | ✅ (`RefillInteractable`) |
| Town | `town.market` | Saanjh Haat | Market stalls (rice ₹45, water ₹20, tea ₹10); *Town Errand* pickup counter | ✅ |
| Town | `town.grocery` | Amaltas Kirana | Second grocery landmark (uses Kirana catalog) | ✅ |
| Town | `town.garage` | Raahi Garage | Ustad Rafiq’s workshop + supplies (`raahi.garage.supplies`), repair-bay objective | ✅ |
| Town | `town.fuel` | Saanjh Fuel | Landmark only (pumps show info; **no fuel transaction system yet**) | ⚠️ info text is stale |
| Town | `town.bus` | Saanjh Bus Stop | Route-board mission turn-in | ✅ |
| Town | `town.parking` | Bazaar Parking | Landmark/parking area | ✅ |
| Town | `town.house.w` | Amaltas Residence | Enterable house | ✅ |
| Town | `town.house.e` | Saanjh Residence | Enterable house | ✅ |

Perimeter hills + segmented rural boundary fence bound the map. Two farm plots and a fenced irrigation tank sit west/east of the village.

## 3. Player character — Sheru

- Movement (`PlayerMotor`, `PlayerControllerSettings`): walk 2.0 m/s, run 4.0 m/s, sprint 6.3 m/s; acceleration 16, deceleration 22; jump height 1.1 m, gravity −24 m/s², coyote 0.09 s, jump buffer 0.12 s; CharacterController height 1.9 m. Low energy (< 20) multiplies speed by 0.72.
- Visual: `ProceduralCharacter` articulated placeholder with procedural idle/walk/run/sprint/turn/jump/fall/land poses (no imported rig or clips).
- Camera: `ThirdPersonCamera` orbit (distance 4.2 m, pitch −25°..+65°, obstruction sphere-cast, smooth 0.07 s); vehicle mode switches target and speed-based framing.
- Needs (`PlayerNeeds`, `LifeSimulationSettings`): Energy 100 / Hunger 85 / Thirst 85 at start; drains per game hour (4.2 / 3.5 / 4.8) plus sprint drain; sleep restores energy to 100 and costs 12 hunger / 15 thirst; freshen-up +10 energy / +5 food / +35 water. **Only energy currently affects gameplay** (speed multiplier).
- Inventory (`PlayerInventory`, 12-slot UI): item-id → quantity dictionary, stack max 99; consumables restore needs; mission items cannot be removed; UI shows 12 slots. **Known gap:** the data model has no hard 12-distinct-item cap (see KNOWN_ISSUES).

## 4. Core loops

### 4.1 On-foot exploration loop
Spawn in Peepalgaon → walk the road → read signs/board notices → tap **USE** near doors, NPCs, counters, wells, objectives → talk/shop/accept missions → sleep at home when tired.

### 4.2 Motorcycle loop
Mount the **Raahi 125** (`Raahi125.prefab`, `MotorcycleDefinition`): 135 kg, max 19 m/s (~68 km/h), reverse 1.8 m/s, acceleration 7.8, brake 13.5, lean up to 26°, engine start 0.55 s, mount 0.42 s, safe-exit search on dismount, auto-recovery below y = −15. Controls replace on-foot controls while riding; HUD swaps to speedometer/gear/engine status.

### 4.3 Life-simulation loop
24-minute in-game day (`FoundationSettings.dayLengthMinutes = 24`, start 08:00) driven by `WorldManager`, consumed by `WorldEnvironment` (sun/sky/ambient/fog/street bulbs/ambience), `PlayerNeeds`, `NpcController` schedules (5 NPCs each with timed activity slots) and timed missions.

### 4.4 Mission loop
Talk to an NPC → **Accept Mission** (or use a route board / objective prop) → follow HUD objective tracker, distance and 3D beacon (`MissionMarkerHost`) → complete each ordered objective → single reward payout (₹) exactly once, persisted → unlock perk.

### 4.5 Economy loop
Earn ₹ from missions → spend at shop catalogs (Kirana / Garage supplies) or world stall counters → items go to bag, consumables restore needs → progression unlocks improve prices/rewards/bike.

## 5. Content catalogue (implemented)

### 5.1 Missions (`Resources/Missions`, registered automatically by `GameManager`)

| Asset | ID | Title | Giver / where | Steps | Reward | Unlock | Notes |
|---|---|---|---|---|---|---|---|
| `ControlsPractice` | `tutorial.controls.jump` | Pehla Kadam | TestArea marker (`MissionPointInteractable`) | 1: jump once and return | ₹50 | — | TestArea only |
| `VillageTownRoute` | `saanjh.route.first_visit` | Bazaar Ka Raasta | Route board at Babli Chai → report at bus stop | 1 | ₹100 | — | SaanjhValley |
| `CommunityCheck` | `saanjh.npc.community_check` | Gaon Ki Baatcheet | Sarpanch Meera Devi; progress by talking to Ramesh & Hariram | 2 talks | ₹150 | — | Phase 5 mission |
| `VillageDelivery` | `saanjh.mission.village_delivery` | Village Delivery | Ramesh Kirana | 1: deliver ration to Neem House 3 porch; 10 game-hour limit; grants `delivery_ration_pack` | ₹180 | Peepalgaon Regular: 10% Kirana discount | Fails cleanly on timeout, retry allowed |
| `MechanicJob` | `saanjh.mission.mechanic_job` | Mechanic Job | Ustad Rafiq | 1: collect clutch & spanner kit (grants `garage_repair_kit`); 2: service at Garage repair bay (consumes kit) | ₹260 | Raahi Express Tuning: +10% bike acceleration | |
| `TownErrand` | `saanjh.mission.town_errand` | Town Errand | Kamla Chachi | 1: pick up spice parcel at Saanjh Haat (grants `haat_spice_bundle`); 2: return to Kamla (consumes) | ₹220 | Saanjh Trusted Courier: +₹25 on Delivery/Mechanic/Errand jobs | |

Progression (`ProgressionManager`): ranks by completed missions — Newcomer → Village Helper (1) → Reliable Rider (2) → Saanjh Trusted (3) → Valley Legend (5); unlock perks above are live in code (`KiranaDiscountFraction`, `BikeTuningMultiplier`, `TrustedCourierBonusRupees`).

### 5.2 NPCs (`Resources/NPCs`)

| NPC | ID | Role | Shop | Mission role |
|---|---|---|---|---|
| Ramesh Kirana | `npc.shopkeeper.ramesh` | Shopkeeper | `peepalgaon.kirana` | Offers *Village Delivery*; advances *Gaon Ki Baatcheet* |
| Ustad Rafiq | `npc.mechanic.rafiq` | Mechanic | `raahi.garage.supplies` | Offers *Mechanic Job* |
| Kamla Chachi | `npc.resident.kamla` | Village Resident | — | Offers *Town Errand* |
| Hariram Kisan | `npc.farmer.hariram` | Farmer | — | Advances *Gaon Ki Baatcheet* |
| Sarpanch Meera Devi | `npc.mission.sarpanch` | Mission Giver | — | Gives *Gaon Ki Baatcheet* |

Each NPC has a `NpcDefinition` with schedule slots (position, activity label, wander radius, facing), greeting/night/lines for each mission state, and a runtime NavMesh (`WorldNavMesh`) so they walk their routine.

### 5.3 Shops and items
- **Peepalgaon Kirana** (`peepalgaon.kirana`): Masala Chai ₹10, Drinking Water ₹20, Masala Biscuits ₹15, Poha Plate ₹25, Rice Sack ₹45.
- **Raahi Garage Supplies** (`raahi.garage.supplies`): Workshop Chai ₹10, Rider Water Bottle ₹20, Spare Headlight Bulb ₹60, Puncture Repair Kit ₹90, 4T Engine Oil ₹120.
- World stall counters (`ShopInteractable`, non-catalog): tea ₹10, water ₹20, rice ₹45.
- `ItemCatalog` defines display names, descriptions, categories, icon badges/tints and restore values for 16 ids. **Known gap:** four shop ids (`masala_biscuits`, `road_water`, `spare_bulb`, `workshop_chai`) have no catalog entry and fall back to generic metadata (see KNOWN_ISSUES).

### 5.4 Inventory items (design intent)
Beverages/food/water (consumable, restore needs), supplies (rice sack), tools (bulb, puncture kit, engine oil — not yet consumed by any repair/fuel system), mission parcels (locked, not removable). Mission parcels: `delivery_ration_pack`, `garage_repair_kit`, `haat_spice_bundle`.

## 6. Controls

| Action | Desktop | Android touch |
|---|---|---|
| Move | WASD / arrows | Left joystick |
| Run | Shift (or joystick nearly full) | Hold RUN button (or joystick push) |
| Sprint | Ctrl | Hold SPRINT |
| Jump | Space | JUMP |
| Look | Mouse (hold right-drag) | Drag right-side area |
| Camera distance | Mouse wheel | Two-finger pinch on the look area |
| Interact | E | USE |
| Pause | Esc | II button |
| Bike: mount/dismount | E | USE / EXIT |
| Bike: engine | F | ENGINE |
| Bike: throttle/brake/reverse | W / S or ↓ / Space | GAS / BRAKE–REV |
| Bike: steer | A / D or ← / → | ◀ LEFT / RIGHT ▶ |

Touch ownership is per-pointer (`TouchControlSurface.OwnerId`) so joystick, look, run, sprint and actions can be held by different fingers simultaneously. A second finger on the look surface pinches the camera distance. Pause/overlay/focus-loss release and reset touch state (`InputManager.ResetMobile`).

## 7. UI / screens (all built in code inside one safe-area Canvas)

Main Menu (Sheru Bhai logo; Play, Continue, New Game, Settings, Language, Credits, About, Exit; overwrite confirmation when a save would be replaced) · Loading screen (progress bar, status, tips) · Pause Menu (Resume, Settings, Save Game, Load Save, Main Menu) · HUD (₹ wallet, HH:MM + DAY/NIGHT, Energy/Food/Water %, region/prompt, objective tracker with distance/timer, 2D mini-map, touch controls, bike cluster) · Dialogue · Shop · Missions · Mission Complete · Inventory · Settings (Graphics Quality Low/Medium/High, Audio Volume, Music Volume, Camera Sensitivity, Control Sensitivity, Reset Defaults) · About · transient message toast.

## 8. Persistence model

`SaveManager` writes `foundation-save.json` in `Application.persistentDataPath`: SHA-256 checksummed envelope, atomic `.tmp` write + `File.Replace`, `.bak` rollback copy, 1 MB size limit, strict validation.
Save v1 fields: balance, totalEarned, totalSpent, hour, volume, energy, hunger, thirst, player position/yaw (flag), bike position/yaw (flag), trackedMissionId, savedAtUnixSeconds, inventory[], missions[].
Not persisted yet: door/pickup state, home ownership, weather state, shop/ledger history beyond totals, manual save slots, customisation.

## 9. Language & localisation (design requirement vs reality)

Vision requires **Hindi and English**.
- **Current:** all player-facing strings are hard-coded English with Roman-Hindi flavour (site names, mission titles, NPC names). There is **zero Devanagari text** and **no localisation system or font** for it. `UIManager`/`WorldGeometry` use Unity’s built-in `LegacyRuntime.ttf`, whose `₹` glyph must be confirmed on device.
- **Target design (see DEVELOPMENT_ROADMAP Phase 11):** a small `Localization` runtime service exposing `Localization.Get(key)` backed by `Resources/Localization/{en,hi}.json` (or a ScriptableObject table), language switch in Settings stored in `PlayerPrefs`, and a bundled OFL font with Devanagari + Latin glyph coverage (e.g. Noto Sans / Noto Sans Devanagari) applied to UI and TextMesh labels. Strings are extracted from `UIManager`, panels, `NpcInteractable`, `HomeBedInteractable`, `MissionDefinition` assets and world labels.

## 10. Art & audio direction

- **Placeholders (current):** primitives for buildings, trees, characters, bike; 6 procedural 256 px albedo textures; original URP sky shader; synthesized 16 kHz WAVs (day/night ambience, engine start/loop, impact); procedural 32 px item icons; 128 px procedural mini-map; 512×512 icon and 1024×512 splash generated by `tools/generate_android_branding.py`.
- **Target:** replace visuals behind existing adapters — `PlayerAvatar`/`ProceduralCharacter`, `NpcVisual`, `MotorcycleVisuals`, `ModularBuilding`, `ModularTree` — with original Blender-modelled meshes/rigs (or properly licensed assets recorded in `docs/ASSET_LICENSES.md`), add real animation clips, keep draw-call and triangle budgets documented per phase.
- **Audio:** keep synthesized placeholders until licensed/original recordings exist; route SFX through `AudioManager.PlayEffect` pool (currently unused by gameplay) so volume settings apply uniformly.

## 11. Technical targets

- **30 FPS** on mid-range 2020-era ARM64 Android devices (requested via `FoundationSettings.targetFrameRate = 30`; measured only through `PerformanceMonitor` on device — not yet run).
- 3 quality tiers (Mobile Low / Medium / High) with separate URP assets (`MobileLowURP`, `MobileURP`, `MobileHighURP`).
- Minimal permissions (0 declared in `AndroidManifest.xml`), no network requirement, offline save.
- APK/AAB size and memory budgets to be set after first real build.

## 12. Scope boundaries / non-goals (current baseline)

- No multiplayer, no cloud save, no IAP/ads, no account system, no analytics.
- No two-wheel traffic AI, no weapon/combat, no swimming, no interiors beyond the modular house shells and temple exterior.
- World expansion beyond Saanjh Valley is explicitly deferred until the vertical slice passes external Unity/Android validation.

## 13. Implemented vs. planned summary

| Area | State |
|---|---|
| Core bootstrap, scenes, menus, save/load | Implemented (static checks pass; Unity run pending) |
| Third-person player + touch controls | Implemented |
| Raahi 125 motorcycle | Implemented |
| Saanjh Valley world + runtime NavMesh + day/night + 3 weather moods | Implemented |
| 5 NPCs, dialogue, 2 catalog shops, 6 missions, ₹ economy, progression, inventory (12-slot UI) | Implemented |
| Home ownership / purchase / property economy | **Missing** |
| Fuel system, vehicle repair/upgrade shop | **Missing** |
| Hindi localisation | **Missing** |
| Rain particles / wet surfaces | **Missing** |
| Realistic art & animation | **Missing (placeholder art)** |
| Hunger/thirst gameplay consequences | **Partial (display only)** |
| Android build / device FPS / Test Runner execution | **Pending external environment** |
