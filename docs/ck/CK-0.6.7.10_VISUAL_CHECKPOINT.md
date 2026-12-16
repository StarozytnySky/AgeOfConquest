# CK 0.6.7.10 — Native settlement sources, static gates and service layers

## Status

Candidate implementation, not complete visual acceptance. A01, A03, A04 and A05 advanced; A02 remains open. No gameplay damage, economy, settlement placement, gate timing or navigation rules were changed.

## Native source investigation

The original skirmish HPFS files contain readable XML settlement records. The new local scanner resolves source classes by their actual `id`, not by filename. Five maps yielded 182 readable records, including 18 fortified towns (6 Gallic, 12 Roman). Eight matched blocks failed parsing, and two additional opening tags did not produce complete matched blocks. 691 of 716 native connection endpoints match a unique tower exactly; all 716 have a closest tower within 16 native units. The scanner preserves original object numbers, coordinates and anchor-relative offsets, records candidate distances and ambiguity, and never claims approximate joints are exact. It is not a full HPFS filesystem or LZIS decoder.

Native gate declarations in `CLASSES/GWALLL00–07.SC.XML` use `GGate0–7`; Roman `RWALLL00–07.SC.XML` uses `RWallL00–07`. Both inherit `Gate` and declare `CVXGate`. This corrects the earlier assumption that long segments were merely a visual gate proxy. All 32 seasonal entity definitions use body layer 3 for the Gallic middle panel or Roman bars. They have no decoded motion timeline. In Unity's existing layered wall renderer, closed gates show all source layers, open gates hide only layer 3 and retain the other layers. The original combined shadow stays unchanged; exact shadow motion and gate transition timing remain unverified. The current gate still occupies its existing simulation cell.

## Service architecture

The new optional atlas exporter resolves twelve native class variants, including both base service rosters and two alternate native variants. Each season yields 32 body layers at 2048×4096 and 11 silhouettes at 2048×1024; the Gallic barracks definition has no separate shadow. All 64 body crops and 22 union shadows were checked against source decoding, including atlas hashes and dimensions. Nominal RGBA32 texture allocation is 40 MiB for one seasonal pair (not a measured GPU peak). The two alternate variants are available locally but are not selected until native layout placement is implemented.

The runtime uses the ten base service variants at simulation positions, preserves founding style, owner tint and fog checks, draws separate source layers using the existing projected sort-offset approximation, and avoids duplicate rendering in the previous supplemental sprite path. Source z bands are recorded but are not yet a native depth algorithm. Missing, invalid or scale-incompatible optional atlases retain the existing supplemental fallback. The prior Roman tavern fallback importer incorrectly pointed at the Gallic Tavern; it now points at the class-backed RHouse01.

F8 records `localServiceLayers`, `serviceSprites`, `serviceAtlasBytes`, `gateSprites`, and `openGateSprites`. `serviceSprites` counts submitted service buildings, not the individual body layers. The benchmark appends `service_sprites` and `service_atlas_bytes`.

## Local usage on Windows

Run in the project root. Only original, locally owned game resources are used. No original maps, sprites or extracted asset payloads are included in release archives.

```powershell
$ck = "D:\Steam\steamapps\common\CK_RageOfWar"
py -3 tools/inspect-ck-settlements.py --source "$ck" --map "$ck\Scenarios\Riverside.bfhp" --map "$ck\Scenarios\Four kingdoms.BFHP" --output "LocalClassicArt/native-settlement-reference.json"
py -3 tools/prepare-ck-service-architecture.py --source "$ck" --season AS --output "LocalClassicArt/services-as"
py -3 tools/prepare-ck-service-architecture.py --source "$ck" --season W --output "LocalClassicArt/services-w"
```

The scanner output is local reference data, not a gameplay map import. The output path must not already exist. The new service packs are optional and require local Classic architecture enabled. If the layered `fortifications-as`/`fortifications-w` packs from 0.6.7.8 are already installed, their stored layer indices work without re-export; otherwise generate them using `prepare-ck-architecture.py --fortifications`. A clean or temporary output directory is required for each exporter.

## Verification

- 133/133 Python cases across 14 suites; five new architecture/source regression cases.
- 16 new NUnit cases authored (service mapping/validation, gate directions and panel visibility); not executed because .NET/Unity are unavailable here.
- Native source map reference scan executed against five original skirmish maps; both fortification packs re-exported successfully with all 32 seasonal gate panel references and six atlas hashes verified.
- Paired visual calibration, true connected perimeters and navigation, native gate animation and open-shadow geometry, exact architecture depth/tie behavior, tower/port variants, damage art and runtime tests remain open. No original game run, Unity rendering or GPU benchmark was performed.
- Original assets, simulation logic and Library are unchanged. Campaign remains deferred; Remastered HD is blocked.
