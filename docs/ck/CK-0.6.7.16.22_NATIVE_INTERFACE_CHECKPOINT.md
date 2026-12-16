# 0.6.7.16.22 — Native Visual & Interface Completion

Base version: 0.6.7.16.21. Candidate; runtime acceptance remains open.

## Implemented

Core Classic priority: H02/H04/H06 advance. Restore source settlement value0–3 rows (population, gold, food, loyalty), source Wagon value2/value3 cargo rows, and actual selected local inventories rather than unrelated home stocks. Render bounded read-only holder portraits and the selected service's queue head with count and remaining time; do not reveal foreign or remembered inventories. Owner-validated occupant accessor preserves simulation identity. Use source main portrait, holder and right-edge frames plus the health icon, retaining older-frame fallbacks; crop native 1600px strips at the reference pixel scale, stretching only beyond their source width. M opens a fixed right-hand minimap derived from the 273x292 source dialog and 256x256 client, with close button, camera dragging, input interception and shared fog-filtered map texture; embedded view remains available. Authored maps use a 256px maximum texture (generated maps 96px), a seasonal palette from decoded terrain VQ mean colors, and skip redundant refreshes while the tick/fog revision is unchanged (4Hz cap). Source minimap.pak has an unresolved LZSS container; palette and fixed positioning are explicit adaptations, not a decoded native minimap. Source audit verified nine class records, two infobar layouts, 48 seasonal terrain records (45 runtime colors; invalid terrain neutral), and seven new HUD textures; 445 previous textures byte-identical (452 total, within runtime limits). 316/316 Python tests in 37 suites; 16 additional NUnit cases authored and one existing garrison case strengthened, not executed. No Unity/.NET/shader compilation, visual capture or 20k benchmark. No vegetation, water animation, world fog blend or building sprite changes. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred and Remastered HD blocked.

## Source-backed geometry and policies

- `INTERFACE/INFOBAR/INFOBAR_GAUL.INI` and `INFOBAR_ROME.INI`: value icons at x=353, y=3/22/41/60; holder and queue start x=504; 70px source cards. Existing embedded minimap reserves part of the holder area; up to six cards, read-only, with an overflow count. The selected service shows only the front recruitment job, not the complete queue. Original holder ordering, grouping, scroll and selection interactions remain unresolved.
- `BaseTownBuilding`, `BaseVillage`: population, gold, food, loyalty; `Outpost`, `BaseShipyard`: gold, food, loyalty; `Wagon`: rows 2/3 are gold/food; `Trader` and `ShipS` inherit Wagon. Enemy/remembered panels never read local or live foreign stock to fill their missing values. Population growth limits are not hard capacity.
- `INTERFACE/COMMON/MINIMAP.INI`: 273×292 dialog, 256×256 client; fixed top-right placement is a modern adaptation, M and X close/open as documented. Existing embedded minimap retained. Both use a shared north-up texture and the expanded view uses the camera footprint instead of allocating a second texture.
- Terrain `TERRAINS.XML` points to separate minimap BMP names. Their `minimap.pak` is LZSS and has not been decoded. The new seasonal swatches use arithmetic mean RGB of the terrain VQ pixels, not original minimap BMP pixels. Invalid ID 15 and unknown IDs deliberately use neutral gray.
- The seven additional local-only HUD textures derive from the two main frames, two holder frames, two right-edge frames and `HEART_ICO.BMP`. Original BMP transparency keys are applied consistently with prior exporter conventions. Original art is not bundled.
- Authored minimap maximum 65,536 texels, approx. 1.0 MiB for two Color32 buffers plus Position samples (assuming 8-byte Position) and a 256 KiB base GPU texture. Refresh is capped at four times per second; markers may lag by up to a refresh interval. No measured performance result.
- World fog, terrain renderer, water animation, vegetation timing, combat and economic simulation are otherwise unchanged.

## Verification

- 316 Python tests passed across 37 suites (including mocks for acceptance tools; those are not actual Unity or managed test executions).
- Source audit: 9 class records, 2 layouts, 48 seasonal layer records, 45 non-invalid runtime color matches.
- 7/7 PNGs matched decoded source pixels; 445/445 previous PNGs byte-identical. 452 total HUD textures, 1,922,755 non-font pixels (under the 2,000,000 cap).
- 16 additional NUnit cases authored; one existing garrison case extended. Not executed: Unity and .NET tools unavailable.
- 0/36 runtime acceptance gates closed; 29 partial, 1 offline complete (C03), 4 verification advanced, 2 other open (A06 deferred, V05 open). No HD/Adventure implementation.

## Owner installation

Regenerate only `hud`:
`py -3 tools/manage-ck-local-art.py update --source "$ck" --pack hud`

Then run `py -3 tools/run-classic-acceptance.py --tests-only` and test M, X, dragging, settlement and cargo panels, selection/ownership changes and a full-HD/ultrawide display. For visual acceptance compare actual CK and Unity screenshots on the same map/season and configuration.

Evidence: `CK-0.6.7.16.22_NATIVE_INTERFACE_EVIDENCE.json`.
