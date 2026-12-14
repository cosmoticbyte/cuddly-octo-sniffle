# Phase 1 architecture

> Historical Phase 1 snapshot. Phase 2 replaces the stationary capsule with a wired player prefab and moves transient input cleanup to InputFrameEnd (LateUpdate order 1000); see PHASE_2_PLAYER_AND_CONTROLS.md.

## Ownership and dependency flow

```
Bootstrap scene → GameManager (persistent, only singleton)
  Settings: Resources/FoundationSettings
  Scenes: SceneManagerController
  Players: PlayerManager ← PlayerRegistration (scene lifetime)
  Input: InputManager ← future mobile adapters
  Economy: EconomyManager
  Missions: MissionManager(Economy)
  World: WorldManager(config)
  Saves: SaveManager(persistentDataPath)
  Audio: AudioManager(persistent transform, config)
  UI: UIManager(GameManager, persistent transform)
```

GameManager creates dependencies in a fixed order in Awake, subscribes to scene events and exposes `IsInitialized` only once construction succeeds. A duplicate root destroys itself before creating services. OnDestroy unsubscribes and disposes owned native input/UI/audio resources and resets timeScale. The static reference resets on subsystem registration. Normal Editor domain/scene reload is enabled in committed settings; custom no-domain/no-scene-reload workflows are not an acceptance target yet.

The root is the orchestration boundary, not a global service lookup in every subsystem. Economy, mission, clock and file services have no singleton references. Scene actors and the direct-scene startup fallback use the single GameManager entry point. PlayerManager enforces one current actor; destroying an old actor cannot unregister a different replacement.

## Scene lifecycle

- `Bootstrap.unity` serializes one GameManager component by stable GUID. Start loads MainMenu asynchronously.
- `MainMenu.unity` serializes FoundationPreview with test geometry disabled. The runtime UI is owned by the persistent root.
- `TestArea.unity` serializes FoundationPreview with test geometry enabled. It creates a camera/listener, light, three original primitives and PlayerRegistration on the capsule. All these are scene-owned. There is deliberately no locomotion/controller in this phase.
- When playing a scene directly, AfterSceneLoad creates the root if none exists. It does not install one on every subsequent scene change.
- Scene loading validates build availability and serializes requests; invalid scene names throw with a clear message. The build scene list is checked before builds.
- One persistent UI EventSystem lives under the root; previews do not create their own. Cameras/listeners belong to the active scene, not the persistent manager root.

## Pause/input/update contracts

GameManager handles escape and world clock in Update. Gameplay is enabled only in Playing state. UI is processed through a separate InputSystemUIInputModule with its default UI actions, so UI remains usable while timeScale is zero. Gameplay action maps are disabled and touch state reset on pause; focus loss pauses rather than silently resuming play. Application suspension saves an existing session.

InputManager exposes live desktop actions and a clamped mobile-adapter boundary. EndFrame clears transient touch deltas/press flags. Future locomotion reads this boundary in Update before root LateUpdate clears it; it must not consume gameplay input in LateUpdate. Phase 2 will add actual virtual joystick/look/action touch components and test multi-finger ownership. Phase 1 touch support is functional menu/buttons, not a claimed mobile movement implementation.

## Data and persistence contracts

- FoundationSettings and MissionDefinition are authored ScriptableObjects. They never store mutable wallet/progress.
- Integer currency operations reject zero/negative values, overdrafts and overflow. Missions set completion state before emitting reward events, preventing repeat completion/reentrant rewards.
- Mission snapshots are copied, sorted and restored using a validated replacement, not aliased lists. Content IDs must remain stable. Mission definitions can be registered explicitly or loaded by bootstrap from `Resources/Missions` when content is added.
- SaveManager stores version 1 foundation data: balance, world hour, master volume and mission progress. It does not yet persist player pose, vehicles, owned properties or a complete world. Those schemas and migration implementations belong to their feature phases.
- JSON is wrapped with a SHA-256 checksum. Size/schema/range/duplicate-ID checks precede restoration. A flushed temporary file replaces the primary. A valid previous primary becomes backup; a corrupt primary never overwrites the backup. Unsupported schemas fail instead of guessing a migration. File replacement still requires real Android filesystem validation.
- Continue restores validated data, then loads TestArea. There is a single local foundation save slot, not cloud storage or an anti-cheat system.

## Rendering/settings

Two committed URP seed assets reference one forward renderer: Medium (0.9 render scale, 35 m shadows), Low (0.8, 20 m). Quality overrides reference distinct pipelines because built-in QualitySettings shadow distance does not override URP's own distance. HDR, extra lights, opaque/depth copies and soft shadows are disabled; MSAA is 2x, cascades 1. Resources/FoundationLit retains the Lit shader in player builds and provides the prototype material template.

Editor configuration uses supported Unity/URP APIs plus SerializedObject for URP light mode fields whose public setters are internal and for activeInputHandler. Their field names must be revalidated on an Editor/package upgrade. URP renderer resource initialization is performed by the package's own OnEnable/editor reload logic during import; hand-authored seed serialization has not yet been reserialized or validated by Unity.

The setup runs once per Editor session and can be reapplied manually. It never replaces scenes, scripts or user assets; it does intentionally enforce foundation-owned rendering/player/physics configuration and build scene ordering. New systems must extend this setup deliberately rather than introducing competing configurators.

## Boundaries for subsequent phases

No vehicle controller, NPC behavior, interaction content, inventory items, weather visuals, navigation world or final art is claimed here. Their folders are ready; creating empty script shells would not add functionality. Keep future systems focused, add tests alongside implementation, and do not add more singleton managers without a concrete lifecycle need.
