# 0.6.5 — Final Classic Acceptance candidate

Baseline 0.6.4.3. **Acceptance remains OPEN.** Version 0.6.5 identifies the candidate,
not a completed 1:1 release. Exclusive reference: original Celtic Kings: Rage of War.

## Evidence available at this checkpoint

- 0.6.4.1: user supplied 405 passing managed tests and five 1200-tick benchmark
  results. P99 timing passed; fixed population criteria were not satisfied.
- 0.6.4.2: user reported all six quick jobs passing (300 ticks); fixed 20k
  minimum 20,000, P99 27.21 ms, one over-budget tick. Natural gameplay
  minimum 19,988, P99 22.82 ms. These are historical, not 0.6.5 measurements.
- 0.6.4.3: user confirmed successful Release build of Aoc.Launcher; no new
  benchmark results or Unity test results supplied.
- 0.6.5: re-extracted the original data.pak from the provided CK archive
  and ran audit-ck-gameplay.py. The complete generated ledger (including
  source hashes) matches the checked-in JSON. 138 partial, 5 missing,
  6 unresolved, 1 scenario. This is coverage, not parity.
- The five missing Stonehenge commands call opaque native WindOfWisdom or
  GlobalSpellStart functions. Scripts establish prerequisites and dispatch,
  not exact effect formulas. Retain them as missing until observed or
  deliberately implemented as documented approximations.

Offline verification: 100/100 Python tests across 11 suites passed, including 10 new review regressions. C# and Unity execution is not available in the delivery environment.

## Run order (Windows / project root)

Close Unity before batch tests. If the editor is not detected, set
`UNITY_EDITOR_PATH` to the complete Unity executable path.

```powershell
# Quick smoke, no long soak
python tools/run-classic-acceptance.py --quick --profile --stress

# Complete standard automated candidate check, no multi-hour soak
python tools/run-classic-acceptance.py --final

# Optional shorter stability test, plus optional 30k/50k stress
python tools/run-classic-acceptance.py --final --soak --soak-minutes 5 --extreme
```

The final mode includes managed tests, player launcher tests, 5k/10k/20k
fixed and natural gameplay (1200 ticks or more), 4/8 factions, battle,
orders, recruitment workload, optional diagnostic profiling, both Unity
test platforms and the Windows build. The 4/8 faction fixture explicitly
disables infrastructure; it is not full-economy multi-faction acceptance.
Benchmark report now records InfrastructureEnabled and FogEnabled.
PlayMode uses the graphics device; EditMode uses -nographics. Both test
reports and logs are written inside the current run's `unity` directory.
The launcher requires >=339 passed EditMode and >=26 passed PlayMode tests,
zero failures and successful exit. Thresholds are discovery floors, not
claims of exact test count. Older `unity-tests` CLI still works, now runs both.

Run review against the exact directory printed by the final runner:

```powershell
python tools/review-classic-acceptance.py --run "TestResults/classic-acceptance-..." --player "Builds/Windows"
```

Optionally add `--archive "path/to/source.zip"` to check distribution
paths and CRCs. The review rechecks version, required job status and
benchmark identity/measurements, the two NUnit XMLs, and player manifest
hashes. It generates 150 command comparison cases plus six manual gates
in a new JSON file; it never certifies parity. Fill the fields with
original observation, expected and actual behavior, steps, version,
environment and evidence. Record deliberate differences separately.
Do not overwrite a completed evidence file with a new template.

## Remaining critical gates

| Gate | State / required evidence |
| --- | --- |
| FA-P01 | 20k managed short run passed historically; full Unity player gameplay with continuously active workload remains open. |
| FA-P02 | Capture CPU/GPU P95/P99, frame pacing, memory/VRAM, resolution, hardware, quality and graphics backend; rendering fixture alone is insufficient. |
| FA-P03 | Short soak first; 30-minute and multi-hour simulated stability, deterministic repeat and restart/cleanup remain open. |
| FA-A01 | Run full C#/Unity suite; compare combat, orders/formations, economy, diplomacy, rituals, siege/naval, camera, terrain, structures and HUD with paired original sessions. |
| FA-A02 | Source path/CRC and player manifest integrity checks added. Clean startup, build with no local CK art, license review, player launch and full-world performance remain open. |
| FA-A03 | Adventure/campaign, map editor, save/load, network multiplayer must be explicitly scoped. |

## Manual scenario matrix (run paired sessions in original and candidate)

Use same factions, controllable map situations, seed if applicable,
camera/zoom, settings and selection. Repeat with Gallic and Roman units.

| Case | Scenario | Evidence |
| --- | --- | --- |
| COM-01 | Direct move, attack, stop, queue, formation and hero follow | video, position/timing, order transitions |
| COM-02 | Class attacks, XP/level, learning, healing, death and garrison cleanup | values, timing, replay notes |
| ECO-01 | City/village production, peasants, research, loans, tribute and cargo | stock/population before/after, delays |
| ECO-02 | Capture, loyalty, repair, outpost selling/interest, scout area | ownership, health, visibility, local resources |
| STR-01 | Alliance/ceasefire, shared support/control/vision, scores, team victory | policy, fog and victory snapshots |
| RIT-01 | Unit spells and six Stonehenge commands | contributor count, toll, target, duration, effect and cancellation |
| NAV-01 | Boarding, cargo, disembark, ship destruction, catapult crew and splash | path, state and damage traces |
| VIS-01 | Camera, zoom, depth, terrain, weather, units, buildings and effects | paired screenshots/video with settings |
| UI-01 | Context commands, portraits, inventory, minimap, feedback, EN/PL | paired screenshots and input sequence |
| PERF-01 | 20k Unity player, both camera views, mixed active gameplay, restart | profiler, frame times, memory, population |
| PKG-01 | Fresh source ZIP without local original art; Rider, Unity, build and launch | logs, manifest, screenshot; legal asset review |

## Scope proposal (not agreed or implemented by this candidate)

Single-player Classic skirmish remains the first acceptance target.
Adventure/campaign, original map editor, save/load and network multiplayer
are unresolved scope decisions. Multiplayer readiness is not networking.
No full-game 1:1 claim while these areas remain undecided. No migration to
ECS/Burst or arbitrary balance changes in this candidate.

Local original art and Library are excluded from source delivery by design.
Apply the patch to an existing project to preserve both. For distribution
testing use a clean copy without imported original assets and a clean build
output; a manifest cannot establish legal provenance or identify old files
that were already present when it was generated.
