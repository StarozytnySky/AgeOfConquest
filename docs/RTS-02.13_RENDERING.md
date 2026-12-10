# RTS-02.13 — World rendering optimization (0.2.11)

## Status

Source implementation authored, not runtime-verified. Baseline: 0.2.10. The authoritative world and camera feel remain unchanged. No Unity Editor, .NET SDK or C# compiler was available in the authoring environment; no actual FPS, GPU draw-call, memory or NUnit result is claimed.

## Presentation architecture

- `WorldChunkVisibility`: shared conservative camera frustum snapshot for terrain, foliage and streamed overlay submissions. The ordered visible list prioritizes the screen center; the frustum is recalculated only on a changed culling matrix. Detailed units consume the resident/visible terrain query; strategic markers still represent the whole known world.
- `ChunkTerrainRenderer`: eight missing tile builds and sixteen explicit inactive tile evictions per frame, even when multiple refreshes occur. Overlay mesh creation is included in each tile build. Inactive LRU cache retains at most 24 tiles after the transition settles. An incoming tile can reuse a cached object when above that limit. The limit is deliberately soft during transitions: leaving a 384-chunk overview does not destroy hundreds of meshes in one frame. Toggling existing objects active/inactive is not covered by the mesh build budget.
- Loading progresses during simulation pause. The HUD reports pending terrain; some newly visible sectors are temporarily not drawn. Detailed units and vegetation wait for their tile. Logical map, orders and simulation continue independently of streaming. Whole-map strategic terrain can take up to 48 build frames on a completely cold Huge map (384 / 8), excluding slow frames and any further camera changes.
- The mesh builder coalesces aligned, same-material 2x2 blocks only when water is planar or when all nine land vertices have identical heights and normals. This is exact geometric simplification, not a general distance-based terrain LOD. Water material and projected area, road surfaces, global lattice and picking heights remain unchanged. Mixed slopes keep their original triangles. Validate T-junction rasterization and shading on real hardware.
- `WorldOverlayGeometry` builds one terrain-aligned mesh for fog and territory passes per resident chunk, with separate shared land/water vertex indices. Eviction destroys the matching overlay mesh; uploaded overlays release CPU-readable mesh data. A 32m chunk has at most 578 lattice vertices (usually 289 for a single surface) instead of the previous fog's 1,024 duplicated vertices. The old per-region fill and border meshes are removed. A chunk may have zero, one or two overlay submissions depending on masks and visibility.
- Territory data uses one static RGBA32 region-ID/edge texture and a 2-row palette, sampled by the shader. Region 0 is unclaimed; region IDs are encoded plus one; four bits mark border sides. Borders remain 350mm wide within each cell. At the 96-region limit the dynamic palette is only 97 × 2 × 4 = 776 bytes of raw pixel data. Palette upload occurs only if displayed colors actually change. The shader clips invisible fog cells and suppresses regions whose settlement is not currently known/visible. No region-specific geometry/material allocation on capture.
- Fog skips chunks whose cells are all currently visible, retaining its existing revision-driven full texture update. The renderer does not stream authoritative fog state.
- Strategic foliage batches up to 256 matrices across visible resident chunks, refreshed only on camera, exploration or residency changes. At most 6,144 potential patches on Huge means at most 24 instanced submissions if every patch is eligible, compared with up to 384 chunk-level submissions. These are theoretical submission bounds, not actual GPU draw calls. Non-instanced fallback remains individual draws. Tactical LOD has 28/32m hysteresis. Static source matrices remain resident in RAM; full asset streaming is deferred.
- ECS renderer skips unchanged transform writes, including stable positions and archetypes; selection/material changes and LOD transitions are still reflected. Dense slots are not stable identities, but equivalent render transforms can safely be reused across replacement identities.

## Diagnostics and generated-world stress

F7 toggles rendering diagnostics: visible/resident terrain, retained tiles, builds/evictions, cache hits, vegetation instances/submissions, overlay mesh/submission counts, ECS transform writes and terrain triangles. Unity Profiler Timeline markers: `AOC.World.Streaming`, `AOC.World.TerrainMesh`, `AOC.World.OverlayMesh`, `AOC.World.OverlayDraw`, `AOC.World.FogRefresh`, `AOC.World.TerritoryPalette`, `AOC.World.Vegetation`.

In Unity:
1. Open the prototype using Age of Conquest > Open Prototype.
2. Select its PrototypeView component. Enable Render Stress World; choose Stress Units 20000 or 50000, Map Family Continent, Forest Density Dense, Use Fog Of War, optional ECS storage/movement/Entities Graphics. Huge is selected automatically for this fixture.
3. Enter Play, press F7, move and zoom the camera, toggle Space and T repeatedly, pause during an overview load, resume, and test a large formation order. Repeat with fog disabled and with different graphics quality settings. For comparison use the original flat stress scene (Render Stress World off).
4. Record `AOC frame sample` in the Editor log. The existing 120-frame warm-up and 300-frame sample include simulation and frame cap/VSync; the log identifies generated world, living units, renderer and chunk counters. Record separate fixed tactical/strategic captures; also collect Profiler Timeline, Frame Debugger and Memory Profiler measurements.

`Match.CreateWorldStress` builds the normal generated-world match with settlements and optional fog, then places extra units into distinct walkable cells until the requested even total is reached. Initial garrison follows normal rules. Two equal faction populations start distributed across the world halves. Normal simulation/AI/combat/capture remain enabled, so the alive population can change. If the terrain cannot support the requested distinct spawn cells, the fixture fails explicitly rather than silently overlapping or reducing the population. Continent/Huge is the supported reference configuration; other map families may have insufficient land. The stress view retains the existing reduced environmental-effects policy for `stressUnits >= 2`. This is a starting population and workload, not evidence that the game sustains 20k active units at 60 FPS over hours.

## Verification

Authored cases: seven EditMode (two also linked into the standalone managed suite) and one PlayMode, plus extended existing chunk/mesh/cache tests. Expected minimum discovery: 165 managed, 201 Unity EditMode, 25 PlayMode, 15 launcher. Run:

```powershell
dotnet test Developer/AgeOfConquest.Dev.sln -c Release --filter FullyQualifiedName~WorldStressTests
./scripts/test-unity.ps1
./scripts/verify-rts01.ps1
```

Independent Python model (not execution of C#): 300 random rectangular material/height grids preserved exact per-material cell coverage with 2,544 coalesced blocks; 100 simulated cache transition sequences with repeated refreshes obeyed the 8/16 budgets and converged to the 24-inactive-tile limit; 29,913 supported even rectangular dimensions had coprime cell count and spawn permutation stride 7919. The Python geometry model tests height/material eligibility and coverage, not normal interpolation, GPU rasterization or shader behavior. The C# tests also check the region encoding, camera snapshot, water projected area, resident overlay sharing, pause and initial 20k/50k populations; none was executed here.

## Deferred and performance acceptance

- Verify C# compilation, URP shader compatibility, transparent draw ordering, hidden-territory privacy, headless behavior, memory lifetime and actual visuals. Capture shader/graphics errors before declaring acceptance.
- General non-planar terrain distance decimation, asynchronous CPU mesh preparation, disk/resource streaming, vegetation matrix eviction, incremental fog subtexture uploads, and further GPU batching remain follow-ups.
- Indirect rendering (`Graphics.RenderMeshIndirect` with GPU buffers/compute culling) is an evaluation candidate, not an implementation in this release. The current bounded instanced batches retain compatibility and simple correctness. Move to indirect only if Frame Debugger/Profiler demonstrate material submission overhead; validate buffer lifetime, indirect args, shader variants, bounds, culling and non-instancing fallback.
- The budget limits operation count, not milliseconds. Geometry generation, first territory texture build and visibility changes remain on the main thread. A cold strategic overview has temporary gaps; no progressive coarse-mesh fallback yet.
- Use standalone Windows player captures, record hardware/settings, actual draw calls and CPU/GPU memory, and verify 20k active-unit gameplay target (60 FPS reference, 20Hz ticks, P95 tick <=25 ms). Stress 30k/50k and repeated multi-hour camera/match transitions remain RTS-14 work. No benchmark was run on the game in this environment.

Next: RTS-02.14 — map generation validation and fairness.
