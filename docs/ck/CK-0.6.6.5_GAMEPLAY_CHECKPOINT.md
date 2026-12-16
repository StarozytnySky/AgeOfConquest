# 0.6.6.5 — Classic Teuton camps, wildlife & AI

Base: 0.6.6.4. Exclusive reference: original Celtic Kings: Rage of War. The local original data.pak SHA-256 matches the preceding checkpoint; CK-0.6.6.5_SOURCE_EVIDENCE.json records the 14 reviewed entries. No original payloads are redistributed.

| Area | Source-backed observation | Candidate implementation | Open comparison |
| --- | --- | --- | --- |
| Teuton tents | TTENT_BEHAVIOR spawns TeutonMetal/TeutonArcher in pairs, shelters them, sends up to 12 when enemies are visible, returns them when safe, transfers ownership after no remaining defenders; TTENT_FEEDING sets food to 10. | Optional scenario `ClassicMatchOptions.teutonCamps`, bounded to 32 distinct walkable positions; initial 18 sheltered troops, pair respawn, stable camp-local IDs, deployment, pursuit inside camp sight, return, casualty retirement, provisional ownership transfer and shelter food assignment. Independent records avoid invalid negative player-array indices. | Original placement, deployment 200 ms stagger, four-way patrol geometry, blocked routes, native threat ranking, hunger/food consumption, direct orders/selection and army transfer after capture. No native tent art, no random tent placement, no standalone building destruction; captured units remain autonomous and outside player population. |
| Neutral combat | Native wolf and tent scripts delegate attack to engine methods. | Basic typed damage and cooldown with player retaliation when idle/eligible and in range, ordinary player-vs-player combat takes priority. Neutral land targets exclude hidden, held, naval and flying units. | Immediate neutral strikes do not yet share animation windup, simultaneous damage, progression rewards, formations, structures, projectile effects or complete tactical targeting. No claim of full combat parity. |
| Wolves | WOLF_LEAD engages when wounded or a target is close, avoids armed enemies; WOLF_ENGAGE/ATTACK have retreat and pack behavior. | Bounded deterministic prey selection (deer and vulnerable land units), live pursuit, loss cancellation, class damage and cooldown; preserve existing rest and threat avoidance. | Native target ranking, hunting healthy military, tower threats, retreat thresholds, shared engagement and dynamic pack splits; bird flight remains open. |
| AI | SQUADMONITOR handles multiple native squads; SENDSQUAD dispatches a squad to an independent destination; GETARMYNEED uses strategic areas. | Do not steal soldiers from another hero when filling primary roster. Secondary existing heroes get different known capturable sites where possible; ordinary home defense still takes priority. | Actual squad production, reinforcement, difficulty, regional strategy and naval transport remain partial. |
| Global rituals | Original manual describes Starvation food reduction every 5 s for 2 minutes but does not state the amount; script delegates to GlobalSpellStart and current duration reference conflicts. Teuton Uprising calls native global effect; manual describes hordes leaving camps to capture settlements. | Both remain disabled. | Determine exact starvation quantity and duration, native uprising army sizes, spawning/ownership/targeting and cancellation. |

## Scenario usage

Pass `teutonCamps: new[] { new Position(x, z) }` to `ClassicMatchOptions` in an authored scenario. Coordinates are simulation millimeters, not reference game units. Standard randomly generated matches do not create tents yet. The candidate HUD draws visible text labels, not original tent or troop sprites.

## Verification

- All 12 offline Python test suites: 109/109 passed (tooling only).
- Four NUnit regression cases prepared: initialization/deployment without player population, invalid definitions, deterministic roster movement and neutral wolf hunting. No .NET SDK/Unity available; none executed here.
- New neutral combat uses bounded spatial queries but has not been performance-tested. No claims of native runtime parity. Command ledger unchanged (146 partial, 2 missing, 1 unresolved, 1 scenario). All manual acceptance cases remain open.
- Remastered HD remains blocked until complete original parity.
