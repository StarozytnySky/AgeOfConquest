# RTS-02 foundation closeout — source audit (0.2.12)

Scope: source review of the world-generation composition and integration, navigation/placement boundary, initial territory accounting, fog/strategic view, chunk streaming and environment contracts; targeted fixes in this delivery. This is not a full runtime/performance/security certification. Previous stage documents retain their test evidence and limits.

| Area | Source foundation | Outstanding risk / action |
| --- | --- | --- |
| RTS-02.1–02.2 camera/overview | Fixed orthographic rig, tactical/strategic transitions, grouped markers | Check actual aspect ratios, HUD exclusion and marker selection; no Unity visual review |
| RTS-02.3 world/chunks | Dynamic bounds, hierarchical navigation, dense unit store | Weighted coarse routing approximate; synchronous graph rebuild on obstacles, congestion and long-session allocations open |
| RTS-02.4–02.6 terrain/water | Seeded height field, seven topologies, separate water graph | Hydrology deliberately simple, no bridges/naval travel, coast geometry and actual slopes need visual verification |
| RTS-02.7 forests | Isolated tree obstacles and instanced LOD | Entire logical vegetation and source matrices resident; no harvesting, production art, indirect rendering |
| RTS-02.8 settlements | Configurable count, clear pads, shared dry component | Legacy first five use older spacing/placement; neutral count can fall short; cross-island settlements deferred; balance warnings not proof |
| RTS-02.9–02.10 territory/roads | Stable regions, owner revisions, connected transport tree, weighted navigation | Fixed two-faction prototype; roads are grid-aligned, approximate global cost at large scale, actual caravans/bridges/ports not implemented |
| RTS-02.11 fog | Three states and visibility filtering | No terrain/obstacle LOS, remembered visual details and shader privacy require real runtime verification |
| RTS-02.12 environment | Deterministic weather/day clock, four fixed palettes | Shader/instancing unverified, no dynamic seasons or gameplay weather modifiers |
| RTS-02.13 streaming | Shared frustum, bounded mesh work, shared overlay and profiling counters | Mesh creation remains synchronous, vegetation buffers resident, frame budgets are counts not time; no measured CPU/GPU performance |
| RTS-02.14 validation | Composed static invariant checks, warning metrics, deterministic retries | Strict batch not executed; validator does not exercise hierarchical path progression, combat, AI or runtime rendering |

## Concrete fixes in this delivery

1. `Match.CreateWorldStress` referenced private `NavigationGrid.CellCount`; expose its read-only getter to remove the source-level accessibility error.
2. Extract starting formation positions into a common helper shared by Match and validator; prevents two divergent spawn layouts.
3. Replace raw procedural start with bounded validated composition, carry requested/effective seeds, and report actionable failures to the menu. Use effective seed for environment. Retain the old flat-reference path and cached direct restart.
4. Update HUD exclusion/strategic viewport for fallback seed line and prevent clicks on F7 diagnostics from issuing orders.
5. Update stale managed test gate (was 163 while 165 were authored at 0.2.11); expected after this stage 188. EditMode minimum 224, PlayMode 25 unchanged. Update Rider profiles and version files.

## Verification priority (not completed)

- **P0:** Install/restore pinned Unity and .NET dependencies. Build managed project and all Unity assemblies; run NUnit and PlayMode suite. Verify the generated-world stress fixture with both backends. Run the exact-seed sweep (`validate-maps 32 ... Dense` and `... None`) and retain JSON. Investigate hard rejects, verify failure UI and repeat map fingerprints.
- **P1:** Test actual all-family rendering in tactical and strategic view, repeated pause/restart and aspect changes, fog privacy and overlay/shader stacking. Validate road/shore/forest geometry and actual army starts. Tune fairness metrics against playtests; do not make playable maps invalid solely for asymmetry.
- **P1:** Profile generation (including retries), cached terrain and duplicate territory generation, CPU tick, GPU frame time, peak RAM/VRAM, fog refresh, pathfinding and 20k/50k full-world fixtures. Retain measurements; no performance promises before profiling.
- **P2:** Full dynamic resource distribution, logistics, transport, combat/LOS and formations in later stages; general terrain LOD, async mesh generation, indirect drawing and long-session memory optimizations in RTS-14.

All 14 RTS-02 source milestones now have implementations/foundations. Their runtime acceptance remains open. Next feature implementation: RTS-03 Units & Formations, while outstanding validation gates run in parallel on a suitable Windows/Unity environment. Original Celtic Kings-inspired camera and freely traversable land remain product constraints. Do not mark the 20k-active-unit target as verified.
