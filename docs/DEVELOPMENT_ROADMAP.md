# SHERU BHAI: APNA SHEHAR — Development Roadmap

Date: 2026-12-15 (Phase 0 audit baseline)
Status: Plan only. Phases 1–8 were implemented in an earlier engagement (source/assets only; Unity/Android validation always pending). This roadmap re-sequences future work around one goal: **a verified playable vertical slice first, then breadth.**

## 1. Where we are (baseline)

| Gate | Status |
|---|---|
| Source/assets for Phases 1–8 present, 7 static validator suites pass | ✅ (re-run 2026-12-15) |
| Unity 6000.0.32f1 import + C# compile | ⛔ not run (no Unity in sandbox) |
| EditMode/PlayMode Test Runner (44 EditMode tests incl. 9 TestCases, 39 PlayMode tests) | ⛔ not run |
| World materialization + occlusion bake | ⛔ not run |
| Android APK/AAB build | ⛔ not run |
| Device QA + 30 FPS profiling (`PerformanceMonitor`) | ⛔ not run |

**Rule going forward:** no new content phase is “done” until its Unity/device checks are actually executed and recorded. Static validation is a gate for committing, never a substitute for testing.

## 2. Strategy: vertical slice before open world

1. **Freeze scope** — Saanjh Valley (320 m) is the whole world for v1. No map expansion, no new vehicles, no new NPCs until the slice passes device testing.
2. **Close correctness gaps found in Phase 0** (data mismatches, editor config drift, 12-slot cap, stale notices, unused audio pool wiring) before adding systems.
3. **Finish the missing life-sim pillars** (home ownership, fuel/repair, rain/weather, Hindi/English) on top of existing services with no architectural rewrite.
4. **Replace placeholder art behind existing adapters** only after the loop is verified fun and performant on a real phone.
5. Keep work in small, testable phases on the working branch; never commit to `main`.

## 3. Phase plan

### Phase 0 — Repository audit & planning (this phase) ✅
**Deliver:** `docs/GAME_DESIGN_DOCUMENT.md`, `docs/TECHNICAL_ARCHITECTURE.md`, `docs/DEVELOPMENT_ROADMAP.md`, updated `docs/ASSET_LICENSES.md`, `CHANGELOG.md`, `HANDOFF.md`, audit findings appended to `docs/KNOWN_ISSUES.md`.
**Acceptance:** no gameplay code changed; existing work preserved; findings listed with file evidence.

### Phase 1 (external gate) — Unity + Android validation of the vertical slice
**Owner:** human with Unity `6000.0.32f1` + Android Build Support + ARM64 device. No new features.
**Tasks:**
1. Open project; resolve package lock (`Packages/packages-lock.json` committed after Unity generates it).
2. **Before touching anything else**, fix/disable the auto-running `FoundationSetup.FirstImport` (it overwrites Phase 8 settings) — see Phase 9 item or apply the small patch first.
3. Compile with 0 errors; capture full Console log either way.
4. Run **Sheru Bhai → Foundation → Validate Foundation**; run **World → Materialize Terrain and World Scene** and **Bake Native Occlusion**; commit generated scene/Terrain assets after review.
5. Run EditMode and PlayMode Test Runner; attach XML results + logs to `docs/`.
6. Build `Sheru Bhai → Android → Build Testing APK`, install via `adb`, run the 10-minute QA script (menu → new game → walk → doors/shops/NPCs → 3 missions → bike → save/quit/continue → resume), capture `PerformanceMonitor.Summary()` per quality tier.
**Exit criteria:** 0 compile errors; all Unity tests pass (or failures triaged with issues); APK launches; save/continue works after force-close; screenshots + `adb logcat` captured; KNOWN_ISSUES updated with real device data.

### Phase 9 — Correctness & consistency fixes (small, code-only)
**Goal:** remove the audit defects before building on them.
1. `FoundationSetup.Configure()`: stop auto-running `FirstImport` on domain load (make configuration an explicit menu action, or make it idempotent with the committed Phase 8 values: 3 URP pipelines including High, renderScale 0.75/0.9/1.0, shadow 18/35/50, LOD 0.65/1.0/1.25, `maximumDeltaTime` 0.0667, target SDK 34, anisotropic/skinWeights per tier).
2. Align `AndroidReleaseBuilder.BuildScenes` order with `EditorBuildSettings.asset` (`Bootstrap, MainMenu, TestArea, SaanjhValley`).
3. Align shop item ids with `ItemCatalog`: rename/add metadata for `masala_biscuits`→`parle_biscuits`, `workshop_chai`→`garage_chai`, `road_water`→`rider_water`, `spare_bulb`→`headlight_bulb` (or add the missing entries), and have every catalog item have one authoritative id.
4. Enforce 12 distinct slots in `PlayerInventory.TryAdd` (reject new ids when `items.Count >= 12`) + EditMode test; UI already shows 12.
5. Update stale in-world text: fuel pump “before the vehicle phase” and garage workshop “later phase” notices; building notice “property ownership arrives in a later phase” → updated after Phase 10.
6. Wire `AudioManager.PlayEffect` to real events (UI click, mission complete, purchase, door, pickup) so volume/music settings affect all SFX; use `PlayMusic` for main-menu/bazaar ambience if desired.
7. Fix stale docs/README statements (90 vs 93 C# files, 0.1 s vs 0.0667 s physics catch-up, “player position not persisted” — it is persisted since Phase 7).
8. Add missing `using` hygiene only if Unity flags it; keep `validate_*.py` green and extend them for the changed invariants.
**Tests:** EditMode additions for inventory cap and shop/catalog id parity (static validator can assert it); rerun all 7 validators.
**Acceptance:** validators green; Unity compile/tests rerun by external gate; no gameplay behaviour regressions.

### Phase 10 — Home ownership & living-world persistence
**Goal:** make “apna shehar” literal — you can buy a home and it stays yours.
**Design:**
- New `House/HousingManager` service owned by `GameManager`: `OwnedHomeId`, `Homes` catalog (id, display name, price ₹, site id), `TryPurchaseHome(id)` → `EconomyManager.TrySpend(price, "Home: …")`, raises `Changed`; `IsOwned(id)`.
- `HomeBedInteractable` requires the home to be owned (or Sheru’s existing family home remains free — design decision: `village.house.w0` is family home, `town.house.w`/`village.house.e2` etc. purchasable at ₹2,500–₹6,000).
- `ModularBuilding` notice shows price / “owned” / purchase prompt; purchase confirmed via dialogue/toast.
- Save v2: add `ownedHomeIds` + optional weather state; `SaveManager.Read` migrates v1 → v2; tests for migration, restore, double-purchase rejection, insufficient funds.
- Persist door open/closed state per site id and pickup-taken flags (lightweight lists in save v2).
**Acceptance:** buy home → sleep there → save → restart → still owned; ledger shows the spend; corrupt/old save v1 migrates; EditMode + PlayMode tests added; device run by external gate.

### Phase 11 — Hindi + English localisation
**Goal:** satisfy the bilingual requirement honestly.
- `Localization/LocalizationService` (plain C#) loaded from `Resources/Localization/en.json` and `hi.json` (JSON via `JsonUtility` wrapper), `Get(key, fallback)`; language in `GameSettings`/`PlayerPrefs`; Settings row “Language: English / हिंदी”.
- Extract strings from `UIManager`, all panels, `NpcInteractable`, `HomeBedInteractable`, `MissionManager`/`MissionDefinition` (titles/descriptions/objectives via keys), `ItemCatalog`, `ShopCatalog` display names, world signs/labels. Keep English fallback for missing keys.
- Bundle an OFL font with Latin + Devanagari (e.g. Noto Sans + Noto Sans Devanagari; record license in `docs/ASSET_LICENSES.md`, size-check TTF subsets) and verify `₹` + Devanagari rendering on device; replace `LegacyRuntime.ttf` in `UIManager`, `WorldGeometry.Label`.
- Tests: every key exists in both languages (static validator or EditMode), language switch updates visible UI, save independent of language.
**Acceptance:** app usable end-to-end in हिंदी; no missing-key blanks; font renders on Android 8–14; device screenshots in both languages.

### Phase 12 — Living world polish: weather, fuel, repairs, day consequences
- Weather: add `Rain` to `WeatherKind`; pooled particle rain (one `ParticleSystem`, cheap settings), wet look via increased smoothness/`_Metallic` tint or shader param, puddles optional; transition ≤ 35 s; keep 3 quality budgets; no rain indoors (`ModularBuilding` bounds check).
- Needs consequences: hunger/thirst below 25 reduces stamina/sprint or blocks sprint; HUD warning statuses use existing `NeedsStatus`; eating/drinking with `TryUse` already exists.
- Fuel: per-vehicle fuel litres in `MotorcycleDefinition`/state, consumption by throttle/RPM, refill at `Saanjh Fuel` via `EconomyManager.TrySpend`; low-fuel HUD warning; persist fuel in save v2.
- Garage services: repair/upgrade at Raahi Garage using existing `garage_chai`/tools items and economy (reuse `ShopCatalog` where possible; no new UI framework).
**Acceptance:** rain/weather transitions bounded and performant on device; fuel can run out and be refilled; no duplicate systems; tests added.

### Phase 13 — Presentation pass (art, animation, audio, branding)
- Replace `ProceduralCharacter`, `NpcVisual`, `MotorcycleVisuals`, `ModularBuilding`/`ModularTree` primitives with original Blender low-poly meshes/rigs (or licensed assets recorded in ASSET_LICENSES), keeping adapters and colliders; add Animator or keep procedural poses until clips exist.
- Add original textures/materials and UI art polish; menu key art from generated icon/splash style.
- Audio: original/licensed SFX set routed through `AudioManager`; keep synthesized fallbacks.
- Budgets: define triangles/materials/textures per scene and verify with device profiler.
**Acceptance:** visual review passes; no reference loss (validators); draw calls/tris within budget on baseline device.

### Phase 14 — Release candidate & distribution
- Regression suite green on clean clone; reproducible build instructions verified; version/build numbering; signed ARM64 AAB (keystore kept out of Git); store listing assets (icon, splash, screenshots in English+Hindi); privacy note (“offline, no data collected”); LICENSE + asset attribution finalised; KNOWN_ISSUES honest and complete.
**Acceptance:** fresh install, upgrade without save loss, offline launch, 20-minute soak test on device at 30 FPS target with measured p50/p95 frame times.

## 4. Immediate next actions (in order)

1. **Phase 9 patch** (can be done now, ~1 session): stop `FoundationSetup` auto-overwrite; align scene order; shop/item id parity; 12-slot cap; stale text; audio pool wiring; stale README lines.
2. **External Phase 1 gate** on a Unity machine as soon as available (blocking all “done” claims).
3. Then Phase 10 → 11 → 12 → 13 → 14 as above.

## 5. Risk register

| Risk | Mitigation |
|---|---|
| No Unity/Android in sandbox → latent compile errors | Phase 9 keeps changes small and syntactically verified; external Phase 1 gate before content expansion |
| `FoundationSetup` auto-run silently reverts Phase 8 settings | Fix first in Phase 9; commit a guard so it never auto-writes on load |
| Placeholder art perceived as final | GDD/TECH ARCH state it; Phase 13 dedicated to replacement |
| Save schema drift | Versioned envelope + migration tests; never reuse old field names |
| Scope creep (bigger map, more features) | Slice-first rule; no map expansion before Phase 1 gate passes |
| Localisation retrofit cost grows with new content | Introduce string keys in Phase 11 before adding new missions/NPCs |
| Performance unverified on device | `PerformanceMonitor` measured per-tier in Phase 1 gate; budgets enforced in Phase 13 |
