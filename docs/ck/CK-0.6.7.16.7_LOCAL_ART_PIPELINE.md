# 0.6.7.16.7 — C03 offline closeout / C02 viewport resize

C03 offline pipeline complete: all 25 packs clean-exported from the original source, 2,108 files / 152,649,463 bytes independently inventoried, all 1,000 PNGs verified and decoded, source SHA-256 checked, independent maps/fidelity verifiers passed. Add aggregate verification reports, deep decoding, exclusive verify/update lock and source-change detection. C02: preserve calibrated tactical density on viewport resize (including saved strategic return pose), cancel stale pointer capture. Two synthetic PlayMode loader lifecycle fixtures and three camera NUnit cases authored, not executed. 256/256 Python tests across 28 suites. No exporter signatures changed, no art regeneration required for already-current packs. C03 implementation and offline verification complete; runtime loading/fallback gate, C01/C02 paired calibration and all 36 visual acceptance gates remain open.

## Completed C03 offline criteria

- Fresh empty output root, original Celtic Kings source only; 21 standard + four experimental packs exported, all 25 independently verified with source checked. No original source files modified. The exporter initially ran from the unchanged 0.6.7.16.6 exporter set; receipts remain valid because exporter dependencies are unchanged in 0.6.7.16.7.
- 2,108 files, 152,649,463 bytes (inventory includes descriptors and raw files, not receipts); 1,000 PNGs checked and decoded. Fidelity verifier: 75 body atlases / 7,791 body frames; 61 shadow atlases / 8,893 shadow frames; 111 fidelity HUD textures. 22 source maps passed the existing independent verifier. Full source and receipt hashes are in the adjacent evidence JSON.
- Deep verification produces per-pack results even when a verifier fails, detects source changes during verification and uses the update lock to avoid reading partially installed packs. Reports must be outside the original source and pack root. An absent, corrupt, stale or unmanaged pack does not qualify as current; a partial catalog or source-unchecked report cannot be offline-complete. The report never claims runtime verification.
- Existing staged updates retain old packs and restore them on normal errors; crash recovery is not transactional across the whole catalog. No exporter dependencies changed. An existing current local pack does not need regeneration. The project archive contains code and metadata only, not the exported original graphics.

## Owner commands (PowerShell; close Unity)

```powershell
$ck = "D:\Games\CK_RageOfWar" # replace with your actual path
py -3 tools/manage-ck-local-art.py update --source "$ck" --include-experimental
py -3 tools/manage-ck-local-art.py verify --source "$ck" --include-experimental --deep --report TestResults/local-art-verification.json
py -3 tools/run-classic-acceptance.py --tests-only
```

The `update` step skips current packs. `verify --deep` checks all PNGs and retains normal independent maps/fidelity verification. `offlineComplete: true` requires all 25 packs, actual source signatures, all current, and deep decoding. It does not assert native parity. Export and verification logs are provided as a separate audit artifact. Runtime fallback still needs a graphics-capable Unity run.

## C02 changes

Authored or measured tactical views maintain pixel density on resolution-height changes within existing zoom limits. If the view is strategic, the stored tactical pose is rescaled and the strategic camera is fitted independently. Pointer capture and pending pan/zoom easing are cancelled on viewport changes to avoid commands based on stale projection. Default uncalibrated procedural zoom stays unchanged. Clamping can alter density; resizing back after a clamp is relative to the clamped zoom. Original CK resize behavior and new paired measurements are not established. No change to source projection constants, unit scale, or simulation.

## Runtime fixtures, unexecuted here

Three EditMode camera cases: tactical resize/cancel pending zoom, strategic resize and return, clamp/invalid sizes. Two PlayMode fixtures load isolated synthetic HUD and legacy terrain packs, exercise missing/corrupt/retry and optional HUD fallback, and check deferred texture release. They never overwrite the owner's local art. Actual Unity and .NET tools are unavailable here. No new gameplay or visual acceptance. 256 Python tests across 28 suites passed.

## Remaining gate

C03 implementation + offline verification complete. Actual old/absent/damaged loader fallback for the full catalog, repeated match cleanup, C01/C02 paired calibration and other V04 cases remain open. No stage 0.6.7.15 or whole Classic visual parity claim; all 36 acceptance gates remain open. Authored scenario admission remains 8 strict + 5 experimental; nine blocked. Remastered HD remains blocked.
