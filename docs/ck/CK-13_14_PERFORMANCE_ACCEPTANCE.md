# 0.6.4 Performance & Stability / 0.6.5 Final Classic Acceptance

Status: historical 0.6.4 baseline; 0.6.5 acceptance remains open. For current commands and criteria see `CK-13_14_FINAL_CLASSIC_ACCEPTANCE.md`. No C# runtime available in the delivery environment.

## Performance gates

Run from the Unity project root:

```powershell
dotnet test Developer/AgeOfConquest.Dev.sln -c Release
dotnet run --project Developer/Aoc.Launcher -c Release -- benchmark-classic 5000 1200 TestResults/classic-5k.json
dotnet run --project Developer/Aoc.Launcher -c Release -- benchmark-classic 10000 1200 TestResults/classic-10k.json
dotnet run --project Developer/Aoc.Launcher -c Release -- benchmark-classic 20000 1200 TestResults/classic-20k.json
dotnet run --project Developer/Aoc.Launcher -c Release -- benchmark-classic 30000 1200 TestResults/classic-30k.json
dotnet run --project Developer/Aoc.Launcher -c Release -- benchmark-classic 50000 1200 TestResults/classic-50k.json
dotnet run --project Developer/Aoc.Launcher -c Release -- benchmark-classic 20000 216000 TestResults/classic-soak-20k.json
dotnet run --project Developer/Aoc.Launcher -c Release -- unity-tests
```

216000 ticks is three simulated hours at 20 Hz, not a three-hour wall-clock run.
The diagnostic uses two factions, a generated continent, full Classic roster and normal
simulation systems. It requests mirrored direct movement to walkable cells; it does not
guarantee every order reaches its destination, sustained combat or replenishment.
An early match end, population below target, or P99 > 50 ms fails the strict gate.
Natural casualties may fail the population gate even when timing passes; report both
separately. A replenishing sustained combat/AI/logistics workload remains to be built.
Managed allocation includes diagnostic loop overhead; managed heap snapshots are not
proof of native memory or leak behavior. First-tick costs are included, not warmed away.
Measure player build separately, including camera modes, GPU, frame pacing, resident
memory, restart cleanup and at least eight factions. Record hardware, build configuration,
seed, local art pack and profiler capture. Do not equate render-only tests with gameplay.

## Final Classic Acceptance

| Gate | Required evidence | Status |
| --- | --- | --- |
| FA-P01 | 20k simultaneously on-field units, P99 <= 50 ms, full workload | Open |
| FA-P02 | 30k/50k stress, dense cells, long soak and cleanup | Open |
| FA-P03 | Unity player GPU/CPU frame pacing, multiple factions | Open |
| FA-R01 | .NET, Unity EditMode/PlayMode and launcher tests/build | Open |
| FA-C01–C07 | Original combat, orders, formations, progression comparisons | Open |
| FA-E01 | Five missing rituals and exact economy/repair/score rules | Open |
| FA-V01–V04 | Paired camera, art, city layout, effects and HUD captures | Open |
| FA-S01 | Explicit Adventure/editor/save/network scope decisions | Open |

Reference exclusively Celtic Kings: Rage of War. Preserve the existing command ledger:
138 partial, five missing, six unresolved, one scenario. Do not promote any entry without
paired evidence. The 0.6.5 release requires explicit acceptance of residual scope and
actual results. No parity or completed performance claim is made by this source update.

## Local batch runner (0.6.4.1)

Run `python tools/run-classic-acceptance.py --soak --unity` from the project root. Each invocation creates a distinct report directory with logs and summary.json. Missing executables are blocked, not passed. Successful command exits alone do not close the final acceptance gates. WallMs and SimulatedSeconds distinguish real elapsed diagnostic time from simulation time.
