# 0.6.7.16.3 — Native Shore, Source Scale & Collision Claims

Candidate based on 0.6.7.16.2. The reference is exclusively Celtic Kings: Rage of War. No Remastered work or random-map generator redesign is included.

## Implementation

- Authored player declarations retain packed RGB555 colors in runtime slot order. All three optional plan-copy operations preserve colors. Units, corpses, structures, camp troops, minimap, territory palette and material fallbacks use the authored tint where supplied. Generated-map color defaults remain unchanged. The native palette ramp is not yet calibrated.
- Naval previews with admitted water data now derive four-connected natural shore pairs from adjacent free static land and navigable water cells. Group candidates by water component and check current land/water passability at rendezvous and completion. Port construction and cargo remain tied to admitted ports. The candidate search does not establish exact native clearance or a reachable land route in every situation.
- The original `buildship` command confirms 1000 gold, zero food and 20000 ms execution delay; those existing constants are retained. The source script calls CreateShip and ShowBuildAnimation; creation internals, launch animation and refund semantics remain open.
- Authored catalog movement/range and unit sight use 64 source units per meter (125/8 mm). Wildlife/camp catalog movement, wolf/camp sight, tower and catapult range, and source-distance building sight use the same conversion. Generated matches retain 25 mm/reference unit. Some other gameplay radii, melee additions, settlement vision and coarse fog quantization remain provisional. Authored structure approach is bounded by the same effective strike range used during combat.

## Collision and palette evidence

All 22 authored scenarios examined. 4584 fortification masks and 5393 other explicit object masks under the measured nearest-cell/Y-flip transform produce 379292 fortification claims over 289010 distinct cells: 89487 blocked overlapping cells, 197283 blocked single-claim cells, and 2240 originally free cells. 3690 explicit objects have no resolved nonempty mask in this audit (including units which need no such mask). A single observed claim is NOT proof of exclusive collision ownership: terrain, implicit obstacles and decor-grid objects are not fully attributed. No original static bit is removed. Destruction therefore remains partial.

111 of 113 selectable source slot colors exactly match RGB555 quantization of VXCONST.INI's player palette. Two custom Riverside colors are preserved as stored, not substituted with a slot index. The exact ramp/blending and color-space display remain acceptance tasks.

Run the local evidence audit, without modifying art packs:

```powershell
py -3 tools/inspect-ck-native-collision-claims.py --source "$ck" --output "native-collision-claims.json"
```

## Verification and release gates

239/239 offline Python tests in 27 suites, including three new cases. Two suites initially failed to import their sibling modules when invoked via runpy; rerunning with the tools directory on the test process path passed all eight cases. Six NUnit cases added (three simulation, three Unity color cases), not run here. No .NET/Unity compiler available. No new runtime or visual acceptance evidence. The 8 strict + 3 opt-in team scenario candidates remain unchanged; eleven are blocked. Native engine-created initial armies, exact AI/diplomacy semantics and static destruction remain open. No source pack/exporter dependency change; no art regeneration required for this release. The previous owner tests and benchmarks remain historical. All 36 visual gates remain open.

```powershell
git apply AgeOfConquest-0.6.7.16.2-to-0.6.7.16.3.patch
py -3 tools/run-classic-acceptance.py --tests-only
```

For paired native verification, inspect a water-enabled map, board and unload away from ports, confirm disconnected water components and blocked shore cells are rejected, and compare the chosen slot's unit, building and minimap color with the original. Check unit movement and siege ranges against original recordings before acceptance.
