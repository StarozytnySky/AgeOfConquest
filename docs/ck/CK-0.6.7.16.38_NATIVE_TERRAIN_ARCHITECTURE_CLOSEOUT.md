# Age of Conquest 0.6.7.16.38 — Native Terrain & Architecture Closeout

Base: 0.6.7.16.37. Exclusive reference: Celtic Kings: Rage of War Classic.

## Implemented
- C02: crop radius measures the farthest corner from the source origin, including asymmetric offsets. Cache each loaded atlas's maximum once; scale using the current visual scale. Include independent architecture and native shadow crops, directional walls, services, fish, motion, wrecks, and enabled center/vegetation previews.
- A03/A04/A05/T03: widen the shared tactical chunk snapshot by the conservative projected radius beyond the existing four-unit padding. Normally visible chunks sort before additional chunks, with existing nearest-first ordering within each group. Geometry bounds, build budget (8/frame) and inactive-cache budget remain unchanged. An unchanged camera/overhang reuses the snapshot; shrinking the margin or entering strategic view restores the prior envelope.
- A05: center-layer preview and independent settlement shadow crops now extend the existing coarse viewport test beyond the composite fallback body where required. Keep fog and anchor residency checks.
- No changes to packaged reference art's visibility envelope or native gameplay rules.

## Verification
- 348/348 Python tests passed, 39 suites. They do not execute Unity code.
- Seven new EditMode cases authored: three crop radii, one guard-band expansion/restoration/priority and unchanged physical bounds, three invalid radii. Not run: Unity and .NET unavailable.
- The owner reported passing tests-only and final on 0.6.7.16.32.3; no fresh owner test evidence for later candidates.
- Native source media and LocalClassicArt were not changed or included.

## Remaining scope / risks
- The guard band is deliberately conservative, global for the loaded architecture packs, not exact per-object frustum clipping. It may keep extra terrain and related presentation layers resident; the existing frame budget still applies but full GPU profiling is required. Large sprites can still wait for a pending anchor tile to build. No claim of eliminated popping or exact original compositor parity.
- The projected crop radius is not a full reconstruction of ground shadow depth or original occlusion. Gate open/closed timing, open-gate union shadow, layer ordering versus units and original masks remain unresolved. No speculative terrain shader, water, original camera or simulation changes.
- T01/T02 remain open: the original transition mask family and shoreline blend/phase require matched original-versus-candidate evidence. T03 and A04/A05 remain partially implemented. All current-candidate runtime gates remain open.
- Next: actual paired capture of terrain seams, shoreline, gate states and large architecture at camera edges; then address confirmed remaining discrepancies. Remastered HD and Adventure remain deferred.

## Owner verification
```powershell
py -3 tools/run-classic-acceptance.py --tests-only
py -3 tools/run-classic-acceptance.py --final
```
