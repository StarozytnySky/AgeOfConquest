# 0.6.7.15 — Camera Calibration & Complete Local Art Pipeline

## Scope

This candidate builds on 0.6.7.14; the reference is the original Celtic Kings: Rage of War. C01–C03 remain partial, and all 36 acceptance tasks remain open. No original data, local packs, source game binaries, or user-generated calibration files are distributed.

## C01–C02: measured projection and camera

- `compare-ck-capture.py camera-profile --authored` supports zoom 5–32 and defaults to the existing authored sprite scale 44/64; `--sprite-scale` can supply an independently measured value within the supported bounds. The legacy generated-map profile uses zoom 10–32 and sprite scale 1 by default.
- Measured profiles retain the initial measured pixel density at different viewport heights when inside zoom limits. Startup zoom = reference zoom × current camera pixel height / reference height, clamped to the appropriate range. Existing generated and authored defaults, user wheel zoom, panning, strategic overview, and simulation are otherwise unchanged. A mid-match window resize does not rescale tactical zoom.
- Terrain comparison uses the authored projection/profile rather than the generated-map profile. F8 schema 3 adds actual camera pixel dimensions without removing existing screenshot dimensions.
- `authored-anchors` checks a fixed axis-aligned projection, fitting only translation. Re-analysis of the previously recorded Riverside screenshot anchors (RArena, RBlacksmith, RTownhall) yields 0 px maximum X residual, 0.5421474664 px maximum Y residual, and 0.3884990445 px RMS residual. Translation (-6264, -843.6673563). This uses existing annotations, not a new screenshot or an independent measurement of pitch/height/scale. Original screenshot parity and input feel remain open.

Example (illustrates the existing reference model, not an additional measurement):

```powershell
py -3 tools/compare-ck-capture.py authored-anchors docs/ck/CK-0.6.7.10.5_VISUAL_EVIDENCE.json
py -3 tools/compare-ck-capture.py camera-profile --authored --axis-x 64 0 --axis-z 0 45.254834 --distance 1 --height 1080 --output "LocalClassicArt/camera-authored.json"
```

The profile command refuses to overwrite an existing profile. Leave an existing calibrated profile alone unless deliberately replacing it. The two profiles (`camera.json`, `camera-authored.json`) are not managed or overwritten by the art manager.

## C03: central local asset manager

`tools/manage-ck-local-art.py` has a fixed catalog of 25 runtime packs: 21 standard and 4 optional experimental candidate packs. It uses existing exporters, not a new replacement artwork decoder. It verifies required manifest formats, source hashes and relevant exporter/dependency script hashes, and the complete generated file inventory. For map and fidelity packs the existing dedicated verifiers are also run; these require Pillow >= 10 before updating/verifying. The source checks conservatively include all three original resource archives for art/candidate packs and the BFHP source inventory for map-dependent packs. Source hashes are sampled once per invocation; do not change the source installation during import.

```powershell
$ck = "D:\Steam\steamapps\common\CK_RageOfWar"
py -3 -m pip install -r requirements.txt
py -3 tools/manage-ck-local-art.py status --source "$ck" --include-experimental
py -3 tools/manage-ck-local-art.py update --source "$ck" --include-experimental
py -3 tools/manage-ck-local-art.py verify --source "$ck" --include-experimental
```

Omit `--include-experimental` for the standard 21 packs. Repeat `--pack` to select specific pack names, e.g. `--pack hud --pack fidelity`; `--force` re-exports a current pack during update. `--root` supports a separate local destination such as the built player's persistent-data `LocalClassicArt` folder. Never set the root inside the original installation.

Status categories: `missing`, `unmanaged` (pre-existing output without a pipeline receipt), `modified` (inventory/hash mismatch), `invalid` (malformed or unsafe files), `stale` (different source or relevant exporter), and `current` (matching inventory and exporter; source compared only when supplied). `verify` exits nonzero if any selected pack is not current or its verifier fails. `status` is read-only. Receipts store the project version but a version bump alone does not force rebuilding unchanged exporters.

Explicit `update` stages one pack, runs the exporter and available dedicated verifier, validates its inventory, then publishes it. Old output and receipt are retained under `LocalClassicArt/.pipeline/backups/<id>/`, even for unmanaged packs; exceptions during normal publication restore the previous pack. Backups are never automatically purged. The exclusive update lock prevents concurrent manager updates. Do not run while Unity is reading assets or another exporter is active. Per-pack replacement is not a multi-pack transaction or a power-loss guarantee; if interrupted, inspect the backup folder and verify before retrying. Remove an abandoned lock only after confirming no manager is active. No original files are changed. Runtime fallback behavior is unchanged; old packs can still be used until explicitly updated. Receipts are local integrity records, not signed authenticity claims.

## Verification

- 213 Python tests across 24 suites passed (15 new).
- Real exports and repeat update/verify: HUD (376 files), maps (573, 22 scenarios), spring terrain (97), AS architecture (3), AS services (5), spring foliage (2), experimental gate candidates (1). 7 packs / 1,057 files. All seven skipped correctly on the second update and returned current on verification against original source hashes.
- Catalog/dependency registration covers 25 packs; other 18 packs were not regenerated through the manager in this turn. Existing fidelity and native-decor output inventories were also readable, but not newly exported through the manager.
- Seven new NUnit cases authored, not run; Unity/.NET unavailable. Original source screenshot/visual comparison, 20k rendering benchmark, and clean/old/absent/corrupt runtime fallback tests remain open. No visual parity or gameplay acceptance is claimed.

Next: **0.6.7.16 — Complete Visual Acceptance**. 0 accepted / 30 partially implemented / 6 other open (A06 deferred and V01–V05 open). Random Map is unchanged; Remastered HD remains blocked.
