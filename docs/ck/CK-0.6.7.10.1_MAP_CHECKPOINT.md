# CK 0.6.7.10.1 — Native Custom Map Catalog & HPFS Import

## Scope and source evidence

The owner selected authored Custom Map support as the priority; Random Map remains a separate existing mode. No campaign work, no HD work. The original source is the locally supplied CK Rage of War archive, not Imperivm. The archive contains 22 `.bfhp` files in `Scenarios` (case-insensitive extension). Every one was actually reconstructed with the new reader.

The observed HPFS header uses 512-byte sectors. Inodes contain a byte length and a pointer depth; the reader supports direct pointers and one level of indirect sector tables. Directory records hold an inode, type and length-prefixed name. Reads follow the actual block order; size bounds, invalid pointers, repeated sectors, unsupported depths and malformed directory/XML/grid headers are rejected. This supersedes the older raw fragment scan, but is not a general HPFS implementation or a decoder of other compressed payload formats.

All 22 maps have a single referenced starting map (Avalon uses map ID 2 rather than 1). The reader reconstructs `game.xml`, `map.xml`, `map.obj.xml`, 16 player XML files and six DIRG grids per map. Original XML attributes and packed grid bytes are preserved without conversion. It validates source grid header and byte length, not native projection, bit order or terrain semantics.

| Grid | Native sample step | Bits per sample |
| --- | ---: | ---: |
| decor | 64 | 16 |
| height | 32 | 8 |
| light | 32 | 8 |
| pass | 16 | 1 |
| terrain | 64 | 4 |
| trans | 64 | 4 |

## Local workflow

```powershell
$ck = "D:\Steam\steamapps\common\CK_RageOfWar"
py -3 -m pip install -r requirements.txt
py -3 tools/prepare-ck-maps.py --source "$ck" --output "LocalClassicArt/maps"
py -3 tools/prepare-ck-maps.py --verify "LocalClassicArt/maps"
```

Output must be a fresh directory. Preparation stages files in a temporary directory, validates the completed catalog and publishes only on success. Each map has a stable source-fingerprint folder, exact file hashes, map size, source-declared player slots, and a generated schematic XY preview. The verifier checks the payload inventory, SHA-256, sizes, grid headers and cross-checks metadata against original XML. It does not prove that a pack is authentic if someone replaces all data and hashes together.

In the Unity editor: `Strategic game → Map source → Custom Map (original CK)`. For a built player the same catalog belongs under `Application.persistentDataPath/LocalClassicArt/maps`. The existing random route is the default and remains playable. The Custom Map catalog is browse-only: start is deliberately disabled rather than launching a random substitute. Previews display object points and declared player markers, not reconstructed terrain or actual CK projection. The preview is size- and hash-checked and released on selection/mode/screen change. Source player controls `Both` and `Human` (IDs 0–7) determine displayed human-capable slots; `Both` also counts as human/AI. Other authored NPC/computer slots remain preserved in the payload. The battle for survival, The fall of Avalon and Trial of heroes have no `Both` slots; do not silently assign AI to human-only slots.

For exact native topology, the previous command still works, now using HPFS reconstruction by default. `--raw-scan` preserves the old fragment method for investigation.

```powershell
py -3 tools/inspect-ck-settlements.py --source "$ck" --map "$ck\Scenarios\Riverside.bfhp" --output "LocalClassicArt/native-settlement-exact.json"
```

## Actual verification

- 22/22 original maps reconstructed, 550 native payload files (132 grids, 352 player files and 66 map/game XML files).
- 13,667 `scriptobj` elements and 1,164 `settlement` elements; all settlement records parsed by the topology extractor. 111 layouts contain native walls/gates, 4,568 connection endpoints, 4,439 unique exact tower matches. Other endpoints remain unresolved/approximate.
- 143/143 Python cases across 15 suites passed; the missing-Pillow regression was rerun with the dependency isolated correctly after the first runner inherited PYTHONPATH. Ten new synthetic reader/catalog cases. One PlayMode case authored, not run. No .NET/Unity executable in the environment.
- Original map sizes: 2 at 8192², 18 at 16384², 2 at 32768² native units. The grid sizes are source dimensions, not Unity world units.
- No original assets or extracted maps are included in the release. Existing local art/Library and generator/simulation remain unchanged.

## Remaining authored-world work

A01: decode grid semantics and remaining scenario resources/rules. A02: real terrain preview and supported-player configuration, UI test. A03: transform native coordinates to world units, reconstruct connected perimeters and footprints. A04: full architecture and gate transitions/occlusion/navigation. A05: explicit authored input to simulation/rendering/navigation, ownership and starting-state mapping, no procedural substitute, restart and runtime verification. A06: after those steps, improve the independent Random Map generator using validated native templates.

This is a candidate importer and browser, not playable Custom Map support. All 36 acceptance tasks stay open. See ROADMAP.md.
