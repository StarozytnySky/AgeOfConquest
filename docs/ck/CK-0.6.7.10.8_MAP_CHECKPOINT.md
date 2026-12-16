# 0.6.7.10.8 — Native Gate States & Authored World Navigation (candidate)

## Source findings

Base: 0.6.7.10.7. Exclusive reference: original Celtic Kings: Rage of War.

All 16 directional gate classes have two eight-connected static `.PASS` components and three type-10 points; the masks and point definitions agree across spring, autumn and winter. The static masks contain a gap between the components. No separate closed-panel pass file was found in the inspected gate entity definitions. This supports investigating a distinct dynamic panel, but does not establish exact native rasterization.

The optional local exporter derives a four-connected candidate through the three points, extending to map-backed static components within four cells. It rejects missing contacts, water, out-of-bounds paths and empty candidates. Only originally free land cells are emitted; static bits are not cleared. Across 22 strategic maps, 423/423 gates have a candidate (4,538 samples, including overlaps across gates); Riverside has six candidates (66 samples). An independent pass checked every candidate sample against raw land/pass grids, map payload digests, object identity, and locality.

Source entrance/exit scripts call native `GetExitPoint` with a destination or settlement center, `GetEnterPoint` with the entering unit, and `GetEnterExit` in ambient movement. These calls establish that native selection is contextual. They do not prove the point type mapping, coordinate conversion, or collision/occupancy selection. Existing bounded placement is retained until those semantics are recovered.

## Implementation

- `inspect-ck-native-gates.py` creates a local-only candidate pack keyed by source map ID and pass/object payload digests; no original masks or generated candidate pack are distributed. The evidence JSON records aggregate counts, class mask hashes and source script hashes only.
- An explicit separate Riverside gate experiment validates the map identity, dimensions, payload digests, source classes and all gate IDs. The match plan copies and validates bounded unique cells on original free land. A missing, invalid or partial pack disables the experiment, not the existing development preview.
- The authored match registers each admitted candidate as a distinct dynamic footprint after original units/wildlife are placed. Closing waits if a land unit or neutral terrestrial animal occupies a candidate cell; opening removes only that owner's dynamic cells. Occupancy uses unit centers, not a fully calibrated native unit radius. The existing navigation revision invalidates route caches/hints after effective changes. No original map pass bit is removed. Destroyed gates release the candidate panel; repair/automatic policy can close it again. Permanent and ten-second overrides, 500 ms polling, source-scale 350-unit look radius and enemy-priority policy are connected for the experiment. Existing generated behavior is unchanged.
- Gate state is reflected by the existing layered visual path; animation and the true native panel shadow/footprint remain unverified. Only the opt-in experiment permits authored gate commands. Normal Custom Map launch stays disabled, and only Riverside can start the experiment.

## Local preparation

From project root, PowerShell:

```powershell
$ck = "D:\\Steam\\steamapps\\common\\CK_RageOfWar"
py -3 tools/inspect-ck-native-gates.py --source "$ck" --output "LocalClassicArt/native-gate-candidates.json" --report "native-gate-review.json"
```

The output files are exclusive-create; move old files aside or use fresh output names. Existing map, terrain, architecture and decoration imports remain compatible. In Strategic Game > Custom Map, select Riverside and choose **Start Riverside — experimental gate panels**. The baseline development preview remains independent. Test both nations' gate visuals, manual/permanent/temporary and automatic modes, routes before/after opening and closing, a unit standing in the candidate and destruction/repair. F8 can capture visual metrics; the gate candidate pack is local only.

## Verification and limitations

Hotfix 1 corrects double-escaped XML attribute delimiters in the experimental gate fixture and replaces the obsolete `FindFirstObjectByType` editor call with `FindAnyObjectByType`. Both fixture variants parse as XML and preserve the original object IDs and counts. Unity compilation and NUnit execution remain unverified. No change to gate gameplay or source packs.

170 Python tests across 18 suites passed (six new), and all 4,538 generated samples were independently checked. Three new NUnit cases authored (gate transitions and navigation revision, occupied cell deferral, invalid admission); not executed. Unity and .NET compiler unavailable. No native executable or Unity runtime was run.

The candidate bridge is inferred and explicitly experimental, not proven native dynamic geometry. Native collision ownership after destruction of static structures, exact entrance/exit behavior, route and animation parity, full source scenario/start army/AI semantics and broader map admission remain open. No static obstacle bits are cleared even on destruction. Random Map remains unchanged in construction; A01–A05 partial and A06 deferred. All 36 visual acceptance tasks remain open (11 partial, 25 other open). Remastered HD blocked.

See `CK-0.6.7.10.8_MAP_EVIDENCE.json`.
