# CK-09/10 — Classic architecture and unit visual identity (0.3.3)

## Reference and scope
Exclusive source baseline: Celtic Kings: Rage of War (`CK_RageOfWar.rar`); see CK-01/02 and UNIT_REFERENCE.csv. The manual describes existing settlements and civilization-dependent infrastructure, not free-form base construction. The reference unit table distinguishes Gaul Swordsman/Spearman/Archer/Horseman and Roman Hastatus/Principle/Archer/Scout; Hero is a common base. The following is an original, independent presentation pack for the existing prototype archetypes, not a reconstruction of copyrighted source pixels or a complete class model.

## CK-09: settlement art
`AocClassicSettlements.png`: 2048 × 1024 RGBA, six 512 × 512 cards, column = Village/Fortress/City; row 0 Gaul, row 1 Roman (top-down authoring). Gallic huts, thatched roofs, palisades and timber towers contrast with Roman tiled roofs, masonry, battlements and civic buildings. Each is a single baked cluster with a magenta cloth region for ownership tint. Roads, doors, walls and houses in the image are decorative: no new navigational barriers or individual building interactions.

`ClassicSettlementRenderer`: one shared material/card, reusable instance buffers bounded by 96 sites, padded atlas rects. Tactical rendering uses a foreground anchor sized from the existing 4/7/10 m settlement envelope; culling has a conservative card-sized margin. Known settlement snapshots govern visibility and owner tint; remembered ownership must not reveal hidden capture. Stable founding style is assigned from HomeFaction, or deterministic stable ID parity for neutral sites, not current owner. This is a temporary display mapping because civilization identity is not yet a simulation field. Strategic mode hides the new cards and retains the pre-existing strategic markers. Custom mesh/material overrides and unsupported-instancing fallback retain the legacy buildings. Tactical labels project above the new artwork.

Limit: baked projection assumes the provisional 45-degree camera, a near-flat site and approximate footprint depth. The entire cluster has one depth plane; exact per-building occlusion, slopes, scale and individual structures require CK-12/13. No new shadow casting, navigation or collision semantics.

## CK-10: unit art
`AocClassicUnits.png`: 2048 × 4096 RGBA, 96 × 96 cells, 16 used columns (8 headings per faction), 40 used rows (5 archetypes × 8 poses). Frames: 640. Normalized foot anchor 7/8 down the cell. Roman and Gallic silhouettes have different shield shapes, helmets, garment/armor details; the existing shared tint shader colors only authored magenta regions, not the entire model. The same ground shadow, selection indicator, simulation tick pose timing, fog and culling remain.

| Existing UnitKind | Gaul visual reference | Roman visual reference |
| --- | --- | --- |
| Infantry | Swordsman | Hastatus |
| Spearman | Spearman | Principle |
| Archer | Archer | Archer |
| Cavalry | Horseman | Scout |
| Hero | Common Hero, Gallic style | Common Hero, Roman style |

Faction 0=Gaul and faction 1=Roman are temporary visual mappings, not rules for future player colors or team/nation configuration. No balance changes, no new recruitable types, no death or special animations, no extracted CK sprites. Animation retains the previous 2 idle / 4 walk / 2 attack sample frames per direction; the original durations are reference values only. The additional historical classes, complete animation sets and hero equipment remain open. No promise of 1:1 visual equivalence.

## Acceptance and performance
- Open Main Menu in Unity, start Continent/Medium seed 1729 (fog off for initial art review), F7: sites 2.5D and Sprites counters. Check both factions, all available settlement types, zoom, labels, movement around the sites, pause, restart and Space. Re-enable fog, test remembered and captured sites; verify style is stable and owner visibility correct.
- EditMode: ClassicSettlementArtTests (9 new cases) and ClassicSpriteAnimationTests (existing indexing test now covers 640 cells). Expected 299 Unity EditMode cases, 25 PlayMode, 188 standalone simulation and 17 launcher cases. Run Windows build and compare editor/player behavior.
- Unit atlas RGBA32 theoretical 32 MiB, settlement atlas 8 MiB, together 40 MiB excluding driver/engine overhead; no mipmaps to prevent cell bleeding. Previous unit atlas was 8 MiB. GPU fill, overlap and memory profiling remain CK-14. Batch count is bounded and not a measured frame-time guarantee.
- Regenerate independently with `python tools/generate-classic-units.py` and `python tools/generate-classic-settlements.py` (Pillow, authoring only). No source-game files required to build or play. Art register updated.

Status: CK-09 first pack and CK-10 partial presentation delivered, both runtime/art acceptance open. CK-11 next, CK-12 calibration then CK-13 gameplay. Unity/.NET SDK unavailable in authoring environment; no actual Unity compilation, shader execution or NUnit pass claimed.
