# Phase 3 — Saanjh Valley environment

Date: 2026-12-14
Status: **Implemented in source/assets and statically tested; Unity/Android acceptance BLOCKED, not claimed complete.**

## Inspection and bounded scope

Inspected the existing Phase 1–2 composition root, player prefab/motor/camera, menu/scene flow, mission/economy APIs, interactions, native setup, test suites, package manifest and metadata validation. No working project files or managers were deleted. The prior obstacle course is retained; its tests now explicitly load TestArea rather than assuming New Game still loads it.

The user explicitly authorized Phase 3 while earlier native compilation/device gates remained pending. This does not resolve those gates. No Unity Editor, shader compiler/Unity package resolver or physical Android device is available in this sandbox. The available Python checks do not compile Unity C# or run gameplay physics.

## Original map

Fictional **Saanjh Valley** contains **Peepalgaon village** in the south and **Saanjh Bazaar** in the north. One bounded 320 × 320 m Terrain, not a huge streaming world. Village/town/connecting-road region names appear in the existing mobile HUD. One player, camera/audio listener, manager set and EventSystem are reused.

Coordinates assume the scene's world root remains at the origin; +Z is north. Spawn is `(0, 0.22, -112)`. The central road occupies X −4…4 and Z −128…128; the direct village-to-town walk is roughly 180 m including the errand approaches. Settlements and road footprints are flat, with peripheral hills and a visible rural fence boundary. Terrain has a collider, 129² height samples, 128² two-layer splat data and a 256² base map.

### Landmarks (18 authored sites)

| Zone | Content |
|---|---|
| Village | Six small courtyard houses, dirt cross-lane, Babli Chai tea stall, Peepalgaon Kirana, protected panchayat well/hand-pump water point, original stepped temple exterior |
| Fields/open land | Two tilled crop plots, neem-style trees, meadow/open ground and fenced shallow irrigation tank |
| Connecting road | Unbroken village-to-town road, centre dashes, roadside trees, street-light posts/night bulbs, direction/slow-road signs |
| Town | Main/cross roads and pavements, two residential houses, Saanjh Haat with three stalls, Amaltas Kirana, open-front Raahi Garage/workbench/tyres, unbranded fuel forecourt/canopy/pumps, sheltered bus stop/bench/report board, striped parking area |

Village houses use 8 × 8 m modular shells with separate walls, floor, roof, shutters, roof water tanks and functioning hinged entrances. There is a real doorway and accessible ground-floor room, not an impassable solid cube disguised as an interior. Shops reuse the shell and place usable counters inside. Garage has an open front and accessible inspection workbench. Temple is explicitly **exterior only**; no invisible interior/ritual system is claimed.

`Resources/World/SaanjhValley.asset` contains stable site IDs/positions/yaws, material/texture/layer/audio references, environment prefab references and the spawn. New Game and Continue now load `Scenes/SaanjhValley.unity`; TestArea remains enabled as a development scene. The single composition root recognizes both as playable scenes.

## Native scene/Terrain integration — what is and is not baked

The committed SaanjhValley scene contains a correctly referenced `WorldBootstrap` root and catalog. At Play Mode/runtime, if its content is absent, it constructs the **actual Unity Terrain/TerrainCollider**, geometry, linked resource-prefab instances, environment rig and existing player/camera without manual component wiring. It does not substitute a fake terrain plane.

Because Unity cannot execute here, a Unity-generated binary TerrainData file and expanded native scene hierarchy have **not** been fabricated. The delivered Editor tooling performs that work when Unity is available:

1. Exit Play Mode and run **Sheru Bhai → World → Materialize Terrain and World Scene**.
2. The tool opens the world additively when needed, preserving other open/untitled working scenes. It calls the same builder with PrefabUtility-linked instantiation, saves TerrainData under `Assets/Game/Art/Terrain/`, marks appropriate static geometry and saves the actual scene. Existing materialized content is retained rather than deleted/rebuilt. It restores the previously active scene afterward.
3. Open SaanjhValley to edit the expanded geometry. Review and commit Unity-generated Terrain/scene/meta changes and the resolved package lock. Parametric house/tree prefabs are already in Git; their generated instance geometry is saved by materialization.
4. **Build Development APK** invokes materialization before BuildPipeline.BuildPlayer, so build-time stripping/static batching can see native Terrain and actual static geometry. Building manually through a custom profile should also materialize first.

After materialization, editing the catalog does **not** destructively regenerate an already-built map; edits to existing content are preserved. To rebuild a changed layout, use a deliberately reviewed copy/new scene or remove only the generated WorldContent after backing up edits, then rematerialize. No automatic deletion tool is supplied.

## Lighting, sky, weather and audio

- Existing WorldManager remains the sole clock; its saved hour drives the new WorldEnvironment. Default game-day length remains 24 real minutes.
- One directional light approximates sun by day/moon by night, with dynamic rotation, intensity/color and restrained daytime hard shadows. No extra per-pixel point-light budget is silently enabled.
- Original custom URP sky shader blends zenith/horizon and a celestial disc, night stars and lightweight cloud tint. Ambient trilight and exponential-squared fog transition with daylight/weather. No HDR dependency, per-frame reflection capture or DynamicGI rebake.
- Street bulbs are emissive night markers toggled by night state, **not** shadow-casting point lights or claims of physically lit street pools. Moon/ambient provide night visibility; inspect on a phone before acceptance.
- Weather foundation supports Clear/Haze/Overcast, seeded automatic target changes every 3–6 real minutes and gradual cloud/fog/light attenuation over up to 35 seconds. Weather freezes while paused; rain, wetness, lightning and vegetation wind animation are not implemented here.
- Two original small mono synthesized ambience loops crossfade by daylight, honoring global master volume/pause. These provide wind/bird/cricket-style ambience, not high-fidelity field recordings or final spatial audio zoning.
- Environment sky/ambient/fog state is restored on teardown only if it still owns the active sky, avoiding clobbering a newly loaded scene's environment. Scene-owned audio stops on unload; no second AudioManager or clock singleton.
- **World → Play Mode QA → Sunrise/Noon/Midnight/Clear/Haze/Overcast** exposes the real systems for inspection. Enter Play and load the world first; weather modes visibly transition rather than instantly faking a success state.

## World interactions

Uses the existing range/line-of-sight revalidated PlayerInteractor and explicit InteractionContext:

- **House/shop doors:** rotating collidable leaves, a larger clearance radius for wider doors, no closed front-wall cube sealing the gap. Room information boards describe the current prototype; property buying/ownership is not invented.
- **Shop counters:** generalized existing ShopInteractable supports tea (Rs 10), water (Rs 20), rice (Rs 45), validated funds and real session inventory stacks. The default water behavior still supports Phase 2 tests.
- **Water source:** capped free water refill into actual PlayerInventory.
- **Garage/fuel:** reachable information interactions accurately state that servicing/fuel transactions wait for the vehicle phase. No fake repair/fuel deduction.
- **Travel mission locations:** accept original `Bazaar Ka Raasta` at the tea-stall board; physically reach the town bus-stop board and interact to receive Rs 100 once. Destination rejects completion before acceptance or after completion and checks the actor is actually nearby. Existing MissionManager handles progress/reward; no duplicate mission manager.

**Persistence limit retained:** money, mission completion and world time save through Phase 1. Position, inventory, door/pickup state, weather progression and property state do not yet form a coherent saved world. Continue respawns in the village. Shop purchases are prototype demonstrations until full inventory/world persistence is implemented; do not call this a release-ready economy/property system.

## Optimization implementation and limits

- Compact single Terrain, bounded small source assets, flat traversal footprints and shallow collidable road/path elevations.
- Parametric building/tree prefabs; real LODGroups switch detailed shells/canopies to cheap non-colliding far proxies. Door renderers are included with near geometry; colliders do not disappear at a visual LOD transition.
- Shared material instances and instancing-enabled assets; native Terrain instancing enabled. URP SRP batching remains on. Actual mesh submission mode is chosen by Unity; do not assume GPU instancing and static batching occur simultaneously on each renderer.
- Fixed building shells are combined in runtime fallback; Editor materialization marks static batching/occludee geometry and selected real opaque walls as occluders. Movable door leaves stay non-static; far proxies are not used to falsely seal doorways in the occlusion bake.
- World texture imports: six 256 px RGB sources, mipmaps, non-readable textures, Android ETC2 RGB compression (GLES3-compatible) enforced by an AssetPostprocessor. Source WAVs are eight-second 16 kHz mono loops; importer uses compressed storage. No downloaded large datasets.
- Camera frustum culling and LOD work in runtime-generated content. **Actual baked occlusion requires Unity:** save all open scenes (including untitled scenes), then run **World → Bake Native Occlusion**. This isolates the world for Compute, uses a view area/small-hole settings, fails explicitly on cancellation/error and restores saved scene setup. Commit the generated OcclusionCullingData/scene/meta assets after review.
- No occlusion data was generated here, and no baked-occlusion FPS benefit is claimed. No giant runtime static combine of the entire map, terrain streaming, enormous vegetation density or mobile post-processing stack.
- Procedural assembly can cause an initial load spike. The native materialization path avoids rebuilding geometry during actual play/build. Both paths still need memory/CPU/GPU profiling on supported Android devices.

## Tests and evidence

| Check | Actual result here |
|---|---|
| 49 C# files grammar parsed | PASS — syntax only, not Unity compilation |
| 742 source/serialized-reference/metadata/build-order checks | PASS |
| Six original asset/data tests: PNG CRC/pixels, PCM format/loop endpoints, asset-size budget, ETC2/mips, site categories/IDs, conservative central-road footprint clearance | PASS — real file/data checks, not physics |
| Git staged whitespace check | PASS at delivery |
| World catalog/flat height footprint/daylight/seeded weather EditMode tests | WRITTEN, NOT RUN |
| PlayMode native Terrain/collider/spawn/LOD/idempotence; actual CC village→town route/one-time mission; actual house doorway; clock/sky/audio/weather pause | WRITTEN, NOT RUN |
| Unity project import, C# and sky/Terrain shader compilation | NOT RUN — blocker |
| Native materialization/occlusion Compute | NOT RUN — requires Editor |
| Physical Android touch traversal, lighting/audio quality and sustained 30 FPS | NOT RUN — blocker |

The route test moves the actual CharacterController along connected waypoints without teleporting between village and town (only setup teleports to the acceptance board). It steps physics deterministically and yields periodically; this is not a realtime performance benchmark. Offline footprint checks cannot prove the generated collider route is playable.

Commands:

```sh
.venv/bin/python tools/validate_foundation.py
.venv/bin/python tools/validate_world_assets.py
```

Run both Unity Test Runner suites as documented in README; updated foundation New Game smoke tests now expect the configured world scene, while Phase 2 regression tests still load TestArea explicitly. No existing test was replaced by an automatic PASS.

## Acceptance steps still required

1. Resolve/import all pinned Unity packages, compile C# plus custom sky/Terrain shaders, run Foundation/Validate Foundation and fix every error. Earlier phase compilation/device gates remain open.
2. Play Bootstrap → New Game. Confirm one registered player/camera/listener/EventSystem and visible Terrain/materials. Spawn in village, walk in real time along road to town and return using actual touch controls.
3. Materialize in Editor, open saved scene, inspect TerrainCollider/data linkage, surface alignment, paths, building/door clearance, LOD changes and all landmark approach points. Compare runtime-generated and saved native paths for duplicates/missing objects.
4. Open/enter a house, open/enter grocery and buy only with valid funds, refill water, inspect garage/fuel, accept/report errand and test premature/duplicate/occluded/out-of-range activation. Verify room collision with camera and door animation from both sides.
5. Inspect sunrise/noon/sunset/midnight and each weather target; ensure night roads/room interiors remain visible, sky has no magenta/stripped shader, audio loops are quiet but audible, and pause/system interruption freezes world/input/audio correctly.
6. Bake native occlusion and inspect open doorway visibility; compare culling/LOD/static batching in the Frame Debugger/Profiler. Validate ETC2 imports and Terrain instancing on Android, not only Editor stats.
7. Install development APK on declared supported devices. Capture logs, frame-time distributions, memory/GC, loading spike and sustained 20-minute thermal behavior while traversing village/town. Report failures honestly; targetFrameRate=30 is not evidence.
8. Commit native generated assets/package lock and update this matrix only with actual results. Await authorization before Phase 4.

## Art/feature fidelity

The layout is original and integrated, but architecture, crop rows, foliage and water are procedural first-pass art; the rough textured URP palette is not a finished photorealistic environment. No copyrighted map/model or licensed asset entitlement is assumed. Source textures/audio are reproducible using `tools/generate_world_assets.py`; provenance is in ASSET_LICENSES.md. There is no vehicle driving, traffic, full NPC population, swimmable/deep water, temple interior or final property/garage economy in this phase.
