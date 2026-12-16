# Age of Conquest — 0.6.7.16.32: Classic Acceptance & Fidelity Closeout

Base: `0.6.7.16.31`. Candidate, not a runtime acceptance release.

## Implementation and decisions

V01–V04 source/evidence hardening: the runner and final reviewer now cross-check individual NUnit case identities and result totals rather than trusting aggregate counts alone. Visual review rejects byte-identical copied screenshot or motion pairs; independent capture is still a manual responsibility. The full-render reviewer flags missing CPU/GPU timing samples, missing local sprite submissions in sampled frames, and impossible local/total sprite counts; these are conservative evidence-quality checks, not native performance thresholds. ClassicSpriteArmyRenderer, ChunkVegetationRenderer and StrategicArmyRenderer clean up acquired resources after constructor failure and guard repeated disposal; sprite cleanup uses finally to release remaining resources if a cache throws. One PlayMode regression for strategic renderer ownership/repeated disposal authored, not run. 340/340 offline Python tests across 39 suites passed. No Unity/.NET compilation, actual renderer failure injection, current paired runtime evidence or 20k full-render benchmark available. No authoritative gameplay, original art, map admission or gameplay constants changed. 148 partial core commands, zero missing, two Adventure deferred; no gate closed, HD blocked.

## Verification
- 340 Python tests passed, 39 suites, in-process unittest harness; includes synthetic NUnit, comparison and benchmark regressions. Synthetic evidence is not a real game run.
- New PlayMode test `PrototypeSmokeTests.StrategicRendererDisposalPreservesBorrowedResources`: dispose twice and verify mesh and owned object are removed while shared material and unrelated sibling remain. Authored only.
- Constructor failure handling not fault-injected. Nested pack construction failures remain outside the scope of these guards.
- The stricter NUnit evidence rule assumes standard NUnit test-case IDs/full names and result categories. Confirm against actual Unity XML.
- Byte-identical files cannot support independent capture; distinct hashes do not prove authenticity. Motion recordings are not decoded by the reviewer.
- Missing timing samples or local sprite submissions are reported as issues rather than silently accepting a subset. Actual drivers may not expose complete GPU timing; record and resolve this limitation manually.
- No Unity/.NET available. No new gameplay or art fidelity claims.

## Remaining owner acceptance
1. Keep `LocalClassicArt` unchanged; run `py -3 tools/run-classic-acceptance.py --tests-only`.
2. Run the new PlayMode test and repeat loading/restarting/returning to menu with memory profiling.
3. Run `py -3 tools/run-classic-acceptance.py --final` for the managed/Unity/build gates. Run full rendering benchmarks for 5k/10k/20k in editor and player separately; use the existing visual review workflow.
4. Collect independent original/candidate observations for all required commands and visual matrix cases. Compare provisional Starvation and Uprising and neutral line-of-fire before changing semantics.
5. Review V05 only after real evidence; no HD or Adventure work.

## Status
148 partial core commands, zero missing, two deferred. 0/148 paired command matches accepted. Visual runtime 0/36; 29 partial, C03 complete offline, V01–V04 advanced, A06 deferred, V05 open. Map admission 8 strict, 6 experimental, 8 blocked.
