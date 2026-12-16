# 0.6.7.10.5 — Native Projection, Settlement Art & Decoration Grid

## Scope and evidence

The owner supplied an AgeOfConquest screenshot and an original Celtic Kings screenshot showing a Roman settlement on Riverside. The reference match uses the original screenshot only, not a new Unity runtime capture. Three source building composites (RArena, RBlacksmith, RTownhall) match at one source pixel per reference screenshot pixel. Their recovered anchor positions share the exact horizontal translation -6264 px; the vertical fit using source Y / sqrt(2) and 22 mm per raw height value has a maximum residual of 0.542 px. This is strong evidence for the authored default projection, not acceptance of all maps/camera states.

- Authored pitch 45 degrees, yaw 0 degrees; generated map camera unchanged.
- 64 source coordinate units per metre retained; native reference 64 px/m, sprite visual scale 44/64.
- Default authored zoom uses screen height / 128, clamped to 5–32; authored calibration uses camera-authored.json independently of generated camera.json.
- Raw terrain height uses 22 mm per sample; authored terrain texel density (64,46) versus generated (32,23).
- Structure labels are contextual by default (selected/hovered); F7 restores diagnostics. Existing full HUD acceptance remains open.

## Native decoration and architecture

DECORS.INI and source decoration grids identify 125 grid types (including the empty type) with an 8-bit type and two four-bit offsets multiplied by four. Six original ElhaSmall placements from the screenshot confirm the decoded offsets. Native class variants and grid types are exported from the user's local original installation. The exporter retains the first source frame; animation, source light, masks and unsupported image kinds remain open.

| Season | Body entries | Shadow entries | Unsupported variants | Pixel-verified crops |
|---|---:|---:|---:|---:|
| Spring | 159 | 116 | 33 | 275 |
| Autumn | 159 | 116 | 33 | 275 |
| Winter | 159 | 116 | 33 | 275 |

825 crops independently reconstructed and compared byte-for-byte against decoded source pixels. The atlas pair is 2048x4096 plus 2048x2048 (nominal RGBA 48 MiB for one season). Optional native renderer uses chunked placements and existing batch buffers; no GameObject per decoration. The package does not distribute original assets. Tower and village variants, static houses, trees and props are source-backed when available; existing fallbacks remain for unsupported entries. Riverside coverage: 909 of 1,223 nonempty grid placements and 132 of 133 selected static object records; these are source/import coverage counts, not measured onscreen counts. No arbitrary relocation or gameplay behavior is added for static objects.

## Local preparation

From project root, PowerShell:

```powershell
$ck = "D:\Steam\steamapps\common\CK_RageOfWar"
py -3 tools/prepare-ck-native-decor.py --source "$ck" --output "LocalClassicArt/native-decor-spring" --season spring
```

Repeat with autumn/winter for those seasons. Existing map and architecture imports remain compatible. The optional exporter refuses an existing output directory; move an older generated directory aside before regenerating. Use F8 to capture current metrics, F7 for labels/diagnostics. Compare the same Roman settlement with the original, preferably same resolution and viewpoint.

## Verification and limitations

153 Python tests across 16 suites passed; 13 new NUnit cases authored, not executed. Unity and .NET compiler unavailable in this environment. No claim of repaired visual gaps or runtime acceptance until a new paired capture. Native gate footprints, animation, routes, scenario/start rules and other map admission remain open. Native lighting, transition masks, unsupported direct-color image encoding and complete vegetation/building shadow coverage remain open. Random Map remains unchanged. Remastered HD blocked.

See the companion JSON for calibration measurements and source hashes.
