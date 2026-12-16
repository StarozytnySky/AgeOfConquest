# CK-13 gameplay completion checkpoint — 0.5.7

Exclusive reference: original Celtic Kings: Rage of War. This is a source implementation batch, not a fully playable or parity-certified release. Full execution tests are deferred by request.

## Victory rules

Strategic Game offers Score Limit (1,000 / 2,000 / 3,000 / 5,000 / 10,000 / 20,000) and Time Limit Military Rating or Score (15 / 30 / 45 / 60 / 90 / 120 / 150 / 180 minutes). The existing Elimination rule is preserved. The three original scripts call native rating functions whose formulas are not exposed. The implementation therefore uses explicitly provisional military rating (nonnegative purchase cost of living combat units) and overall score (military rating plus local and transported gold). Scores use initial configured team IDs; direct alliance changes affect combat and vision. Threshold/lead checks and a 300-second sudden-death window run once per second. Native notification at 80%, exact threshold/lead handling, scoring weights, early termination and tie semantics need comparison; do not infer original parity from these counters.

## Religious rituals

New research: Ghoul Summoning (1600 gold, 20 s), Invisibility (500 gold, 10 s), Cloud of Plague (2000 gold, 20 s). Prerequisites follow the original religious research commands. Select eligible druids/priests and use the contextual button, then right-click walkable ground. The selected contributors approach the center and sustain the effect with a shared health budget. One-second pulses are a provisional replacement for native animation/sacrifice timing. The ghoul has 600 HP, no normal food or direct attack, and a hostile damage aura (10 per pulse, provisional radius based on reference range). Invisibility marks a snapshot of allied units and selected heroes' armies, suppresses opponent targeting/visibility, and ends on attack, range exit, alliance change or loss of the ritual. Concealed units are visible to their owner only. Cloud of Plague has reference damage 35 and range 550; its current pulse affects both sides except water units, ghouls and ritual contributors. Exact target exclusions, drain allocation, health floor and damage cadence require original-engine comparison. No original spell animation or effect art is included. Beast Control is not implemented: neutral animals, ownership restoration and flying eagle behavior are required.

## Cargo and siege

ShipS cargo capacity is 1000 combined gold/food. The scenario toggle creates a boat at a player's available coastal starting shipyard. The original command catalog exposes warship production but no verified ShipS purchase price or build command; the toggle is explicitly an implementation convenience, not a classic rule. Select a boat and use the transport action buttons, then right-click a reachable owned coastal settlement. Transfer occurs at the port on arrival and shares the existing conservation logic. Ports on different water regions are rejected. Independent shipyard economies, cargo AI and acquisition parity remain open. Right-click a friendly catapult with eligible soldiers to reinforce it, subject to ten-place capacity. Native shot spread, area damage, aiming and complete siege behavior are still open.

## Alliance vision and AI

Optional Shared allied vision merges source coverage of direct allied factions, not transitive alliances, and retains previously explored terrain after peace breaks. It does not grant unit control. AI extends the existing five-second planner with one warship, visible naval targets, healer recruitment, healing, researched rituals and nearby catapult crew reinforcement. It does not implement full naval logistics, siege construction or native strategy.

## Formation and remaining source gates

FORMATIONS.XML records Line BonusAttack=6, BonusDefensePierce=50, BonusRange=20; Block BonusDefence=100; Horse Wings BonusAttack=4, BonusDefenceSlash=50; Ranged Wings BonusAttack=4, BonusDefenceSlash=5. The native interpretation is not established (including the conflicting Line text description). These bonuses are deliberately not activated. Remaining items, tavern services, original visual effects, Shared Control and Beast Control are not delivered in this batch. See ROADMAP.md for acceptance gates.

## Verification

Eight NUnit cases authored (cargo conservation, allied visibility revocation, concealment, three ritual costs, ghoul restrictions and victory options). No C# compiler, Unity editor or runtime tests available/executed here. Archive integrity and patch reproduction are validated separately. No new original graphics distributed or re-export required.
