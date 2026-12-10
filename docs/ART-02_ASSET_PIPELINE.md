# ART-02 — World art catalog and shared presentation

Status: foundation implemented, Unity compile and visual validation pending. No new art package is included. This is deliberately separate from simulation; all current fallback assets remain available.

## Catalog setup

Open Unity, outside Play Mode:
`Age of Conquest > Art > Open World Art Catalog`.
This creates or selects `Assets/Resources/AocWorldArt.asset`. It never overwrites an existing catalog.
Use `Age of Conquest > Art > Validate World Art Catalog` to report malformed slots and invalid mesh geometry. Empty slots are intentional fallbacks. Commit the generated asset and its .meta alongside imported assets. Restart the match / reopen the scene after edits; live hot swapping is not supported. The Resources reference ensures the catalog and its dependencies are included in builds; Addressables, remote loading and per-biome catalogs are not part of this milestone.

| Field | Slot order / contract |
| --- | --- |
| Unit Near / Unit Far | Infantry, Spearman, Archer, Cavalry, Hero |
| Settlements | Village, Fortress, City |
| Plants | Oak crown, Pine crown, Willow crown, Shrub, Grass tuft, Trunk, Strategic canopy |
| Distant Crowns | Oak, Pine, Willow |
| Unit Material | Shared base material; cloned once per faction/selection tint |
| Ground Material | Shared template for seasonal terrain and roads, with existing separate water shader |
| Building Material | Shared building/obstacle material |

Use mesh assets (not scene GameObjects or prefabs), one triangular submesh and UV0, normals and tangents where needed. Near unit envelope is centered 1×2×1; far unit 1×1×1. Existing unit scale multipliers apply, and the renderer derives a grounding offset from mesh bounds. Settlement assets are ground-origin in metres, within X/Z widths 4/7/10 m (village/fort/city) and 6 m height; one owner marker remains separate. Vegetation assets are normalized ground-origin, within 1.1×1×1.1 m and use the existing placement matrices. These restrictive envelopes are a starter contract to keep culling and footprints conservative; richer rigged multi-part models, equipment and animations require ART-06–10. Avoid visual overhangs or misleading obstacles.

Use opaque URP Lit-compatible material templates with a base color and ECS-compatible shader for units; the system clones templates to protect imported assets from changes, then applies existing faction/season colors. A material that cannot be tinted or whose shader is unsupported falls back; shader compatibility, render queue, texture quality and performance still need real Unity inspection. Do not assign arbitrary custom shaders until tested. No new shader dependency. Ground UVs on generated terrain use world X/Z / 4 (one repeat per four metres), with tangent vectors and matching seam coordinates; existing flat benchmark tiles retain primitive UVs.

UnitArtLibrary resolves ten stable mesh slots per match and shares them with GameObject and Entities Graphics renderers. Selection forces near detail; threshold 11/14 pixels per world metre preserves hysteresis. Conservative ECS render bounds enclose all meshes. Both renderers retain existing team colors, transforms, visibility filtering and strategy aggregation; no changes to simulation. Vegetation uses existing chunk batching, seasonal/wind shaders and procedural fallbacks; imported meshes are borrowed, not destroyed. Imported catalog assets are never modified at runtime.

## Import conventions

Use original/source-licensed FBX or OBJ meshes and PNG/TGA textures, metres, Y-up, +Z forward, deterministic names, correct pivots and applied transforms. Source assets outside Resources can be included as catalog dependencies. Use the `docs/ART_ASSET_REGISTER.csv` ledger to record author, source, license, permitted redistribution, modifications and review status. Keep source authoring files separately if large. For textures use sRGB albedo, linear normal/packed data, mipmaps, repeat wrap on tiling ground textures and appropriate platform compression. Avoid unique textures per unit; share atlases.

## Verification

Run the new EditMode suite WorldArtTests. Empty catalog and malformed slots must preserve fallbacks. Import one compatible mesh in each category, validate, play, zoom across thresholds, switch strategic/tactical view, select and capture a settlement, restart, and repeat with Entities Graphics off/on. Check no pink shaders, bounds/culling, seamless terrain UVs, no destroyed imported assets, no extra simulation changes. Record Profiler CPU/GPU, mesh counts and texture memory at 20k/50k workloads; no measured performance claim is made here.

Known limitations: no production meshes or textures; single-material static meshes only; no custom vegetation material slots, no team-color masks, no animation, no asset streaming, no automated license verification. The system validates bounds and topology, not actual artistic quality or every vertex; manual import review remains necessary.
