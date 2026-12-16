# CK-12.10 visual acceptance worksheet

Keep filled worksheets and screenshots local (prefer LocalClassicArt/VisualAcceptance/).

Build: 0.4.6
Unity / graphics API / GPU: ______
Original CK edition and resolution: ______
AoC resolution and effective seed: ______
Reference image / candidate PNG and JSON (file names, tick): ______
Measured camera profile and sprite scale: ______

Use PASS / FAIL / BLOCKED / NOT RUN, never infer a pass from source code.

| Case | Expected | Status | Evidence / notes |
| --- | --- | --- | --- |
| CK-12.10.1 | Matched ground basis, calibrated pitch/yaw/zoom, no mirrored or sheared fit | NOT RUN | |
| CK-12.10.2 | Matching unit and fortress silhouette size; no cropped lower portion; near/far zoom | NOT RUN | |
| CK-12.10.3 | Terrain color, roads, beach, water, seams and mask family transitions | NOT RUN | |
| CK-12.10.4 | 3 seasonal foliage packs, fallbacks, native proportions, anchors, fog, overlap | NOT RUN | |
| CK-12.10.5 | Matching direction, frame/pose, anchor, attack/death and shadow synchronization | NOT RUN | |
| CK-12.10.6 | Player color masks, non-team colors, opacity, shadows and selection | NOT RUN | |
| CK-12.10.7 | Units before/behind buildings, tree overlaps, slopes, fog memory, custom 3D meshes | NOT RUN | |
| CK-12.10.8 | Text visible; both faction skins; HUD fractions; input at 1024×768, FHD, QHD, ultrawide and 4K | NOT RUN | |
| CK-12.10.9 | Lab opens; fixture starts/freeze/resume; preview/restore; F8 PNG/JSON; measurement and overlay | NOT RUN | |
| Regression | 0.4.5.1 clipping and 0.4.5.2 menu text fixes stay resolved in the new build | NOT RUN | |
| CK-12.10.10 | All material failures resolved or explicitly accepted; reproducible evidence attached locally | NOT RUN | |

CK-12.12 is a separate performance gate: profile 20,000 simultaneously active living units across a map, including a representative dense visible battle. Do not substitute fixture FPS or screenshot metrics for the benchmark.
