# CK-13.14 — Combat & Unit Fidelity (0.6.1)

Reference: original Celtic Kings: Rage of War only. No Imperivm data. Source packs remain local. See `CK-13_14_COMBAT_TIMING.json` for reproducible record hashes and `CK-13_14_COMMAND_AUDIT.json` for updated command coverage.

## Implemented source changes

- Direct combat: previous common 22/13 tick schedule replaced by class-specific animation duration/action moment; quantization is independent ceiling at 20 Hz. Twenty attack variant records map to nineteen class IDs (two hero variants share identical timing). Training uses class period. ShipL has no corresponding attack clip, so retains 22/13 fallback. No new damage or defense formula is inferred. Windup cancelled when a non-engaging order requires movement, and concealed attackers revealed at commitment.
- Learn: `COMMANDS.XML` ordinal 31 and `SUBAI/DRUID_LEARN.VS`. Druid or priest approaches a visible non-hostile field teacher with greater personal XP. Gain is floor((inherent level + 3)/4), capped at teacher XP; teacher XP is unchanged. Druid Teach 1330/560 ms; priest 630/280 ms. Existing progression level/HP mapping used. Native `FindUnit2HTL(3)` selection replaced with deterministic nearest eligible visible teacher in sight. No research gate on command. L then right-click teacher; new move/attack/other tactical order cancels. No Teach visuals yet.
- Targeted heal: both original Heal clips 2184/728 ms; amount 19 + effective level sampled at order start, target cannot channel sacrifice/ritual; reveal healer at commitment. Existing native range approximation retained. Heal visuals and stationary autonomous mage healing remain open.
- Call peasants: command ordinals 56/57, 0 gold/food, 5 population, 25000 ms. `VILLAGE_TRAINPEASANT.VS` creates five civilians and orders them to supplied non-hostile settlement if eligible. Use existing local service queue (Tavern, including village logical service), 150 ms between spawns, deterministic nearby exit placement, automatic eligible tribute destination; C on owned village/town. A civilian arriving at a non-hostile populated settlement increases its population by one and is retired. Right-click destination with civilian-only selection; mixed groups use entry command. Civilians are not military capture participants or blockers; gate proximity still includes them.

## Explicit residuals and acceptance gates

| Finding | Status / next evidence |
| --- | --- |
| FA-C01 | No Unity or .NET SDK in environment; compile and execute all fixtures before acceptance. Eight new NUnit cases authored and earlier attack timing test updated. |
| FA-C02 | Animation record timings verified, but actual native attack rate modifiers, ranged flight, damage interpolation, specialities and recovery remain unmeasured. Building/ship attacks still have separate provisional timing. |
| FA-C03 | Formation fields retained without speculative multiplier; compare matched original encounters. |
| FA-C04 | `UNIT_STAND_POSITION.VS` establishes 120-reference-unit melee guard radius, short pursuit and return to anchor, while ranged targets are chosen around anchor within weapon range. Current strict no-chase stance is not equivalent. `BASEMAGE_STAND_POSITION.VS` heals in place. Native queued commands and remaining dispatch semantics still open. |
| FA-C05 | Learn and both civilian recruitment commands now partial, not accepted. Teacher scan/sleep, exact levels, population minimum, neutral/zero-capacity holders, gender/nation civilian visuals and native exit geometry remain provisional. Gaul/Roman hero XML `heroarmyexpgain` differs (25/37); its native meaning must be established before changing XP formula. |
| FA-C06 | All ritual/wildlife timing, exact concealment and native target filters remain open. |
| FA-C07 | Naval, siege and projectile comparison still open. |

## Verification

Run `python tools/verify-ck-combat-timing.py --source <original-extracted-dir> --output docs/ck/CK-13_14_COMBAT_TIMING.json` and `python tools/audit-ck-gameplay.py --source <original-extracted-dir> --output docs/ck/CK-13_14_COMMAND_AUDIT.json`. Source verifier compares attack table to original entity XML and checks documented mage timing records; not an executable simulation test. Command ledger is a manually classified inventory, not a percent-complete metric. Run `dotnet test Developer/AgeOfConquest.Dev.sln -c Release` and Unity EditMode tests locally; then paired original comparison, visual checks and 20,000 active-unit benchmark. Existing asset exports remain compatible.
