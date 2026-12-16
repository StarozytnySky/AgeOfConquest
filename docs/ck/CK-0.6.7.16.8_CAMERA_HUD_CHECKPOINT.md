# 0.6.7.16.8 — Camera Interaction & Contextual HUD

## Scope and evidence

Base: 0.6.7.16.7. Exclusive reference: original Celtic Kings: Rage of War. C01/C02/H01/H02/H04/H06 advance: revalidated historical Riverside source hash and three exact building anchors (all four height samples per anchor), six decoration offsets and fixed-model maximum residual 0.542 px Y / 0 px X. Multi-span original calibration rejects conflicting or mirrored annotations without overwriting existing profiles. Re-anchor wheel retargeting on the visible ground point and retain unclamped density through temporary resize limits in tactical/overview modes; new explicit wheel input replaces the resize reference. Minimap clips the actual convex ground-plane footprint and uses exact world aspect for drawing and click mapping. Contextual button press snapshots semantic context and selected IDs; release after context change is cancelled, unused roster slots and non-classic no-op page switch are hidden. Source minimap colors, exact contextual arrangement and original runtime feel remain open. 261/261 Python tests across 28 suites; 12 new NUnit cases authored, not run. C03 offline complete from the previous release, no exporter changes or regeneration required. All 36 runtime acceptance gates remain open.

Historical source verification: SHA-256 of data.pak, assets.pak, rle.mmp and Riverside.bfhp matches the retained 0.6.7.10.5 evidence. All three source building records are unique and have the expected coordinates; all four height corners per object are flat at the recorded raw height. Six recorded decor grid entries contain the exact recorded high-byte offsets; max difference between previously annotated local offsets and decoded source offsets is 0.9 source units. This is a new source check of the old observations, not a new screenshot or a fitted independent height model. The fixed projection's three recorded building residuals remain 0 px horizontal and max 0.542147 px vertical, RMS 0.388499 px. Original screenshot was not available to reopen; no new native or Unity render performed.

## Camera controls

- Wheel retarget derives the new target from the visible pose, preserving the current cursor anchor with easing when map bounds permit. Accumulated wheel steps still use the pending zoom; a new wheel target supersedes old pan/anchor easing. Simultaneous new pan, map clamping and terrain height can move the anchor (the anchor model uses the horizontal ground plane).
- Consecutive viewport resizes retain the unclamped requested tactical zoom through limits, including saved tactical pose in overview. Explicit wheel zoom establishes a new density. Zoom remains bounded 5–32 authored / 10–32 generated. Startup density follows existing policy; no change to default angles, unit scale, world simulation or original art.

## HUD

- The true convex ground-plane view is clipped against the world extent, up to 8 vertices, instead of its axis-aligned bounding box. Draw and pointer mapping use exact world aspect, not the rounded dimensions of the 96-pixel-budget texture. A retained noninteractive painter draws the overlay; fog and refresh cadence unchanged. This is an analytical ground-plane overlay, not proof of original minimap projection or terrain occlusion.
- Primary contextual commands and page switch capture selection IDs and semantic context on press. Release in a changed context cannot silently turn e.g. Attach into Recruit. Hide empty roster slots and the non-classic no-op page switch; retain existing authoritative command validation. Original slot ordering and panel geometry still open.

## Optional multi-span calibration

The existing single-pair command remains available. New `camera-profile-batch` reads a JSON document with `reference` = `Celtic Kings: Rage of War`, `referenceHeight` = original viewport height in pixels, and `samples` (3–64 distinct identifiers). Each sample has `id`, `groundAxisWorldDistance` in metres, `axisX` and `axisZ` objects with signed `x`, `y` screen vectors (Y up). All samples must use the same camera pose scale, and each pair must represent equal-length perpendicular ground axes at the same elevation. Do not copy candidate F8 vectors into original evidence. Independent samples are manual; the tool checks consistency but cannot authenticate their independence. Profile generation fails for contradictory, invalid or mirrored pairs, with a 2.5% maximum residual threshold, and never overwrites an existing file. `--sprite-scale` can supply independently measured scale. Default source scale remains provisional. Use a separate output first; only deliberately copy it to `LocalClassicArt/camera-authored.json` after reviewing the data.

```powershell
py -3 tools/compare-ck-capture.py camera-profile-batch --authored --measurements original-measurements.json --output TestResults/camera-authored-candidate.json
```

## Verification

- 261 Python tests (28 suites) passed, including five multi-span cases; suites were completed in two batches due to command timeout. No test cases were removed.
- 12 new NUnit cases: seven camera, four polygon clipping and one contextual press. No Unity or .NET installed in this environment; not executed. Source and lexical checks are not a compilation.
- All 25 art packs were verified in the previous release; no exporter or asset dependencies modified in this release. No regenerated source art included.
- All 36 visual runtime acceptance gates remain open. C03 implementation and offline verification remain complete; C01/C02 are not fully accepted and the package 0.6.7.15 cannot be closed without genuine paired original/candidate observations and loader lifecycle checks. H01/H02/H04/H06 remain partial; no change to map eligibility (8 strict, 5 experimental) or HD gate.
