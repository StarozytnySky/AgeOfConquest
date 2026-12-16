# 0.6.7.10.6 — Native Terrain, Decoration & Architecture Completion (candidate)

## Changes and measured source evidence

Base: the owner's uploaded 0.6.7.10.5 project. Reference: original Celtic Kings: Rage of War only.

- The shared IMGRLE decoder accepts kind 0, RLE2 encoding 3, empty palette and little-endian RGB555 pixels. It retains crop origins, supports narrow and wide row offsets and rejects truncated runs, invalid row extents, unexpected palettes and bit-15 values. Thirty distinct direct-color sources / 40 frames (including nonzero frames) were compared with an independent array-based decoder; 551,465 opaque samples, no set high bits or literal header-key pixels. This confirms the observed run/color layout; in-engine gamma/appearance is not verified.
- Each seasonal native decor export now includes 192 bodies and 123 shadows, zero unsupported entries within the selected catalog (formerly 159/116/33). All 945 exported atlas crops were compared byte-for-byte against reconstructed source composites. Atlas dimensions remain 2048x4096 and 2048x2048 (nominal RGBA 48 MiB for one season); schema 7/8 unchanged. Current renderer still uses first frames, not native decoration animation.
- Riverside import coverage: 1,223/1,223 nonempty grid placements and 133/133 selected static records. Across 22 supplied strategic maps: 41,198/41,198 nonempty placements and 5,455/5,455 selected static records per seasonal catalog. These are source/import coverage counts, not rendered or simulated counts. Other object classes, animation and shadow ordering remain open.
- Authored terrain retains every source layer ID; Ground 2 has its own 256x200 texture, layer 2 shares layer 0's image but preserves its ordering. The existing original terrain packs already export all 16 layers. Duplicate paths must agree on dimensions and digest. Random terrain mapping is unchanged. Across the 22 maps, 67,443 terrain samples use ID 1, including 2,545 in Riverside.
- Original transition grid: 1,736,704 samples, all zero across the 22 maps. The existing family-A mask selection is retained; corner positioning, blend equation and mask polarity still require paired evidence.
- All source light grids range 0–21 with modal value 16. Raw samples are encoded in authored mesh vertex colors. F9 toggles an experimental linear brightness multiplier `min(raw,21)/16`, OFF by default, with no simulation or generated-map change. F8 records `nativeLightPreview`. Actual native light response, sprite lighting and shadows remain unverified.
- Reusable `tools/inspect-ck-native-footprints.py` reads 36 original fortification classes (32 walls/gates and four towers). Each has a 128x128, 16-source-unit, one-bit DIRG footprint; all three seasonal references match per class. All 16 gate classes declare three type-10 points. Under nine centered-origin hypotheses, the best overlap with the original Riverside map pass bits is only 4–103 out of 135–239 bits per gate (see evidence for each). Thus these footprint masks cannot be assumed to be already baked into the map or treated as the final gate-panel collision transform. No dynamic collision state or scenario execution is guessed. Scenario properties are recorded in the source audit; runtime owner/start, AI and victory rules remain open.

## Local usage

From project root, PowerShell:

```powershell
$ck = "D:\\Steam\\steamapps\\common\\CK_RageOfWar"
# Move existing output aside first; exporter refuses to overwrite a pack.
Move-Item "LocalClassicArt/native-decor-spring" "LocalClassicArt/native-decor-spring-0.6.7.10.5"
py -3 tools/prepare-ck-native-decor.py --source "$ck" --output "LocalClassicArt/native-decor-spring" --season spring
```

If the old pack does not exist, skip `Move-Item`. Repeat for autumn/winter if needed; retain the old folders as rollback. Existing terrain and map packs are compatible when their full generated payloads are present. No local original art is distributed in this update.

Optional source audit:

```powershell
py -3 tools/inspect-ck-native-footprints.py --source "$ck" --output "native-footprints-review.json"
```

Open the Riverside development preview. Compare the same original Roman settlement and terrain at the same camera and resolution. Capture F8 with F9 OFF, toggle F9, capture F8 again. Confirm the new decoration count and original visual scale, and check the Console for errors.

## Verification and release gates

- 159 Python tests passed across 16 suites (six new tests); 40 direct-color frames compared independently and 945 atlas crops checked.
- Five new Unity/NUnit cases authored: native layer orientation and four raw light-byte cases. No Unity or .NET runtime/compiler is available in this environment; C#, shader and actual game startup remain unverified.
- No changes to authoritative navigation, generated maps or scenario rules. Standard Custom Map launch stays disabled; Riverside preview only. Dynamic footprint placement and gate closure/opening, native light and blend calibration, animation and further gameplay binding remain open.
- A01–A05 remain partial; A06 deferred. All 36 visual acceptance tasks remain open, 11 partial. Remastered HD blocked.

See `CK-0.6.7.10.6_VISUAL_EVIDENCE.json` for counts and source hashes.
