# 0.6.7.10.2 — Native DIRG Decoding & Source World Preview

## Scope and implementation

- Keep Custom Map independent from Random Map. Do not construct or silently substitute a procedural battlefield.
- `NativeMapGrid` is a Unity-independent, immutable decoder for all six DIRG layers. It checks magic, step, bits, dimensions and exact payload length; supports low-bit-first packed 1/4-bit samples, unsigned bytes and little-endian 16-bit words. Its native-coordinate sampling uses exclusive far boundaries, without projecting into simulation millimeters.
- `NativeWorldSource` reads all six verified grids and indexes every original `scriptobj` by original ID, class, exact X/Y, nullable raw owner and settlement membership. It retains a private copy of complete `map.obj.xml`, including groups and unindexed attributes. XML DTD and external resolution are disabled. The frontend verifies file length and SHA-256 using the existing schema-1 local manifest before loading each source file.
- The selected source snapshot is reused while switching preview layers and released when the map/menu changes. The UI offers terrain IDs with declared start crosses, previous object position diagram, raw height/light, raw pass bits, transition IDs and decoration presence. The new views are bounded to 320 pixels along the longest axis and use nearest sampling. They are diagnostic native XY views, not the original isometric engine render. Terrain colors are means of the original Spring VQ textures (first frame of water); all 22 supplied maps declare spring. No original images or map payloads are redistributed.
- Existing schema-1 map catalogs remain compatible. Random Map remains unchanged.

## Source verification

Re-read all 22 original strategic BFHPs and compare the 25 preserved payloads per map against the local catalog: all 550 are byte-identical. `--inspect-grids` validates the catalog and independently decodes all 132 grids in Python, totaling **46,891,008 raw samples**.

| Layer | Samples |
| --- | ---: |
| Decoration | 1,736,704 |
| Height | 6,946,816 |
| Light | 6,946,816 |
| Pass mask | 27,787,264 |
| Terrain | 1,736,704 |
| Transition | 1,736,704 |

All 22 maps have fewer horizontal terrain discontinuities under low-nibble-first packing than high-nibble-first. For Riverside, 4,480 vs 6,233 of 16,256 horizontal edges. Across the source index, 218/218 Fish are on layer 12 or 13; 594/594 Wolf and 504/504 Deer are on pass bit 0; 138/138 ROutpost and 131/131 GOutpost are on bit 1. This strongly supports XY sampling and blocked-bit polarity, but the mask is not equivalent to all land/water or dynamic navigation rules. Every supplied transition sample is zero: native transition derivation remains unresolved. Height values are unsigned raw samples in this reader, not calibrated heights. Source continuity favors unsigned over signed interpretation in all 22 maps, but physical height scaling and exact projection are not established.

The object index contains 13,667 unique-per-map IDs and 1,164 settlement IDs with source coordinates in range, including 1,710 records with owner code 16 and 993 without an owner field. Do not reinterpret native owners as current faction indices. Riverside contains 274 object records and 12 settlement elements; that does not mean 12 playable cities.

## Local usage

Existing imported `LocalClassicArt/maps` can be reused. If absent:

```powershell
$ck = "D:\Steam\steamapps\common\CK_RageOfWar"
py -3 tools/prepare-ck-maps.py --source "$ck" --output "LocalClassicArt/maps"
```

```powershell
py -3 tools/prepare-ck-maps.py --verify "LocalClassicArt/maps"
py -3 tools/prepare-ck-maps.py --inspect-grids "LocalClassicArt/maps" --report "native-grid-report.json"
```

The report destination must be new (no overwrite). The shipped evidence report includes extra local comparison/texture provenance and verification metadata. In Unity open Strategic Game → Custom Map (original CK) → Original map → Preview layer.

## Verification and blockers

15 Python suites, 147 cases passed (four new decoder cases). The source-evidence report was produced successfully from the 22-map catalog; exact BFHP-to-pack comparison was also executed. Five NUnit cases were added for bit packing, bounds, malformed headers, immutability and source index identity. No .NET SDK, C# compiler or Unity editor is available in this environment, so C# compilation, the frontend and NUnit are unverified.

**Riverside is not playable yet.** The source world is now readable in C# code but not an authoritative simulation world. Remaining: calibrate native XY/height and terrain transitions against the original; define native owner codes and class mappings, settlement topology, resources and scenario rules; adapt the existing generated-only `ProceduralTerrain`, `WorldSettlements`, `Match`, renderer and navigation around a shared authored-world contract. Preserve identities, native starts, connected walls and gate footprints. Implement a separate actual native launch path and test Riverside end-to-end before enabling the start button. A01–A05 remain partial, A06 deferred. No acceptance criterion is closed. No Library or local assets changed; Remastered HD remains gated.
