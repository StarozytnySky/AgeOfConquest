# 0.6.7.7 — Classic Runtime Visuals & Audit

Exclusive reference: Celtic Kings: Rage of War. Adventure is optional and deferred. Remastered HD is blocked until every in-scope Classic acceptance gate is closed.

## Implemented in this checkpoint

- Player and regular-unit bow actions (Gaul/Roman archers and regular TeutonArcher class) now emit an optional read-only cosmetic snapshot at the existing committed strike. Only attacks whose source and target are visible to the prototype's player-zero observer are captured. Expiry is ten ticks, the ring holds at most 8192 records, and overflow discards oldest records with a diagnostic counter. The tactical local renderer enables recording only once its original Arrow1 clip is loaded. Strategic and headless simulation do not need the records. The renderer samples the original 32-direction clip and its matching shadow when available, culls by chunk and current fog, and never schedules a hit.
- The trace interpolates the recorded source and target positions over ten ticks (the 495ms source clip rounded to 20 Hz). This is a **provisional post-strike visual**, not native projectile ballistics: damage occurs at the current simulation action tick before the trace reaches the target. No new damage, target acquisition, projectile collisions, fire effects or combat timing changes. Exact source offsets, native timing, per-class variants, towers, ships and independent neutral camp troops are not yet integrated.
- The optional schema-3 body and silhouette packs now replace the existing single short-wall sample in tactical play when both packs validate and match the base architecture scale. Missing, invalid or mismatched packs retain the older body/shadow path. Matching the prototype perimeter's world-X axis against projected short-wall connection axes is explicitly provisional. No new walls, connected geometry, gate animation, individual long-wall layer rendering, or navigation changes are implied.
- F8 captures report actual arrow and directional wall submissions, availability of directional wall art, nominal directional wall atlas bytes, and dropped arrow traces. The rendering benchmark appends four CSV columns with these counters and reports their maxima. Older columns keep their positions. The wall atlas nominal cost is 32 MiB for two 2048-square RGBA32 textures; this is not measured VRAM.
- Synchronize VERSION (which was stale at 0.6.7.4), the Unity bundle version, README and ROADMAP. No original art is distributed.

## Source evidence and decisions

The previously verified original Arrow1 source clip contains 16 rows × 32 directions and has a 495ms source timeline (see `CK-0.6.7.3_VISUAL_CHECKPOINT.md`). This does not establish travel duration or the original damage moment. The current trace is a presentation approximation and remains an open fidelity item.

The previously exported seasonal `layers.json` records for both nations define short-wall variants 0–3 with connection axes vertical, positive diagonal, horizontal, negative diagonal; variants 4–7 repeat those undirected axes with different ordering/offsets. The current renderer chooses only variants 0–3, interpreting these coordinates in the projected plane. Native world-to-source connection geometry is not established by these records; the current simulation has only independent perimeter samples, not a connected native fortress. Long-wall layers and gates are not inferred from short-wall metadata.

## Local preparation

Existing exports remain usable. For new visuals, run from the project root in PowerShell with a legally installed original game:

```powershell
$ck = "D:\\Steam\\steamapps\\common\\CK_RageOfWar"
py -3 -m pip install -r requirements.txt
py -3 tools/prepare-ck-fidelity-art.py --source $ck --output "LocalClassicArt/fidelity-new"
py -3 tools/verify-ck-fidelity-art.py --pack "LocalClassicArt/fidelity-new"
py -3 tools/prepare-ck-architecture.py --source $ck --output "LocalClassicArt/fortifications-as" --season AS --fortifications
py -3 tools/prepare-ck-architecture.py --source $ck --output "LocalClassicArt/fortifications-w" --season W --fortifications
```

Skip the directional exports if valid packs already exist. Importers require new output paths; after successful fidelity verification, preserve the old `fidelity` directory under a separate name and rename `fidelity-new` to `fidelity`. Do not overwrite or delete the original game data. Restart the match to reload local packs.

## Visual acceptance matrix — open until observed

| Scenario | Required evidence | Status |
| --- | --- | --- |
| Camera and world scale | Paired original/candidate captures at equal resolution, known ground axes and measured scale | Open |
| Terrain and shoreline | Spring/autumn/winter; shallow/deep water, coast, animated waves and transitions | Open |
| Fortifications | Both nations; independent short-wall sample and eventual connected native perimeter, gates and layer occlusion | Open |
| Unit presentation | Idle, walk, attack, death, body/shadow directions; wildlife and transport | Open |
| Projectile presentation | Visible bow fight, hidden targets, rapid arrows; native launch/impact and effects separately | Open |
| Contextual HUD | Selection, command icons, minimap, health, gate policies and all supported resolutions | Open |
| Asset compatibility | New packs, old packs, absent packs, malformed pack fallback | Open |
| Runtime performance | 20,000 active-unit complete Unity render benchmark, CPU/GPU and memory counters, no silent overflow | Open |

Capture matching original and candidate scenes at the same resolution and camera mode. Use F8 in the candidate; the JSON and PNG are stored under the Unity persistent data path in `VisualCaptures`. Use the existing measured-reference JSON format and record pairs with:

```powershell
py -3 tools/record-classic-visual-pair.py --reference-json original.json --reference-png original.png --candidate-json candidate.json --candidate-png candidate.png --scenario "bow combat, matching view" --output TestResults/visual-bows.json
```

This records geometry and hashes, not automatic visual parity. Assess animation timings with recordings and original data; a static screenshot cannot establish them. Use the existing `Age of Conquest > Benchmarks > Classic Rendering (CK-12.12)` Unity menu to record the full world performance fixture. Verify that `arrowSprites` / `directionalWallSprites` are positive in scenes deliberately showing those objects, and that dropped arrow visuals are understood in heavy fights.

## Verification

- 127/127 offline Python tests passed across 14 suites.
- Nine new C# NUnit cases authored (one managed combat invariance test, five wall-axis cases and three arrow-interpolation cases); not compiled or executed here. Unity, C# compilation, GPU, and paired captures are unavailable in this environment.
- No new local art export was required for this source batch; the existing verified Arrow1 and seasonal directional atlases are the inputs.
- Contextual HUD, native architecture sorting, gate animation, native arrow flight, paired visual acceptance and the mandatory gameplay audit differences remain open. No Library or user-local asset changes. No full Classic acceptance claim.
