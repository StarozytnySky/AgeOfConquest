# 0.6.7.2 — Classic Teuton Sprites & Wildlife Combat Presentation

Reference: original Celtic Kings: Rage of War only. No original asset bytes are distributed. Adventure remains optional and Remastered HD blocked.

## Implemented

- `TeutonArcher` and `TeutonMetal` occupy appended local fidelity slots 62 and 63, without renumbering existing visual identities. Each includes original idle, walk, attack and death clips, with 12 directions, original crop origins and source timeline metadata. Matching native silhouettes are decoded separately.
- Visible independent Teuton troops now render via the shared instanced sprite renderer. Camp-local identity is paired with camp index; hidden, sheltered and dead units are excluded. Existing per-frame fallback labels remain when original art is absent, invalid or streaming. Gallery now supports both classes and all four poses.
- Presentation metadata records the actual last move tick, movement start, last strike and facing; damage, movement kernel, cooldown and capture rules are unchanged. Attack visuals begin at the observed strike, not a native anticipation phase. Death clips are exported/inspectable, but independent camp death snapshots in battle are not implemented.
- Neutral wolves face prey at strike and sample the attack clip from the existing strike clock, with idle/walk and labels as fallback. Neutral wildlife labels are suppressed only when original bodies are submitted; controlled wildlife labels are unchanged.
- The additional body cache is independently capped at 80 MiB (72 MiB nominal for all eight RGBA32 atlases); shadow cache independently capped at 48 MiB (12 MiB for all eight R8 atlases, or 48 MiB RGBA32). Lazy loading and older optional packs are preserved. Actual device residency and performance are unmeasured.

## Source verification

| Class | Idle frames | Walk frames | Attack frames | Death frames | Total |
| --- | ---: | ---: | ---: | ---: | ---: |
| TeutonArcher | 84 | 156 | 180 | 240 | 660 |
| TeutonMetal | 84 | 168 | 168 | 240 | 660 |
| Total | 168 | 324 | 348 | 480 | 1320 |

All eight shadow clips have matching body frame counts. All eight body manifests report exact source timeline correspondence. Attack durations are 1065 ms (archer) and 994 ms (raider), not new gameplay parameters. Both death animations have 8800 ms source duration.

| Original entry | SHA-256 |
| --- | --- |
| `CLASSES\TEUTONARCHER.SC.XML` | `ca4bca957a16fdb6562bc97f581ea9c96a1bf15c020506510b185a92372823ef` |
| `ENTITIES\UNITS\TEUTONARCHER\TEUTONARCHER.ENT.XML` | `625b0e46956b688ffc9569af415460581dac469e0b1df7a5cb1a854576a9909c` |
| `CLASSES\TEUTONMETAL.SC.XML` | `c108cb864d758b4671ed137a16ea4dc7df78e33821bf4533e812d0b3137e5013` |
| `ENTITIES\UNITS\TEUTONMETAL\TEUTONMETAL.ENT.XML` | `79b46b5ab605167b19549c22b43c25903470de7ef66a7bba6557aef9d9865f4f` |

## Local preparation

From the repository root, use your authorized original game directory containing `data.pak`, `assets.pak` and `rle.mmp`. Export to a fresh folder (the tool refuses to overwrite an existing one).

```powershell
$ck = "D:\\Games\\Celtic Kings"
python tools/prepare-ck-fidelity-art.py --source $ck --output LocalClassicArt/fidelity-new
python tools/verify-ck-fidelity-art.py --pack LocalClassicArt/fidelity-new
```

After successful export and verification, back up your existing `LocalClassicArt/fidelity` folder and rename `fidelity-new` to `fidelity`. If no previous folder exists, simply rename the new folder. Enable the local original graphics option and use the Classic Sprites backend for the next match. The Unity menu `Age of Conquest > Classic Unit Comparison` can inspect both Teuton classes. Existing older fidelity packs still work, but do not contain the new body/shadow files.

## Remaining work

- Original terrain transitions and shore layers, camp/cave architecture shadows and complete building sort/occlusion.
- Original animation transitions, attack anticipation and corpse events for independent neutral units; wagon/mule visual variants, bird flight and full effects/projectile coverage.
- Native contextual HUD, camera/world scale calibration, original/candidate paired captures, 20,000-unit full-runtime profiling.
- Unresolved gameplay differences and two rituals remain required. No claim of full Classic acceptance.

## Verification

- Real source export of the two new Teuton classes succeeded: eight body atlases, eight matching shadow atlases, 1320 frames each. The existing pack verifier independently checked all new PNG hashes, bounds and timeline metadata using a test manifest with no HUD entries; the full updated fidelity pack was not re-exported in this check.
- Added eleven Unity EditMode cases (two class mappings, gallery, identity and seven animation cases). Not compiled or executed: Unity/.NET unavailable.
- All 119 offline Python tests passed across 13 suites, including two new exporter regression cases. No Unity execution or native screenshot comparison was performed.
