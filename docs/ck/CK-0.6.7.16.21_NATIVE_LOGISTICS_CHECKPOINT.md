# 0.6.7.16.21 — Native Logistics, Settlement & Visual Completion

Base: 0.6.7.16.20. Exclusive reference: original Celtic Kings: Rage of War. Source and offline verification, not runtime acceptance.

## Implementation

- Resolve the concrete `Trader` (Mule) class rather than the abstract Wagon parent: health 400, reference speed 80, radius 40; retain stable simulation IDs and the prior art binding. Source selection radius 45 is recorded but not separately mapped into the renderer.
- `UnloadCargo` is appended to the existing action enum; existing specific gold/food actions retain their values. Contextual right-click delivery uses known current central settlements or ports only, and does not override explicit targeting or non-central structure clicks. Empty carriers are not retired. Mixed legacy cargo is preserved and independently capacity-bounded.
- Native land cargo selection resolves the endpoint together with the ownership and route-domain checks. Authored access uses static connectivity and live passability. The carrier must enter the target cell before transfer, for land or water. Generated maps retain their existing arrival radius. The same endpoint is used by queued and automatic orders, with route hints invalidated when the target changes.
- Tribute land preflight checks connectivity between the spawn point and destination. The baseline AI chooses a connected food source and delivers both cargo balances; the naval AI also delivers both. Existing dispatch limits and thresholds remain in place.
- Restore contextual ordinary-unit entry to eligible friendly holders using the existing authoritative validation and holder pipeline. No foreign holder control or forced entry introduced.
- No local pack exporter or sprite assets changed.

## Source evidence

`inspect-ck-native-logistics.py` checks Trader/Wagon/ShipS inheritance, concrete properties, four load amounts, default Building commands, unload and enter script markers, four holder capacities, the resource threshold of 100 and village/shipyard/outpost supply scripts. The JSON contains hashes of the 20 source records, not the original assets.

The source unload script uses one `restype`, enters the building and erases the carrier. Our compatibility model permits mixed balances and preserves overflow rather than silently destroying resources. The exact native stock setter/loader semantics and `GotoEnter` geometry are not established. The original entry verifier references `DiplGetShareView`; foreign/allied holders are still unsupported for ordinary soldiers. Dynamic gate reachability, native follow/holder behavior, unrestricted dispatch cadence and source creation fees remain open. Original source commands and scripts are not evidence of the original engine's complete runtime behavior.

## Validation

- 310/310 Python tests passed (36 suites). Simulated acceptance fixtures can print managed/Unity pass messages; those are mocked Python cases, not actual managed/Unity execution.
- Five new NUnit cases and one strengthened native cargo fixture: concrete stats, independent cargo caps, exact authored cell arrival, empty/nonempty contextual delivery and native access lifecycle. NUnit execution not available here.
- No Unity editor or .NET SDK; no C# compilation, gameplay screenshot, GPU/20k benchmark or paired original observation. All 36 runtime acceptance gates remain open.
- No admission change: 8 strict preview candidates, 6 opt-in experimental candidates, 8 blocked. Scenario admission is secondary to core Classic mechanics/graphics.
- Adventure remains deferred, Remastered HD blocked.

## Local verification

From repository root:

```powershell
py -3 tools/inspect-ck-native-logistics.py --source "$ck" --output .local-logistics-audit.json
py -3 tools/run-classic-acceptance.py --tests-only
```

Test an empty/loaded mule, both cargo types, a full target, a blocked or disconnected approach, a cargo boat, a village-to-fortress tribute and entry/exit of a soldier group. No asset regeneration is needed.

Next: concentrate on the visual and interface gaps of core Classic (unit/settlement context panels, movement feedback, terrain/vegetation and fog), followed by final acceptance, rather than broadening scenario admission.
