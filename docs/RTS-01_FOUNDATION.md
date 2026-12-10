# RTS-01 — simulation foundation, 0.1.1

Historical implementation notes. For the current release, see `RTS-01_CONTINUATION.md`.

## Changes
- `Match` remains the only authoritative state owner. The movement phase resolves all target positions before any positions are published. This deliberately removes the old list-order dependency; 0.1.0 replays are not guaranteed to match 0.1.1.
- `MovementKernel` is shared by the managed and Burst/Jobs paths. `IMovementBackend` computes positions only. Native buffers are retained and explicitly disposed on reset/destruction.
- `SpatialGrid`: fixed 4-world-unit cells covering the existing bounded map, rebuilt once after movement, then used for combat and settlement presence. Exact circular distances and explicit-target precedence are retained. Equal distance chooses the lowest unit ID. Capture ignores casualties even though the grid was built before damage.
- Living counts are maintained at spawn/death instead of rescanning all units.
- A reused selection hash set avoids repeated linear membership checks during rendering; selection ordering for formation commands is unchanged.

## Dependencies and runtime
Burst 1.8.26 and Collections 2.6.3 are documented released versions for Unity 6000.0. They are candidate pins for the project's 6000.7 target, not a verified resolution. Open the project in Unity and check Package Manager, Console and `packages-lock.json`. Do not replace the package lock with invented entries.
- https://docs.unity3d.com/6000.0/Documentation/Manual/com.unity.burst.html
- https://docs.unity3d.com/6000.0/Documentation/Manual/com.unity.collections.html

The default game still uses the managed backend. To test the jobs implementation in the prototype, select the Age of Conquest scene object in the Inspector, enable **Use Burst Movement** and enter Play Mode. Reset also disposes the previous backend. The Unity packages are dependencies even when the managed backend is chosen.

This is not a full Entities/ECS migration. Only movement arithmetic has been moved into an optional parallel job. Target resolution, combat, capture, economy and AI stay on the main simulation thread. Rendering remains primitive GameObjects and the built-in renderer. ECS/Entities Graphics/URP follow once editor and benchmark gates pass. No pathfinding, obstacle avoidance or multiplayer determinism is claimed.

## Benchmark procedure
In the editor outside Play Mode, choose **Age of Conquest > Benchmarks > Run Simulation Suite**. The suite creates separate synthetic matches with 100, 500, 1000, 2000 and 5000 active units at creation. There are 20 warm-up and 120 timed ticks per case. Each size runs managed+grid and jobs+grid; 100, 500, 1000 also run managed+full-scan. Results:
- `Logs/simulation-benchmark.csv`: mean, P95, maximum tick milliseconds and surviving unit count.
- `Logs/simulation-benchmark-environment.txt`: Unity version and machine information.

These scenarios have no settlements, no recruitment, no AI and no rendering. Combat can decrease living counts. The benchmark does not establish a sustained 5000-unit battle or FPS. Editor timings include job scheduling and buffer copies. Verify Burst compilation status independently (Jobs > Burst menu). Use the same editor/machine settings for comparisons. For production measure standalone player CPU and GPU separately. Current gameplay unit cap remains 100 living units per faction and 1600 allocated IDs; only the synthetic benchmark accepts 5000 total units.

## Acceptance
1. Unity opens and package resolution/compilation succeeds without errors.
2. Run all EditMode tests; check managed vs grid equivalence, managed vs jobs equivalence, reset/disposal.
3. Play the prototype with the managed path, then enable jobs and repeat; check movement, attacks, recruitment, capture and F5 reset.
4. Run suite, keep CSV, compare P95 against the provisional 25 ms target and check allocations in the Unity Profiler.
5. Commit actual generated project settings and package lock. Only then select the ECS and graphics migration strategy.

## Remaining
- ECS component storage and system group (single authority, no dual simulation).
- URP and Entities Graphics configuration and render benchmark.
- Navigation/pathfinding and formation collision.
- Runtime verification of the full project and target performance.

## Authoring verification
JSON/assembly definitions parse, Unity meta GUIDs are unique, and source delimiters are balanced. An independent Python reference model compared 1,500 randomized grid queries (nearest enemy and presence) to exhaustive scans, including map edges and zero radius. This verifies the geometry/tie-rule model, not compiled C# execution. No Unity, .NET SDK or C# compiler was available. All 23 NUnit cases and the editor benchmark are authored but not executed.
