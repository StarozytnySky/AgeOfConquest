# 0.6.7.10.9 — Native Settlement Entrances, Object Lifecycle & Map Admission (candidate)

## Baseline

Built on 0.6.7.10.8 Hotfix 1. The owner reported that Unity no longer produced compilation errors after that hotfix; the new candidate has not been compiled here.

## Source evidence

`BARRACK_TRAIN.VS` and `ARENA_HIREHERO.VS` call GetExitPoint with the settlement center as the target; UNIT_ENTER uses GetEnterPoint relative to the entering unit. VILLAGE_TRAINPEASANT requests an exit relative to a target. The original recruitment script may insert a unit into the settlement when no exit is found; this fallback is not yet implemented. Source point type 2 and positive local Y are a provisional geometric hypothesis, not a decoded implementation of these native APIs.

- 16 seasonal building classes, 1,149 source objects on 22 strategic maps.
- 3,335 declared type-2 points; 2,080 unique in-bounds free land points under positive local Y versus 1,404 under the negative hypothesis.
- 832 buildings have at least one candidate; 317 have none. Riverside: 16 objects, 43 declared points, 29 candidate points, 12 objects with candidates.
- The exporter preserves exact source coordinates, rejects blocked/water/out-of-bounds points, and retains explicit empty records. Local pack includes map identity, dimensions, season and three payload digests. It is not shipped with the source archive.

## Runtime source implementation

- Add optional access plan admission (complete class-scope records, unique, bounded coordinates, validated map payload digests). Plan composition retains experimental gate panels regardless of application order.
- Add a distinct Riverside building-access preview. It uses gate candidates if a valid local gate pack is already admitted; otherwise it runs independently. Normal Riverside and the gate-only experiment remain available. No other maps are admitted.
- Recruitment selects a point from the actual service structure, or the village center for village peasants. Prefer the settlement center as target for service recruits and the requested target for village recruits. Paid recruitment waits when no candidate is free.
- Garrison entry uses the nearest available building point and requires arrival in the same free fine-grid cell. A temporarily blocked target is not accepted. The explicit exit order and ownership transfer preflight all living occupants before changing holders; authored units are not placed on the blocked center as a fallback. Capture waits if safe release cannot be achieved. Generated maps retain the previous placement fallback.
- Original static wall mask bits stay immutable during destruction and repair. Gate panel ownership from the preceding experiment remains independent; full original destruction and repair semantics are still unresolved.

These changes are provisional gameplay-dependent corrections tracked against A04/A05 and 0.6.6. No source geometry is treated as proven native routing; candidate choice is nearest by squared distance, not a recovered native route-selection algorithm. Missing candidates may stall recruitment or capture. Unit clearance, congestion, native entrance animations, exact holder fallback, additional object classes, AI/initial armies and broader map admission remain open.

## Local preparation

From project root (PowerShell):

```powershell
$ck = "D:\\Steam\\steamapps\\common\\CK_RageOfWar"
py -3 tools/inspect-ck-native-access.py --source "$ck" --output "LocalClassicArt/native-access-candidates.json" --report "native-access-review.json"
```

The exporter refuses to overwrite an existing output. Move an old pack aside before regeneration. Existing local maps, art and gate packs remain compatible. Select Riverside > Start Riverside — experimental building access. Compare recruitment at barracks, village production, garrison entry/exit and blocked passages. Do not treat this preview as a complete native map implementation.

## Verification

174/174 Python tests passed across 19 suites, including four new exporter cases. Actual original map scan completed. Three NUnit cases authored (plan validation, exact candidate selection, gate composition), not executed. Unity and .NET tools unavailable. No native game or paired Unity capture executed. 0 accepted / 11 partial / 25 other open visual acceptance tasks. Random Map generation unchanged; Adventure deferred; Remastered HD blocked.

## Next

Recover native point types/selection for the remaining buildings, validate runtime routes and gates, implement the source holder fallback and safe static footprint ownership, complete scenario rules and additional object subsystems before expanding live map admission. See the accompanying evidence JSON.
