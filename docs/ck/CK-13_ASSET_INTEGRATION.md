# CK-13 — Classic Gameplay & Asset Integration (0.5.9)

Base: 0.5.8. Source implementation; not a runtime acceptance release. Exclusive reference: original Celtic Kings: Rage of War. Full regression and performance tests are deferred at the user's request.

## Local art

Run `py -3 tools/prepare-ck-extra-art.py --source "D:\Games\CK_RageOfWar" --output "LocalClassicArt/supplement"` from the project root. Input requires original assets.pak, data.pak and rle.mmp. Export refuses existing output and publishes atomically. Previous local packs are unchanged. Built players require the same pack in their persistent data directory. No native art or scripts are included in release archives.

- 35 visual IDs: 7 animated unit classes (four wildlife species, GGhost, two ships), Catapult, 24 seasonal/national service building cards, 3 seasonal ruin cards. 52 clips, 2,982 frames/cards. Buildings are static first-frame layer compositions; AS covers spring/summer/autumn for these structures. Tavern art is shared by the nations in the source.
- Compact kind-1 palettes are accepted only with exact declared length and valid indices; kind-2/team and kind-4/shadow validation remains strict.
- Existing streaming queue and instanced depth renderer are reused. The optional supplement has a separate 272 MiB RGBA budget; all exported atlases total 265.25 MiB nominal RGBA32 if resident simultaneously, not measured VRAM. Existing unit budget remains 320 MiB. No new Unity dependency. Missing clips retain existing fallback representations. Source sprites have provisional 44 pixels/world-unit; bird altitude and surface anchors are not calibrated.
- Catapult build progress maps to the native construction rows. Idle uses a static sample of the directional fire body; fire uses available source rows despite XML discrepancy. Ship attack clips use idle when no body attack clip exists. Native reflections, additional shadow layers, original ritual effects and exact animation/occlusion remain open. Neutral labels are retained.

## Gameplay

- Neutral wildlife now chooses bounded deterministic local movement. Deer flee nearby threats, wolves follow their seeded pack leader, birds roam above land/water. These are source-guided approximations, not a port of native AI. Neutral records remain outside player population; release does not spawn a presentation corpse. Native predation and flight/landing transitions remain open.
- The original COMMANDS.XML and CREATE_*_BOAT/MULE_{SMALL,BIG,VERIFY}.VS scripts contain loaded carrier requests for 250/1000 food/gold and minimum transport stock 100. Loaded creation commands now check ownership and available stock again at execution; successful creation transfers cargo from the local inventory. Existing cargo limits are preserved. The underlying engine functions are unavailable; partial loads and no extra creation fee are provisional, not verified original rules. Previous empty-mule recruitment and optional scenario boats are unchanged. Independent ports, automatic selection/exit movement and exact placement remain open.
- Select own settlement for Food mule / Gold mule; own operational shipyard for Food boat / Gold boat. Click for 1000, Shift-click for 250. Existing land/water cargo transfer orders remain available.

## Verification and open gates

Offline: 19 importer, 8 architecture and 9 unit exporter tests passed (36 total); 52 PNG/JSON pairs checked for bounds, hash, timeline and nonoverlap; all 2,982 crops matched fresh source decoding/composition using the same decoder. This does not independently validate the original executable's pixels or Unity runtime. Two NUnit cases were authored (deterministic wildlife and loaded mule conservation); not run. Unity/.NET compilation, game execution, visual parity, 20,000-unit benchmark and full tests are not performed. See accompanying SOURCE_EVIDENCE JSON for source hashes and atlas counts. Remaining implementation includes independent ports, exact city layouts, quest-item effects, other services, diplomacy negotiation, wider shared control, full AI, native score and formation bonus arithmetic. Do not equate asset decoding with 1:1 gameplay acceptance.
