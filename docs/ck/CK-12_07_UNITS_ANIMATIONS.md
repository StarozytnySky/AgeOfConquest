# CK-12.7 — Original unit animations (0.4.3)

## Scope and evidence

Only the supplied Celtic Kings: Rage of War archive was used. `assets.pak`,
`data.pak`, and external `rle.mmp` match the source RAR CRCs. No original
game executable was run. All generated source graphics stay local and outside
Unity's Assets directory, build and Git. Use only assets you have permission to use.

- `tools/prepare-ck-units.py` resolves each original `.SC.XML` class reference
  from `data.pak`, the corresponding `.ENT.XML` body layer from `assets.pak`,
  and the supported indexed RLE2 frames from `rle.mmp`.
- 16 playable non-hero class IDs and two explicit provisional hero appearances
  (GHero01/RHero6) exported: 72 clips (idle, walk, attack/defence, death);
  8,708 decoded body frames. 8 or 12 columns, source crop rectangles and
  animation replacement offsets are retained. The stable enum-to-art
  mapping is independent of faction for named classes.
- Original direction columns were visually inspected in swordsman and
  horseman idle frames: 0 faces down, quarter-turn left, half-turn up,
  three-quarter-turn right. The frame records appear row-major. Direction
  and row interpretation still need cross-class runtime visual confirmation.
- XML positive frame durations are retained, omitting zero-duration
  sentinels. Source image counts differ from declared XML rows in five
  clips (Viking attack/death, druid and priest defence, Roman spearman idle).
  Actual row counts are used, standard ping-pong sequences are reconstructed
  where supported, and the five discrepancies are marked `exactTimeline=false`.
  All clips retain `actionTime` as metadata; it never changes the
  authoritative attack schedule. No claim is made about original special
  actions, transitions, team remapping, or exact playback of every source row.
- Atlases use compact power-of-two dimensions, transparent padding and
  SHA-256; provenance identifies original class, entity, body image and
  original XML attributes. All 72 PNGs were decoded independently with Pillow
  and their manifest bounds, crop spacing, hashes and timing sums checked.

## Local setup

Extract the authorized original game outside this project (e.g.
`D:\Games\CK_RageOfWar`). The folder must contain `assets.pak`, `data.pak`,
and `rle.mmp` together. Python 3.10+; exporter uses only the standard library.

```powershell
py -3 tools/prepare-ck-units.py --source "D:\Games\CK_RageOfWar" --output "LocalClassicArt/units"
```

For a smaller test export use `--class GSwordsman --class GHorseman`;
the output directory must be new or absent. Partial exports are supported
for inspection, not merged into existing folders. To replace a previous export,
rename the old local folder before creating another one. The exporter only
publishes a complete requested set after successful conversion.

In the Unity editor, open **Age of Conquest > Classic Unit Comparison**,
enter Play Mode, select a class and pose, then inspect all 8/12 directions.
Pause/Resume and Restart are available. The yellow cross marks the projected
XML origin. The preview uses the same validated clip and frame sampling
as gameplay; it is not a screenshot of the original engine.

In the game settings, enable **Local original CK terrain / buildings / units
(next match)**, then start a new tactical match using Classic Sprites
(not the optional Entities Graphics backend). In a built player the local
folder is `Application.persistentDataPath/LocalClassicArt/units`, not the
build's StreamingAssets. The independent packaged atlas remains the default.
Missing, invalid or over-budget clips fall back independently.
The battle HUD reports local living sprites, visible death snapshots and batches.

## Runtime integration

- `LocalClassicUnitPack` owns one shared material/texture for each loaded
  class+pose atlas. Each slot attempts loading once per match; PNG dimensions,
  bounded reads, SHA-256, atlas bounds and timeline are checked before use.
  Textures use point sampling, no mipmaps, clamp, and are destroyed at match end.
  The nominal RGBA unit-body cache cap is 320 MiB (all exported clips occupy
  290.5 MiB if uploaded as RGBA32, excluding materials, driver overhead, CPU
  decode temporaries, terrain/buildings and other resources). Loading is lazy
  and synchronous on first visible use; profile first-use stalls and memory
  on the target machine. There is no eviction or background streaming yet.
- `ClassicSpriteArmyRenderer` uses stable identity, observed displacement,
  visible target direction, attack windup/cooldown and authoritative tick.
  Idle/walk loop; attack and death clamp. Frame sampling is at the 20 Hz
  simulation tick, not an interpolated per-render clock. Animation timing
  does not alter unit movement, attack damage, navigation or gameplay.
- Body batches are grouped by actual atlas/material, 256 instances per draw,
  with reusable arrays and one shared card mesh. The old selection/ground
  shadow path remains. Source palette remapping is deliberately disabled for
  local body materials until CK-12.8; the selected ground ring remains.
- Crop and XML offsets are projected using the same provisional 44 px/world
  unit as architecture. The original source camera and unit/building scale
  are not yet measured. Depth lift and cutout ordering are provisional.
- The authoritative match removes casualties immediately. A bounded list
  (maximum 4,096) shows death clips only for recently observed retired IDs
  (within five simulation ticks) whose last position remains visible in fog.
  These are visual snapshots, not corpse entities; they cannot be selected,
  targeted or affect collision. Death outside view, after a long render gap,
  or while strategic view is active is not reconstructed. Position at
  retirement can differ from last observed position. Future authoritative
  presentation events and proper corpse/shadow ordering are still open.
- Legacy, Wagon/Mule, naval, neutral, and other not-yet-mapped classes retain
  packaged visuals. Hero appearance is selected by current two-faction
  prototype convention; character-specific appearance is deferred.
  Mage defence is a visual reference only; no magic gameplay is added.

## Validation

```powershell
py -3 tools/test-ck-art-import.py
py -3 tools/test-ck-terrain-preparation.py
py -3 tools/test-ck-architecture.py
py -3 tools/test-ck-units.py
```

All 48 Python tests passed (17 + 14 + 8 + 9). Authored Unity EditMode tests
for known class mapping, 8/12 direction mapping, frame boundary/loop/clamp,
descriptor rejection and projected anchor. Unity and .NET are not installed
in this verification environment; no C# compilation, shader test, PlayMode
test, actual visual parity or 20,000 active-unit FPS result is claimed.

Next: CK-12.8 original shadow frames, original palette/player color semantics,
alpha and inter-object draw order; resolve the remaining visual and runtime
gates before accepting fidelity. No simulation source or packages changed.
