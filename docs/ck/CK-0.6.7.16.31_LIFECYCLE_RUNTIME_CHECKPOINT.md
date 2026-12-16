# Age of Conquest — 0.6.7.16.31: Classic Lifecycle & Runtime Consolidation

Base: `0.6.7.16.30`. Candidate, not a runtime acceptance release.

## Implementation
- PrototypeView: all initialization and restart phases are within exception handling. Match-owned presentation root is separate from the host. Terminal cleanup retires successfully assigned resources once and logs disposal exceptions while continuing with remaining resources.
- ChunkTerrainRenderer: tracks owned generated meshes independently of tile components and records tiles before geometry construction; eviction releases tracked meshes, disposal releases any remaining tracked meshes even if children have already been destroyed.
- GameShell: validates a single active prototype, handles configuration and scene activation errors, disables invalid candidates before Start and returns to menu after unloading the failed owned scene.
- RetainedBattleHud and FogOverlayRenderer: constructor failure releases allocated panel/host or material/mask, respectively.
- No changes to the authoritative simulation, original resources, native command semantics, map admission, or `LocalClassicArt`.

## Tests
- Python: 337/337 passed in 39 suites, run in one Python process via the existing unittest harness. The fixture tests of the acceptance runner are not real Unity/.NET results.
- New PlayMode test: `PrototypeSmokeTests.ComponentRemovalReleasesOwnedPresentation` (destroy a generated tile before the owner, then remove the prototype component; assert generated mesh, camera and hierarchy are destroyed while an unrelated child survives).
- Expanded PlayMode test: `FrontendSmokeTests.RestartAndRepeatedStart` (old camera destroyed, exactly one new camera, active scene belongs to the new match).
- Unity/.NET and shader compilation not run (unavailable). New/expanded C# tests authored only.
- Failure injection for all individual renderer constructors and asynchronous frontend destruction during a load is not covered; partially allocated resources in constructors other than the two corrected here remain a potential risk. Actual repeated-match memory profiling is required. No runtime gate is accepted.

## Owner verification
1. Keep the existing `LocalClassicArt` directory.
2. Run `py -3 tools/run-classic-acceptance.py --tests-only`.
3. Run the new/expanded PlayMode tests from the Unity Test Runner (prepare scenes first).
4. Repeat start, pause, restart and return to menu; verify one camera, no orphaned terrain meshes or HUD panels, no console errors and stable memory after warmup.
5. Collect current-version V02 paired visual/gameplay evidence and V03 5k/10k/20k full-render evidence before V05.

## Status
148 partial core commands, zero missing, two Adventure deferred. 0/148 paired observations accepted. Visual runtime 0/36: 29 partial, C03 offline complete, V01–V04 advanced, A06 deferred, V05 open. Map admission 8 strict, 6 experimental, 8 blocked. No HD or Adventure.
