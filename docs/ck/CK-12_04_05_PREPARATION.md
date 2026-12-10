> Historical preparation note. Superseded by `CK-12_04_05_RUNTIME_TERRAIN.md` in 0.4.1; the claims below describe the earlier preparation only.

# CK-12.4 / CK-12.5 — preparation supplement for 0.4.0

**Status: partial implementation, not a released 0.4.1.** The exact 0.4.0
project ZIP was located in the Library but its bytes were unavailable to the
working environment. This supplement adds new files only; it does not replace
existing gameplay, camera, shaders, project settings or ROADMAP.md. Apply it
to a local copy of 0.4.0. It has not been built in Unity or Rider.

## Evidence from original Rage of War

Only `CK_RageOfWar.rar` was inspected. Extracted `assets.pak`, `data.pak`,
`config.ini`, `vxSettings.ini`, `player.ini`, `randommap.pak` and
`Riverside.bfhp` matched their RAR CRCs. The original executable was not run.
The XML `TERRAIN/TERRAINS.XML` in `assets.pak` specifies 16 ordered z layers.
The 40 distinct VQ files include 12 per season and 4 shared ones; one
season-specific texture (GRASS512) is not referenced by those 16 layers.
The water VQs are 512x5120, and the XML declares 10 frames each. Their vertical
frame layout is plausible but animation order and timing remain unverified.

The 56 transition bitmaps are 64x46 grayscale, in four families A–D, each
containing the 14 nontrivial four-corner combinations. The mean intensity
of each 4x4 corner region, thresholded at 128, agrees with its filename
for all 224 tested corners. The bits correspond to TL, TR, BR, BL;
1 means a dark corner. The renderer's actual blend polarity, family
selection, layering, interpolation and world-space footprint remain unknown.

The 64:46 mask aspect ratio is **not** sufficient to identify the original
camera angle. `config.ini` is LZIS-encoded; no camera parameters were decoded.
Do not convert this ratio into a production camera setting.

## Apply and use locally

Copy the supplement files into the existing 0.4.0 root or apply the additive
patch from that root with `git apply --check` followed by `git apply`.
The helper imports the existing `tools/import-ck-art.py` by filename and expects
its public-in-practice functions `Pack`, `decode_vq`, and `png_bytes`, as seen
in the 0.4.0 patch. It uses Python 3.10+ and the standard library only.

```powershell
py -3 tools/test-ck-terrain-preparation.py
py -3 tools/prepare-ck-terrain.py export --source "D:\Games\CK_RageOfWar" --season SPRING --output "Assets/LocalClassicArt/TerrainSpring"
py -3 tools/prepare-ck-terrain.py export --source "D:\Games\CK_RageOfWar" --season AUTUMN --output "Assets/LocalClassicArt/TerrainAutumn"
py -3 tools/prepare-ck-terrain.py export --source "D:\Games\CK_RageOfWar" --season WINTER --output "Assets/LocalClassicArt/TerrainWinter"
```

The output path must not already exist. Keep generated assets local, out
of version control and public distribution. No original bitmap, texture,
XML payload or generated preview is shipped in this supplement.

Each export creates 16 distinct PNGs, 56 BMPs, `pack.json`,
`comparison-map.json`, and `comparison-preview.png`. The manifest preserves
z order, terrain types and XML attributes, relative paths and SHA-256 hashes.
The comparison layout covers all 16 binary corner patterns; the preview
uses Ground 1 and Grass 1 with the family A masks. It is an offline synthetic
contact sheet, not a reconstructed original map or Unity scene. Black-mask
coverage is an explicit hypothesis, not a verified original blend equation.
Additional terrain pairs are recorded as future test cases, not rendered.

## Camera measurement workflow

Capture the original game at a known viewport resolution. Measure the screen
displacements of equal ground distances along two perpendicular world axes
on a level patch. Under an axis-aligned orthographic model, pitch is
asin(depth pixels / horizontal pixels), and Unity orthographic size is
viewport height * world distance / (2 * horizontal pixels). The helper
calculates the estimates; do not use them if yaw or perspective assumptions
are violated. The world distance must use the chosen simulation units and
the viewport must exclude HUD space where applicable.

```powershell
py -3 tools/prepare-ck-terrain.py camera --horizontal-pixels 100 --depth-pixels 50 --world-distance 10 --viewport-height 800
```

The values above are a synthetic example (30 degrees, size 40), not original
CK calibration. Measure sprite anchors and world scale separately; do not
change simulation coordinates just to match art proportions.

## Verification

- 10 standalone synthetic regression tests passed.
- Real archive: all 56 BMPs loaded by Pillow; 224 corner means validated.
- Three local seasonal pack exports succeeded (16 textures / 56 masks /
  16 layers each), with independent NumPy/Pillow VQ/PNG adapter matching
  the documented importer function interface. All preview PNGs opened.
- The exact 0.4.0 importer module could not be executed because the project
  ZIP was unavailable. The adapter is analysis-only, not shipped.
- No Unity compilation, scene, camera controller or runtime renderer verified.
- No 20,000-unit performance measurement was performed.

## Remaining integration

1. Recover exact 0.4.0 source and run helper against its existing importer.
2. Integrate configurable camera and world-to-screen calibration into the
   actual existing controller; capture comparable reference screenshots.
3. Import local textures with deliberate color space and mask settings;
   sample original-size textures without changing simulation coordinates.
4. Implement batched terrain blending with verified polarity and variants;
   keep original prototype fallback. Do not silently substitute artwork.
5. Turn the comparison recipe into a real scene, compare seasons, transitions,
   roads, shores, water and unit/building anchor positions.
6. Connect manifest pack IDs to a runtime selector independent of simulation;
   prove that switching does not reset game state and respects asset licensing.
7. Update the original ROADMAP.md and release version after integration.
