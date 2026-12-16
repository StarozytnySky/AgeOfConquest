# 0.6.7.10.3 — Native World Assembly, Terrain Chunks & Topology (candidate)

## Scope and implementation

Authored Custom Map remains the priority. Random Map, campaign and the original local art packs are unchanged. This release adds the bridge from verified native data to projected, indexed world records, not a fully playable original match.

- `NativeWorldSource`: typed settlement resources, population and capacities, object health, direction, cave destination-set reference and immutable raw XML attributes. Preserve original IDs, class variants and owner codes; never convert absent values into generated defaults.
- `NativeScenarioMetadata`: validate `game.xml`, `map.xml` and all 16 player declarations through the checksum-gated local catalog. Retain raw game/exploration rules, color, AI and relations. Two inactive player records in North and South have off-map coordinates (three coordinates total); retain them. Active Human/Both starts must be in bounds.
- `NativeWorldAssembly`: deterministic centered X/Z conversion, stable object lookup, settlement membership and unique primary anchors. Categorize all 173 distinct case-insensitive source classes found in the 22 maps; category recognition is not native behavior or art coverage. Keep the original class name and raw data even when a class is not recognized in future maps.
- Original 32 wall/gate class type-7 connection offsets, including asymmetry, are checked against the original class and entity definitions. Only exact, unique tower matches within the same settlement are resolved. No nearest-neighbor snapping, inferred walls or generator substitutes.
- Engine-independent `BuildTerrainChunk`: native height-grid resolution (500 mm at the diagnostic scale), raw height, light, terrain/transition IDs and shared vertices on chunk edges. Callers must explicitly provide height scale and zero. Source far boundary repeats the final sample; native edge interpolation, rendering and height calibration remain open.
- Conservative diagnostic ground navigation uses the existing 2 m `NavigationGrid`: any underlying bit 1 or water ID 12/13 blocks a coarse cell. Fine source-space query preserves 16-source-unit resolution. Neither is a validated native dynamic navigation model; no gate clearing, unit clearance or ship routing is inferred.
- The Custom Map browser validates all 25 source payloads per map when assembling; it now has topology, coarse land navigation and source-resolution land mask previews in addition to the previous seven modes. Topology shows source points, unresolved endpoints and categorized objects. This is diagnostic 2D presentation, not the native isometric world.

## Projection policy (not native calibration)

64 native coordinate units = 1000 simulation millimeters, with native X increasing toward +X and native Y increasing toward -Z. This scale is chosen to align the source 16/32/64 lattices with the existing engine grid and to fit all 22 maps into `WorldLayout`. It is independent of the existing provisional combat reference-unit conversion. Do not equate the two or ship this as the original scale. For a small 8192 map it gives 128 m × 128 m; normal 256 m square; huge 512 m square. Height scale, height zero, native coordinate projection and sprite scale need paired comparison with original CK before gameplay use.

## Source verification

The 22 original BFHPs were reread and all 550 original extracted payloads compared byte-for-byte. Independent audit verified all 32 numeric wall/gate offsets against original `data.pak` and `assets.pak`.

| Metric | All maps | Riverside |
|---|---:|---:|
| Objects | 13,667 | 274 |
| Settlement elements | 1,164 | 12 |
| Unique primary anchors | 1,164 | 12 |
| Wall/gate endpoints | 4,568 | 100 |
| Unique exact tower joints | 4,439 | 97 |
| Unresolved endpoints | 129 | 3 |
| Conservative 2 m land cells | 434,176 | 4,096 |
| Clear conservative cells | 205,783 | 781 |
| Source-resolution land samples | 27,787,264 | 262,144 |
| Clear source-resolution land samples | 18,412,146 | 128,335 |

The Riverside coarse land view admits only 19.1% of its cells vs 49.0% of fine samples under the same tentative pass/water interpretation. This demonstrates that simply reusing the 2 m mask as authoritative native pathfinding loses corridors. The difference is not a measured gameplay path failure or a confirmation of native mask polarity. The unresolved joints are not moved. Object owner codes, such as 15/16, are not treated as player slot indices. In Riverside the authored Roman town belongs to code 1 and the Gaul town to code 2 while player XML IDs are 0 and 1; general mapping remains to be established.

Reproduce independently from installed CK and the existing verified local map pack:

```powershell
py -3 tools/inspect-ck-native-world.py --pack "LocalClassicArt/maps" --source "D:\Steam\steamapps\common\CK_RageOfWar" --output "native-assembly-report.json"
```

See `CK-0.6.7.10.3_ASSEMBLY_EVIDENCE.json`. No original BFHP, raw XML, texture or binary data is included in the release; the report contains aggregate counts, class identifiers and checksums. Existing schema-1 local packs require no reimport.

## Verification and admission

150 Python tests across 15 suites passed; three new regression cases cover fine/coarse navigation and the offset table. One dependency-negative test initially failed because the test runner had added Pillow to PYTHONPATH; rerunning the suite in its normal environment passed all four cases. Five new NUnit cases authored (source identity/economy, exact/ambiguous joints, fine/coarse navigation, terrain chunk boundaries and scenario declarations). .NET SDK, C# compiler and Unity unavailable; NUnit, C# compilation, shader and UI runtime are unverified.

Custom Map Start stays disabled. The authored data is **not yet passed to Match** and the chunk mesh input is not yet attached to the gameplay renderer. The existing Match constructor still generates home settlements, starting armies, infrastructure and neutral entities; this must be separated before selecting a native map. A06 remains deferred.

### Remaining A01–A05 integration gates

1. Calibrate native XY, height and terrain IDs/transition/decor/light response against original. Determine exact source owner codes, starting-game rules, item holders, cave links, and neutral behavior.
2. Build an authored terrain renderer from the chunk input with original terrain textures, water, vegetation and building variants; use original positions, not procedural settlements.
3. Introduce a native navigation resolution/footprint contract shared by simulation and renderer. Distinguish dynamic gate footprints from immutable terrain; preserve fine passages and naval routing.
4. Implement a separate authored Match initialization path, stable source-to-runtime IDs, original population/resources, ownership, unit spawning and neutral entities. Do not call generated setup or create placeholder cities.
5. Connect frontend Start/restart to the authored identity only when supported scenario rules are enforced; run Riverside end-to-end before expanding. Keep human-only restrictions and failure handling.
6. Only after authored integration, adapt the random generator to verified source layouts.

A01–A05 remain partial, A06 deferred, all 36 visual acceptance cases remain open. No campaign work or Remastered HD admission.
