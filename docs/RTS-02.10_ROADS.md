# RTS-02.10 — Roads & Transportation (0.2.8)

Status: source foundation authored; compile, runtime and visual verification pending.

## Gameplay contract

Roads improve travel, not eligibility. A walkable grass/highland cell remains walkable regardless of road presence or territorial owner. Water, rock, existing blocking trees and dynamic obstacles remain blocked. Shrubs and grass are visual only and their instances are suppressed on road cells. The planned forest speed penalties, marshes and unit-specific movement profiles are not implemented yet.

| Cell | Initial speed |
| --- | ---: |
| Main road | 130% |
| Local road | 115% |
| Open land | 100% |
| Highland | 90% |

## Deterministic generation

`WorldRoads` generator version 1 runs after terrain, settlements and vegetation. It builds a dry road between the two home fortresses, then extends a connected tree of settlement links using nearest-site distances with stable ties. Each edge is routed via integer Dijkstra, using slope-sensitive construction costs, a preference for flatter cells and reuse of existing tracks. The backbone has N-1 links for N settlements. A main route upgrades shared local cells. Routes are four-neighbor cell paths (2 m grid); the retained terrain/forest obstacle mask is unchanged. Current sites all share a single accessible land component. No network is created on unpopulated isolated islands.

`TryGetTransportRoute` returns ordered link IDs. `GetExposure` reads current region states along an individual link, counting friendly/hostile/neutral/unclaimed cells and overlapping contested cells; it does not restrict orders. `PortAt` returns dry shore candidates connected to a nearby non-village settlement (16 m search, only the home land component). `CrossingAt` returns eligible dry-bank short river crossing candidates adjacent to an existing road; it does not create a bridge. Candidate counts may be zero. There are no caravans, ports, ships or resource delivery yet.

## Navigation

The optional immutable `NavigationGrid` speed profile uses 1–200 percent values and integer inverse-speed costs. Full-grid reverse Dijkstra on small maps and region-local Dijkstra on larger maps use the sum of endpoint costs for each cardinal edge. Hierarchical coarse fields use the mean walkable-cell cost of each region as an approximate travel cost; the selected portal lane remains stable per unit. This is not an exact global fastest route on larger maps. The per-tick budgets remain 32 full, 8 coarse and 128 local new fields, with the original cache budgets and rotating deferred-request priority. Unweighted reference/benchmark/water navigation remains supported.

`Match.MoveUnits` scales integer base speed by the current cell before dispatching to any movement backend. All managed/Burst/ECS movement therefore receives the same input multiplier. Movement between exact coordinates, local avoidance, and portal lane decisions mean the theoretical center-to-center field cost is not an exact elapsed-time prediction. Road state does not introduce new per-unit scene objects or per-tick graph regeneration.

## Presentation

The existing pooled `ChunkTerrainRenderer` uses two additional shared material slots for road cells. It reuses the terrain triangles, so roads follow the height lattice and share chunk edges without extra overlay geometry, colliders or per-cell objects. Both road types are currently 2 m grid tracks, distinguished by color; smooth curves, variable widths and junction art remain future visual work. The tactical and strategic views use the same geography. F5 reuses immutable terrain/vegetation/roads and creates a fresh navigation snapshot; frontend restart regenerates the same versioned configuration. The HUD includes the settlement link count (EN/PL).

## Verification

15 shared NUnit cases authored in `WorldRoadsTests`, plus extension of the existing restart PlayMode case. An independent Python model of the indexed heap and weighted reverse fields matched a heapq-based distance oracle on 120 randomized grids; the synthetic detour example also matched expected costs (1894 vs 2000, short off-road 200). This is algorithm-model validation only, not C# or Unity execution. Run:

```powershell
dotnet test Developer/AgeOfConquest.Dev.sln -c Release --filter FullyQualifiedName~WorldRoadsTests
./scripts/verify-rts01.ps1 -UnityEditor "C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Unity.exe"
```

No Unity or .NET SDK was available in the authoring environment. The acceptance gates remain: C# compilation, execution of all tests, visual inspection (URP/built-in, both camera views), large-map route quality, pathfinding and generation profiling, and the 20,000-active-unit gameplay target. The new `benchmark-roads` managed command uses synthetic weighted road corridors and distributed formation targets. It does not measure procedural road generation, Unity rendering or complete logistics.

```powershell
dotnet run --project Developer/Aoc.Launcher -c Release -- benchmark-roads 20000 120
``` Higher-level logistics and live traffic, dynamic road/bridge changes and optimized global weighted portal routing are not completed here.
