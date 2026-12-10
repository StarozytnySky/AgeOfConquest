# RTS-02.7 — Forests & Vegetation (0.2.5)

Status: source foundation authored; .NET/Unity runtime verification pending.

## Generation and navigation

- `WorldVegetation` v1 is a separate immutable layer over unchanged terrain generator v3. Seed, family, world size and density reproduce the plant descriptors. Each 2 m navigation cell has at most one plant; chunks contain at most 256 descriptors (fewer at edges).
- Four density modes: None, Sparse, Normal (default), Dense. Integer value noise produces forest clusters, hash samples give species/height/rotation/jitter. Oaks dominate lowlands, pine is favored in highlands, willow is available near water. Shrubs and grass are decorative and increase near water. No plants on water or rock.
- Blocking trees are only placed in one seed-selected parity class of both axes, with a fully traversable eight-neighbor ring. Their rings remain unblocked by other trees. Any four-connected path passing through a removed tree cell can detour around its ring, so tree placement cannot split or merge an existing land component. This does not prove that the current hierarchical router will always find an optimal path.
- Keep centers within 12 m of the five settlements and the original inland cross corridors clear (plant jitter is at most 300 mm per axis). Tree blockers cannot touch water or rock; the existing immediate shore/crossing candidates remain accessible. Vegetation creates a fresh combined navigation mask for the real prototype; the terrain-only API and flat stress workloads are preserved.
- Trees are static obstacles, not harvestable resources. All trees block the full navigation cell rather than a precise trunk radius. There is no cover/visibility bonus or dynamic forest clearing yet.

## Presentation

`ChunkVegetationRenderer` builds static matrix arrays once per match. Shared procedural low-poly crowns, trunks and understory meshes; no GameObject or collider per plant. Near tactical zoom (orthographic size <=30) renders the full set; distant tactical zoom uses simpler crowns and omits shrubs/grass. Strategic view shows a single woodland patch per nonempty 8 m bucket, anchored to a real tree, at most 16 patches per chunk. Bounds include canopy margins; visibility is updated only when camera culling matrix changes. Draw submission happens every frame in LateUpdate even while paused. Shader/material instancing support is required for GPU instancing; if device support is absent, draw individual instances as a correctness fallback, not a performance target. A null graphics device does not submit vegetation. All owned meshes/materials are released on scene destruction.

On Huge (98,304 navigation cells, 384 chunks), theoretical ceilings are 98,304 plant descriptors, 24,576 trees (one per four cells), and 6,144 strategic patches (one per 8 m bucket). Actual counts depend on terrain, clearance, density and seed. Matrices and descriptors for all chunks remain in RAM; no full streaming or indirect GPU drawing yet. No per-tick vegetation generation or per-unit vegetation queries are introduced; extra obstacles can affect route computation and crowd behavior. GPU/CPU/RAM costs are unmeasured.

## Verification

Ten new shared NUnit cases: seven family/seed/scale combinations check reproducibility, chunk ownership, mask consistency, isolated blockers, component counts, coastal access and 18 starting units; density ordering/disabled mode; settlement/corridor clearance; invalid input. One new PlayMode test exercises vegetation submission, strategic patch limits and pause; existing restart test also checks density and count. Minimum gates: 104 managed, 135 Unity EditMode, 22 PlayMode, 15 launcher. No actual C# compilation, test execution or GPU profiling in the authoring environment.

Run `dotnet test Developer/AgeOfConquest.Dev.sln -c Release --filter FullyQualifiedName~WorldVegetationTests`, then the full managed/Unity suites. Inspect all families at four densities in both camera modes, verify visual obstacles and paths, profile dense Huge maps in Windows x64, validate 20k active-unit gameplay and resource cleanup across repeated matches. Production models, materials, wind, seasons, forestry, indirect rendering and generated-content streaming remain later stages (RTS-02.12/02.13 and economy). Next: RTS-02.8 natural settlement distribution; update protected areas to use the new settlement layout then.
