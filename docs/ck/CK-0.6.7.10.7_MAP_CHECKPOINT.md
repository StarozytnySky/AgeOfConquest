# 0.6.7.10.7 — Native Fortifications, Navigation & Scenario Integration (candidate)

## Source findings

Base: 0.6.7.10.6. Reference: original Celtic Kings: Rage of War only.

The local mask lattice is 128 x 128, step 16 source units, low-bit-first. The best of 72 orientation/origin hypotheses for each of the six Riverside gates uses inverted local Y. The fixed candidate rounds each source anchor to the nearest 16-unit cell, with ties down, and maps the mask around its center. Tested against all 22 strategic maps:

| Class family | Objects | Candidate samples | Overlap | Exact objects |
| --- | ---: | ---: | ---: | ---: |
| Walls | 1,861 | 170,522 | 169,524 | 1,693 |
| Gates | 423 | 76,282 | 75,810 | 337 |
| Towers | 2,300 | 132,488 | 131,665 | 2,007 |
| Total | 4,584 | 379,292 | 376,999 | 4,037 |

99.40% of candidate samples coincide with set map pass bits. Counts include samples shared by multiple objects; these are not unique cells. Three Riverside Roman gates match all 702 samples; the three Gallic gates match 397/415. All 16 source gate classes declare three type-10 points, identical across their three seasonal definitions. The source scripts establish a 350-source-unit automatic look radius, 500 ms polling, ten-second manual overrides and a 180-second elimination timeout. Script hashes and original declarations are in the companion evidence.

**Limit:** overlap does not establish exact dynamic panel ownership. Map bits can also come from terrain, other fortifications and decorations. Do not remove any original pass bits from this result or claim native gates can open. Closing/opening panel masks, unit-occupied-cell behavior and source exit rules require paired evidence.

## Source implementation

- `NativeWorldAssembly.ProjectFortificationMaskCandidate` exposes the explicit projection into fine world-row-major cells. The optional local footprint pack contains 36 checksum-verified raw masks; it is generated from the owner's original installation, not distributed. Custom Map has an eleventh preview layer, green for overlapping candidate bits and orange for absent bits. It does not modify simulation.
- `NavigationGrid.ReplaceDynamicFootprint` is an internal deterministic multi-cell ownership primitive. Separate legacy occupancy and reference counts preserve static bits and overlapping owners; duplicate cells are deduplicated and invalid input fails before modification. Route caches invalidate once per effective footprint change. The primitive is not yet attached to authored gate orders.
- Riverside now validates the declared Elimination rule, start map/player, season, human/AI slot controls, nations, no predefined allies, no bonus and no explicit AI name. Initial camera uses the Roman slot source start (7239,1691), with Gaul slot (1219,3179) preserved. Home recentering still uses the home fortress. Existing runtime elimination implementation is selected explicitly; no new native VS interpreter is claimed. Fog remains a preview override, relations/difficulty/AI/start-army semantics remain open.
- The all-map audit finds 113 selectable slots, 17 human-only, 104 unique candidate owner homes, and 96 unique candidate homes matching the declared race. Owner code = slot + 1 is not a universal mapping. Normal Custom Map launch stays disabled, and only Riverside remains eligible for the experimental preview. Random Map is unchanged in behavior.
- Gate HUD reports the blocked collision state and disables open/close commands; the existing authoritative queue guard remains in force.

## Local verification

From project root, PowerShell:

```powershell
$ck = "D:\\Steam\\steamapps\\common\\CK_RageOfWar"
py -3 tools/inspect-ck-native-scenarios.py --source "$ck" --output "native-scenario-review.json" --footprint-pack "LocalClassicArt/native-footprints.json"
```

The outputs are exclusive-create; use new filenames or move existing output aside first. The local-art directory must exist. Keep the pack and generated report local; the project release contains no original raw masks. In Strategic Game > Custom Map, select Riverside, choose `Fortification mask candidate (local pack)`. Check overlap and compare with the raw pass-mask and topology views. Launch the development preview and check the initial camera and disabled gate commands; check Random Map gate actions have not regressed.

## Verification

164 Python tests across 17 suites passed (five new). All 22 original maps and 36 fortification classes were audited; 72 hypotheses per Riverside gate were evaluated. Four NUnit tests were authored (projection, scenario start/admission, atomic overlap, legacy overlap); they were not run. No .NET/Unity compiler or original runtime available. Actual UI, route cache behavior under gameplay load, gate panels and full scenario behavior remain unverified. A01–A05 partial; A06 deferred; 0/36 accepted, 11 partial, 25 other open. Remastered HD blocked.

See `CK-0.6.7.10.7_MAP_EVIDENCE.json`.
