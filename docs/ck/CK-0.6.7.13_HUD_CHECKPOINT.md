# 0.6.7.13 — Native Contextual HUD & Input (source candidate)

Base: 0.6.7.12. Exclusive reference: original Celtic Kings: Rage of War.

## Source and implementation
- Audited 17 original CMDBAR/INFOBAR INIs, 68 numeric rectangles and COMMANDS.XML (150 commands, 132 button declarations, 19 cursor attributes). Common MINIMAP.INI declares a 273x292 window; runtime use, anchor and projection are not established. Source expressions, conditional context layout and complete command ordering remain open.
- Shared layout now uses original selection name (114,12,225,20), health frame (110,30,164,30) and health region (137,39,124,4), and fits 51px command artwork in existing slots. Selected and empty backgrounds use distinct source art. Detail/economy position is an adaptation to keep existing information visible. Portrait-only fallbacks retain text. Existing command semantics and keyboard bindings remain unchanged; bottom slot ordering is not the native dynamic command matrix.
- HUD exporter: 375 textures (previous 266 all byte-identical; 109 additions), 1,744,915 decoded pixels, 103,369-byte manifest; bounds 400 entries and 2,000,000 pixels. Existing hash and dimension checks retained. Includes original building and Teuton portraits, selected backgrounds and health images, town action and Stonehenge ritual button states. Original Roman CREATE MULE and ATTACH paths still missing; fallback retained. No duplicate entries with fidelity extension.
- HUD now prefers source civilian identity (same as body art), shows visible selected structure health and appropriate national portrait (where identified) and Stonehenge portrait. Town action icons, six ritual icons and food sales states connect to existing commands; two unimplemented rituals remain disabled. No new gameplay commands, no new ritual mechanics.
- Fog-filtered minimap remains at 4 Hz, now accepts left click/drag on the drawn image only, clamps at map boundaries and centers the camera without issuing a world order. Drag capture persists outside the image until release and resets on focus loss/pause/match restart. Clicking from strategic view restores tactical view before centering. Camera footprint is a conservative axis-aligned approximation on the ground plane, not a measured native polygon. No right-click order from the minimap.
- Delayed 350 ms command tooltip displays complete existing title/cost text when native full-size button art is used; missing native icons retain text. Source cursor directories (three CUR files, seven images) and 28 font files audited; mapping, rendering, exact font metrics and contextual target feedback remain open.
- Seven supported resolution arithmetic checks recorded (640x480, 1024x768, FHD, QHD, 2560x1080, 3440x1440, 4K). Actual UI Toolkit clipping, hit routing, DPI and screenshot comparison require Unity.

## Rebuild local art
Old HUD packs remain readable but lack the additions. Regenerate only `hud`; fidelity remains compatible. Move old pack to a unique backup location (exporter refuses to overwrite an existing output).

```powershell
$ck = "D:\\Steam\\steamapps\\common\\CK_RageOfWar"
if (Test-Path "LocalClassicArt/hud") {
    Move-Item "LocalClassicArt/hud" "LocalClassicArt/hud-0.6.7.12"
}
py -3 tools/prepare-ck-hud.py --source "$ck" --output "LocalClassicArt/hud"
py -3 tools/inspect-ck-native-hud.py --source "$ck" --hud "LocalClassicArt/hud" --output "native-hud-review.json"
```

## Verification and outstanding acceptance
- 194/194 Python tests across 22 suites (four new audit cases), 375 PNG pixel round-trips via independent PNG reader and source decode, source and PNG hash validation, 266 old PNG hashes unchanged.
- 13 NUnit cases authored, not run; six modified C# files checked for lexical regressions and balanced delimiters (not compilation). No Unity or .NET compiler available.
- All H01–H06 remain partial: full context layout/command matrix, queue and inventory placement, source minimap projection, exact fonts/cursors, input/fog/visual parity and resolution screenshots still open. Earlier map/unit/effect blockers retained. Random Map unchanged; Adventure deferred; Remastered HD blocked.
- 0 accepted / 28 partial / 8 other open of 36. Next implementation: 0.6.7.14 Terrain, Water, Vegetation & Environment.

Original art remains local only, not included in the release archives.
