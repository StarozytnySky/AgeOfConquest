# CK-12.8 — Shadows, indexed player colors and depth (0.4.4)

## Local workflow

The only reference is the supplied original Celtic Kings: Rage of War. Use
authorized `assets.pak`, `data.pak`, and `rle.mmp` outside the repository. No
original graphics are shipped. Export into fresh folders; tools refuse to
overwrite. If upgrading, rename the old local folders first (keep a backup
until the new output is verified). From the project root:

```powershell
py -3 tools/prepare-ck-shadows.py --source "D:\Games\CK_RageOfWar" --output "LocalClassicArt/shadows"
py -3 tools/prepare-ck-units.py --source "D:\Games\CK_RageOfWar" --output "LocalClassicArt/units"
py -3 tools/prepare-ck-architecture.py --source "D:\Games\CK_RageOfWar" --output "LocalClassicArt/architecture-as" --season AS
py -3 tools/prepare-ck-architecture.py --source "D:\Games\CK_RageOfWar" --output "LocalClassicArt/architecture-w" --season W
```

Existing 0.4.3 body packs remain valid; re-exporting enables the new indexed
color masks. Enable the existing local original graphics option and start a
new match. Use Classic Unit Comparison and Classic Architecture Comparison in
the Unity editor to see matched original silhouettes and anchors. Galleries
show the exported source RGB (team recoloring occurs in match shaders).

## Evidence and implementation

- Match layer-2 replacement to each animation's layer-1 body in original
  entity XML; require equal actual frame counts and direction columns, use the
  same frame index and original offsets. 69 of 72 clips exported, totaling
  8,084 frames. RPrinciple, RScout and HeroRoman death shadows have invalid/
  unsupported frame counts; no speculative frame substitution.
- Architecture: all 12 reference samples for AS and W contain a decodable
  shadow; union source silhouettes into a separate atlas per season. Only
  existing settlements render in gameplay; walls, gates and towers remain
  gallery samples. No new gameplay entities.
- Indexed team mask: observed type-2 table entries 0..63 equal 0x6666 and
  RGB palette entries 0..63 duplicate 64..127. For explicitly player_color
  XML images only, mark these reserved indices with alpha 254; ordinary
  decode, non-team indices, transparency and RGB are unchanged. For unknown
  tables do not recolor. This is a conservative inferred mask, NOT a proven
  original team-color transform. The shader uses the existing faction tint
  with a luminance-like ramp; the original color ramp is not yet known.
  60/72 body atlases and both architecture body atlases contain marked pixels.
  Index/normal draw modes are not recolored by this new rule.
- The sprite shader interprets alpha 254 as an opaque marked pixel and
  alpha 0 as transparent. Original silhouettes use black alpha 128
  (provisional opacity), straight-alpha blending, no depth write, a queue
  before body alpha test. Ground projection preserves projected source crop
  on a horizontal plane; actual height relief can clip or hide parts of a
  shadow. The separate procedural selection ring remains; missing unit shadows
  use existing ellipse; missing building silhouettes leave prior art unchanged.
  Shadows of missing death clips are not invented.
- Local body matrices now use XML anchor depth plus a small constant view bias
  instead of the previous crop-dependent lift. Foliage already uses origin
  depth. This gives a common provisional depth convention for local bodies,
  not exact original layered sorting. Body pixels below the origin can be
  occluded by terrain; ties and mixed prototype/local assets need runtime
  inspection. Static architecture is flattened; multi-layer building
  foreground/behind transitions are not yet implemented.
- Match-owned shadow atlas cache uses validated dimensions, SHA-256, frame
  counts, crop bounds, matching scale, and fixed IDs. Separate budget is
  192 MiB for unit shadow cache (160.5 MiB nominal for all supported unit
  atlases), plus a separately owned architecture cache (one 16 MiB atlas
  loaded per match). Existing body texture budget 320 MiB is unchanged.
  Atlases are loaded synchronously on first use; instanced submissions use
  fixed buffers. Selection rings remain independent. Corpse snapshots retain
  faction tint. No simulation, nav, balance or job changes.

## Verification and outstanding gates

55 Python regression tests passed (17 importer, 14 terrain, 8 architecture,
9 unit, 7 new shadow/palette tests). All 71 exported shadow PNGs, 72 unit
body atlases and 2 architecture body atlases independently checked using
Pillow for SHA-256, alpha values, dimensions, crop bounds and non-overlap.
Three Unity EditMode regression cases added but NOT executed.
No Unity/.NET SDK available here; compile/shader, scene switching, exact
original color/alpha, ground relief/occlusion, depth ties and benchmark at
20,000 active units remain open. Do not equate asset decoding with 1:1 visual
acceptance. CK-12.9 UI is next; visual acceptance CK-12.10 and performance
CK-12.12 remain gates.
