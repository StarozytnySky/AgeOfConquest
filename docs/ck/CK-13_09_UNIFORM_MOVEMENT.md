# CK-13.9 — Uniform land movement hotfix (0.5.1.2)

## Problem and implementation

The user reported that soldiers preferred roads instead of obeying the desired direction. The generated navigation grid previously assigned 130% speed to main roads, 115% to local roads and 90% to highlands. Inverse-speed costs influenced both local and coarse route fields, so a longer route could be selected to reach a faster road. Movement also applied that multiplier per tick.

`WorldRoads.CreateNavigation` now creates an unweighted grid using exactly the existing obstacle mask. All generated land movement uses 100% of the unit's normal speed, including walkable highlands. The normal class-specific speed, squad march cap and combat stops remain. The highland penalty is also removed to avoid indirect road preferences at terrain boundaries. The road builder still uses its own construction costs: these affect where the road is drawn, not the unit movement graph. Road materials, settlement links, exposure, shore/crossing candidates, foliage and world generator versions are unchanged.

`NavigationGrid` recognizes an explicit all-100 profile as the unweighted case and skips the weighted allocations and per-step speed lookup for the default grid. Explicit nonuniform profiles remain supported for isolated custom tests; no generated map or launcher benchmark supplies them. The old `benchmark-roads` command is retained as a compatibility alias for `benchmark-formation` with `weighted_roads=false`. `WorldMapValidator` version 2 rejects any non-100 generated navigation profile. Validation fingerprints include the validator version and thus change even though geography does not.

The 0.5.1.1 unit pass-through and hero controls remain unchanged. Grid and hierarchical routing, water, rock, blocking trees, dynamic obstacles and bounds remain unchanged. This is not a new straight-line/path smoothing algorithm: the existing grid can still produce turns around obstacles or cardinal waypoints. No original graphics need re-exporting.

## Verification

Five NUnit regression cases are authored: uniform corridor routing on two grid sizes, real generated roads vs terrain-only navigation on two grid sizes, and rejection of nonuniform road speeds despite a correct mask. Seven existing map-family cases now check reference speed on every cell. The explicit custom-profile tests are retained, and the wrong-mask test no longer assumes speed differences. Execute:

```powershell
dotnet test Developer/AgeOfConquest.Dev.sln -c Release --filter "FullyQualifiedName~WorldRoadsTests|FullyQualifiedName~WorldMapValidationTests"
```

Manual acceptance: order the same unit across grass, a main road, a local road and a walkable highland; check the same normal speed and no deliberate detour to follow a road. Verify obstacle avoidance, hero orders and units passing through one another. Restart the match so the navigation grid is reconstructed. No Unity/.NET SDK is available in the authoring environment; C# compilation, execution and live gameplay verification remain open. CK-13.9 is not complete.
