# 0.6.7.16.16 — Native Gameplay Completion candidate

## Implemented
- A01/A05: read and validate authored initial stocks and explicit population/gold/food capacity. Reject invalid inventories during preview admission and direct match preflight. Expose capacities independently from current owner and inventory.
- A05: natural population growth uses the authored target, preserving already existing excess and leaving explicit population additions unchanged. Separate food/gold capacities are used by production, transfers, tribute dispatch, outposts, loans, tavern actions and Golden Rain. Generated matches retain the historical defaults.
- A02: Custom Map diagnostics display the number of economic sites with explicit capacities and blocked center samples. No unsupported map is silently admitted.
- A03: index cave candidates by settlement identity instead of quadratic scanning; maintain unique reciprocal matching and stable source order.
- A04/A05: use a free capture approach within the provisional authored 250-source-unit range (3906 mm). Store exact approach separately from site identity, reroute if a dynamic panel blocks the target, and keep source pass bits intact. AI primary/secondary capture selection rejects sites with no local geometric approach. No route parity or complete engine collision semantics are claimed.
- A04: skip automatic presence queries for authored gates without admitted experimental dynamic panels.

## Actual offline evidence
- 22 original strategic maps, 735 economic settlements with all six inventory/capacity values present and consistent. Source population targets 20–200 for populated sites; 298 sites have target zero. Original town hall, village, outpost and shipyard gold/food capacities match the current class defaults.
- 623 blocked center samples, 615 with a geometrically free candidate within 250 source units, 8 without. All 735 have unique in-bounds anchors in this audit. Geometric freedom does not establish a reachable route or the exact original entrance.
- 13 opt-in metadata candidates unchanged; eight strict baseline candidates, nine maps remain blocked even with all existing opt-ins.
- 290/290 Python tests in 31 suites executed; 9 new NUnit cases authored (5 map cases, 4 economy cases). Python suite contains mocked acceptance-runner fixtures, not a Unity or .NET run.
- No local art pack changes required.

## Open blockers / decisions
Natural growth target and capture approach selection are source-informed implementations, not confirmed engine algorithms. No native named AI interpreter, computer-only owner armies, human-only multiplayer scenarios, starter-army rules, static footprint ownership, gate animation or exact entrance/exit rules were completed. No automatic clearing of original pass bits. No change to source admission counts. C#/.NET/Unity/shader compilation and live playtesting unavailable; no runtime acceptance claimed. 36 acceptance tasks remain open. A06 (random map templates) stays deferred until authored map acceptance; Adventure remains optional and deferred; Remastered HD remains gated.

## Local verification
`py -3 tools/inspect-ck-native-gameplay.py --source "$ck" --output .local-native-gameplay.json`
`py -3 tools/run-classic-acceptance.py --tests-only`
Test a previously admitted authored map with blocked settlement centers, including capture orders, tribute and natural growth. Compare against original CK and retain reports/screenshots. Do not equate the offline geometry audit with route proof.
