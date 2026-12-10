# ART-03 — Terrain textures and materials (0.2.15)

## Included assets and architecture

Four original, seamless 512 × 512 texture pairs are committed under
`Assets/Game/Prototype/Resources/AocTerrain`. The PNGs are generated offline from
periodic Gaussian noise, cellular stone/pebble fields and height gradients.
No third-party photography or Imperivm assets are used. The optional authoring
tool `tools/generate-terrain-art.py` uses NumPy, SciPy and Pillow; Python is NOT
required to open, build or play the game. The files are already generated.

| Map | Import | Channels |
| --- | --- | --- |
| `*_Albedo.png` | sRGB, repeat, mipmaps, anisotropic 4 | RGB color |
| `*_Surface.png` | linear, repeat, mipmaps, anisotropic 4 | RG normal XY, B smoothness, A ambient occlusion |

The packed data is deliberately not a Unity normal-map import. The shader
reconstructs the positive tangent-space Z component and transforms the result
using the chunk mesh tangent frame. Metallic is zero. The normal data describes
small-scale texture relief; there is no displacement of the logical terrain.
Rock UVs are rotated and their packed XY is rotated back to the world tangent
frame.

`TerrainSurfaceArt` loads eight shared textures and creates one linear RGBA32
world mask, bilinear and clamped. Each texel maps to a 2m cell at its center:
R rock coverage (0, 105, 255), G road coverage, B main-road emphasis, A dry
land. Water stays in the existing water submeshes. Shader weights are normalized
by construction: earth replaces part of the grass/rock blend; snow blends a
fourth pair in winter. Global UVs and low-frequency world variation avoid
chunk seams and reduce obvious repetition. All land indices are submitted in
slot zero with one shared material, retaining the seven-slot mesh contract
for older tests and the fallback. No navigation, generation or simulation
source was changed.

The new shader uses URP `UniversalFragmentPBR` with main light, ambient
probe contribution, main-light shadow reception and depth-only pass. Reference:
Unity Graphics URP Lighting and LitForwardPass APIs, not copied shader code.
Additional lights, terrain shadow casting, depth normals, advanced decals,
texture arrays and terrain parallax are not implemented in this slice.
Shader compile and render validation are still required.

## Fallback, ownership and performance

Default procedural worlds load the new surface automatically under a graphics
pipeline. Flat reference benchmarks, null graphics, unsupported/missing
shader or texture, and an explicitly configured catalog `groundMaterial`
retain the old path. An unsupported compiled shader may still need local
debugging; the fallback is not a guarantee against every import error.
Only one match material and one world mask are newly owned; shared texture
assets are not destroyed by the match. The mask is built once, then uploaded
with the CPU copy discarded. At Huge size (384 × 256 cells) it is 384 KiB.
Eight 512px RGBA32 textures including mipmaps have a conservative theoretical
upper bound of about 10.67 MiB before platform-specific formats and engine
overhead. This is not a measured memory report. Textures are initially
uncompressed to preserve packed channels. Compression and streaming budgets
must be profiled in ART-16. Shader samples: one mask plus six layer maps,
with two extra samples in winter. Existing chunk mesh budgets are unchanged.

## Local acceptance

1. Close Play Mode. Import the updated project and inspect the Console.
2. Choose Age of Conquest > Art > Open Terrain Preview; press Play.
   This opens an unsaved representative Continent Medium world with sparse
   forest, five sites, clear weather, no fog and seed 1729. It does not write
   the existing scenes or build settings. Choose another Season in the
   Inspector before Play. If a custom ground material is already configured,
   clear it only if you intend to use the packaged default.
3. Press F7: `Terrain: layered PBR` confirms the new material path, not shader
   correctness or measured FPS. Inspect grass, rock, local/main roads,
   shoreline, zoom and strategic-view transitions; compare all four seasons.
4. Run `TerrainSurfaceArtTests` in Unity EditMode (12 authored cases: four
   texture pairs, six encoding cases, generated mask and shader presence/error).
   Run the full 244-case EditMode and existing shared/PlayMode suites.
5. Build Windows Game and run the actual EXE. Verify texture import, normals,
   lighting, shadow reception, visibility overlays, frame time and memory.

## Status

PNG generation and source/package checks completed in the authoring
environment. Unity and .NET SDK are unavailable there. No Unity screenshot,
shader compile success, NUnit result, measured GPU gain or finished art
quality is claimed. The terrain is the first visual slice; trees, buildings,
units, water and UI remain prototype art. The final representative art review
is open. Next: ART-04 vegetation.
