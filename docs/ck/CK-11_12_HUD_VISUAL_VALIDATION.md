# CK-11/12 — Classic interface and visual validation (0.3.4)

## Reference and scope
CK-01 documented INFOBAR and CMDBAR in the supplied original Celtic Kings archive: a contextual top information bar and a bottom command bar (1024×53 reference rectangle). CK-02 documented group shortcuts Ctrl+1–9 / 1–9. The 80/60 nominal pixel bar heights, original independent icons, colors and responsive layout are implementation choices; no pixel-exact claim. No Imperivm material or extracted original art is distributed.

## CK-11 implementation
- Retained UI Toolkit top and bottom bars; one shared pixel layout used for hit testing, strategic fitting and drawing. The icon strip has four prototype recruitment actions, select all, focus, map, territory, diagnostics and capture. Commands dispatch only after press and release in the same slot. HUD blocks world pointer commands. No action on gaps.
- Single/multiple own unit selection reports aggregate prototype HP; known settlement clicks show the known owner and last-seen status. Global stocks are explicitly marked prototype, not settlement inventories. Fog remains authoritative.
- Ctrl+1–9 stores stable unit IDs; 1–9 recalls living eligible units, pruning dead IDs. Groups reset on a new match and are not hero squads. Recruitment moved from number keys to the strip.
- Existing F5/F6/F7 developer shortcuts and WASD remain temporarily; F8 is capture. Classic diplomacy, command queue, attack-move, capture orders, transport, hero inventory and local resources require CK-13. Buttons are routed by existing game input (not a full accessibility/focus-navigation UI).

## CK-12 measurement
Use Unity → Age of Conquest → Open Main Menu → Play. Select Continent, seed 1729, Medium, Summer/Clear, fog off for comparison. Move to a representative area, press F8, then find the path logged as `AOC visual capture requested`. PNG is requested at end of frame; JSON is sampled during LateUpdate. Confirm both files exist; screenshot capture may fail on some platforms. Capture a tactical and strategic view; do not resize while capturing. Use consistent 1024×768 if supported, then 1920×1080.
JSON includes resolution, tick, seeds, fingerprint, projection axes, camera parameters, nominal card heights and HUD heights. Nominal card heights are geometry extents, not measured opaque sprite silhouette. The report does not infer actual original-game measurements.

From a real original-game capture manually measure two ground vectors representing equal-length perpendicular edges with consistent +X/+Z directions. Convert screenshot Y down to Y up by negating dy. Record width/height, top/bottom HUD heights and `axisX`, `axisZ` objects containing x/y. Do not assume arbitrary edges are equal. Save as `reference.json`. Run:

```
python tools/compare-ck-capture.py reference.json path/to/capture.json
```

The tool compares relative axis lengths, angle, headings and HUD fractions; no threshold automatically declares parity. For a useful visual comparison inspect also unit footprint/height ratios, settlement silhouette, terrain color, overlapping trees/units/buildings, readable labels, fog privacy and whole-map fit. Save paired captures and record observations per item. Original-game screenshots remain local reference, not redistributable assets. Map scales and sprite silhouette require separate measurement; no matching seed or layout is assumed. The first 45-degree camera remains provisional.

## Acceptance and limitations
Run Unity EditMode `ClassicBattleLayoutTests` (11 cases), full EditMode/PlayMode, exercise commands at 1024×768 and 1920×1080, confirm press/release outside cancels, selection never issues orders through HUD, control groups restore survivors, pause suppresses actions, fog hides unknown sites and both bars leave room in strategic view. Compare 20k/50k render workloads; per-frame selected HP aggregation and UI batching need profiling. Original game runtime and Unity are unavailable in authoring environment: exact visual fidelity, screenshot capture, new HUD and tests remain unverified. CK-12 acceptance stays open. Next CK-13 local economy and gameplay parity; CK-14 runtime optimization.
