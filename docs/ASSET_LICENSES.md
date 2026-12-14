# Asset provenance

## Phase 1 inventory

- Foundation geometry: Unity cube/capsule primitives composed by original project code; no external models or textures.
- Foundation material colors/UI layout: original project definitions.
- Font: Unity-provided LegacyRuntime font, used through Unity's built-in resource API; not redistributed as a separate downloaded font.
- URP Lit shader/renderer: Unity package-owned dependencies, referenced by package asset GUID, not copied source. Their package licenses apply.
- No third-party music, sound effects, Blender files or asset packs included.

Before adding an external asset, record: asset name/path, original source URL, author, exact license/version, download date, permitted modifications/distribution, attribution text, and any restrictions. Keep license text with ThirdParty assets. “Free to download” is not a redistribution license. Preserve original Blender-compatible source where rights and repository size permit; do not commit large source libraries without a storage plan.

## Phase 2 additions (2026-12-14)

- Sheru placeholder and Mohan guide visual: original jointed primitive male figures composed in `ProceduralCharacter.cs`, teal shirt, trousers, dark hair and moustache. No scanned likeness or borrowed game character.
- Idle/breathing, walk/run/sprint gait, turning, jump/fall/landing: original procedural transform poses with exponential transitions and analytic two-bone leg posing. No downloaded mocap or AnimationClip files. These are a replaceable placeholder, not a claim of realistic production animation.
- Mobile HUD circle/rounded textures: original 64 x 64 generated pixel shapes; no external icon/font download.
- Practice obstacles, door, counter, notebook and motorcycle inspection marker: original Unity primitive compositions. Vehicle marker has no driving physics.
- No vetted external free character/animation library has been acquired. A final realistic model, rig, terrain foot placement and polished animation set remain art/validation work; preserve the controller and replace only its visual adapter when licensed assets are selected.
