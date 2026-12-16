# 0.6.7.5 — Classic Shoreline Transitions & Airborne Shadows

Exclusive reference: Celtic Kings: Rage of War. Adventure remains optional; Remastered HD is blocked until in-scope Classic parity.

## Implemented

- Load the original wave (10) and shore-rock (11) texture layers already present in schema-1/2 terrain packs. No new asset export is required for intact existing packs.
- Build one additional global point-sampled corner lattice for water (sand 9, shore rock 11, shallow water 12, deep water 13). Share the existing depth threshold (2000 simulation units) with the chunk renderer. Preserve world coordinates, chunk pooling, collision, hydrology and navigation.
- Use the original transition mask atlas for mixed water cells. Pure shallow and deep patches select their original water texture directly. Blend dry and wet material appearance on existing water geometry, and blend shallow/deep water. Use layer 11 for rocky land adjacent to water. The shoreline wave band uses layer 10 and exists only on mixed shore patches with a shallow-water corner. The 4-second repeating UV phase, 35% maximum blend, mask family A and blend construction are provisional, not recovered native rules. Reduced motion and strategic view freeze the phase.
- Expand the terrain comparison scene from 70 to 72 patches, adding sand/wave and sand/shore-rock pairs, while preserving all 64 mask-family samples.
- Separate airborne bird and existing siege-stone body heights from their ground/surface shadow anchors. The fallback siege marker now shares the existing visual interpolation/arc and chunk/Fog of War visibility with the original sprite. No damage, flight scheduling, attack or balance changes.

## Source evidence

`assets.pak`, directly reopened from the extracted original CK reference. `TERRAIN/TERRAINS.XML` specifies layer 10 (waves), 11 (shore rocks), 12 (shallow water, ten frames, `transition_terrain="10"`, `animate_transition="1"`, `transition="2"`), and 13 (deep water, ten frames, `transition="2"`).

| Entry | SHA-256 | Decoded dimensions |
| --- | --- | --- |
| `TERRAIN/TERRAINS.XML` | `0dfa3dc6a69ec995e872b833541c16a2b7ef7bfa1cbbc95aed4cac3992d04ac2` | XML |
| `TERRAIN/WAVES.VQ` | `93bde8abd3f5949a1e880b9b921082fcbeb05d05bf236e1dbc331735cdfc472d` | 256 × 199 |
| `TERRAIN/SPRING/ROCKS2.VQ` | `7fa26920b9bf9d385525fd42f6996e12ce03845788a319e5617137d22738dd64` | 512 × 380 |
| `TERRAIN/AUTUMN/ROCKS2.VQ` | `7fa26920b9bf9d385525fd42f6996e12ce03845788a319e5617137d22738dd64` | 512 × 380 |
| `TERRAIN/WINTER/ROCKS2.VQ` | `db8ee5032454348638a965a3a3527e971d25695b1978f9b759ccfd7e3933e486` | 256 × 200 |

All six wave/shore-rock references across the three previously exported seasonal packs were decoded from the original VQ sources and independently compared pixel-for-pixel to their PNGs; hashes and dimensions match each runtime descriptor. The winter shore-rock texture has a different size from the spring/autumn texture; original dimensions are retained.

## Verification

- 125/125 Python tests passed across 14 suites; these are existing offline tooling tests, not shader execution.
- 15 new Unity EditMode cases authored (water classification, shared corners, wave phase and shared siege path), plus extended existing layer and comparison-grid checks. Not executed: no .NET SDK or Unity editor in this environment.
- Local Unity verification: open **Age of Conquest > Classic Terrain Comparison** in Play mode for each season. Inspect patches 9/10 and 9/11. In a real match with local art enabled, inspect sandy and rocky shores, shallow/deep boundaries, chunk seams, paused/reduced motion and strategic view. Compare existing catapult projectile sprites and their fallback markers, and check bird/stone shadows on water and slopes. Inspect shader/console errors and GPU timings. Use a paired CK capture before claiming native visual parity.
- Existing complete local terrain packs already contain both layer PNGs. Re-export only if missing or invalid; all previous complete local pack upgrades can be performed together at the end of 0.6.7.

## Open

Exact native shoreline mask/animation rules, wet geometry and shoreline occlusion, native wall/gate variants and layered architecture depth, arrow flight and action/impact timing, full contextual HUD, paired visual comparison and 20k full-render acceptance remain open. No campaign, HD or simulation changes.
