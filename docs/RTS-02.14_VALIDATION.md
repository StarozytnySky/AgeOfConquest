# RTS-02.14 — Map generation validation (0.2.12)

## Scope and lifecycle

`WorldMapGeneration` builds `ProceduralTerrain` → `WorldVegetation` → `WorldRoads` → fresh weighted `NavigationGrid`. `WorldMapValidator` checks the actual generated static layers before `PrototypeView` creates its Match and renderers. Flat benchmark/reference scenarios are deliberately not passed through the procedural validator. `MapValidationReport` has a version, quality category and diagnostic codes, rather than a misleading single numerical score.

Gameplay accepts the first playable map. Attempt zero uses the requested seed. On a hard failure or an explicit `MapGenerationException`, the next seed is `unchecked(seed + attempt * (int)0x9E3779B9u)`. Gameplay permits four attempts (including the original), diagnostic CLI up to eight. No seed is silently changed for a warning. Input errors, unexpected exceptions and resource failures are not swallowed. If all attempts fail, no partial world is started; the menu shows the reason and the console records diagnostics. A successful replacement seed is shown in HUD/F7. The effective seed also drives weather; restart from the same requested options replays the same deterministic policy, while direct restart reuses the already validated static world and recreates navigation.

## Hard invariants

| Diagnostic family | Invariant |
| --- | --- |
| `navigation_dimensions`, `navigation_mutated`, `land_mask` | Fresh matching grid; water, rock and tree cells blocked and dry open land walkable |
| `hydrology`, `water_family`, `water_connectivity` | Water type matches surface/family, positive bounded depth, valid connected region labels; inland river and lake are connected |
| `vegetation` | In-world, correctly indexed chunk and unique cell, dry accessible surface, tree obstacle and counts agree |
| `settlement_count`, `settlement_sites` | Minimum five, no excess over target, stable IDs, two distinct home forts, neutral extra sites, water proximity consistency, extra-site pad/relief/separation |
| `settlement_connectivity`, `starting_units` | All settlement centers and starting formations share walkable land; opposite factions do not share initial cells |
| `road_mask`, `transport_graph`, `offroad_access` | Uniform generated land speed (since validator v2 / 0.5.1.2) and road mask match, cardinal ordered links and connected graph, dry port approaches and river-crossing candidates, off-road land remains |
| `territories` | Initial region seeds, ownership, excluded cells and accounting agree |
| `generation_feasibility` | Known generator could not place the required sites or connect their roads |

The validator uses four-neighbor BFS for connectivity and distances; it does not warm the mutable route caches or simulate combat. The static check detects connectivity, not all bugs in the hierarchical runtime pathfinder or crowd behavior. Initial placement uses the same requested coordinates and `TryFindPlacement` as Match. Multiple friendly units can share one navigation cell (subcell placement is the existing prototype behavior).

## Non-fatal quality diagnostics

`settlement_shortfall`, `land_topology`, `spawn_relocation`, `home_area_balance`, `neutral_distance_balance`, `neutral_count_balance`, `water_access_balance`, `forest_access_balance` are warnings. Provisional ratio threshold: greater than 2:1, with absolute difference greater than one unit of the measured quantity. Missing distances are -1; no imbalance inferred where a resource proxy is absent. Expected land components are 1 for Continent, Coastal, Island and Mountainous; 4 for SmallIslands, 2 for LargeIslands, 3 for Mediterranean. Small extra land fragments are a warning, not a reason to reject a playable map.

Distances are cardinal cell counts (one step = 2 m), not measured travel time. Area metrics count reachable walkable cells nearer to each home; ties are excluded from both home-area metrics. Neutral ties are reported separately. Water and forest-edge access are proxies for potential future resources, not actual economic or military fairness. Road generation, neutral counts and the initial five legacy sites remain unchanged. No score guarantees symmetrical starts or fair matches.

The 16-hex-digit FNV-1a fingerprint includes validator/generator versions, seed, dimensions, topology, heights, hydrology, plant descriptors, roads, site metadata and initial territory IDs. It is reproducibility diagnostics, not a cryptographic checksum, save-game state hash or multiplayer proof. It excludes dynamic simulation and presentation settings.

## CLI and verification

```powershell
dotnet run --project Developer/Aoc.Launcher -c Release -- validate-map SmallIslands 2 -12345 4 TestResults/map-validation-single.json
dotnet run --project Developer/Aoc.Launcher -c Release -- validate-maps 3 1729 TestResults/map-validation.json Dense
dotnet run --project Developer/Aoc.Launcher -c Release -- validate-maps 32 1729 TestResults/map-validation-dense.json Dense
dotnet run --project Developer/Aoc.Launcher -c Release -- validate-maps 32 1729 TestResults/map-validation-none.json None
dotnet test Developer/AgeOfConquest.Dev.sln -c Release --filter FullyQualifiedName~WorldMapValidationTests
```

`validate-map`: family enum, scale (1/2/4/8), full signed 32-bit seed, attempts (1–8), optional JSON destination. Normal forest/settlement density. `validate-maps`: seeds per family and size (1–128), starting signed seed, output path, forest density (None/Sparse/Normal/Dense). Dense settlement preset. The sweep wraps signed seed increments deterministically and **never retries**, producing 28 × requested seed count exact configurations. Default 84, recommended 896 per density. Exit code 0 only if all audited maps are playable; warnings are included but do not change the exit code. Unexpected exceptions fail the command rather than conceal implementation bugs. The JSON file is written at completion, not a streaming progress file. Times are local runtime measurements; no precomputed C# results are shipped.

23 new shared NUnit cases cover seven families, four scales, fingerprint determinism, wrong masks/speeds/dimensions, dynamic mutation, non-fatal shortfall, seed extremes, invalid input, injected feasibility failures, bounded hard-validation failures and unexpected fault propagation. Existing frontend restart assertions cover requested/effective seed, attempts and fingerprint.

Independent arithmetic checks performed in the delivery environment: 160 randomized synthetic BFS masks compared to a separate Dijkstra implementation; 1,029 signed seed sequences (including extremes) checked for eight distinct candidates and original seed preservation. Not a run of the C# world generator. .NET SDK and Unity are unavailable: actual build, full seed sweep, NUnit suites, Unity presentation and runtime performance remain unverified.

See `RTS-02_AUDIT.md` for closeout and follow-up gates.
