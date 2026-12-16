# 0.6.7.16 — Complete Visual Acceptance checkpoint (OPEN)

Base: 0.6.7.15 project ZIP. Exclusive reference: Celtic Kings: Rage of War. Adventure is optional and deferred. Remastered HD remains blocked until all in-scope Classic gates close. This is a source and evidence-tooling update, not completed visual acceptance.

## Verified here and owner-reported evidence

- The owner supplied console output from `manage-ck-local-art.py verify --source "$ck" --include-experimental` on 0.6.7.15: all 25 packs current, source checked; all 22 maps verified; Fidelity reported 62 body atlases / 6,502 body frames, 49 shadow atlases / 7,611 shadow frames and 111 HUD textures. The preceding update skipped all 25. This is user-reported local evidence, not an execution of the owner's filesystem here.
- Independently reverified the seven previously available local packs against the same original source with the 0.6.7.16 manager: classic-local-spring, architecture-as, services-as, foliage-s, hud, maps, native-gate-candidates.json. All seven current; dedicated map verifier confirmed 22 local maps. No exporter or exporter dependency changed; no local pack needs regeneration for this source update.
- 226 Python tests passed in 25 suites (13 new evidence-review cases). A first local harness invocation had two module import errors because it did not include the tools directory; corrected harness ran all suites successfully. Python tests are not Unity tests.
- Attempted the existing `run-classic-acceptance.py --final`. All 17 jobs, including the optional profiling job, were blocked by the local `dotnet` execution error. No C# compiler, shader import, NUnit execution, Windows build or managed performance result is claimed.
- No new original/candidate paired screenshots, timing recordings, or real Unity render benchmark CSVs were supplied. No acceptance gate is closed.

## Source corrections and instrumentation

- The Unity Fidelity Lab still clamped the zoom slider to 10 and sprite scale to .75 and only saved `camera.json`, inconsistent with the authored range of 5–32 and .625–1.25. It now uses the current world type for live preview bounds and a separate authored profile switch for fit/save. It exports explicit original reference, camera mode, map catalog ID, season and optional measured world distance. Unknown distance is not interpreted as a zero-length calibrated axis. The generated profile retains its stricter limits.
- F8 schema 4 captures carry `mapKind`, `nativeMapId`, `nativePlayerOwnerCode` and the three experimental pack flags from the admitted match. The existing generated-map fingerprint stays separate. Source map ID is the validated catalog ID, not a proof of runtime scene content or an executable hash. Direct developer-created authored fixtures without a catalog ID cannot satisfy authored-map identity validation.
- The full-render fixture writes a JSON sidecar beside its existing CSV/TXT with candidate version, hardware, editor/player identity, requested workload, sample count, warmup, fog/infrastructure/local-art flags and the SHA-256 of the CSV. The reviewer recomputes actual min/max living count, P95/P99/max timing, unavailable device timings, pending/failed atlases, and dropped visual counts. It keeps editor and player workload slots separate. A 300-frame tactical fixture is not a dense-fight, strategic switch, long-duration or complete player acceptance.
- The new evidence matrix records 22 authored tactical map cases (8 eligible preview maps, 14 initially blocked), 17 comparison groups, six lifecycle cases and six render coverage slots (editor/player × 5k/10k/20k). Group cases require detailed notes and all relevant supplementary evidence; one example screenshot does not establish an entire roster, resolution matrix or all poses. A paired PNG is checked for geometry, decoded pixels, version, mode and map identity/season when specified. Motion cases require two separate recordings; the reviewer hashes these files but does not decode or assess their timing. No numeric image-difference threshold is treated as parity.

## V01 — local compile and automated execution

Close Unity before batch Unity tests and the build. From the project root:

```powershell
dotnet test Developer/AgeOfConquest.Dev.sln -c Release
py -3 tools/run-classic-acceptance.py --final
```

The second command includes the managed and player launcher tests, Unity EditMode/PlayMode, fixed/natural population, repeat, multi-faction and stress workloads, and a fresh Windows build. Keep its printed `TestResults/classic-acceptance-...` directory, including logs/XML/JSON, and the matching `Builds/Acceptance/...` manifest. The ordinary final runner cannot replace GPU or manual visual verification. Use `--final --soak` for the additional long-duration workload after basic regressions pass.

## V02 — pair capture and observations

1. Start the same map/season/view in the original game and candidate at identical resolution. Start with Riverside, both factions, then Mountain Battlegrounds. Capture the original PNG and use F8 in the candidate. F8 writes PNG + JSON under the Unity persistent data directory `VisualCaptures`; the Unity console prints the path.
2. In Unity open **Age of Conquest > Classic Fidelity Lab**. Load the original PNG, mark signed equal ground axes and enter measured HUD sizes. Enter original mode, season, authored map ID (from matrix or `LocalClassicArt/maps/catalog.json`) and independently established equal edge world distance when available. Export original measurements JSON. For the candidate use the actual F8 JSON, not a manually re-labeled old screenshot. In strategic mode do not save a tactical camera calibration profile.
3. Create a draft next to the evidence files:

```powershell
py -3 tools/review-classic-visual.py --output TestResults/visual-0.6.7.16-draft.json
```

Copy the original and candidate PNG/JSON, recordings and supporting files beneath the draft directory. Fill the appropriate `observations` records, keeping the IDs. Use `not-run`, `blocked`, `observed-match`, or `observed-difference`. Include environment, reproducible steps, expected and actual observations, relative paths to `pair.referenceJson`, `pair.referencePng`, `pair.candidateJson`, `pair.candidatePng`. Motion cases also use `recordings.reference` and `recordings.candidate`; lifecycle cases require `files` containing logs/profiler evidence. Record any differences; the reviewer does not waive them. Do not mark one screenshot as establishing all poses, map types or resolutions.

## V03 — render performance

In Unity use **Age of Conquest > Benchmarks > Classic Rendering (CK-12.12)**. Run 5,000, 10,000 and 20,000, with local art, optimized atlases and fog enabled; keep resolution and initial camera fixed during the automatic sample. Each fixture writes CSV/TXT/JSON under `Benchmarks` in the persistent data directory. Keep all three files together. Record dense fight and tactical/strategic switching separately; the existing fixture samples tactical frames only, is not guaranteed to sustain the target living count, and is currently exposed through an editor fixture rather than a standalone player workflow. Standalone render workloads and long soak remain open. No frame rate target or GPU result is invented.

## V04 — lifecycle and clean player

Exercise clean import/startup, missing or malformed local packs and recovery, repeated start/end/restart, scene switching, memory/atlas release and clipping at the supported resolutions. Use copies for destructive fixture experiments, never remove original installation files. Collect current logs and profiler reports. Verify the fresh Windows player manifest from the selected final run. Verify original local art exclusion independently of known-path/format source ZIP checks.

## Review

Use actual paths printed by the tools; the following is an illustrative command with local placeholders:

```powershell
py -3 tools/review-classic-visual.py --evidence TestResults/visual-0.6.7.16-draft.json --run "TestResults/<run>" --player "Builds/Acceptance/<run>" --benchmark "D:/Captures/classic-render-5000.json" --benchmark "D:/Captures/classic-render-10000.json" --benchmark "D:/Captures/classic-render-20000.json" --output TestResults/visual-0.6.7.16-reviewed.json
```

Each benchmark JSON must retain its same-stem CSV next to it. `--archive` may check the current clean source ZIP. Report stays beside the draft to preserve relative evidence paths. The review validates file completeness and hashes, not the authenticity of observations; even a complete report retains `visualAcceptance: open` pending independent review. V05, all residual A/U/E/H/T/C defects and independent gameplay gates remain open.
