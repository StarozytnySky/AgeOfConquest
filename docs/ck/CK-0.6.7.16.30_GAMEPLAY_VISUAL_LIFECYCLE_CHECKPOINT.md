# 0.6.7.16.30 — Classic Gameplay & Visual Acceptance — lifecycle and ritual presentation

Base: `0.6.7.16.29` (provided full-project ZIP). Reference remains original Celtic Kings: Rage of War. No local original assets redistributed or changed.

V04 lifecycle source corrections: standalone restarts stop old audio, retire the old simulation, preserve fog-edge and world-effect previews, rebuild the match-bound renderers and minimap, restore the original initial camera focus and suppress the initiating pointer frame. A failed rebuild disables the prototype with a diagnostic instead of continuing on a disposed match. Disabling the view stops audio/music, clears transient pointer and camera input and resets the tick accumulator; Update rechecks readiness and pause after input dispatch. The audio pack owns only a listener it creates, detaches completed PCM references before LRU admission, and supports idempotent disposal and an isolated loader root. Mist presentation now requires at least one living field contributor at its center; no authoritative ritual cost, timing, damage, or native semantics changed. 337/337 Python tests passed across 39 suites; three NUnit cases authored (one EditMode, two PlayMode), not executed. Unity/.NET compilation, actual audio/graphics, frontend scene unload/reload and paired original runtime comparison remain unverified. No changes to original art, native map admission or gameplay constants. 148 partial core commands, zero missing, two Adventure deferred; no acceptance gate closed. Adventure deferred; Remastered HD blocked.

## Verification boundaries

| Area | Source change | Acceptance |
| --- | --- | --- |
| V04 restart | Standalone restart resets match and transient state; retains optional presentation toggles, applies initial camera focus, rebuilds match-bound renderers and minimap, stops on failed initialization. Benchmark restart disabled to avoid mixing samples. | New PlayMode test; actual Unity run pending. Frontend additive-scene transitions are not exercised by this new test. |
| V04 audio | Stop channels on disable, guard repeated disposal, remove only pack-owned listener, detach finished PCM references before cache eviction. Synthetic fixture loads from temporary directory and checks component cleanup across two load/dispose cycles. | PlayMode pending, actual playback and memory profiling pending. |
| E03/Mist | Read-only visual projection requires at least one living contributor at the ritual center. Remaining distant helpers cannot maintain cloud artwork alone. | EditMode pending. Does not alter combat or simulation effect rules; exact native visuals not accepted. |
| V01 | Existing Python suite passes. | Managed/.NET and Unity unavailable. |
| V02–V05 | No new owner runtime results, paired original captures or full-render measurements. | All acceptance gates remain open. |

## Local verification

1. Apply patch over 0.6.7.16.29, or overlay ChangedFiles.zip. Preserve `LocalClassicArt`.
2. Run `py -3 tools/run-classic-acceptance.py --tests-only` and retain current NUnit XML and summary JSON.
3. In standalone prototype test F5 restart (Ctrl+F5 in Classic), including tactical/strategic view, fog edge toggle, optional effects and authored camera start. Repeat at least twice and verify no stale visual or audio state.
4. In frontend verify repeated play/restart/return-to-menu, optional audio missing/invalid fallback, pause/resume, and resource counts after unload. The new standalone test does not replace these manual V04 checks.
5. Compare Mist, Uprising and Starvation, neutral guard/Teuton attack behavior, and fog-safe sound and projectiles against the original. Record divergences rather than treating candidates as native parity.
6. Run V02 capture matrix and V03 5k/10k/20k full-render benchmarks before V05.

## Offline verification

337/337 Python tests in 39 suites, executed in-process. Three new C# tests authored but not run. No Unity or .NET compiler is installed here.

| Suite | Tests | Result |
| --- | ---: | --- |
| test-ck-architecture.py | 17 | PASS |
| test-ck-art-import.py | 23 | PASS |
| test-ck-atlas-streaming.py | 5 | PASS |
| test-ck-audio.py | 9 | PASS |
| test-ck-core-consolidation.py | 6 | PASS |
| test-ck-fidelity.py | 19 | PASS |
| test-ck-hero-portraits.py | 5 | PASS |
| test-ck-hud.py | 10 | PASS |
| test-ck-local-art-manager.py | 23 | PASS |
| test-ck-native-access.py | 4 | PASS |
| test-ck-native-admission.py | 5 | PASS |
| test-ck-native-animation.py | 9 | PASS |
| test-ck-native-backlog.py | 6 | PASS |
| test-ck-native-closeout.py | 4 | PASS |
| test-ck-native-collision-claims.py | 3 | PASS |
| test-ck-native-combat.py | 4 | PASS |
| test-ck-native-computer-preview.py | 5 | PASS |
| test-ck-native-decor.py | 4 | PASS |
| test-ck-native-economy.py | 4 | PASS |
| test-ck-native-environment.py | 5 | PASS |
| test-ck-native-gameplay.py | 5 | PASS |
| test-ck-native-gates.py | 6 | PASS |
| test-ck-native-hud.py | 7 | PASS |
| test-ck-native-interface.py | 6 | PASS |
| test-ck-native-layout-preview.py | 8 | PASS |
| test-ck-native-logistics.py | 2 | PASS |
| test-ck-native-maps.py | 19 | PASS |
| test-ck-native-scenarios.py | 5 | PASS |
| test-ck-progression-reference.py | 5 | PASS |
| test-ck-projectile-art.py | 17 | PASS |
| test-ck-shadows.py | 10 | PASS |
| test-ck-sprite-depth.py | 4 | PASS |
| test-ck-terrain-boundaries.py | 4 | PASS |
| test-ck-terrain-preparation.py | 16 | PASS |
| test-ck-teuton-art.py | 4 | PASS |
| test-ck-units.py | 9 | PASS |
| test-classic-acceptance-continuation.py | 11 | PASS |
| test-classic-acceptance-review.py | 16 | PASS |
| test-classic-visual-review.py | 13 | PASS |
