# Classic Runtime & Fidelity Consolidation — 0.6.7.16.29

Base: 0.6.7.16.28 FullProject.zip. Exclusive reference: original Celtic Kings: Rage of War.

Ordinary Teuton patrols share the existing free-exit and bounded navigation logic with disaster troops, departing and returning through a walkable point without clearing source collision bits. Sheltered troops return to the same roster. Independent attacks and player retaliation respect current land collision; stationary authored guards select a directly reachable target, and raiders prefer a directly reachable in-range enemy. Neutral projectiles are emitted only when both shooter and target are visible to the local observer. The existing bounded audio queue carries attack/death roles for Teuton patrols and raiders, authored guards (exact source class), and hunting wolves; player retaliation also records its committed attack. Optional local bindings, fog, viewport and existing playback limits remain in force. The acceptance reviewer rejects incomplete/inconsistent NUnit totals, failed cases and suite failures, and shares the runner's minimum counts. 337/337 Python tests across 39 suites passed in-process; four NUnit cases authored, not executed. Unity/.NET compilation, actual movement/combat/audio, paired runtime evidence and 20k full-render benchmarks remain unavailable. The collision/line-of-fire rule is a conservative candidate, not decoded native ranged behavior. Starvation and Teuton Uprising constants/semantics remain provisional; 148 partial core commands, zero missing, two Adventure deferred. No art pack changes, map admission unchanged, no acceptance gate closed; Adventure deferred and HD blocked.

## Implementation and decisions

| Area | Source candidate | Runtime acceptance |
| --- | --- | --- |
| Ordinary Teuton patrol | Shared safe exit, existing bounded navigation, return to shelter without allocating a new troop. | Open: blocked tent, alternate route, repeated deployment, dynamic gate. |
| Neutral combat | Direct-route checks for independent strikes and player retaliation; guards and raiders prefer an available direct target. | Open: native ranged line-of-fire, blocked cells/gates, dynamic route and selection, attack timing, explicit neutral targeting, tower interactions. |
| Visual and audio | Fog-safe arrow creation; bounded class attack/death events with authored guard class aliases, no player slot; wolf hunting events only. | Open: actual local binding availability, audio playback, volume, viewport, lifecycle; no new native sounds. |
| V01 review | Reject malformed or contradictory NUnit summaries and suite-level failures; use common runner minimums. | Offline Python pass; actual Unity and managed results still required. |

The free exit is the closest walkable cell within the existing capture radius, not a decoded original tent access rule. Direct land connectivity is deliberately conservative, including for ranged strikes, and may need to be relaxed only with paired native evidence. It does not solve dynamic route deadlocks. No native ritual constants or horde ownership/distribution were changed; Starvation still uses the provisional 20-food pulse.

## Verification

- 337/337 Python tests passed across 39 suites (in-process unittest execution; standalone subprocess launch stalled in this environment).
- Added 4 unexecuted NUnit cases: blocked tent deployment, blocked/unblocked retaliation, neutral attack/death queue and expiry.
- No local Unity editor or .NET SDK; no new runtime, shader, audio, paired original captures or full-render performance evidence.
- No changes to `LocalClassicArt`, art exporters, source map admission, or 20k performance criteria.
- Acceptance: 148 partial core commands, 2 deferred Adventure, 0/36 visual acceptance gates closed.

## Local verification checklist

1. Preserve existing `LocalClassicArt`, apply the patch over 0.6.7.16.28, open the project in Unity and Rider.
2. Run `py -3 tools/run-classic-acceptance.py --tests-only`; retain summary JSON, both NUnit XML reports and logs.
3. On a map with tents, compare normal deployment and return on a blocked tent with the original. Check closed/open gates, guards and raiders, melee and ranged strikes, fog and tactical audio. Compare Starvation and Uprising separately; record native observations rather than assuming exact parity.
4. Verify repeat matches, audio silence on missing assets, reset and restart (V04). Run paired visual matrix V02 and 5k/10k/20k renderer workloads V03 before V05.
5. Next: 0.6.7.16.30 — current-version runtime results, paired Uprising/Starvation and neutral combat checks, visual acceptance and V04 lifecycle regressions; no HD or Adventure.

## Test suites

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
