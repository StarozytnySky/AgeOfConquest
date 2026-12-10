# CK-12.1–12.3 — Original asset decoding and local importer (0.4.0)

## Scope and evidence

Only the supplied Celtic Kings: Rage of War archive `CK_RageOfWar.rar` was used.
Nine original files (eight PAKs and the external `rle.mmp`) were extracted to a
temporary analysis directory and verified against their RAR CRCs. The original
executables were not run. No original textures, sprite frames, palette payloads,
or music are included in this delivery. Use the importer only with assets you
are permitted to use; keep generated output local.

### CK-12.1 — HMMSYS packs

Six HMMSYS pack directories and 5,330 records were parsed with bounds checks,
case-insensitive lookup, duplicate detection and safe name validation. The
new reader retrieves complete selected payloads, not just index metadata.
`minimap.pak` (LZSS) and `randommap.pak` (LZIS) are separate formats and are
not supported by this reader. Package overlay/patch precedence is not inferred:
choose the pack explicitly. No generic archive extractor is provided.

### CK-12.2 — Observed graphics formats

- VQ: all 40 `mbqv` records in assets.pak decoded into RGBA buffers, comprising
  17,045,248 pixels. Header: 44 bytes; mode 0/1 uses 8/16-bit indices; a codebook
  contains four 16-bit colors per vector; horizontal four-pixel blocks reconstruct
  the image. RGB555 expansion is provisional; original channel interpretation,
  texture orientation, transparency, tiling and seasonal blending need visual
  confirmation. Water strips are not yet integrated as animations.
- IMGRLE: 26-byte header and observed 54-byte external frame records.
  The `pamm` reference is an absolute byte offset into the separate 169,864,686-byte
  `rle.mmp`. Standard frame rectangles use inclusive endpoints. Per-row 16-bit
  offsets locate runs; skip/count pairs describe transparent spans and literal
  indexed pixels (encoding 1) or silhouette spans (encoding 7).
- Types 1/2 use a 256-entry palette in supported records. Type 2 includes an
  additional 512-byte table; retained locally as metadata, but its team-color
  interpretation is unverified. Type 4 is decoded as a black shadow with
  provisional alpha 128. No claim is made about original alpha, anchoring
  semantics, color conversion, or timeline/direction ordering.
- 1,449 of 1,591 MMP records in assets.pak passed structural checks for every
  frame (69,593 frames). 142 records were rejected or unsupported. This is
  structural validation, not a visual comparison of all frames.
- Fully decoded 1,216 swordsman frames across idle, walk, fight, death, taunt,
  transition and their separate shadows, plus 19 selected tree and arena frames.
  Two larger arena assets are among the unsupported records.
- Selected real BMP verified. BMP export copies the bitmap intact, not a decoder.
  Detailed results: `ASSET_DECODE_VALIDATION.json`.

### CK-12.3 — Local workflow

The new `tools/import-ck-art.py` uses Python 3.10+ and the standard library only.
It supports explicitly selected HMMSYS records, VQ -> PNG, supported
IMGRLE -> individual transparent PNGs plus JSON crop/offset metadata, and
BMP copy. It rejects malformed/unsupported formats, bounds frame and image
sizes, and refuses to overwrite an existing output directory. Failed exports
do not publish a partial asset directory.

1. Extract your own original RAR outside this repository (e.g. `D:\Games\CK_RageOfWar`).
   The source directory must contain `assets.pak` and `rle.mmp` side by side.
2. Install Python 3.10+ if not already present. Open PowerShell in the
   AgeOfConquest project root. Use `py -3` (or `python` if configured).

```powershell
py -3 tools/import-ck-art.py --source "D:\Games\CK_RageOfWar" list --contains GSWORDSMAN
```

3. Export one terrain texture and a complete idle animation:

```powershell
py -3 tools/import-ck-art.py --source "D:\Games\CK_RageOfWar" export --entry 'TERRAIN\SPRING\GRASS1024.VQ' --output 'Assets/LocalClassicArt/GrassSpring'
py -3 tools/import-ck-art.py --source "D:\Games\CK_RageOfWar" export --entry 'ENTITIES\UNITS\GSWORDSMAN\GSWORDSMAN_IDLE.RLE.MMP' --output 'Assets/LocalClassicArt/GaulSwordsmanIdle'
py -3 tools/import-ck-art.py --source "D:\Games\CK_RageOfWar" export --entry 'ENTITIES\UNITS\GSWORDSMAN\GSWORDSMAN_IDLE_SHADOW.RLE.MMP' --output 'Assets/LocalClassicArt/GaulSwordsmanIdleShadow'
```

For one sprite frame add `--frame 0` and choose a fresh output directory.
Use `--pack PATCH1.PAK` explicitly to select a patch record. The output
contains PNG/BMP files and an `asset.json` manifest with original entry hash,
dimensions and per-frame coordinates/offsets. Unity can import these image
files as regular textures. To inspect alpha select a PNG in the Project
window; use the Inspector preview. Do not copy exported images to Resources,
StreamingAssets or version control. `Assets/LocalClassicArt` and its root
.meta are ignored. Do not force-add them.

This is an external conversion importer, not yet an automatic Unity renderer
integration. Gameplay still uses the independent prototype atlas. No import
settings, runtime asset selection or HD pack is installed by the tool. A later
stage must calibrate the original projection and metadata, construct atlases,
configure filtering/alpha, validate visual parity and implement pack selection.

## Tests

```powershell
py -3 tools/test-ck-art-import.py
```

All 17 synthetic regression tests passed in the analysis environment.
Actual original sample decoding was performed as described above; exported
sample PNGs were verified with an independent image reader. Unity, .NET and
runtime visual tests were not run. The previously reported Entities Graphics
first-open exception remains unresolved. CK-13.7 onward is paused, not removed.
No claim of 20k performance or visual parity is made.

Next: CK-12.4 camera/proportion calibration and CK-12.5 initial terrain
integration, with original screenshots at known resolution and explicit
texture orientation/color checks; finish unsupported graphics as needed.
