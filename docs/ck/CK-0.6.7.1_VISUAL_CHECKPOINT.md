# 0.6.7.1 — Classic Terrain, Water & Map Objects (source checkpoint)

Reference: original Celtic Kings: Rage of War only. No original asset bytes are included in this delivery.

## Implemented

- `TERRAINS.XML` declares ten frames for each of layers 12 (shallow) and 13 (deep); both decoded strips are 512 × 5120. Runtime terrain descriptor schema 2 publishes twenty separately verified 512 × 512 PNGs, retaining the original frame zero filename. Schema 1 remains readable with static water.
- Unity validates every frame, shares the match-owned textures and switches only texture references; no geometry changes or per-frame texture allocations. Reduced motion and strategic view use phase zero via the existing presentation clock. The provisional 5 fps and top-to-bottom strip sequence are not yet verified against the native engine. Additional texture storage is approximately 24 MiB assuming RGBA32 and full mip chains (18 new 512-square frames).
- Architecture schema 2 adds three source composites: Teuton camp (395 × 344), southwest and southeast caves (519 × 434 each). Original class definitions explicitly distinguish the two cave directions. Runtime keeps the existing twelve-entry shadow contract and accepts old architecture descriptors. New body cards are submitted only for currently visible, resident chunks, with the existing sprite scale, XML origin and material/depth path. Camp/cave interaction remains unchanged, and provisional HUD markers remain.
- The architecture gallery includes all fifteen samples when the new pack is available. The capture presentation reports whether animated water and the extended architecture pack are loaded (`localAnimatedWater`, `localMapObjects`).
- Existing terrain masks, seasonal foliage mapping, terrain/collision logic, simulation and default camera orientation are unchanged. Existing foliage exporter was exercised for S/A/W (12 source cards each).

## Local preparation

Keep your existing `LocalClassicArt` directories as a backup. The tools refuse to overwrite an existing output folder. Export to fresh temporary folders using the updated scripts, then replace the matching local folders only after successful export. The source folder must contain your authorized original `assets.pak` and `rle.mmp`. For example, from the project root (PowerShell):

```powershell
$ck = "D:\\Games\\Celtic Kings"
python tools/prepare-ck-terrain.py export --source $ck --output LocalClassicArt/classic-local-spring-new --season SPRING
python tools/prepare-ck-architecture.py --source $ck --output LocalClassicArt/architecture-as-new --season AS
```

Repeat terrain with AUTUMN and WINTER (`classic-local-autumn-new`, `classic-local-winter-new`); architecture with W (`architecture-w-new`). After backup, rename each `-new` folder to the matching name without the suffix. Enable the existing local original graphics option. Existing foliage and shadow packs do not require re-export for this update.

## Verification

- Extracted original assets.pak and rle.mmp from CK_RageOfWar.rar. Verified full terrain exports for SPRING/AUTUMN/WINTER: twenty distinct water PNG hashes per season, all matched descriptor hashes. Verified both AS/W architecture exports: 15 entries, 2048 × 2048 atlas. Verified all three foliage exports using the unchanged importer.
- All 117 Python tests passed across 12 individually executed suites (two new water-strip regression tests); added six Unity frame-selection cases and one extended architecture descriptor case, not executed.
- Unity, C# compilation, native screenshot comparison, actual GPU memory and rendering performance remain unverified in this environment.

## Open fidelity gaps

Native water cadence and frame ordering, wave/shore-rock transition layer, exact mask compositing and selection of A–D variants, ground/grass material placement, native foliage identities and geometry, original building layer depth/sorting, shadows for the new objects, dynamic gates, other service buildings, native camera measurements, unit animation and combat effects, and complete contextual HUD. Teuton and cave bodies are static composites; no new random cave placement or gameplay changes are introduced. Neither visual nor gameplay acceptance is closed; Adventure is deferred and Remastered HD blocked.

## Source digests

| Original archive entry | SHA-256 |
| --- | --- |
| `TERRAIN\TERRAINS.XML` | `0dfa3dc6a69ec995e872b833541c16a2b7ef7bfa1cbbc95aed4cac3992d04ac2` |
| `TERRAIN\SWATER.VQ` | `26e193453c734c04757836ddaced3ad2b83b316714d80d5d2001b2733014aadd` |
| `TERRAIN\DWATER.VQ` | `e984e9113187776477ee47671bab1c37b635c924c82c8d46f84905bc5d1323b4` |
| `ENTITIES\BUILDINGS\TEUTON_CAMP\TEUTON_CAMP_AS.ENT.XML` | `1b24d4f1a3bfd940483bf319aae2349baa1d30a46d4345622218d4b93b747ccb` |
| `ENTITIES\BUILDINGS\TEUTON_CAMP\TEUTON_CAMP_W.ENT.XML` | `d153dbc253f7fe38b3ab017fa6b9115cc4a72ae442ca181f3dbf013fc2796d42` |
| `ENTITIES\MAPOBJECTS\TELEPORT_1\TELEPORT_1.ENT.XML` | `277781f0695cddfa25d68f935c8c6dc218de7ceaa46022965e7abc71a247b677` |
| `ENTITIES\MAPOBJECTS\TELEPORT_2\TELEPORT_2.ENT.XML` | `e5c080663e3d4d6e9af98ff004bb772a4cf09a9a9472ba0f152abf23c47949cd` |
| `CLASSES\TELEPORT_1.SC.XML` | `7886f2f17e7084c998ce588bb107f7cd24765d32bfe85d9a806c2790eb4e61d1` |
| `CLASSES\TELEPORT_2.SC.XML` | `f3a81759cae7d150a5f0999c2ea0e12f5da3a8b14bdbf0b82d6ac6dccf945414` |
