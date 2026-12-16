# Classic Maps, Architecture & World Fidelity — 0.6.7.16.36

Base: 0.6.7.16.35. Exclusive reference: original Celtic Kings: Rage of War.

## Implementation and evidence

A01/A02/A03/A05: map exporter and verifier now preflight original object IDs, class names, inclusive coordinates, signed Int32 attributes, settlement identity/hierarchy and XML size, before creating a catalog that the runtime cannot parse. The original 22 strategic BFHPs from CK_RageOfWar.rar were independently extracted and re-exported to a temporary catalog: 550 payloads, 132 grids, 13,667 objects and 1,164 settlement records verified; all passed. A04/A05: source service classes now select all 12 exact architecture slots, rather than the founding civilization of the enclosing settlement; The fall of Avalon contains GDruidHouse (source object 710, settlement 1, RTownhall). The same source map has 576 mixed-style wall/gate/tower records; fallback fortification art now preserves the source class civilization (directional atlas already used exact slots). Only a bound primary village center can override a settlement's native body, not another member object. C02/T03: native decoration, village label, shadow, motion, vegetation, wreck and fish crops use their own pack scale with the existing visual scale; current exporters all declare 44 px/world-unit, so this is a consistency guard, not new camera calibration. No source media, LocalClassicArt, map admission, gameplay or static collision bits changed. 348/348 Python tests across 39 suites passed. 25 NUnit cases authored (24 architecture cases and one managed-compatible primary-center case), not executed; Unity/.NET unavailable. V01 and --final remain passed only on the owner-reported 0.6.7.16.32.3 baseline. All 36 formal current-candidate gates remain open; 29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open. 148 partial core command implementations, zero missing, two Adventure deferred. Exact gate animation/static collision ownership, terrain transitions, vegetation playback, camera calibration, map admission and runtime fidelity remain open. HD remains blocked.

### Actual source map audit

The original 22 strategic map containers were extracted from the `Scenarios` directory of the supplied `CK_RageOfWar.rar`. Adventure and Packs archives were excluded. The modified `prepare-ck-maps.py` exported all 22 to an isolated temporary directory and its `verify()` function completed successfully. No source assets are included in this release.

| Map | Original object records | Settlement records |
|---|---:|---:|
| Ascendency.bfhp | 296 | 44 |
| Battle for Stonehenge.BFHP | 956 | 67 |
| Four kingdoms.BFHP | 582 | 41 |
| I of the sea.BFHP | 645 | 48 |
| Island chaos.BFHP | 561 | 52 |
| Island troubles.BFHP | 1119 | 138 |
| Islands war.BFHP | 524 | 53 |
| Mountain Battlegrounds.BFHP | 450 | 64 |
| North and South.BFHP | 524 | 41 |
| River of Teutons.BFHP | 424 | 47 |
| Riverside.bfhp | 274 | 12 |
| Shattered lands.BFHP | 613 | 66 |
| The Teuton Sun.BFHP | 1210 | 134 |
| The battle for survival.BFHP | 518 | 54 |
| The cross shaped islands.BFHP | 1139 | 36 |
| The deadly triangle.BFHP | 437 | 37 |
| The fall of Avalon.BFHP | 1359 | 36 |
| The mountain wall.BFHP | 519 | 54 |
| The northern coast.BFHP | 334 | 43 |
| Trial of heroes.BFHP | 527 | 48 |
| Volcano.BFHP | 168 | 12 |
| X marks the spot.BFHP | 488 | 37 |

| **Total** | **13667** | **1164** |

The source audit found 1 service and 576 wall/gate/tower records whose class civilization differs from the primary class civilization of the enclosing settlement. All are in `The fall of Avalon.BFHP`. This comparison is source metadata evidence, not proof that the map is admitted or playable. All 316 source village records matched their primary class; the new bound-primary guard is a defensive fix for additional records, not an observed vanilla map error. Current local exporters agree at 44 pixels per unit; no arbitrary camera scale or native shadow offset was introduced.

## Verification

- Python: 348/348 across 39 test modules, including two new map validation cases.
- Source map export and checksum verification: 22/22, 550 payloads, 132 grids.
- Authored 25 NUnit regression cases (14 exact service slots, 10 fallback styles, one primary-center binding case); not executed here.
- Unity/.NET not installed. No claim of successful C# compilation, native match launch or visual parity for this candidate.
- No changes to map admission policy, source pass grid, dynamic gate ownership, original art, generated maps or gameplay rules.

## Next candidate

Continue source-backed terrain/world presentation, remaining gate and architecture layers, and camera/terrain calibration only with supporting evidence. V01 rerun, V02 paired visual comparison, V03 full GPU benchmark, V04 runtime memory and V05 remain open; HD and Adventure remain deferred.
