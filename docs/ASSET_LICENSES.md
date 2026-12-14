# Asset provenance

## Phase 1 inventory

- Foundation geometry: Unity cube/capsule primitives composed by original project code; no external models or textures.
- Foundation material colors/UI layout: original project definitions.
- Font: Unity-provided LegacyRuntime font, used through Unity's built-in resource API; not redistributed as a separate downloaded font.
- URP Lit shader/renderer: Unity package-owned dependencies, referenced by package asset GUID, not copied source. Their package licenses apply.
- No third-party music, sound effects, Blender files or asset packs included.

Before adding an external asset, record: asset name/path, original source URL, author, exact license/version, download date, permitted modifications/distribution, attribution text, and any restrictions. Keep license text with ThirdParty assets. “Free to download” is not a redistribution license. Preserve original Blender-compatible source where rights and repository size permit; do not commit large source libraries without a storage plan.
