# ART-04 — Vegetation and natural environment (0.2.16)

## Delivered
The first original foliage pack is generated once per match by `VegetationArt` and reused by `ChunkVegetationRenderer`. There are no per-plant scene objects. The world generator, vegetation positions, collision mask, roads, settlement clearances, fog rules and fingerprint are unchanged. The new meshes fit the catalog's normalized envelope; each has one submesh, UVs, colors and normals. Runtime meshes are destroyed at match end, imported overrides remain borrowed.

| Slot | Near triangles | Far triangles |
| --- | ---: | ---: |
| Oak crown | 360 | 50 |
| Pine crown | 192 | 60 |
| Willow crown | 380 | 48 |
| Shrub | 300 | not drawn |
| Grass | 54 | not drawn |
| Trunk | 64 | 64 |
| Strategic woodland | 60 | 60 |

The crown counts exclude the separate shared trunk. Counts are calculated from mesh topology, not GPU benchmarks. Existing zoom hysteresis, chunk culling, streaming and strategic instancing remain in place. Custom meshes are honored independently for near and far slots; if their detail-texture contracts differ, the renderer uses a separate shared material. It does not interpret custom UV/vertex colors as built-in foliage detail. The environmental shader samples the shared texture only for built-in art, retains seasonal tints and wind, and leaves water unchanged. The existing static fallback remains if the shader is unsupported. No new gameplay or shadows are introduced.

## Assets
`Resources/AocVegetation/Bark.png` and `Leaves.png` are original periodic 256×256 linear grayscale detail maps in RGB PNG containers. Both use repeat wrapping and mipmaps. Reproduce with `python tools/generate-vegetation-art.py` (NumPy and Pillow, authoring only; not required to run or build the game). No external art inputs. See `ART_ASSET_REGISTER.csv`.

## Acceptance
1. Unity → Age of Conquest → Art → Open Vegetation Preview → Play. The scene is unsaved and does not change build scenes.
2. Compare oak, pine, willow, shrubs, grass, roads and terrain with the previous build. Switch seasons before Play and compare the same map.
3. Pan, zoom across the existing LOD threshold, toggle strategic view and pause. Verify stable silhouette, no visible UV seams, no vegetation on roads where suppressed, and no new fog leaks.
4. F7 displays submitted vegetation triangles, not actual rasterized GPU triangles or draw calls. Measure the 20k/50k stress scenes on the same hardware, resolution, camera and graphics settings.
5. EditMode → VegetationArtTests (14 cases): geometry bounds and budgets, nondegenerate faces, deterministic generation, imported texture settings, shader and override material contract.
6. Rebuild Windows Game after import. Keep prior build for A/B visual comparisons.

## Limits
This is a first procedural stylized pack, not production botanical assets. No cutout leaf cards, individually textured branches, rock/log decorations, seasonal shedding or snow geometry yet; winter uses existing palette, wind is visual. The shader uses existing simple directional shading rather than a new vegetation PBR lighting pipeline, and shadows remain disabled for foliage as before. Tactical mesh triangle counts increase; measured GPU cost and art approval are pending. Unity/.NET SDK were unavailable in the authoring environment, so NUnit tests, actual shader compilation and GPU measurements have not been executed. Next ART-05: water and shores. ART-16 remains responsible for final asset optimization and measured budgets.
