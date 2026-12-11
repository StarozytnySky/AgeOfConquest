# Validation and acceptance

Authoring environment: no Unity Editor, .NET SDK, C# compiler, or Windows runtime available. Tests below are authored, not executed. No player executable is included.

## Automated EditMode tests
Nine tests in `MatchTests.cs` cover initial state, tick-boundary recruitment, affordability/hero rules, invalid and foreign orders, map clamping, periodic production, neutral capture, enemy targeting/combat and repeatability with matching input.

Fourteen additional cases in `SimulationFoundationTests.cs` cover movement boundaries, stress scenario sizes, grid/full-scan equivalence, jobs/managed equivalence, native buffer growth and disposal. See `RTS-01_FOUNDATION.md` for the benchmark.

Ten additional cases in `NavigationAndEcsTests.cs` cover static routing, disconnected targets, cache eviction, Match routing, integer movement edge cases and ECS equivalence/lifecycle. Seven are shared with Rider; three require Unity.

## First local acceptance run
1. Import Unity project; verify Package Manager resolves all pinned packages and Console has zero compile errors.
2. Run all EditMode tests (expect 42 cases passing). If any fail, preserve EditMode.xml and Editor.log.
3. Open prototype using the menu and enter Play Mode. Verify five settlement markers, two armies, no exceptions, and the camera works.
4. Select blue units and order them toward an uncontested neutral village. Verify capture after 5 s of exclusive presence and higher gold/food income.
5. Recruit with 1–4 and confirm cost subtraction and units appearing near the home fort. With insufficient funds, neither resource nor unit count should change.
6. Right-click a hostile unit; observe pursuit and damage. Capture the enemy fort; verify match result, then F5 resets.
7. Build Windows prototype from the menu; launch outside the editor. Verify input, shader appearance and results.
8. Commit generated scene metadata and settings after successful import; retain package lock.

## Deferred verification
Package compatibility with 6.7, runtime import, C# compilation, Windows player build, visual QA, actual performance measurements and deterministic cross-platform replay.

## 0.1.3 Rider gate (historical)
See `RIDER_SETUP.md` for the acceptance checklist. The committed SDK solution links the same simulation/test sources. Expected discovery: 28 managed cases and 33 Unity cases. Neither toolchain was available in the authoring environment; no build or runtime pass is claimed.

## 0.1.4 foundation acceptance
Nine new EditMode cases (seven shared, two Unity-only) cover storage, dynamic obstacles, formation destinations, avoidance and authoritative ECS equivalence. Two PlayMode smoke cases exercise the reference renderer and the experimental ECS configuration. Expected discovery is 35 managed, 42 EditMode and 2 PlayMode cases. Run `scripts/verify-rts01.ps1`; inspect the actual outputs before closing the stage. See `RTS-01_COMPLETION.md`.


## 0.1.5 player launcher gate
15 authored standalone NUnit cases; separate solution preserves the existing 35 managed game cases. No .NET SDK, Unity or Windows available in authoring environment. No restore, compilation, NUnit execution, UI smoke test or player launch claimed. See `RTS-01.1_LAUNCHER.md` for Windows acceptance.

## 0.1.6 frontend gate
Three additional PlayMode cases in `FrontendSmokeTests.cs` load the generated entry scene and exercise menu navigation, unavailable modes, exit cancellation, pause/tick freeze, resume, return, restart and repeated start requests. Expected totals: 35 managed game cases, 42 EditMode, 5 PlayMode, 15 standalone launcher NUnit cases. `scripts/verify-rts01.ps1` now prepares both scenes before testing and requires at least five passing PlayMode cases. See `RTS-01.2_FRONTEND.md` for UI/manual acceptance. No runtime tests executed here.

## 0.1.7 settings gate
12 additional authored PlayMode cases: 9 store/normalization/recovery/localization tests and 3 frontend integration tests. Expected discovery: 35 managed game cases, 42 Unity EditMode, 17 Unity PlayMode and 15 standalone launcher NUnit cases (109 across these suites, including shared managed/Unity cases). The verification script requires at least 17 passing PlayMode cases. See `RTS-01.3_SETTINGS.md` for Windows display, localization, persistence and input acceptance. No runtime execution claimed.

## 0.1.8 classic camera gate
Nine authored Unity-only EditMode cases cover fixed orientation, analytical ground projection, cursor anchor, zoom bounds, map focus bounds, screen-relative axes, frame-rate independent easing, motion cancellation and proportional edge input. The existing two prototype PlayMode tests now check orthographic orientation. Expected discovery: 35 managed game cases, 51 Unity EditMode, 17 Unity PlayMode and 15 standalone launcher NUnit cases (118 across suites including shared managed/Unity cases). The Rider and PowerShell EditMode gates require at least 51 passing cases. Unity compilation and runtime tests not executed. See `RTS-02.1_CAMERA.md` for interactive QA.

## 0.1.9 strategic view gate
Eight new EditMode cases cover map fit across four aspect ratios, tactical pose restoration, faction grouping and synthetic 20k/50k aggregation. Two new PlayMode cases exercise reference and experimental rendering mode switches, running ticks, pause and restoration. Expected totals: 35 managed game cases, 59 Unity EditMode, 19 Unity PlayMode, 15 launcher NUnit cases (128 across suites including shared tests). No runtime tests executed here. See `RTS-02.2_STRATEGIC_VIEW.md` for manual input and profiling acceptance.

## RTS-02.3 (0.2.0)
12 shared and one Unity-only authored cases: 47 managed, 72 EditMode, 19 PlayMode, 15 launcher cases expected. No runtime execution claimed. See `RTS-02.3_WORLD.md`.

## RTS-02.3 completion (0.2.1)
Five shared cases, one ECS-only EditMode case and one PlayMode case added: expected 52 managed, 78 Unity EditMode, 20 PlayMode and 15 launcher cases. These are authored tests, not execution results. New 20k/50k formation workloads and route deferral counters are available. See `RTS-02.3_WORLD.md`.

## RTS-02.4 terrain (0.2.2)
Nine shared, four Unity-only and one PlayMode case added: expected 61 managed, 91 Unity EditMode, 21 PlayMode and 15 launcher cases. Existing pooling smoke test now checks generated mesh vertices and shared normals. Tests are authored, not executed here. The integer generator was independently cross-checked for seed repeatability, height bounds and connected prototype settlements. See `RTS-02.4_TERRAIN.md`.

## RTS-02.5 classic map types (0.2.3)
19 additional shared authored cases, expected 80 managed, 110 Unity EditMode, 21 PlayMode and 15 standalone launcher cases. Extended the existing restart case to exercise Small Islands. Independently evaluated the integer topology and connected placement for 205 seeds per water family at Small and three larger scales with seed -792389973 (1,040 configurations total); independently checked mountain connectivity on 16 size/seed combinations. This is a mathematical cross-check, not execution of C#, Unity, actual route jobs or rendering. See `RTS-02.5_MAP_TYPES.md` for limits and acceptance.

## RTS-02.6 hydrology (0.2.4)
14 shared and one Unity-only ray-picking case authored; existing terrain/pooling/restart cases updated. Expected 94 managed, 125 Unity EditMode, 21 PlayMode and 15 standalone launcher cases. Independent numerical check: 308 configurations (88 inland, 220 sea); the five inland starts remained flat and connected in all tested cases. See `RTS-02.6_HYDROLOGY.md` for exact seeds, limitations and acceptance gates. No actual C# compilation, routing performance, Unity render or Windows execution result is claimed.

## RTS-02.7 vegetation (0.2.5)
10 shared cases and one PlayMode case authored; restart test expanded. Expected 104 managed, 135 Unity EditMode, 22 PlayMode and 15 standalone launcher cases. Run all suites and inspect actual rendered vegetation in tactical and strategic modes. Verify density selection, no invisible blockers, pause rendering and resource disposal. Profile dense Huge maps with the target 20k units; flat stress benchmarks do not measure vegetation. See `RTS-02.7_VEGETATION.md`.

## RTS-02.8 settlements (0.2.6)
12 shared cases authored, existing restart PlayMode case extended. Expected minimum 116 managed, 147 Unity EditMode, 22 PlayMode and 15 standalone launcher cases. Run the new suite, verify capture of extra cities/forts does not end the game, inspect actual/requested counts, marker legibility and vegetation clearance. Independent numerical model checked 140 dense configurations; not a C# execution or fairness benchmark. See `RTS-02.8_SETTLEMENTS.md`.

## RTS-02.9 territories (0.2.7)
11 new shared cases (expected minimum 127 managed, 158 Unity EditMode), two existing strategic PlayMode cases extended (22 total), launcher 15. Test flat distance oracle, all map families, connected regions, stable geography across vegetation, disputed/canceled/completed capture, area accounting and movement independence. Verify shader on URP and built-in, pause/return/restart cleanup, border legibility at Huge zoom and 20k active-unit profiling. Independent model: 102 synthetic/flat partitions checked against a per-settlement distance oracle; all 16 border masks conserve strip area. No C# execution in authoring environment. See `RTS-02.9_TERRITORIES.md`.

## RTS-02.10 roads (0.2.8)
15 new shared cases (expected minimum 142 managed, 173 Unity EditMode), 22 existing PlayMode cases with restart coverage extended, launcher 15. Verify dry connected road paths for all families, deterministic generation, off-road availability, weighted faster detours versus short off-road paths, hierarchical portals, actual movement speed, dynamic obstacle invalidation and political exposure. Profile generation for Huge/96 sites and weighted movement under 20k active-unit load. Independent model: 120 randomized weighted-grid comparisons against a heapq oracle plus synthetic detour/short-cut cost assertions; not execution of C#. Unity/.NET execution is pending. See `RTS-02.10_ROADS.md`.

Historical weighted stress commands: since 0.5.1.2, `benchmark-roads` is an alias for `benchmark-formation` with uniform speed. The new road-neutral regressions are documented in `ck/CK-13_09_UNIFORM_MOVEMENT.md`.

## RTS-02.11 fog of war (0.2.9)
Ten shared cases and one PlayMode case authored; existing restart coverage extended. Expected minimum 152 managed, 183 Unity EditMode, 23 PlayMode, 15 launcher cases. Verify faction separation, persistent exploration, source removal, cached coverage, last-seen settlement ownership, hidden attack rejection, blind movement, and 20k/50k synthetic sources. Verify texture alignment, shader clipping of territory, fog rendering in both camera modes, hidden entities and their shadows, pause, restart and full-information mode. Independent model matched 120 randomized disk-union oracle cases, including boundary cells and overlap. Unity/.NET execution and performance measurements are pending. See `RTS-02.11_FOG.md`.

## RTS-02.12 seasons and environment (0.2.10)
Eleven shared cases and one PlayMode case authored; restart and profile tests extended. Expected minimum 163 managed, 194 Unity EditMode, 24 PlayMode, 15 launcher cases. Independent model checked 9,600 consecutive ticks, 1,000 randomized periodicity samples and 1,024 seeded weather periods. Verify all seasons/weather, clock/pause/restart, effects and lighting toggles, URP/built-in shader compilation, fog overlay, GPU instancing, weather mesh cleanup and 20k unit rendering under effects on/off. Actual Unity/.NET execution is pending. See `RTS-02.12_ENVIRONMENT.md`.

## RTS-02.13 world rendering (0.2.11)
Seven new EditMode cases (two shared) and one PlayMode case authored; existing terrain streaming/mesh tests extended. Expected minimum 165 managed, 201 Unity EditMode, 25 PlayMode, 15 launcher. Test camera visibility, per-frame budgets, cache eviction and reuse, exact projected water coverage, territory texture encoding, shared mesh lifetime, pause streaming and 20k/50k initial populations. Verify shader privacy and visual rendering, GPU instancing and fallback, render queues, draw calls, CPU/GPU memory and frame times on a representative Windows machine. No Unity/.NET execution in the authoring environment. See `RTS-02.13_RENDERING.md`.

## RTS-02.14 map validation (0.2.12)
- Authored 23 shared NUnit cases; expected discovery: 188 shared/managed, 224 Unity EditMode, 25 PlayMode, 15 player launcher tests. Shared tests are counted in both managed and EditMode.
- Run `dotnet test Developer/AgeOfConquest.Dev.sln -c Release`, `scripts/test-unity.ps1`, and the PlayMode gate in `scripts/verify-rts01.ps1`.
- Run `validate-maps 32 1729 TestResults/map-validation-dense.json Dense` and `validate-maps 32 1729 TestResults/map-validation-none.json None` (896 configurations each), plus chosen extreme signed seeds with `validate-map` or `validate-maps`. Investigate every rejected exact seed rather than hiding it with retry. Warnings require balancing review, not automatic rejection.
- Independent Python arithmetic model matched a separate shortest-distance oracle for 160 synthetic masks; 1,029 signed-seed retry sequences were checked. These are not runs of the actual C# generator.
- No .NET SDK or Unity editor in delivery environment. Actual test execution, full matrix output and player/Profiler verification are pending. See `RTS-02.14_VALIDATION.md` and `RTS-02_AUDIT.md`.
