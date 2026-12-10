# RTS-02.8 — Settlements & World Distribution (0.2.6)

## Implementation
- `WorldSettlements.GeneratorVersion = 1`, independently versioned from terrain v3 and vegetation v1. The existing five sites are retained, including the two starting forts and three villages; extra sites receive stable IDs in placement order. No terrain, hydrology or flat benchmark changes.
- The generator targets four area-scaled densities, or an explicit total from 5 to 96. A target of 0 uses the preset. The terrain API defaults to Classic to preserve prior tests; normal game setup defaults to Normal. Extra sites are neutral and cycle City, Village, Fortress, Village. Actual count can be smaller than requested, never larger; no invalid site is forced. The HUD displays actual/requested count.
- Candidates are selected on a seeded 4 m lattice on the home-connected land component. A new site needs a dry, traversable 7×7 navigation-cell square (14 m), a maximum 1 m difference across the 8×8 height vertices, and at least 18 m distance to every preceding site. The initial five retain their old rules. Placement updates nearest-site distance incrementally; it favors spacing, gentle terrain, seeded variation, water within 16 m for cities and mildly favors the less-served home by straight-line distance. This is a heuristic, not a guarantee of balanced starts or equal travel times.
- Logical footprints: village radius 2.5 m, fort 4 m, city 5 m. Vegetation uses a pre-rasterized 12 m exclusion around every site, preserving the old inland corridors. No per-plant full settlement scan. Tree connectivity rules remain unchanged. `NearWater` is metadata for later resources/ports, not a resource or usable port.
- Match uses every generated site with stable IDs. Existing capture duration/radius applies to all types. Prototype income per second: village 7 gold/10 food, fort 4/5, city 12/12. Only enemy home fortress capture triggers victory; recruiting still occurs at own home. Extra neutral forts cannot end the match. Full economy, territory, structures and upgrades are not implemented here.
- Distinct placeholder settlement models and strategic marker sizes; offscreen HUD labels culled, crowded strategic labels reduced to homes, capture activity and hover. All markers remain visible in strategic mode. The menu and HUD are localized EN/PL; restart preserves seed, size, family, forest density, settlement density and target.

## Automatic requested counts (including homes)

| Preset | Classic | Sparse | Normal | Dense |
| --- | ---: | ---: | ---: | ---: |
| Small | 5 | 6 | 7 | 8 |
| Medium | 5 | 7 | 10 | 12 |
| Large | 5 | 13 | 22 | 30 |
| Huge | 5 | 37 | 70 | 96 |

## Verification
12 shared C# cases authored (7 family cases, target validation, expanded match, two capture/income cases, capacity shortfall), plus an extension of the existing restart PlayMode case. Independent Python numerical model of the placement algorithm, not C# runtime execution, checked 7 families × 4 sizes × 5 seeds (1729, -17, 0, int.MinValue, int.MaxValue) in Dense mode:

| Size | Requested | Observed actual range | Reached target |
| --- | ---: | ---: | ---: |
| Small | 8 | 5–8 | 5/35 |
| Medium | 12 | 10–12 | 32/35 |
| Large | 30 | 21–30 | 30/35 |
| Huge | 96 | 41–96 | 30/35 |

The model also placed nine sites on Large Continent (seed 1729); Small Islands with target 96 returned five. Results illustrate capacity differences rather than certifying every seed or Unity runtime behavior. Test execution is pending because this environment has no Unity/.NET SDK.

Run `dotnet test Developer/AgeOfConquest.Dev.sln -c Release --filter FullyQualifiedName~WorldSettlementsTests`, then full managed and Unity tests. Verify actual scene rendering, capture behavior, restart and marker interactions in both camera modes; profile generation and crowded maps. Next: RTS-02.9 territory and ownership. Natural placement of the original five sites, multi-island settlements, naval transport, resource nodes, generated roads, complete city geometry, population, AI and strict fair starts remain open. No 20k active-unit performance guarantee.
