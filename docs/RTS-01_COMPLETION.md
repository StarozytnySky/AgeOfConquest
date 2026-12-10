# RTS-01 foundations — 0.1.4

## Implementation boundary

The project now supports two authoritative storage implementations. `Match` remains the single tick coordinator and controls commands, economy, combat, capture and AI. `ManagedUnitStore` holds reference state. `EcsUnitStore` holds complete unit state in components inside a private world; its managed handle list contains no unit state. When passed as both the store and movement backend, its manually invoked system queries the same authoritative entities and schedules the shared integer movement kernel. The resulting positions are scratch data; Match applies avoidance then publishes positions. The older `EcsMovementBackend` remains a reference slice and stores indices only. The ECS store uses per-unit EntityManager access, not yet chunk-wide combat/capture or other systems; measure before migrating additional phases. No performance gain is assumed.

`EntityArmyRenderer` creates a shared render template and instantiates it into the default presentation world. Shared meshes/materials, stable visual handles, conservative bounds and screen-size LOD (capsule/cylinder to cube with hysteresis) replace per-unit GameObjects when enabled. The renderer never writes unit gameplay state. A failed initialization or refresh warns and falls back to the original GameObject path. The default configuration remains managed and GameObject-based until validated. The primitive meshes are placeholders, not final assets; LOD is an explicit mesh switch based on orthographic zoom, not Unity LODGroup baking. Actual batching, culling, shader support and player rendering require Unity 6.7 verification. Package/assembly compatibility is not established by older API examples.

## Navigation

- Dynamic cell changes happen via `Match.TrySetObstacle` between ticks, cannot overwrite immutable terrain or trap a living unit, and invalidate cached distance fields. The reverse-field cache is bounded at 128 entries with constant-time lookup by goal cell.
- `QueueFormationMove` sorts and deduplicates owned unit IDs, centers slots, checks 350 mm destination clearance, and finds nearby unreserved positions if blocked. It does not guarantee a connected path to every slot or whole-formation clearance along the route.
- Optional local separation uses a reusable 1 m spatial grid and a 700 mm distance threshold. Tick-rotated priority resolves proposed positions against accepted and remaining positions. Lateral steps have the same movement budget, cannot enter blocked cells or cut blocked corners. Existing overlaps can remain if stationary; dense crowds may deadlock. There is no physics, radius-aware path planning or guaranteed progress yet.
- F6 toggles a demonstrative temporary cell; F5 resets the match, including dynamic obstacles and rendering handles. Local avoidance is enabled by default in the visual prototype, but is opt-in in the headless reference Match to preserve regression semantics.

## Benchmarks

The Unity suite generates 38 rows: four baseline backends per size, three additional navigation/avoidance configurations per size, and three small full-scan reference cases. It reports warmup (20), sampled ticks (120), mean/p95/max ms and alive count. The ECS-authoritative configuration pairs a single store/backend instance. All measurements must be collected locally. There are no invented FPS or ms values.

Headless: `dotnet run --project Developer/Aoc.Launcher -c Release -- benchmark-nav 5000 120`.

For rendering stress, open the prototype, set Stress Units to 100, 500, 1000, 2000 or 5000, then enter Play Mode. Compare Use Entities Graphics off/on with identical movement/store settings, resolution, zoom and quality. The component samples 300 frame intervals after 120 warmup frames and prints summary to Console; it includes simulation, editor overhead and possible VSync. Capture actual CPU Main Thread, Render Thread, GPU frame time, draw calls, memory, and rendering correctness using Unity Profiler and Frame Debugger. Repeat in a standalone Windows player with consistent VSync and hardware; stress is not normal gameplay and casualties may change the active count. The expected benchmark count is initial units, not a claim that all remain alive or visible.

## Local verification gate

1. Install .NET 10 SDK and Unity 6000.7.0f1 with Windows Build Support; resolve project dependencies in Unity. Use the existing Rider solution.
2. Close Unity; run `scripts/verify-rts01.ps1 -UnityEditor "C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Unity.exe"`. It checks managed build/test, generates URP, runs EditMode and PlayMode cases, executes the benchmark suite and requests a Windows build. Run without skip switches for full requested coverage.
3. Expect 35 managed, 42 Unity EditMode and 2 PlayMode test cases. The PlayMode tests assert startup and visual-entity counts, not actual GPU pixels. Inspect logs and fix compile or runtime failures before proceeding.
4. Open the prototype. Test Managed, Burst, ECS slice, authoritative ECS storage with managed movement, and authoritative ECS storage with its own movement. Test each renderer separately. Verify all five settlements, controls, formation orders, recruitment, capture, F6 obstacle/replanning and F5 reset. Test zoom-driven LOD and ensure no invisible or leaked visual entities.
5. Collect simulation CSV and rendering profiler captures. Decide whether to retain or migrate the remaining managed phases to ECS based on measurements, rather than blindly rewriting the simulation. Record decisions and default backend. Verify crowd bottlenecks and radius-aware movement needs before RTS-02/03.
6. Launch the Windows build outside Unity; repeat functional smoke testing. Commit the actual generated scene, metadata, project settings and package lock after a successful import. No fabricated asset or lock YAML is included.

## Status

Source-level implementation of the above is present. The authoring environment has no Unity, Windows, Rider or .NET SDK; the code has not been compiled or run. The stage is not verified. ECS migration beyond unit storage/movement, advanced crowd navigation, rendering validation and measured performance remain open. The next proposed roadmap entries are RTS-01.1 (player launcher), RTS-01.2 (bootstrap/menu) and RTS-01.3 (settings/profiles); none is implemented in this update.

API references checked for implementation direction:
- https://docs.unity.com/en-us/engine/6000.7/manual/packages-list/packages-all/pack-core/com-unity-entities-graphics
- https://docs.unity.cn/Packages/com.unity.entities.graphics@1.4/manual/runtime-entity-creation.html (older API example; confirm compatibility in 6.7)
