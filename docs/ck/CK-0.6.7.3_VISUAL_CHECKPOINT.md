# 0.6.7.3 — Classic Projectile Source Art & Neutral Death Presentation

Exclusive reference: original Celtic Kings: Rage of War. No original art is distributed. Adventure is optional; Remastered HD is blocked until full in-scope Classic parity.

## Implemented

- Explicit independent Teuton casualties are captured on the alive-to-dead transition caused by neutral retaliation. The read-only presentation record stores camp-local ID, owner, class, position, facing and tick. A bounded list (4096) is pruned at 8800ms; active rosters, damage, movement and player population are unchanged. The renderer samples the original death clips and shadows, respecting current fog and chunk visibility. This is source implementation only; Unity runtime acceptance remains open.
- Original Arrow1, Arrow2, Arrow3 and FireArrow grids are now exported into the fidelity pack, preserving crop offsets, source hashes and exact timeline metadata. Their 32 directions are allowed only by the projectile exporter/verifier. Each has 512 frames (16 rows × 32 directions) and 512 corresponding shadow frames. These are source assets, not yet rendered in battle. Native flight trajectory, source offset semantics and launch/impact timing must be established before integration; no damage logic was changed.
- All production Python image tools that import Pillow now provide an install instruction when the package is missing. `requirements.txt` lists Pillow >= 10.0.0. The exporter and verifier report unmatched shadow ID, pose and reason. Original reference inspection found `Crow/death` raises `Invalid frame count` during native sprite metadata decoding; the actual user pack manifest is needed to confirm their warning is the same. No fabricated shadow fallback was added.

## Original source evidence

| ID | Entity | Frame count | Duration | Entity SHA-256 |
| --- | --- | ---: | ---: | --- |
| Arrow1 | `ENTITIES\VISUALS\ARROW\ARROW.ENT.XML` | 512 | 495 ms | `53ef0c1ecd321416abd9d2726bc26f5c4847954dccb7ad1fd7ed6326f860ed10` |
| Arrow2 | `ENTITIES\VISUALS\ARROW\ARROW.ENT.XML` | 512 | 495 ms | `53ef0c1ecd321416abd9d2726bc26f5c4847954dccb7ad1fd7ed6326f860ed10` |
| Arrow3 | `ENTITIES\VISUALS\ARROW\ARROW.ENT.XML` | 512 | 495 ms | `53ef0c1ecd321416abd9d2726bc26f5c4847954dccb7ad1fd7ed6326f860ed10` |
| FireArrow | `ENTITIES\VISUALS\ARROW\FIRE_ARROW.ENT.XML` | 512 | 528 ms | `dcd2e14317f5abc94610e9971dbb37cc771d70d1a23245d9a9262e2883e16cfb` |

All four targeted body and shadow exports from original assets passed the independent verifier: 2048 frames each, nominal body bytes 8 MiB and shadow R8 bytes 2 MiB. The full fidelity pack was not re-exported. Old manifests without projectile IDs remain accepted.

## Local preparation

From the repository root in PowerShell:

```powershell
py -3 -m pip install -r requirements.txt
$ck = "D:\\Steam\\steamapps\\common\\CK_RageOfWar"
py -3 tools/prepare-ck-fidelity-art.py --source $ck --output "LocalClassicArt/fidelity-new"
py -3 tools/verify-ck-fidelity-art.py --pack "LocalClassicArt/fidelity-new"
```

The importer refuses to overwrite a folder. After successful verification, keep a backup of the existing fidelity folder and rename the new folder to fidelity. This re-export is optional for the Teuton death visuals if the 0.6.7.2 pack is already prepared; the four new projectile atlases are not required for gameplay yet.

## Verification

- 123/123 offline Python tests passed across 14 suites, including four new tests for projectile export mapping, shadow mismatch, missing dependency diagnostics and verifier pairing.
- Real original arrow source export and independent PNG verification passed for all four targeted atlases and shadows.
- One new Unity EditMode fixture authored for casualty metadata and lifespan; no C# compiler or Unity available here.
- Native runtime death rendering, projectile flight and source-to-candidate comparison remain open. Other open visual scope: mule graphics (native Wagon class has no explicit entity), architecture shadow layers, sort/occlusion, terrain transitions, shoreline, complete contextual HUD and paired camera calibration.
