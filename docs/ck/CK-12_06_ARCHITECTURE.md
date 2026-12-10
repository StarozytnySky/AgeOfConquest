# CK-12.6 — Original architecture (0.4.2)

## Implementation

Base: exact released 0.4.1 project ZIP. Exclusive reference: original `CK_RageOfWar.rar`; no Imperivm material. The original executable was not run.

The RLE2 frame record contains a 32-bit flag at frame offset 38. Flag 0 uses
16-bit row offsets and flag 1 uses 32-bit row offsets. In the actual archive
71,076 observed external records had flag 0 and payload <= 65,535 bytes,
260 flag 1 and larger payloads. Of those 260 wide frames, 216 decoded successfully;
44 belong to six records with unsupported IMGRLE headers. All selected
architecture frame-zero layers decoded successfully, including original
Gaul/Roman outposts and Roman town hall. The old 0.4.0 decoder rejected these
large frames. No claim is made that every RLE2 layout is supported.

The local exporter reads selected `.ENT.XML` image and layer definitions.
It retains z, sort offsets, crop, XML offsets, source entry names/hashes and
frame count in `layers.json`. The static body is assembled by z, sort Y, and
layer index in ascending order, with transparent pixels skipped. This is a
provisional ordering; `drawmode` semantics, player-color remapping, variation
selection and shadow composition are not reproduced. Shadows are decoded for
verification but omitted from the body atlas. All samples use frame zero.

Two local-only 2048x2048 RGBA atlases (AS and W) were generated, each containing
12 samples: Gaul/Roman town hall, outpost, representative house, tower, short
wall and long gate assembly. The long wall assembly is a gate reference;
its exact state/animation is not validated. Non-winter seasons share AS.
`architecture.json` carries atlas dimensions, SHA-256, ordered entry IDs, crops
and a common **provisional** 44 pixels/world-unit scale. Runtime checks the
manifest, dimensions, bounds, overlap and file hash before loading. The local
atlas is a separate optional fallback from local terrain. The existing
instanced settlement card renderer selects six body samples for existing
settlements, uses XML origin + crop, original aspect ratio, and a view-depth
lift to reduce flat terrain clipping without changing orthographic projection.
The label follows the cropped body. Prototype palette remapping is disabled
for local bodies. Founding nation remains stable; current owner HUD and fog
logic remain unchanged. Authored overrides are preserved. No new gameplay
structures, footprint changes, wall collision, gate animation or full town
layouts are added. Unit art is unchanged. Exact depth interaction with units,
slope and buildings, color, scale, and ordering are not established.

## Local usage (PowerShell)

Extract your authorized original game outside the project, with `assets.pak`
and `rle.mmp` side by side. From the project root:

```powershell
py -3 tools/prepare-ck-architecture.py --source "D:\Games\CK_RageOfWar" --output "LocalClassicArt/architecture-as" --season AS
py -3 tools/prepare-ck-architecture.py --source "D:\Games\CK_RageOfWar" --output "LocalClassicArt/architecture-w" --season W
```

The output directories must not exist; keep generated original assets local.
For standalone players use the `LocalClassicArt` folder under Unity's
`Application.persistentDataPath` (not Assets/Resources or StreamingAssets).
Enable **Local original CK terrain / buildings (next match)** in settings,
start a fresh match. Test with AS and winter and missing/corrupt files.
Use **Age of Conquest → Classic Architecture Comparison**, enter Play,
choose season on the component before entering Play. This is a gallery of
12 cropped images at common scale, not a decoded original city map. Yellow
crosses mark the projected source origin. Compare against original screenshots
at known resolution and adjust pixelsPerWorldUnit only after measurement.
Never commit/distribute the original generated atlases.

## Verification

- 17 importer, 14 terrain/calibration, 8 architecture tests pass (39 total).
- Both real exports: 24 composites total, 76 layer frame-zero decodes.
- Wide frames: 216/260 decoded; unsupported headers are listed in JSON.
- Authored Unity EditMode tests for six mappings, invalid descriptors and
  projected anchors. Unity, C# compilation, shaders and visual scene tests
  not executed; no .NET or Unity installation in this environment.
- Simulation, navigation, dependencies, and 20k target unchanged. No 20k
  performance result claimed. Previously reported Entities Graphics first-open
  exception remains open. See roadmap for acceptance gates.
