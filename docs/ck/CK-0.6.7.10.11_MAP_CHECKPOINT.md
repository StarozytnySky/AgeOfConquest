# 0.6.7.10.11 — Native Map Closeout & Naval Object Foundations

## Baseline and implementation

Built from 0.6.7.10.10. All source analysis uses the supplied original Celtic Kings: Rage of War. The two-map whitelist is replaced in the frontend by the strict verified local elimination review. Eight scenarios meet this limited policy: Riverside, Mountain Battlegrounds, Island Chaos, River of Teutons, The Teuton Sun, The Mountain Wall, The Northern Coast and X Marks the Spot. Selecting a source slot reorders the nation, owner and start arrays together so runtime faction zero is the selected local player. The existing engine AI controls the remaining slots. Fourteen other maps still fail one or more metadata criteria. Normal Custom Map Start remains disabled; no procedural substitute.

The source inventory contains 1,838 explicit records matching the audited unit-class names, including 220 with a selectable player owner explicitly declared across all 22 maps. None of the eight admitted candidates has such an explicitly owned unit record. This does not establish original starting-army creation, inherited owner semantics, or native AI. No generated starter army is introduced. Non-default relation flags are preserved in source and rejected by the preview policy.

Ordinary standalone neutral DefItemHolder records are converted into existing ground items only if every slot resolves to a supported ordinary item and the exact location is free. Three holders contain eight entries; two holders (six entries) are neutral, one is player-owned and remains unsupported. The runtime binding retains item IDs; this is not a full native bag container/lifecycle implementation. Source direction is used during initial unit presentation, before ordinary motion takes precedence.

## Water experiment

Use the separately labeled "experimental water and ports" preview with a local, identity- and digest-checked pack. It uses a 250 mm source-resolution grid, candidate water terrain IDs 12/13 and unset pass bits, and cardinal connected regions. Eight seasonal shipyard classes were audited; 9 of 29 source ports have a free land/water endpoint pair among original type-2 points, four pairs across the eight admitted maps. Exact runtime walkability is rechecked after gate occupancy. No arbitrary berth is generated. Supported owned ships at valid water positions can initialize; existing movement/building/boarding rules are candidates, not native parity. Authored cargo creation is disabled. Of 218 fish records 216 are on candidate free water; all five ShipL records are on candidate free water. These figures are source samples, not successful runtime bindings. Fish first-frame crop decoded in all three seasons (same 80-frame source entity), added to optional local decor export; no fish simulation or fishing mechanic. Current fog visibility is required for the static fish image.

## Reproduce local pack and validate

Run from the project root (PowerShell):

```powershell
$ck = "D:\Steam\steamapps\common\CK_RageOfWar"
py -3 tools/inspect-ck-native-closeout.py --source "$ck" --output "LocalClassicArt/native-water-candidates.json" --report "native-closeout-review.json"
```

The exporter refuses to overwrite an existing output; move old files before repeating. Prior map, gate, access and art packs remain compatible. Optional fish art requires rerunning `tools/prepare-ck-native-decor.py` for the relevant seasons into new directories, then replacing the old local pack after successful export. Full updated atlas exports were not verified here. No proprietary source assets or local candidate packs are distributed.

Test all eight previews, especially local slot switching, larger maps, gate/access composition, source object binding counts, item pickup, port build/move/boarding, fog and route connectivity. Run Unity EditMode tests including the four new cases. Check 20k full-render and large fine-water-grid memory/performance in the appropriate runtime. The candidate does not clear original static pass bits, and native destroy/rebuild ownership remains unresolved.

## Random map and handoff

Audited 17 original settlement templates (239 member objects, each with a unique anchor), including four towns, five villages and eight port variants. Placement groups cover 8192, 16384 and 32768 native sizes, with 16, 22 and 23 declarations respectively. No changes to the existing random generator; A06 remains deferred. Native start/AI/diplomacy rules, all map admission, exact gate/entry/berth geometry, original static destruction, 129 unresolved wall joints and runtime/visual parity remain open. No completed acceptance status is inferred from implementation.

Next independent implementation batch: **0.6.7.11 — Unit Animations, Palettes & Shadows (U01–U06)**. Carry all map blockers forward for later focused closure and final visual/gameplay acceptance. Remastered HD remains blocked; Adventure remains optional.

## Verification

183 Python cases across 21 suites passed; one environment-dependent missing-Pillow test passed when rerun with the intended environment. 22 original source maps audited. Fish frame zero decoded for each season. Four NUnit cases authored, not executed. Unity/.NET compiler unavailable; no actual Unity startup, playtesting or profiling. Source audit and tests do not establish native parity.
