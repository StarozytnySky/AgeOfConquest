# CK-12.12 — Classic rendering performance (0.4.7)

## Evidence and scope

The exact 0.4.6 release ZIP is the baseline. The user reported it works well;
final measured original screenshot parity is still open. Keep the confirmed
sprite-depth and frontend typography hotfixes. The only original visual source
is the supplied Celtic Kings: Rage of War archive. No original artwork is
included in the release. All generated assets remain outside version control.

## Changes

- `ClassicAtlasQueue<T>` owns a single CPU worker/result per pack (one unit-body
  queue, one unit-shadow queue). Each known slot is requested once. Up to 72
  body and 72 unit shadow requests, but only two active CPU payloads; requests
  contain known paths, not decoded arrays. Workers read bounded JSON/PNG files,
  validate SHA-256, descriptors and PNG dimensions, and decode the known exporter
  filter-zero RGBA PNG format using raw DeflateStream and Adler verification.
  The existing Unity PNG decoder remains the compatibility route for alternate
  PNG layouts or unsupported fast-path decoding. Workers never create textures,
  materials or meshes. Unity's string JsonUtility.FromJson overload supports
  background threads. At most one body and one shadow result is uploaded on the
  main thread each render frame. The GPU upload itself is not asynchronous and
  may still stall. Pending and failed bodies/shadows use independent fallbacks.
  Pending deaths may join their original timeline if the clip arrives in time;
  otherwise the corpse expires. The match-owned queue drops pending requests
  at teardown; a bounded in-flight CPU read can finish but cannot publish.
- Body raw RGBA32 preserves all channels, including reserved alpha 254 team
  color markers, and uses exact bottom-up rows, point filtering and existing
  crop UVs. Never enable lossy block compression on the marked alpha channel
  without an independently tested team mask. A verified compressed PNG is
  retained for compatibility if the device substitutes or rejects raw upload.
- Shadow shader samples linear R8 red as alpha, with no change to depth or
  blending. The same byte alpha is used; unsupported R8/alternate PNGs retain
  RGBA. Architecture shadows use R8 synchronously at match startup when
  available. Comparison galleries retain the synchronous RGBA path because
  their ordinary GUI texture preview expects an alpha channel. Body and shadow
  residency budgets remain 320 MiB and 192 MiB respectively, charged by the
  selected storage format. If the R8 upload falls back to RGBA the budget is
  rechecked. These are nominal texture bytes, not total actual VRAM or CPU
  staging memory. No atlas is evicted while referenced by an active batch;
  supported original content fits these limits. Resources are match-owned.
- Cache per-clip row lookup and camera basis, reorder safe culling checks,
  avoid repeated path allocation and duplicate selection checks. Preserve
  original timing, directions, origins, visual scale, depth, fog, blend and
  256-card GPU instancing. Existing movement Jobs/Burst and normal simulation
  remain unchanged. The optional stress-only factory argument populates all
  playable classes with classic rules; default legacy workloads are unchanged.
- New F8 report fields and Fidelity Lab show unit/shadow bytes, pending/failed
  atlas counts, actual R8 count, sprite submission CPU and atlas pump CPU ms.
  `AOC.ClassicSprites.Submit` and `AOC.ClassicSprites.AtlasUpload` markers are
  available in the Unity Profiler. The sample buffer is preallocated; the
  benchmark avoids allocating capture DTOs and strings each frame.

## Offline verification and nominal savings

Re-exported 72 unit body atlases and 71 shadow atlases from original packs.
`tools/verify-ck-atlas-streaming.py` checks the canonical PNG structure, SHA-256,
CRC, bounded zlib output, all rows and pixels against Pillow. It verifies the
bottom-up RGBA order and alpha bytes of the offline model, not the C# runtime.
Body atlases contain 2,000,683 alpha-254 pixels; none are intentionally changed.

| Textures (all supported clips, one architecture season) | RGBA32 MiB | R8 path MiB |
| --- | ---: | ---: |
| Unit body atlases (72) | 290.500 | 290.500 |
| Unit shadow atlases (69) | 160.500 | 40.125 |
| Architecture shadows (one season) | 16.000 | 4.000 |
| Total | 467.000 | 334.625 |

Nominal saving: 132.375 MiB (75% for the shadow subset; about 28.35% of this
combined subset). Does not include terrain, foliage, UI, packaged fallback,
materials, driver alignment, temporary CPU buffers or other resources. Actual
residency depends on requested clips and device support. The three known
unsupported shadow clips remain unsupported; no invented replacements.

Run the independent verification against already exported local art:

```powershell
py -3 tools/verify-ck-atlas-streaming.py --units LocalClassicArt/units --shadows LocalClassicArt/shadows
```

Requires Pillow, already used in the previous fidelity tools. No local asset
re-export or additional tool is needed for normal gameplay with existing packs.

## Unity benchmark: real living population, not synthetic quads

1. Open the project in its configured Unity editor. Confirm compilation and
   shader import. Run EditMode and PlayMode tests.
2. Open `Age of Conquest > Benchmarks > Classic Rendering (CK-12.12)`.
3. Set 20,000 living units, Local original packs on, Fog of war on, Async
   loading / R8 shadows on. Choose Open benchmark fixture, then Play. It uses
   a generated Huge world, requested seed 1729, dense vegetation, spring,
   clear weather, mixed Gaul/Roman roster (18 visual classes), Burst movement
   and normal navigation, combat, AI and economy. The unsaved scene is separate
   from the regular match; don't save over a shipped scene. The camera starts
   at the home settlement with zoom 32; use the same Game view resolution.
4. Keep camera still and do not pause or enter strategic view during the first
   run. Warmup: at least 120 frames, at most 900, requiring 30 consecutive
   frames without queued unit/shadow/terrain work where possible. After 300
   tactical frames, the tool writes CSV and TXT in
   `Application.persistentDataPath/Benchmarks` (open via report folder button).
5. Stop Play Mode, reopen the fixture with the same options but disable Async
   loading / R8 shadows; compare reports. This disables the new atlas I/O and
   R8 path while retaining common 0.4.7 renderer improvements, not a byte-for-
   byte 0.4.6 baseline. Compare only like-for-like actual local sprite coverage,
   camera, resolution, VSync and hardware. Repeat with fog off, camera pan/zoom,
   tactical/strategic switches, different seasons and 5k/10k/50k workloads.
6. Use Unity Profiler CPU/GPU/Memory, Frame Debugger and a Windows player build
   for final profiling. Report real FPS, P95/P99/max frame time, simulation tick
   time (separate simulation suite), GPU time, allocations and memory. Frame time
   includes VSync/cap/scene/AI; sprite CPU ms measures submission plus atlas
   work, not GPU duration. Report includes warmup peaks; the synchronous atlas
   cost is included in sprite CPU time, not the asynchronous pump counter.
   Requested population is not visible sprite count; normal combat, AI, hunger
   and recruitment may change living counts. Require actual at least 20k living
   units throughout the final acceptance workload. No final measured 20k or
   60 FPS guarantee is made by this source delivery.
7. On a normal match, check original team colors, opacity, orientation, shadows,
   complete buildings/units, text, fog, deaths, and missing pack fallback.
   During first use placeholders may appear briefly while the atlases load.
   Repeated restarts must not retain old workers' GPU resources. In the fidelity
   lab wait for Pending=0 before comparing images. Save F8 reports for diagnosis.

## Remaining work

82 Python tests ran here (77 previous + 5 new). The new Unity tests cover
raw orientation/markers, checksum, noncanonical fallback, timeline parity,
queue sequencing/disposal, R8 upload, original Unity PNG comparison and
20k classic-roster fixture. No Unity or .NET SDK exists in this environment;
those 11 authored EditMode cases, shader compilation, actual GPU rendering and
runtime benchmark could not be executed. Further GPU BCn compression, separate
team masks, presentation Jobs/Burst/spatial indexing, indirect rendering,
async GPU uploads, memory eviction and final profiling are deferred until real
measurements justify their trade-offs. Original 1:1 visual acceptance remains
open. Resume CK-13.7 hero squads after the runtime regression check, keeping
final CK-12.12/CK-14 acceptance gates in the roadmap.
