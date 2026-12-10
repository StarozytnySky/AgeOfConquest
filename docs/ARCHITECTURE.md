# Architecture and technical decisions

## Dependency direction
Unity Input System → Prototype presentation → command queue → pure C# Match → read-only-by-value state snapshots → presentation.
Only the simulation changes authoritative state. Movement input is resolved from the beginning-of-phase state and published together; an optional parallel backend computes positions only. Unity GameObjects are views, not game state. Input event timing is not deterministic across machines; identical ordered commands at identical ticks are the reproducibility contract.

## Fixed tick
20 Hz (50 ms). Positions are integer milliworld units. Orders are checked on insertion and application. The same ordered inputs produce stable iteration order; combat damage is accumulated before health changes. The prototype frame loop bounds catch-up to 250 ms of elapsed time per frame; this deliberately discards excess wall time during a severe hitch. This is not a network synchronization protocol.

## Current implementation versus target
| Area | Current | Target |
| --- | --- | --- |
| Simulation storage | Managed or exclusive ECS storage with stable IDs and dense retirement | ECS components, archetypes, system groups |
| Rendering | GameObject reference renderer or optional Entities Graphics, editor-generated URP baseline | URP, Entities Graphics/instancing, LOD |
| Movement | Integer movement, snapshot phase, optional Burst/Jobs or ECS; budgeted hierarchical portal routing, local avoidance | Advanced crowd and formation steering |
| Combat | Cooldown + radius + simultaneous damage + reusable spatial grid | Projectiles, morale, armor, abilities |
| AI | Single scripted baseline every five seconds | Economy, strategy and tactical schedulers |
| Content | Static immutable balance values in code | Versioned validated data definitions |
| UI | Temporary OnGUI HUD | UI Toolkit and accessible input actions |
| Networking | None | Deterministic command protocol or authoritative snapshots after feasibility testing |

## Decisions
1. Unity 6.7 LTS is the chosen editor family. Initial editor target 6000.7.0f1; package compatibility must be confirmed at import. The manifest declares 6.7-aligned core package candidates, URP 17.7 and the existing Burst/Rider versions; actual resolution and compatibility are not verified.
2. Pure C# first for rules testing. Do not implement two authoritative simulations. Move storage/system ownership incrementally to Entities when the editor baseline and package resolution are verified.
3. Generate URP assets using Unity editor APIs, preserving existing scenes and rejecting conflicting pipeline overrides. Verify the generated configuration before art production; Entities Graphics is implemented as an optional presentation path; runtime verification and profiling are pending.
4. Permanent integer IDs are monotonic and never reused within a match. Dense iteration slots are transient; `TryGetUnit(id, out state)` resolves handles. After combat and capture, dead slots are removed by deterministic swap removal, including ECS entities and moved native job indices. Scratch buffers retain their peak concurrent capacity. No artificial 100/faction or 5k gameplay cap.
5. Combat and capture query a bounded dense grid rebuilt after movement. Exact distance and stable target ordering remain; dense cells can still cause quadratic behavior. Full scan remains a reference for regression and benchmarks, not the default path.
6. No source or binary dependency on Imperivm. Separate repository, no native executable modifications.
7. No promise of cross-platform lockstep: integer movement alone is insufficient; enforce command ordering, state hashing, deterministic navigation, and replay tests before networking.

## Performance gates
Gameplay target: 20,000+ simultaneously active units at 60 FPS on a documented reference PC, with 5k/10k/20k benchmark tiers and 30k/50k stress tiers. Tick P95 goal <= 25 ms at 20 Hz, leaving headroom within the 50 ms tick interval. Measure P99, GC allocations, CPU frame/tick, GPU timing, memory, spatial congestion, route requests and long-session churn. Test combat, AI, supply, movement and strategic overview together, not just idle instances. These are targets, not measured performance. Dynamic capacities, ID retirement, chunk spatial queries and budgeted hierarchical/flow-field navigation are authored. The benchmark-only limit is 50,000, not a gameplay cap. Batched ECS phases, advanced formation steering, and camera-independent AI time slicing still require development and profiling. No camera-driven gameplay changes.

## Player launcher boundary
`Launcher/` provides a separate Avalonia/.NET 10 solution. It only locates a built Windows x64 player, validates local metadata, passes typed display overrides and observes its process. `Developer/` remains the Unity development toolchain. Game initialization and UI Toolkit menu belong inside Unity (RTS-01.2); player settings/profile contract is authored in RTS-01.3. No network dependency or multiplayer UI. A versioned build manifest is a seam for future signed updating, not a trusted signature today.

## Official references
- https://unity.com/blog/unity-6.7-lts-is-now-available
- https://docs.unity.com/en-us/engine/6000.7/manual
- https://unity.com/releases/editor/archive

## RTS-01 implementation notes
See `RTS-01_CONTINUATION.md` for current navigation, optional ECS slice, URP setup and acceptance gates. `RTS-01_FOUNDATION.md` records the historical 0.1.1 foundation. The normal gameplay cap is unchanged; benchmark scenarios bypass the normal cap only in isolated matches.

## Frontend boundary (RTS-01.2)

The Windows build starts at `Frontend.unity`; `Aoc.Frontend` owns the retained UI Toolkit screen state and the lifetime of one additively loaded `Prototype.unity`. It depends on `Aoc.Prototype` and the Input System, never the reverse. `PrototypeView` exposes a readiness flag and a pause/input gate, while `Match` remains the sole authority for game state and ticks. UI does not mutate unit or economic state. During gameplay the menu panel is hidden and does not pick pointer input; during pause the match does not process orders or ticks. Restart and return unload the owned scene, including its simulation/native resources, before a new match is loaded. The old direct developer launch remains independent. Future modes can supply their own scene/session descriptor and local settings without changing the player launcher contract. Multiplayer stays deferred.

## Local presentation preferences (RTS-01.3)
`LocalProfiles` owns versioned local identity and preference persistence. `GameShell` controls edits and profile selection; `GamePreferences` is a validated value snapshot, `PreferenceRuntime` applies Unity presentation options, and `PrototypeView` caches camera preferences on change. `LocalText` resolves English/Polish labels. No preferences enter authoritative match commands, state hashes or future multiplayer synchronization. Launcher display flags are session startup overrides; game preferences are persisted separately.

## Tactical camera (RTS-02.1)
`ClassicCameraRig` owns presentation-only focus, bounds, fixed orientation and smoothed zoom targets. `PrototypeView` handles local input and updates the pose before selection or ray-based orders. The rig uses the same easing factor for position and zoom to preserve a cursor ground anchor when not constrained by bounds; the camera stops during drag selection, pause and focus loss. The projection is compatible with the existing orthographic Entities Graphics LOD calculation. It neither changes authoritative ticks nor depends on the number of units during ordinary movement/zoom. Explicit group focus scans only selected IDs; the existing renderer and simulation still need 20k profiling. RTS-02.2 adds a presentation-only `StrategicGroups` grid and a reusable four-material mesh. Strategic fit uses projected world extents and a HUD-safe viewport. Buckets rebuild on tick/selection/viewport changes, not every rendered frame. The overview disables detailed GameObjects or ECS presentation entities, but never changes the authoritative match. Clicking a marker selects its cell/faction members; enemy marker attack resolves to a stable representative ID. The current two-faction fixed map and transition costs remain limitations; chunk-adaptive grouping and profiling are later work.

## Procedural land terrain (RTS-02.4)
`ProceduralTerrain` is immutable, engine-independent, versioned and integer-based. `CreateNavigation()` makes independent static/dynamic masks; the same global 2 m lattice drives `ChunkTerrainRenderer` meshes, tactical elevation and `TerrainProjection` picking. Generation and chunk construction currently run synchronously. Simulation positions remain X/Z and camera visibility never controls simulation. The terrain is reused on direct restart and reconstructed from the same options on scene restart. Future map families and water build on this boundary, and save/replay must retain generator version, seed and dimensions.

## Classic map topology (RTS-02.5)
`MapFamily` uses explicit stable enum values. `ClassicMapTopology` evaluates integer normalized cell centers using seeded bounded coast perturbation. `ProceduralTerrain` generator version 2 owns the height lattice, surface mask and settlement centers. The five water families label four-neighbor connected land regions once, then select clear sites within the largest region using deterministic max-min distance. Other land components remain navigable locally. The `Match` constructor consumes the terrain settlement centers, preserving the previous layout for Continent/Mountainous and legacy flat workloads. `ChunkTerrainRenderer` uses a fourth shared material for water; the existing lattice/picking remain authoritative for presentation. Save/replay must retain generator version, family, seed and world dimensions. No per-unit topology recomputation or camera dependency is added. Real water geometry, water route classes and naval transport are not implemented.
