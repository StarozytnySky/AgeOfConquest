# CK-07/08 — Classic environment foundations (0.3.2)

Reference: CK-01 `TERRAIN/TERRAINS.XML` inventory establishes sixteen ordered layer definitions including three grasses, earth, rock, roads, sand, shoreline/water and seasonal variants. Exact pixel artwork, blend rules, original camera projection and foliage dimensions were not decoded or measured. This pack is independent original procedural sample art, not extracted or pixel-matched CK art.

## Terrain
Eight shared 512×512 RGB diffuse maps, repeat wrapping, mipmaps, sRGB. One global four-channel blend mask from existing `TerrainSurfaceArt.BuildMask` preserves water/rock/roads, with continuous world coordinates. `AocClassicTerrain` blends three grass variations, earth, rock, sand at shore and roads, with restrained slope shading and seasonal snow/tints. It avoids specular PBR and responds to environment light. Existing PBR path remains a fallback if the classic shader/assets are unavailable; valid explicit ground override retains precedence. Water shader, geometry, roads, physics and geography are unchanged. The classic path does not reproduce all sixteen original layers or their ordering and has no dynamic terrain-shadow receiving pass.

## Foliage
15 independently generated cutout cards, 5 kinds × 3 variations, 256×256 per tile in a 1024×2048 atlas (8 MiB uncompressed RGBA32, no mipmaps). View-aligned cards use the existing plant position as foot anchor, original trunk base at y=224/256, two triangles per card. A stable position-based shader variant selects one of three silhouettes. Shared materials by kind, optional wind and seasonal tint. For near trees, a separate two-triangle alpha-blended ground shadow is submitted. Shadow is a flat approximation and may clip on sloped terrain. Strategic canopy patches retain prior mesh renderer; far trees omit shadows and low vegetation. Existing fog exploration filter and resident-chunk culling remain. Tactical valid mesh overrides switch the entire foliage path to legacy (keeps trunk/crown pairing); strategic overrides remain separate. `Use Classic Foliage` can disable the new path for comparison. No per-plant scene objects. Camera-aligned cutouts have depth at the ground anchor; large overlapping silhouettes, fog edges, slope intersections and shadow ordering require actual Unity review. No mipmaps to avoid cross-tile bleeding: distant aliasing is an open trade-off. No exact original tree scale is claimed.

## Acceptance
- Import in Unity, prepare game scenes and run EditMode (290 expected) and PlayMode (25 expected); verify shaders compile.
- Age of Conquest → Art → Open Vegetation Preview → Play, then F7 (`Terrain: classic diffuse`, `Foliage 2.5D`). Compare at the same seed with legacy foliage toggle, zoom and strategic Space.
- Verify roads, transitions between sectors, shoreline, seasonal changes, shadows on slopes, unit/settlement occlusion and exploration masking. Inspect frame debugger and profiler; no FPS claim.
- Run main menu match, restart and build Windows Game. Compare against original CK screenshot at same resolution once measured. Next CK-09/10: architecture and historical unit art.
- Reproduce original artwork with `python tools/generate-classic-environment.py` (NumPy/Pillow authoring only). No source-game assets distributed.

Unity and .NET SDK not available in authoring environment. Tests authored, not executed; final visual approval remains open.
