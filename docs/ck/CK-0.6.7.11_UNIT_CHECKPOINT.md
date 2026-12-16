# 0.6.7.11 — Unit Animations, Palettes & Shadows (candidate)

Baseline: 0.6.7.10.11. Reference: original Celtic Kings: Rage of War only. No original art is included.

## Implemented
- U01: Source class identity retained for authored civilian units, including Gaul villagers. All four source variants select exact local visual IDs. `TeutonWolf` and `TeutonMetal` share the original entity definition; use the same atlas. Hero variants and generated civilian selection remain incomplete.
- U02: 72 base clip row mappings independently checked against positive-duration XML frames and decoded directional grids. Five declared-row discrepancies remain in the metadata; distinguish exact row mapping from exact declared dimensions. Viking attack/death and Roman spearman idle use decoded rows; druid/priest defence uses ping-pong. Added four original Heal/Teach body and shadow clips; select them from read-only, visible, in-range simulation plans rather than queued orders alone. No combat balance change. Direction wrap fixed. Exact native transition/catapult/bird and playback semantics still open.
- U03: Bounded opt-in field casualty history (4096 entries, ten seconds), based on actual retirement at simulation tick rather than renderer disappearance; exclude held units, wildlife releases, delivered cargo and hidden deaths. Keep observed events while switching to strategic view; consume once and filter current fog. Off-screen heading fallback remains provisional. Camp-specific casualties remain separate. No state/order dependency on presentation.
- U04: Decode compact 16-byte empty shadow frame records (kind 4), preserve index with transparent atlas pixel. Recover RPrinciple/death (144 frames, 11 empty), RScout/death (240, 6), HeroRoman/death (240, 238), Crow/death (132, 2). Remove the hard-coded Crow exclusion. All 72 base body/shadow grids now match in frame count; tested new crops, not every base atlas. Original shadow opacity, terrain slope and visibility require runtime comparison.
- U05: 69/72 base body clips satisfy the existing reserved index marker rule; GSpearman walk/attack/death are exceptions. Restrict shader indexed marker to exactly alpha 254, not arbitrary translucent pixels. No claim of recovered faction colors or exact native RGB ramp.
- U06: All six original ShipL/ShipS idle/walk/death reflection/body grids and timing sequences agree. Require full timing compatibility before sharing frame indices, cache result per clip. Existing layer queue/50% opacity retained; water occlusion/depth ties and pixel comparison remain open.

## Verification
- 186/186 Python tests passed across 21 suites (3 new compact-record tests). Some suites required the regular Python environment for dependencies.
- 1348 exported crop comparisons against decoded source pixels passed, including 257 transparent empty shadow frames. Four mage body clips (296 frames) and four matched shadows (296 frames); four recovered death shadows (756 frames).
- 10 new NUnit cases authored (4 civilian variants, 1 Teuton alias, 3 direction cases, 1 secondary-layer timeline, 1 casualty history); existing two mage learn cases extended. Not executed. No Unity, shader compiler or .NET SDK in this environment.
- Source/atlas checks are not Unity runtime acceptance or GPU profiling. Original game was not executed.

## Local preparation
From the project root, move the existing `LocalClassicArt/shadows` and `LocalClassicArt/fidelity` folders aside, then regenerate using the original installation:
```powershell
$ck = "D:\\Steam\\steamapps\\common\\CK_RageOfWar"
py -3 tools/prepare-ck-shadows.py --source "$ck" --output "LocalClassicArt/shadows"
py -3 tools/prepare-ck-fidelity-art.py --source "$ck" --output "LocalClassicArt/fidelity"
py -3 tools/verify-ck-fidelity-art.py --pack "LocalClassicArt/fidelity"
```
The existing base and supplemental body atlases remain compatible; regenerate `units` optionally for the additional timeline evidence fields. Original assets remain local. Verify actual casting, learning, death, fog and tactical/strategic switches, shadows and ship reflections in Unity.

## Remaining
All U01–U06 are partial; no acceptance closure. Carry remaining work into the final acceptance and targeted follow-ups. A01–A05, H05, T01/T03/T04, C01/C02 remain partial; A06 deferred. Remastered HD blocked. Next implementation batch: 0.6.7.12, Native Combat & World Effects, with open unit issues retained.
