# 0.4.6 — CK-12.10 Classic Fidelity Lab and local foliage

## Scope and evidence

Base: 0.4.5.2. The user confirmed that the menu text and the earlier building/unit clipping symptoms are resolved on their machine. Preserve both hotfixes. The only fidelity reference remains original Celtic Kings: Rage of War (`CK_RageOfWar.rar`). No original-game executable was run. The two original files used for foliage were checked against RAR CRCs: `assets.pak` (136,583,746 bytes, CRC32 1c2e8f18) and `rle.mmp` (169,864,686 bytes, CRC32 3b4061eb). Original assets and screenshots are local-only; do not redistribute them. The original sprite colors and alpha interpretation continue to depend on the previously implemented decoder; byte-exact decoded pixel comparison is not proof of original engine color fidelity.

## 1. Classic Fidelity Lab

Open Unity → **Age of Conquest → Classic Fidelity Lab**. This EditorWindow is not part of a Windows player build. It can be docked next to the Game view. It links the existing Terrain, Architecture, Units and HUD comparison scenes (stop Play Mode before opening another scene). It also creates a new, unsaved **reference fixture** using the actual `PrototypeView`, normal simulation/renderers, Continent/Small/Normal forest and settlements, requested seed 1729, clear weather, no day/night cycle. Season, local pack use and fog are selectable. It is not a reconstructed original-game map. The seed can fall back deterministically; compare the effective seed and map fingerprint in the capture reports.

1. Open the fixture with `Local original packs` enabled, choose Spring, fog off and `Freeze at initial tick` enabled. Open the Game view at a fixed resolution, e.g. 1024×768 or 1920×1080; click Play. Freeze applies to this isolated developer fixture only. Streaming and rendering continue while the fixture's simulation is paused. Wait for terrain to finish streaming.
2. In the lab, read the current camera/scale. The sliders draft pitch (20–80°), yaw (-180–180°), tactical orthographic zoom (10–32), and local unit/building scale (0.75–1.25, default 1). Click **Apply preview (not saved)**. The actual tactical rig is recreated around the existing focus, using its original world bounds and vertical margin. No map, navigation, simulation, asset-file or game-preference edits are made. Normal match previews are editor-only; pause/resume controls are available only in the fixture. The local scale affects original unit/building body crops, matching shadows, settlement culling/labels, but not fallback sprites or generated foliage. Selection rings remain at the original gameplay scale. Runtime input, culling and visual overlap require Unity acceptance.
3. Click **Restore pre-preview camera / scale** to undo the first preview within this match. The current focus is retained (camera panning is not undone). Stop Play Mode to discard unsaved previews. A strategic view must return to tactical view first.
4. Use **Capture PNG + JSON** or F8 while playing; the lab can request a capture even when the fixture is frozen. Keep the Game view visible; wait for rendering/streaming and check that both files actually exist. **Open capture folder** opens the OS file explorer at the Unity persistent data capture location. The existing screen capture is requested in LateUpdate; the PNG is written by Unity after that request. Do not resize or change the view between sampling and capture. The JSON schema 2 now includes the actual loaded local terrain/architecture/HUD status, rendered unit and local shadow counts (shadow counts include corpses), vegetation type, submitted batches, resident terrain chunks, active units, seed/tick, presentation scale, graphics API, last frame time and Unity allocated/reserved memory. These are diagnostics, not GPU VRAM or a statistically meaningful benchmark. The legacy `infantryCardPixels` and `fortressCardPixels` fields are now explicitly labeled as nominal fallback card extents, not original sprite silhouette measurements.
5. For comparison with the previous fallback graphics, leave Play Mode, reopen the same fixture with local packs disabled and the same season/fog/resolution. Use initial tick and matching effective map seed; the lab also works with a normal match. To observe movement and occlusion, resume the fixture, issue orders and freeze again at the required tick. Resizing, camera changes, Unity domain reload or switching scenes may clear local lab UI state; screenshots and JSON remain on disk.

## 2. Compare with the real original game

Collect actual original CK PNG screenshots yourself at the same resolution (convert original BMP screenshots losslessly to PNG if needed). No CK screenshots or original geometry measurements are supplied by this release. In the lab, load the original PNG and the AoC PNG. The overlay is available only for identical resolutions and preserves native proportions; opacity is adjustable. It does not align distinct maps automatically. Do not interpret pixel differences from different terrain or different frames as renderer errors.

- Click three points per image: the origin and positive endpoints of two **equal-length perpendicular ground edges**. Select edges from a documented or measured ground basis, not arbitrary roof/wall edges. Pixel Y is converted from down to up. Enter HUD top/bottom heights in native pixels. The lab compares the basis angle and HUD fractions. Optional fourth/fifth clicks bound a matching building or the same unit/pose; the lab compares normalized height. Enter the matching object label before exporting both measurement JSONs. Clear points to remeasure.
- An orthographic camera fit requires a measured or explicitly established common world distance in AoC world units. The initial distance field is empty (0). Unknown original world distance means absolute zoom is not established; do not enter a guessed number and claim parity. Fit rejects unsupported pitch/zoom, mirrored or sheared vectors and residuals above 2.5%. Use the fitted pose in the sliders for comparison. Only explicit **Save measured camera.json (local)** writes `LocalClassicArt/camera.json`; replacing an existing profile needs confirmation. The profile keeps schema 1 and adds optional `spriteScale`, defaulting to 1 for older files. Enable the existing **Local measured camera profile (next match)** setting to use it in ordinary play. Manually adjusted sprite scale is not itself a measured camera fit. In Windows builds the local folder is under `Application.persistentDataPath` as before.
- The CLI remains compatible with original F8 schema 1/2 and manual measurements. For matching object annotations it also reports normalized object width/height ratios:

```powershell
py -3 tools/compare-ck-capture.py reference-measurements.json candidate-measurements.json
```

- Optional per-pixel comparison requires Pillow, installed separately from the game's runtime. Both PNGs must be opaque, same-sized, and already aligned. Use a matching patch of terrain, palette sample, HUD or matching isolated object. `--roi` is x, y, width, height in top-left native pixels; omit for full frame. The output must be a fresh directory, preferably below the ignored local art directory. The report includes SHA-256, native pixel error statistics, exact/within-8 RGB fractions and mean color, plus an absolute RGB difference image. These are objective differences, not a perceptual/CK-fidelity score. Never publish source-derived reports or difference images without permission.

```powershell
py -3 -m pip install Pillow
py -3 tools/compare-ck-images.py original.png candidate.png --roi 100 200 200 100 --output LocalClassicArt/fidelity-report-01
```

## 3. Original seasonal foliage (CK-12.10.4)

Previously the tactical vegetation used only independently generated atlas art. The new exporter selects 12 original body samples per season from original entity XML and RLE2, preserving the native pixel crops, alpha and XML origins. Four presentation groups (three deterministic spatial variants each):

| Generated plant group | Observed original source IDs |
| --- | --- |
| Oak (broadleaf analogue) | TR1, TR3, TR4 |
| Pine (conifer analogue) | BOR1, BOR3, TR8 |
| Willow (alternate tree analogue) | TR2, TR5, TR6 |
| Shrub | BUSH01, BUSH02, BUSH03 |

These are visual analogues, not verified botanical identifications. Seasonal XML names differ and some conifers share AS art. Summer uses S. Each atlas is 2048×2048 RGBA32, 16 MiB nominal GPU texture storage (one season loaded per match). Three 512×512 cells in each of four rows share a fixed pixel origin (256,384); source crops are copied without resampling. The shader uses the same opaque depth band and fog anchor as before. Original local trees are static frame 0, not reconstructed wind animations; their seasonal body colors are used without an extra seasonal tint, retaining environment lighting. Card scaling uses original native aspect and a representative spring above-origin pixel span per group against the already generated plant height. This is provisional, not a calibrated original world scale. Generated positions, deterministic variants, navigation, collision and strategic canopy path are unchanged. Grass and ground shadows remain packaged approximations; custom mesh overrides retain priority. A missing/invalid season pack falls back independently. No older pack needs re-exporting.

With the original game's `assets.pak` and `rle.mmp` side by side:

```powershell
py -3 tools/prepare-ck-foliage.py --source "D:\Games\CK_RageOfWar" --output "LocalClassicArt/foliage-s" --season S
py -3 tools/prepare-ck-foliage.py --source "D:\Games\CK_RageOfWar" --output "LocalClassicArt/foliage-a" --season A
py -3 tools/prepare-ck-foliage.py --source "D:\Games\CK_RageOfWar" --output "LocalClassicArt/foliage-w" --season W
```

The exporter refuses to overwrite a folder and publishes a complete pack atomically. Enable **Local original CK graphics and HUD (next match)** to load the relevant foliage pack during ordinary gameplay. The capture report distinguishes `local-classic (grass fallback)`, `packaged-classic`, `mesh` and `none`.

## 4. CK-12.10 acceptance gates (not automatic completion)

| Gate | Implementation/verification status | Required local comparison |
| --- | --- | --- |
| CK-12.10.1 Camera | Measured fit + live preview implemented; prior synthetic fit passed | Original PNG with a known ground basis; verify zoom, pan, perspective at 1024×768 and 1920×1080 |
| CK-12.10.2 World/object proportions | Matching object annotation and bounded local body/shadow scale implemented | Compare same unit, pose and building at comparable zoom; verify selection, labels and no clipping |
| CK-12.10.3 Terrain | Existing pack/transition gallery linked; aligned RGB ROI tool implemented | Compare grass, dirt, roads, shore, mask families and seasonal colors; water animation and exact blend remain open |
| CK-12.10.4 Foliage | 36 original static body samples exported and decoded-pixel verified; runtime loader/shader implemented | Check 3 seasons, original versus fallback, anchors, tree overlap, fog, approximate shadows; animation and grass open |
| CK-12.10.5 Animation | Existing unit gallery linked; annotation/overlay available | Compare directional idle/walk/attack/death frames and timelines, body/shadow synchronization, remaining XML ambiguities |
| CK-12.10.6 Shadows/palette | Existing CK-12.8 output preserved; actual availability counters and aligned comparison | Compare light/shadow intensity, player-color ramps and transparency; no arbitrary retuning |
| CK-12.10.7 Draw order | Existing user-confirmed depth hotfix preserved | Test unit in front of/behind fortress, tree/building overlaps, slopes, fog edges, equal-depth ties, custom meshes and near/far zoom |
| CK-12.10.8 HUD | Existing text hotfix preserved; native HUD measurements and comparison | Check text, faction skins, hit regions, 4K/ultrawide and original panel fractions; exact layout/contextual panels remain open |
| CK-12.10.9 Lab | Implemented in source, deterministic fixture + PNG/JSON tools | Unity compile, open fixture, preview and restore, capture and reopen, compare actual PNGs |
| CK-12.10.10 Acceptance | Open | Record local passes/fails and paired captures for all above; no parity score or 20k claim without actual runs |

Use the worksheet `CK-12_10_ACCEPTANCE_TEMPLATE.md` to record evidence. Do not mark visual or performance gates complete until executed on the user's Unity setup. Next planned implementation is CK-12.12 (0.4.7), including renderer memory/streaming and 20k living/active unit tests, after visual regression review.

## 5. Executed verification and remaining limitations

- 77 Python tests passed (66 previous, 11 new: foliage anchor, bounds, seasonal selection, image ROI/color errors and normalized object metrics). Pillow is only required by the optional image tool/tests, not by runtime or foliage export.
- Real original foliage exports: 3/3 seasons and 36/36 cards. An independent PNG reader decoded the atlas and compared each region against the source RLE2 decoder's RGBA output; crop anchors, tile bounds and SHA-256 checked. No source pixels are included in this project delivery. The original executable was not run.
- 10 new Unity EditMode cases authored (3 projection fits, rejection, legacy profile, 4 native aspect cases, and descriptor validation). No Unity editor or .NET SDK available here: no C# or shader compilation, Unity tests, gameplay screenshot, GPU memory or runtime benchmark executed. Verify the lab and foliage shader in Unity before treating this as visually accepted.
- Default camera and existing HUD dimensions, old pack formats, sprite depth fix and frontend text fix remain unchanged. No simulation source, Jobs source or dependencies changed. New original foliage is selected only when local art is enabled and a valid new pack exists. Exact projection, sprite proportions, original color mapping, alpha, terrain transitions, architecture layouts, animated foliage and overlapping objects remain open. No original screenshot pair was available, so no numerical parity claim.
