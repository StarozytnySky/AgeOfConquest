# 0.6.6.6 — Classic map objects, wildlife & AI profiles

Base 0.6.6.5. Exclusive reference: original Celtic Kings: Rage of War. The accompanying source evidence records 13 original entries; original payloads are not redistributed. All changes are candidates pending managed and Unity tests and paired observation.

## Random-map objects

`RANDOMMAP/PLACEOBJECTS.XML` specifies 1 Teuton tent for map size 8192, 3–7 for 16384, and a maximum of 3 per player for 32768, with a 4000-pixel minimum spacing parameter. The original engine's influence, benefit, rescue, terrain suitability and placement algorithm are not available. The candidate selects the source count range (large maps target the stated maximum), converts the pixel spacing proportionally to the current world width and uses bounded deterministic rejection sampling, walkability and clearances from settlements, structures, caves, ruins and Stonehenge. The four current map presets map to three original size buckets (1, 2, 4/8). Actual counts can fall below the target or source minimum when placement fails; no invalid object is forced into the map. Source art, player control after capture, and full neutral combat are open.

New skirmishes created through the frontend default to generated tents; `Disable Teuton tents` disables them. Programmatic options retain authored-only tents by default for compatibility and tests. Explicitly enable `generateTeutonCamps: true` when constructing a generated scenario; authored and generated modes are mutually exclusive. `Disable wildlife`, `Disable ruins` and `Disable stonehenges` suppress those initial objects. They do not disable later explicit ritual summons. Other original map restrictions, cave pairing and exact map generation remain open.

## Wildlife

The candidate uses source group ranges for crows, wolves, eagles and deer, with bounded placement of whole groups. Original group spacing and center distance parameters guide placement; member offset geometry, map-scale conversion, suitability and random distribution are provisional. Fish are not implemented. On a constrained map the number of groups may be lower than the source minimum. The existing 512-record ceiling is retained. Initial wildlife does not count towards player population.

`WOLF_LEAD.VS`: groups larger than four may split, and prospective routes avoid military, towers and tents. Candidate splits a nearby existing pack deterministically, chooses new IDs without reusing the original group ID, and prioritizes nearby armed units, towers and tents before pack following. It does not merge separate packs, implement native random leader choice or reproduce its route-probing algorithm. `CROW_IDLE.VS`: candidate grounded/stationary crows can follow nearby moving flock members; exact altitude, takeoff/landing animation, threat triggers, circling, timing and eagle flight are open.

## AI difficulty

`AI/AI.INI` defines:

| Profile | Economy ms | Strategy ms | Recruit/dispatch ms | Squad monitor ms | Military count cap | Evaluation cap | Attention points | Druids per 100 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Easy | 5000 | 2000 | 10000 | 5000 | 100 | 20000 | 1 | 0 |
| Normal | 3000 | 1500 | 5000 | 1000 | -1 | -1 | 3 | 10 |
| Hard | 2000 | 1000 | 2000 | 1000 | -1 | -1 | 10 | 20 |

Each AI participant has an independent immutable profile, exposed in the skirmish menu. The current combined planner runs at the source **dispatch** interval (not four independent schedulers), with Normal as the compatibility default. Ground recruitment uses the military count cap (including queued jobs), not the unavailable native strength rating; existing ship construction remains separate. Easy skips the generic infrastructure upgrade planner and does not request new druids. Normal/Hard request mages using the source ratio applied to the bounded planner army; the secondary army allocation respects the attention-point budget for new distinct goals. Hard may use a subset of healing inventory items at the source monitor's self-health thresholds. No combat or resource cheat multipliers added. The original defensive personality, full economic/recruit/squad state machines, score caps, full item logic, army creation/reinforcement, naval strategy, exact ratios and native difficulty remain open. The previous arbitrary 40-living-unit ground recruitment limit is removed; current benchmarks must be repeated after this change.

## Acceptance and verification

- Starvation and Teuton Uprising remain disabled: exact native quantities/timing/ownership and army behavior unresolved. `transport`/Adventure and the remaining command review are unchanged (146 partial, 2 missing, 1 unresolved, 1 scenario).
- Eight NUnit cases prepared (including three parameterized difficulty cases); no SDK/Unity available in this environment, so no C# compile or managed/Unity execution is claimed.
- Full original-vs-candidate map, AI, wildlife and combat comparison, 20k full game performance and manual acceptance remain open. Remastered HD is blocked.
