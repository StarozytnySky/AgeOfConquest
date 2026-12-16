# 0.6.5.1 — Classic Acceptance continuation (candidate)

Base: 0.6.5. This combined delivery advances the proposed 0.6.5.1–0.6.5.4 workstreams; it does not mark any of the four acceptance gates complete. Reference: Celtic Kings: Rage of War only. No new evidence from the original executable or new runtime reports was supplied. The original manual supplied new documentary evidence. The updated ledger has 141 partial, 2 missing, 6 unresolved and 1 scenario; no command is certified as exact parity.

## Gameplay and benchmark correction

- Reject invalid/eliminated faction requests before recruitment dispatch; valid requests retain their existing economy rules. Three managed/shared regression cases added.
- The 0.6.5 launcher used null options for two factions. `Match.InitializeInfrastructure(matchOptions?.EnableInfrastructure ?? false)` meant infrastructure was disabled, also in the classic render fixture. Explicitly enable it for two-faction managed benchmarks and the classic rendering fixture; preserve HomeCapture for that fixture. 4/8 factions still use the existing infrastructure-disabled configuration. Historical 20k results are NOT proof of the larger workload. The 20k roster regression now checks the infrastructure-enabled fixture. Recruitment requests do not prove recruitment succeeded.

## Stonehenge: three new partial effects

Original source: the English manual (page 20, PDF SHA-256 `32e79b76e0797f30ffef907ca1535426a8e74b0fca395445b649de4c3abf8576`) and original `data.pak` (SHA-256 `763580361887d7a330cf3f332e406303734412d85e23fca22365452246f3a7d4`). Only independently implemented effects and paraphrased evidence are distributed.

- Wind of Wisdom: one personal level per sacrificed eligible mage, up to level 40; applies to living progression-eligible units across factions. `STONEHENGE_WIND_OF_WISDOM.VS` passes the whole eligible mage count. The native `WindOfWisdomLimit=20` constant has unresolved semantics; current implementation follows the manual cap and provisional existing XP thresholds, not a confirmed native formula.
- Golden Rain: five mages, 20 gold every two seconds for 120 seconds. The manual describes strongholds; implementation uses cities and fortresses, including other owners, capped by existing storage capacity. The XML describes settlement storage more broadly; exact native target selection is open.
- Death Wish: six mages, 40 damage every two seconds for 60 seconds. Current implementation targets all living priests/druids including contributors and garrisoned mages. Contributor exemptions and native cancellation behavior are unknown; the effect can terminate early when all contributors die.
- Timed effects pulse immediately, as suggested by the initial zero countdown in `STONEHENGE_WAIT_FOR_FINISH_SACRIFICE.VS`, then every 40 ticks. Existing Bloodlust targeting is retained. HUD exposes four partial effects; Starvation and Teuton Uprising remain explicitly unavailable. Starvation food amount is unknown and manual duration/interval conflict with the original constants/script. Teuton tent behavior remains native and unverified.
- Eight shared NUnit cases authored for level cap, stock targeting and unavailable effects; full execution and paired original tests are still required.

## Runtime acceptance

The new `--repeat` runs the same 20k natural gameplay fixture twice, in separate launcher processes. `--final` includes it. `ObservableStateSha256` hashes a stable JSON projection of public unit fields sorted by ID, settlements and public local economy fields, stock and living counts after the timed loop. It excludes hidden state (e.g. queued orders, navigation, fog, research jobs, fractional economy counters), so matching hashes are a reproducibility smoke test, not a full determinism proof or save format. Hash calculation is outside timed ticks.

```powershell
python tools/run-classic-acceptance.py --quick --profile --stress --repeat
# After short tests pass, close Unity and run:
python tools/run-classic-acceptance.py --final
# Optional shorter soak; not a substitute for final long-duration stability:
python tools/run-classic-acceptance.py --final --soak --soak-minutes 5
```

The current standard final runner requires correct reported fog/infrastructure settings, repeat identity and snapshot hash. New run directories contain the build log and a copy of the build manifest; the actual Windows build is stored under `Builds/Acceptance/<run-name>`, not `Builds/Windows`. Existing ordinary build/player commands are unchanged. The unique build directory must be empty, preventing stale output being treated as fresh.

The Classic Rendering (CK-12.12) Unity fixture now requests CPU/GPU timings using FrameTimingManager with frame timing stats enabled. CSV contains device_cpu_ms and device_gpu_ms; zero/invalid readings are excluded from the summary, which explicitly gives sample availability. Timings can be delayed/repeated or unsupported on a backend; use Unity Profiler for independent validation. Frame timing stats can add overhead. The benchmark remains a developer fixture, not full player acceptance or a GPU pass/fail test. Record resolution, quality, driver, hardware, local pack selection, camera and active count. The Stonehenge HUD now lists all six rituals with four enabled and two unavailable; new ritual art is not included. No visual parity is claimed.

## Visual and gameplay evidence

Use original and candidate at matching resolution and camera mode, and F8 to capture candidate measurements. Annotate original JSON with `reference: Celtic Kings: Rage of War`, width/height, cameraMode (tactical/strategic), signed equal-length ground axes (axisX/axisZ: x/y), topBarPixels and bottomBarPixels. The measurement tool checks version, matching resolution and PNG header dimensions and records input hashes and geometry differences. It is not a full PNG decoder or an art/animation comparison.

```powershell
python tools/record-classic-visual-pair.py --reference-json original.json --reference-png original.png --candidate-json candidate.json --candidate-png candidate.png --scenario "Gaul tactical camera" --output TestResults/visual-pair.json
```

Generate or refresh review with the exact current run and actual player directory (replace `<run>` with the printed name):

```powershell
python tools/review-classic-acceptance.py --run "TestResults/<run>" --player "Builds/Acceptance/<run>"
```

The player manifest must match the one copied from the selected run. The review does not certify parity. Fill manual entries using `open`, `blocked`, `observed-match`, or `observed-difference`. Include reproducible steps, environment, expected/actual observations, candidate version, original observation for commands, and nonempty evidence files relative to the review JSON. Do not mark missing/unresolved/scenario commands as matches. Scope decisions remain undecided unless explicitly documented as `{ "decision": "included" or "deferred", "rationale": "...", "approvedBy": "..." }`. A recorded observation is not automatically an approved difference. Reimport using `--evidence <filled-review.json>`; output remains beside the original review and its evidence. The review hashes files and validates completeness, not authenticity. Use the same candidate version; a changed version needs new observations.

## Clean source acceptance

```powershell
python tools/prepare-clean-classic.py "D:/Downloads/AgeOfConquest-0.6.5.1-project.zip" "D:/Projects/AocClean651"
```

Destination must not exist. Source archive undergoes path/CRC/version/required-entry checks before staged extraction. No existing project, Library or local CK art is removed. Run Unity import/build/startup in the clean copy; for license checks also use a clean runtime user-data location without imported local art. Manual verification of licenses and source/player startup is required. The source ZIP is not a game distribution or a legal provenance guarantee.

## Open gates

- Two missing ritual effects, three newly partial rituals requiring native validation, six unresolved commands, original paired gameplay, campaign/editor/save/multiplayer scope decisions.
- Visual paired original observation, camera/HUD/animation/art acceptance.
- Fresh managed/Unity execution, infrastructure-enabled performance, repeat, GPU/frame pacing, long soak and complete player gameplay.
- Clean import, build, launch, licensing. Keep Final Classic Acceptance OPEN.
