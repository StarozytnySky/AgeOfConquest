# 0.6.7.9 Classic Projectile Coverage & Structure HUD

## Source evidence

Original Celtic Kings: Rage of War only. The original `data.pak` class definitions declare `projectile_class="Arrow"` for GArcher, RArcher, TeutonArcher and Tower (inherited by its four tower variants), and `projectile_class="Fire_Arrow"` for ShipL. The source `assets.pak` entity definitions contain ordinary Arrow1/2/3 animation grids and the Fire_Arrow grid. They do not establish native animation selection or authoritative projectile flight/impact rules. No original files are distributed.

| Original entry | SHA-256 of extracted bytes |
| --- | --- |
| `CLASSES\ARROW.SC.XML` | `bb931416805f32b9461be45945ced73ea67d568adc53144aa6d743087f0b5438` |
| `CLASSES\FIRE_ARROW.SC.XML` | `413c77f5841d592b04ab3cdfa46a19a35a5175a3a2937100d8a235581da03d2c` |
| `CLASSES\GARCHER.SC.XML` | `a64149135c9abd77fc40103102fb47524f933934cad65c1435ef73297e3e3e49` |
| `CLASSES\RARCHER.SC.XML` | `dc7f6c3e2de8a96e9063c3c047befe0712acc0ed9416ea46237fd754d405316e` |
| `CLASSES\TEUTONARCHER.SC.XML` | `ca4bca957a16fdb6562bc97f581ea9c96a1bf15c020506510b185a92372823ef` |
| `CLASSES\SHIPL.SC.XML` | `6f209b417165458fbcbf32a45420c8bb6b8419114a379967e8bdb96e73cee409` |
| `CLASSES\TOWER.SC.XML` | `38875b09f2a4e9deb13b65aef18df760fa0ffa93af8d924cc83f7d1c78acd24e` |
| `CLASSES\TOWER01.SC.XML` | `a0a05c83876f9c05b07d321715251f1a58cd132d4b89bd55d0eada20a8b66bb8` |
| `CLASSES\TOWER02.SC.XML` | `c4345770697ffc5070985f121e177de4989470e16e9ceffc704bc79d4bfd3fd4` |
| `CLASSES\RTOWER01.SC.XML` | `980093de270717772530dffc5dace888d343297c6c557c1bd7b7b5f2757ea511` |
| `CLASSES\RTOWER02.SC.XML` | `ff1e2ad21afc683bc966069d38cba5d50ff72eff4640c67fd2aa9c6d30791991` |
| `ENTITIES\VISUALS\ARROW\ARROW.ENT.XML` | `53ef0c1ecd321416abd9d2726bc26f5c4847954dccb7ad1fd7ed6326f860ed10` |
| `ENTITIES\VISUALS\ARROW\FIRE_ARROW.ENT.XML` | `dcd2e14317f5abc94610e9971dbb37cc771d70d1a23245d9a9262e2883e16cfb` |

## Implemented source paths

- `ClassicArrowVisual` stores a projectile kind in the existing fixed-capacity ring. The original ordinary-arrow constructor remains source-compatible with its default parameter.
- Unit-versus-unit strikes use typed source class mapping; camp archer attacks and retaliation, structure attacks and tower shots append visible endpoint traces without modifying health, cooldown or action timing. Fog and unit visibility checks are presentation-only. No history is allocated without a tactical consumer.
- Arrow1 and FireArrow are independently optional local clips and use matching shadows when available. They share the previous ten-tick linear ground trace; missing art skips that effect rather than substituting a different projectile. No added per-projectile Unity objects.
- Military structure selection (gate, wall, tower, catapult, shipyard) suppresses unrelated recruitment and roster actions; R routes to the selected owned structure. The port displays separate build/cargo/repair actions with matching hit rectangles and existing authoritative availability queries. Tower repair displays 250 gold, matching the existing simulation price. No changes to economic costs or mechanics.

## Verification and acceptance

All 128 existing Python tests passed across 14 suites. No new Python tests. 14 new C# NUnit cases authored: eight source projectile class cases and six structure-context cases. Existing arrow presentation independence test now asserts ordinary kind. No .NET SDK or Unity runtime available; C# compilation, actual shot emission from each source, rendering, UI interaction, profiler and 20k tests remain unverified.

Re-import the local fidelity pack only if it predates the projectile export (0.6.7.3):
```powershell
py -3 -m pip install -r requirements.txt
py -3 tools/prepare-ck-fidelity-art.py --source "D:\Steam\steamapps\common\CK_RageOfWar" --output "LocalClassicArt/fidelity"
py -3 tools/verify-ck-fidelity-art.py --pack "LocalClassicArt/fidelity"
```

In Unity, test an archer-vs-unit engagement, archer-vs-building attack, hostile camp, defended tower and battleship battle. Compare plain and fire-arrow visuals, fog privacy, missing clip behavior, and identical gameplay with visuals disabled. Check port repair and disabled commands, tower cost and R/C hotkey routing. Use F8 and the established full-render benchmark. Native projectile physics, release/impact synchronization, ordinary variant selection, exact launcher heights, impact effects, full fortress perimeter, actual gate animation and full contextual HUD remain open. No full Classic or HD acceptance claimed; Adventure remains optional.
