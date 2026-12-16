# CK-13 — Final Expansion (0.5.8)

Base: 0.5.7. Exclusive reference: original Celtic Kings: Rage of War. This is a source implementation batch, not a completed fidelity audit. No original assets or scripts are included in the release. Reference hashes and selected numeric values are recorded in `CK-13_FINAL_EXPANSION_SOURCE_EVIDENCE.json`.

## Shared tactical control

Opt-in, disabled by default. A controller must be a living player in the same configured team and have an active direct alliance. Selection supports allied land troops and their hero squads. Ground Move, Attack Move, Patrol, Stand Ground and visible unit attacks are delegated to the actual owner without changing ownership. Mixed selections are partitioned by owner. Tactical requests are checked at application; active delegated plans are revoked when permission is lost. Ordinary AI army planning avoids active delegated plans and their attached soldiers. This is not complete Shared Control: naval, infrastructure, hero membership, ritual, capture, inventory and economic actions remain owner-only. Exact native shared-control semantics and conflicts with specialized AI behaviors require testing.

## Wildlife and Beast Control

Research Beast control (250 gold, 20 s, Ritual chamber prerequisite). The reference PossessSight is 1500, PossessToll is 2. A bounded neutral layer stores up to 512 stable records outside the player unit store. Initial neutral groups are deterministic provisional placements. The ritual selects a nearby animal and claims nearby same-class animals, or creates an eagle if none are nearby. Controlled animals use owned unit slots; release preserves health and position in the neutral record and retires the owned representation. Death updates the neutral record. Four classes are supported: Wolf, Deer, Eagle, Crow. Birds use direct map-bound movement instead of ground/water navigation. Animals cannot be recruited or used as ordinary squad members, garrison occupants or ship/catapult crew. Neutral animals are static labels, not fully simulated creatures; neutral AI, combat and native placement remain absent. Deer inherited health interpretation, native RNG, flight altitude/turning, channel cadence and multi-caster toll distribution are provisional. Controlled wildlife unit IDs are transient. No original animal art is exported here.

## Siege projectiles

Explicit ground, unit and structure targeting; stop cancels future launches. Shots have a fixed impact point and persist after launcher loss. Reference scatter radius 200, splash radius 100, base/additional fire rate 40/28 per ten minutes; implemented base damage 60. Scatter uses a bounded deterministic PRNG, not the native distribution. Flight speed is provisionally 1000 simulation millimeters per tick (Manhattan distance), with full area damage including friendly targets; native falloff, flight, targeting and friendly-fire semantics require acceptance. Impacts use a reusable spatial-query buffer. Fog-filtered projectile dots are temporary visualization, not original projectile animation. Exact simultaneous impact and crew-release semantics need runtime tests.

## AI

One catapult per AI player via bounded candidates around known visible hostile structures, at least four eligible independent crew and eight available soldiers. Direct reachability is checked before issuing construction. Cargo boats route food or gold between reachable owned ports based on stock imbalance. Existing boat acquisition remains scenario-only for ShipS. Religious research is extended. These are bounded heuristics, not original AI reconstruction.

## Remaining work

Independent shipyards, additional services, quest-specific item effects, diplomacy negotiations, full Shared Control, complete town layouts, native formation bonuses and score formulas, full wildlife/ship/catapult/ritual visuals and native AI remain open. No arbitrary native formation bonus or scoring formula introduced. Five NUnit cases authored (shared control/revocation, default off, animal data/recruitment isolation, neutral population isolation, deterministic scatter). Full Unity and .NET execution deferred; no compiler available. Packaging checks do not prove gameplay correctness or 20,000-unit performance.
