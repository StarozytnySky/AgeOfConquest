# 0.6.7.16.4 — Native Item Presentation & Visual Backlog

Base: 0.6.7.16.3. Exclusive source: original Celtic Kings: Rage of War. No original assets are distributed in the project archive.

## Implementation

- H02/H03: source slot normal/glow BMPs, two nations. Existing panel layout retained. Co-located visible items group by position; a hero can choose a specific item from a live eight-row paginated list. Existing authoritative pickup checks are retained, and chest-source flags do not follow picked-up inventory items or subsequent drops.
- E05: original DefItemHolder leather bag has seven rows / 1400ms. World uses closed row zero once per visible loose-item position; native chest contents use the persistent chest instead. Opening is gallery-only; fire, chimney smoke and other automatic emissions remain unmapped.
- U02/U04: ten exact special body/shadow pairs (1280 directional frames in each set) are available in Classic Unit Comparison. Druid before sacrifice, priest sacrifice, Viking taunt, five crow clips and two eagle turn clips. Source state transitions and runtime shadow appearance are not accepted yet.
- T03: fountain and well1 (5 rows / 1000ms each), well2 (14 rows / 2800ms). Separate 2048x2048 RGBA atlas per season (16 MiB decoded for the current season), static shadows reused. Reduced motion and remembered objects freeze at first row. No movement or collision changes. Tree/crop ping-pong remains unresolved.
- H05: standalone AROW.CUR and SWARD.CUR decoded from indexed DIB/AND mask, 32x32, hotspot (0,0). Destination-dependent XOR rejected. Gallery only; executable IDC mappings unknown. 28 FNT/AAF resources inventoried without exporting fonts.
- U05: GSpearman idle has explicit 0x6666 first-64 marker words; walk/fight/death tables match all 256 packed RGB555 values, despite duplicated first two RGB blocks. No new team-color mask inferred.

## Actual checks

240/240 Python tests (27 suites), including one new cursor regression case. 72/72 animation crops match freshly decoded source pixels and offsets. All 18 previous seasonal atlas/descriptor files and all 375 old HUD PNGs match the baseline export. Fidelity verifier: 55 body IDs, 75 body atlases/7791 frames, 61 shadow atlases/8893 frames, zero unsupported shadow clips. Lexical comparison of 15 edited C# files: no new lexer error tokens (one existing multiplication sign in a string). This is not a compiler test. Eleven additional NUnit cases are authored, not executed. Unity and .NET unavailable here. No new in-game acceptance.

## Update (close Unity first)

```powershell
$ck = "D:\Steam\steamapps\common\CK_RageOfWar"
py -3 tools/manage-ck-local-art.py update --source "$ck" --pack hud --pack fidelity --pack native-decor-spring --pack native-decor-autumn --pack native-decor-winter
py -3 tools/manage-ck-local-art.py verify --source "$ck" --pack hud --pack fidelity --pack native-decor-spring --pack native-decor-autumn --pack native-decor-winter
py -3 tools/run-classic-acceptance.py --tests-only
```

Use the actual local source path. Existing packs remain usable with fallback graphics. No new native scenario admitted. All 36 acceptance gates stay open; random generator deferred, Adventure optional, Remastered HD blocked.
