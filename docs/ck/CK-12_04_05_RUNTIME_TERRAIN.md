# CK-12.4 / CK-12.5 — Local terrain integration and camera profiles (0.4.1)

## Implementation and verification boundary

Base: the user-uploaded AgeOfConquest.rar (VERSION 0.4.0 with the previous
preparation supplement already present). Original reference: only the supplied
Celtic Kings: Rage of War archive. No Imperivm material was used. This delivery
adds source code, a local exporter, shader, camera configuration, comparison
scene generator and tests. Unity 6000.7.0f1, the .NET SDK and the original game
runtime were not available here. Unity compilation, shader compilation, play
mode, actual reference-camera measurement, visual parity, and 20k-unit
profiling remain open. No original graphics, game executables or extracted
texture payloads are distributed.

## 1. Install the local graphics pack

Use your own authorized copy of the original game. Extract the archive
outside the project (e.g. `D:\Games\CK_RageOfWar`, containing `assets.pak`).
From the project root, using Python 3.10+:

```powershell
py -3 tools/prepare-ck-terrain.py export --source "D:\Games\CK_RageOfWar" --output "LocalClassicArt/classic-local-spring" --season SPRING
py -3 tools/prepare-ck-terrain.py export --source "D:\Games\CK_RageOfWar" --output "LocalClassicArt/classic-local-autumn" --season AUTUMN
py -3 tools/prepare-ck-terrain.py export --source "D:\Games\CK_RageOfWar" --output "LocalClassicArt/classic-local-winter" --season WINTER
```

The output directory must be new. If you have an earlier preparation export,
choose a new temporary directory, verify it, and replace the old directory
manually. Do not copy data into `Resources`, `StreamingAssets` or the project
repository. `LocalClassicArt/` at the project root is ignored by Git and
outside the Unity asset database. In a built Windows player the expected
folder is `Application.persistentDataPath/LocalClassicArt`, normally
`%USERPROFILE%\AppData\LocalLow\DefaultCompany\AgeOfConquest\LocalClassicArt`
for the current PlayerSettings. Copy only your permitted local exports there.
The project ZIP and patches intentionally contain no decoded original assets.

The exporter retains the original ordered 16-layer definition, VQ PNG
files, 56 BMP transition masks, source/PNG SHA-256 hashes, and the original
comparison preview. It now produces `runtime.json` (flat schema 1), a
1024x184 linear `transition-atlas.png` with 64 fields (four families ×
16 patterns), and two separately cropped 512x512 static first water frames.
The 0000 and 1111 fields are generated constants; the remaining 56 are exact
grayscale mask samples converted from black to upper coverage. The water
strip playback sequence is not asserted or animated.

## 2. Select the art pack

Open the project in Unity Hub / Unity 6000.7.0f1 and start the existing
Frontend scene. In Settings, enable **Local original CK terrain (next
match)**. Start a new match with procedural terrain and the exported season.
Summer uses the spring pack, because the reference defines three season
folders. The packaged independent prototype remains the default. Missing,
invalid, or unsupported local textures fall back to the existing renderer
with a warning. A custom terrain catalog remains the fallback if configured.
For the direct Prototype scene use the serialized `useLocalClassicTerrain`
field on PrototypeView instead.

Selection is intentionally applied at match creation, not during active
combat. There is no game-state reload or simulation coupling to art selection.
The future independent HD pack is not implemented. Original sprite,
building, vegetation, UI and sound integration remain later tasks.

The runtime loader bounds the manifest and image size, restricts paths to
direct local PNG files, checks SHA-256 and the PNG header before decoding,
keeps texture dimensions, and releases owned GPU resources at match
teardown. Corner data is uploaded once per map as a point-sampled linear
RGBA texture. Its four channels encode TL/TR/BR/BL layer IDs (first byte
also stores mask family). World-aligned corner coordinates cross pooled
chunk boundaries. The same shared shader samples up to four distinct
layers in original z order using actual masks; no texture objects per tile
or unit. Water remains the existing hydrology mesh with two local static
materials. The underlying integer simulation, world generation, movement,
pathfinding, collision, picking and chunk budgets are unchanged.

Initial gameplay mapping: grass 3, highland 6, local road 7, rock 8,
shore sand 9, shallow/deep water 12/13, main road 14. The comparison scene
also loads ground and alternate grass layers. Actual reference type mapping,
exact mix/priority at three-way junctions, variant-selection rules,
color channels, VQ orientation, repetition density and shore effects still
require visual validation. Gameplay uses mask family A initially;
B/C/D are available in the comparison grid. Black-as-upper coverage and
32×23 source texels per world metre are explicit provisional choices,
not reverse-engineered original rendering rules. No simulation metres
or sprite dimensions are altered based on these hypotheses.

## 3. Comparison map

In Unity choose **Age of Conquest > Classic Terrain Comparison**.
The menu asks whether to save any modified scene, then opens a new unsaved,
empty comparison scene with one component. Select its season in the
Inspector and enter Play Mode. It builds 70 separated cells in a single
mesh with the gameplay shader:

- 64 patterns: A–D × 0000–1111, ground 0 versus grass 3.
- Six layer pairs: 0/7, 3/6, 3/9, 9/12, 12/13, 3/14.
- On-screen labels identify masks and layers; `showLabels` can be disabled.
- The default camera is axis-aligned and uses asin(46/64) ≈ 45.95° for
  comparison of the bitmap aspect only. This is not a measured CK pitch.
- `useMeasuredCamera` uses the optional local profile's pitch/yaw; the
  grid always fits the viewport in overview mode rather than applying the
  tactical zoom. No original textures are saved in the scene.

For a gameplay A/B comparison, choose the same fixed map seed, scale,
family, season, settlement count and initial match configuration.
Capture the packaged mode and local mode with F8 (PNG plus JSON in
`Application.persistentDataPath/VisualCaptures`). The report now records
`terrainArt` as `local-classic`, `packaged-classic` or `fallback`.
The actual deterministic map fingerprint should stay the same.

## 4. Camera / world proportions

The existing fixed-angle orthographic camera supports pitch, yaw,
tactical zoom, cursor-anchored zoom and the strategic overview. Defaults
remain 45°/45°/18 Unity units until measured. No screenshots of the running
original game were supplied. Do not infer the original camera yaw or world
scale solely from the rectangular mask dimensions.

Measure two equal, known-length ground axes in an original unscaled
game screenshot (flat terrain, same ground origin, X right/Y up; negate
the screenshot's downward Y displacement). Establish the reference
ground distance in Unity metres explicitly, using known map-grid anchors
rather than a guessed character height. Use the actual camera pixel height.
The command below is a **synthetic example** (not an original measurement):

```powershell
py -3 tools/compare-ck-capture.py camera-profile --axis-x 84.85 60 --axis-z -84.85 60 --distance 4 --height 1080 --output "LocalClassicArt/camera.json"
```

The example represents approximately 45° yaw, 45° pitch and size 18.
The fit calculates horizontal scale, pitch and yaw from the measured
2x2 ground basis and rejects mirrored/sheared observations, residual
above 2.5%, non-finite data and parameters outside the existing rig
range (pitch 20–80°, zoom 10–32). It creates a new profile without
overwriting an existing one. Enable **Local measured camera profile
(next match)**, separately from art selection, or the corresponding
PrototypeView inspector field. The rig uses the validated local values.
Missing or invalid data retain the inspector defaults.

Use the existing comparison script's two-file mode for reference/capture
JSON axis lengths, angle/headings and HUD fractions. Record at least one
original tactical capture and one original overview, compare landmark
proportions and screen spans, then revise this provisional mapping.
The same camera basis is used for picking and visibility in the existing rig.

## 5. Verification

```powershell
py -3 tools/test-ck-art-import.py
py -3 tools/test-ck-terrain-preparation.py
```

The existing 17 importer tests and 14 terrain/calibration tests pass
in the analysis environment. All three seasons were exported using
the actual uploaded 0.4.0 importer plus the new runtime output. Independent
Pillow verification confirms 48 layer references (16 per season),
192 atlas fields (64 per season, pixel-for-pixel), all PNG dimensions
and SHA-256 values, and 6 static water frames. See
`CK-12_04_05_RUNTIME_VALIDATION.json`.

New Unity EditMode cases cover all corner patterns, shared edges, the
category mapping, comparison grid, path validation, season IDs and
camera validation. Run Unity EditMode and PlayMode test suites locally.
Check Console and shader compilation, run the comparison scene for each
season, test missing/corrupt pack fallback, compare F8 captures at equal
seed, and return to the menu and start a different pack to check teardown.
Check the previously reported Entities Graphics first-open exception
separately. No 20,000-unit performance claim is made; profile the local
renderer in the later acceptance/performance gate.
