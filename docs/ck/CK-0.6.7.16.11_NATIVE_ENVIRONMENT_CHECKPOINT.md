# 0.6.7.16.11 — Native Terrain & Environment

Candidate based on 0.6.7.16.10. Exclusive source: Celtic Kings: Rage of War. No Remastered, Adventure, or generated-map redesign.

## T01 — Terrain transitions

All 56 original 64×46 masks examined, 224/224 corner polarity checks agree with TL/TR/BR/BL black coverage. The 512 compatible rectangular neighbor pairs contain unequal boundary pixels (maximum delta 255); this does not prove a defect in the original engine. F12 toggles an authored-only diagnostic: fade to bilinear shared-corner coverage over the outer eighth of each patch, normalize weights for distinct source layers, and retain the original mask samples in the interior. This changes the provisional compositing equation, not the texture assets or simulation. Default is off. CPU reference tests exhaustively compare shared edges on a three-layer lattice; they are not GPU tests.

## T02 — Shoreline

Use layer 14 (Roman roads) as land and reject invalid layer 15 for wave-band previews. All 22 original authored scenarios checked: 1,724,950 interior corner patches, 33,350 previous shallow/land matches, 33,376 corrected, 26 newly included, none removed. Deep/land remains 486. Source water strips, 5 FPS candidate and 4-second wave phase remain unchanged and uncalibrated. No collision, hydrology, terrain geometry or navigation changes.

## T03 — Decoration motion

Source OakStump is a CVXItemHolder derived from BaseWell, with one seven-row body, an idle-to-idle 1400 ms declaration and no shadow layer. Add seven exact decoded crops to the existing optional motion atlas; runtime samples at 200 ms per row as a presentation candidate, not an established engine trigger. The old schema 10 (24 rows) and new schema 11 (31 rows) both load. Row counts resolve by object ID, not absolute atlas offset. Reduced-motion/remembered objects freeze at row zero; unexplored objects remain hidden. No item-holder mechanics changed.

Clean exports in spring, autumn and winter: 195 static bodies / 125 shadows / 80 fish rows / 31 motion rows each; zero unsupported selected variants. All 93 motion crops match decoded source RGBA and anchors; 72 previous motion crops retain identical pixels and anchors. All 18 static/shadow/fish files match the clean 0.6.7.16.10 exports byte for byte. Motion atlas remains 2048×2048 (16 MiB RGBA32) per loaded season. Three wrecks have declared 1000 ms timelines but require correct layered reflection/shadow composition; trees/crops have mismatched timeline metadata and remain static.

## T04 — Environment evidence

F8 captures sampled weather, minute, daylight, wind, reduced effects, bright mode, precipitation visibility and F12 mode. Distinguish AoC weather/day/night options from native terrain light. Fogs is a CVXDecor with two 1500 ms animations, Watersteps a CVXFeedback with an 800 ms animation; these do not establish fog-of-war, precipitation or triggering semantics. None of the 48 seasonal minimap bitmap references resolved by basename in the two inspected packs. No guessed palette or lighting formula added.

## Verification

269/269 Python tests across 29 suites; 13 new NUnit cases authored but not executed. Unity, .NET and shader compilation unavailable in this environment. No paired live screenshots or runtime acceptance. C03 historical offline completion retained; changed native-decor exports independently rechecked. All 36 runtime acceptance gates remain open.

Reproduce the source audit (original archive/extracted local game only):

```powershell
py -3 tools/inspect-ck-terrain-boundaries.py --source "$ck" --output "native-terrain-boundaries.json"
```

Refresh only the changed local art packs:

```powershell
py -3 tools/manage-ck-local-art.py update --source "$ck" --pack native-decor-spring --pack native-decor-autumn --pack native-decor-winter
py -3 tools/run-classic-acceptance.py --tests-only
```

Compare the same authored shoreline with F12 disabled/enabled, Ctrl+F10 shore preview, F9 candidate light and F11 raw light. Use F8 for paired captures, and compare the oak stump while visible and remembered. No original game graphics are distributed in the update.
