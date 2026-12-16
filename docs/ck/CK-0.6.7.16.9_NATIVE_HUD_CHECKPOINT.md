# 0.6.7.16.9 — Native Context Panels & Authoritative HUD

## Implementation

H01–H06 advance: audit both nine-slot empty menus, all 150 command declarations and 286 class contexts (26 value-row declarations, 17 classes with 70 default-command blocks / 122 command entries). Preserve declared order and source attributes without inventing class-inheritance or dispatch semantics. Shared command availability for render and pointer dispatch; source inventory geometry, separate commander and roster health, four combat values from the authoritative equipped attack/defense band, owned recruitment queues, debt, loyalty and holder summaries; visible Teuton camp markers. Five new source stat textures (397/397 decoded and hashed; 392 previous images byte-identical), clean Fidelity export verified (75 body / 61 shadow atlases). Source MinimapEmptyColor is documented, not assigned an unproven runtime role. 263/263 Python tests across 28 suites; ten new NUnit cases authored, not run. C03 historical full offline verification retained; changed HUD/Fidelity exports reverified. All 36 runtime acceptance gates remain open.

- H01: Audit empty menu positions and metadata, not a reconstruction of dynamic command inheritance. Main HUD shares availability checks for recruitment, attach/detach and pointer capture; target-specific tactical/transport validation remains authoritative in simulation. Existing command shortcuts and bottom-bar layout deliberately retained.
- H02/H03: Use source inventory origin (504,2), 70×76 displayed cards with six-pixel spacing and four value rows; clip to 80px bar. Separate individual/army health, authoritative equipped attack and typed defense; hero average food from current controlled food-bearing selection, not inferred original `SelAvgFood()` engine internals. Long names and status use the former inventory strip, a deliberate adaptation. Owned service/settlement/ship queue and holder counts do not disclose remembered live stock or HP. Five source stat graphics: attack, piercing, defense, loyalty, army health. Older packs use text fallback.
- H04: Plot currently visible Teuton camps, retain fog and exact existing minimap footprint. Source `MinimapEmptyColor=15817` (RGB555 123,115,74) recorded without guessing its runtime application. Source palette and display rule unresolved.
- H05: Retain raw hotkey/tooltip/command metadata; do not activate unverified hotkey bindings. Exact APF font and IDC mapping remain open. Roman attach and mule art missing in current export; fallback preserved.
- H06: Seven screen dimensions, both factions, tested by authored geometry cases; additional reference coordinate, hero roster health and equipped combat-band cases. No Unity execution or actual DPI/screenshot verification.

## Verification

- 263/263 Python tests, 28 suites; two new tool tests.
- Fresh HUD export: 397 PNGs decoded and checked against manifest SHA-256; 392 previous PNGs byte-identical. Five additions are 18×18.
- Fresh Fidelity export: independent verifier confirms 75 body atlases / 7,791 frames, 61 shadow atlases / 8,893 frames, 111 HUD textures.
- Original source audit: 286 parsed class declarations, zero parse errors; 150 command declarations; two 9-entry empty-menu layouts; 70 default-command blocks, 122 command entries. No original executable run.
- Ten authored NUnit cases are not executed. Unity and .NET not available in this environment. No claim of compilation, FPS or 1:1 visual acceptance.

## Owner update

Update local `hud` and `fidelity` packs because their shared exporter dependency changed. Other packs are unchanged. Keep Classic-only scope, 13/22 preview candidates, Adventure deferred, HD blocked. H01–H06 remain partial: exact context ordering, full native panels and holder window, missing command art/semantics, minimap palette, APF/IDC bindings, actual layout/interaction comparison. C03 offline complete; runtime gate open. All 36 runtime gates remain open. Next concentrated work: source context ordering and original UI behavior where verified, then remaining terrain/environment and gameplay-dependent blockers.
