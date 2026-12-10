# RTS-02.2 — Strategic World View (0.1.9)

## Implementation
- Space switches instantly between the existing classic tactical view and a map-fit view; exact current tactical focus/zoom are restored. Home or F return to tactical view and center on the fortress or selected units. Pan/scroll are locked in overview to preserve the entire map. The classic 60°/45° orientation stays fixed.
- The fit projects the map rectangle onto camera axes, adds world padding and reserves a normalized safe rectangle below the temporary HUD. Resolution changes refit and cancel in-progress selection. No changes to the fixed-tick clock or orders.
- The overview aggregates living units into 8-world-unit buckets by faction, with a centroid, selected count, and lowest stable ID. For the existing 96×64 map, there are at most 234 unit buckets; this includes the positive boundary cells. These are temporary visual groups, not permanent squads.
- A single reusable mesh has four material batches (player/opponent/selection/neutral); army diamonds, selection outlines and settlement squares reuse the existing materials. Detailed GameObject models or ECS render entities are hidden in overview. ECS presentation entities are switched via SetEnabled, which can incur structural changes during transitions; this needs profiling. Terrain, obstacles and settlement geometry stay visible.
- Buckets/mesh refresh when tick, selection or viewport changes. Aggregation is O(unit slots + cells); no per-unit visual object creation in overview. Hover reports group count. LMB selects a whole friendly bucket; drag selects displayed marker centers, Shift adds. RMB on a hostile marker attacks its lowest-ID living representative, otherwise orders formation movement on the ground. This is not yet a full group-vs-group combat system.
- The renderer reads the same authoritative Match; switching modes cannot change combat, AI, economy or the tick rate. Fog-of-war and territory overlays are deferred; the current prototype has no fog.

## Validation
1. Run the existing verification script (Unity and .NET 10 required). Expected 59 EditMode and 19 PlayMode cases. New synthetic aggregation cases do not spawn a 20k/50k simulation.
2. Start a game through `play-menu`. Press Space, check all ground corners and settlements at 4:3, 16:9, ultrawide and window resize. Check marker and text readability. Press Space again and compare pose/zoom; check Home/F and drag cancellation.
3. Click friendly markers, shift-add, drag across multiple markers, press Tab and check selection highlights/counts. RMB on open ground and enemy markers; verify units obey on returning to tactical view. Check overlap behavior and avoid clicking through HUD.
4. Observe tick progression and ownership changes in overview. Pause/resume, restart, return to menu and start again. Repeat using both rendering backends. Verify hidden ECS entities and GameObjects, and absence of unexpected logs.
5. Profile mesh update, main thread group reads and mode-switch costs. Test current supported stress counts, and repeat with 20k/50k once Match storage/map limits are removed. Check GPU draw calls and memory; four material batches are not a guarantee of four actual draw calls in every render pipeline.

## Open limits
Unity runtime, actual visual quality and performance have not been verified. Fixed two-faction bounds and 5k benchmark cap are unchanged. Marker overlap, adaptive grouping on larger maps, fog, territorial overlays, stable army objects and optimized ECS visibility transitions require further work. RTS-02.3 is next (world dimensions/chunks); RTS-14 remains the real 20k active-unit performance gate.
