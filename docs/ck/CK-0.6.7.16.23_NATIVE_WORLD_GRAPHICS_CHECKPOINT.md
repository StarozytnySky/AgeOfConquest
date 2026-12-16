# Age of Conquest 0.6.7.16.23 — Native World Graphics & Environment Completion (candidate)

Base: 0.6.7.16.22. Original reference: Celtic Kings: Rage of War only.

## Implementation
Core Classic priority: T02/T03/T04 and E05 advance. Export 43 seasonal vegetation aliases (258 source crops; 108 spring, 114 autumn, 36 winter) with verified source origins and independent static shadows. Shift+F12 toggles a presentation-only preview using the 3460 ms sum of XML durations, six physical rows and a provisional padded ping-pong order; the conflicting 6200 ms declaration remains unresolved. Atlas loads on first activation (16 MiB spring/autumn, 4 MiB winter), then retains it until match disposal; old packs use static art. Remembered and reduced-motion objects use row zero, unexplored objects are not submitted. Shift+F12 also enables the source Watersteps clip (4x8, 800 ms) at visible shallow-water cells within 250 mm of observed moving land units; 400 ms staggered probe interval, fixed 512-event capacity, no navigation changes. Shift+F11 toggles conservative fog edge shading: manual bilinear alpha never below the authoritative point sample, neighbor chunk coverage and no change to simulation visibility. Existing F11/F12 and Ctrl+F12 behavior retained. 258 vegetation crops and 32 Watersteps frames checked against source evidence; all 30 earlier atlas and descriptor files byte-identical. No building layer changes, native water wave algorithm, new ship reflections, or exact CK fog blend claimed. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked.

| Season | Aliases | Frames | Atlas dimensions | RGBA32 bytes |
|---|---:|---:|---|---:|
| Spring / Summer | 18 | 108 | 2048 × 2048 | 16777216 |
| Autumn | 19 | 114 | 2048 × 2048 | 16777216 |
| Winter | 6 | 36 | 2048 × 512 | 4194304 |

- The 13 logical frame durations are 140, 200, 300, 140, 400, 500, 200, 140, 200, 500, 300, 140, 300 ms. The candidate row mapping is 0,0,1,2,3,4,5,4,3,2,1,0,0. Neither this padding nor placement phase is established as native playback.
- All six stored rows retain native XML anchors. Row zero exactly matches every previous static alias. Static shadows remain unchanged.
- Waterstep events are presentation-local and use existing Fidelity art. Land navigation excludes shallow water; this is shoreline feedback, not restoration of the original engine's wading or emission rules. No hidden effects are rendered.
- The fog preview preserves opaque unexplored terrain in the mask and never reduces point alpha. Shader and depth behavior still need live visual comparison.

## Local update

```powershell
py -3 tools/manage-ck-local-art.py update --source "$ck" --pack native-decor-spring --pack native-decor-autumn --pack native-decor-winter
```

Use an authored map and local CK art, Shift+F12 for vegetation/shore feedback; Shift+F11 for conservative fog edges. Both previews start disabled; use F8 to capture numeric counters. The existing Fidelity pack supplies Watersteps. No original textures are bundled.

## Verification

319/319 Python tests passed in 37 suites; 15 additional NUnit test cases authored, not executed. Source verification: 258/258 seasonal vegetation crops (including 43 row-zero/static matches), 32/32 Watersteps crops, and 30/30 previous atlas/descriptor files identical to a clean 0.6.7.16.22 export. Unity/.NET/shader compilation and live captures unavailable.

## Acceptance

0/36 runtime acceptance; 29 partial, 1 complete offline (runtime open), 4 verification advanced, 2 other open (A06 deferred; V05 open). No acceptance gate closed. Unity/.NET and shader compilation unavailable; visual captures and 20,000-unit benchmark not run. Remaining priorities: exact world layering and ship reflections, water waves and light, native command feedback and interactive HUD, then paired runtime acceptance.
