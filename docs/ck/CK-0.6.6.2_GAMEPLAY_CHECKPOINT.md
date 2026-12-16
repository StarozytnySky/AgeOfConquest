# 0.6.6.2 — Classic guard, escort & services

Base: 0.6.6.1. Exclusive reference: original Celtic Kings: Rage of War. See `CK-0.6.6.2_SOURCE_EVIDENCE.json` for the pinned pack hash, 14 entry hashes and observed command/formation attributes. The local `data.pak` SHA-256 matches the preceding audit. No original script or art is shipped.

## Gameplay candidates

| Area | Source finding | Candidate implementation | Open comparison |
| --- | --- | --- | --- |
| Melee Stand Ground | `UNIT_STAND_POSITION.VS` uses a fixed original position, 120-reference-unit search, short GotoAttack and return when no target remains. | 3,000 mm anchor radius (existing 25 mm scale); deterministic grid query, melee pursuit and return, cancel windup if target leaves range/visibility, persistent order and formation slot retained. | Native target ranking, local path, reacquisition during return, native idle interval, queued-command exit and separate hero stance semantics. Current pursuit does not impose a separate physical leash on path detours. |
| Ranged Stand Ground | Script searches around the original position at weapon range and does not issue GotoAttack. | Stationary weapon-range acquisition and attack-time anchor check. | Actual native ranged target ranking, minimum range and range modifiers. |
| Mage Stand Ground | `BASEMAGE_STAND_POSITION.VS`: stationary visible healer, in-range wounded non-hostile non-sacrificing target, HealAmount + level, action/finish animation timing. | Explicit guard plans only; nearest eligible target with stable ID tie-break, staggered one-second scans, 15/44 tick action/full animation, recovery before target switch, no movement, target visibility/range revalidation, cancellation on replacement orders. | Native FindUnit2HTL ranking and idle/AI learn behavior, exact amount sampling and visuals. No assumption that every idle mage uses this command. |
| Civilian escorts | Peasant inherits Peaceful -> Unit; Unit provides attach, verifier checks valid unit, non-hostile hero and Freedom. FORMATIONS.XML puts Peasant into the central block. | Permit own field peasants to join ordinary hero rosters, classify as central support in every formation. Correct mounted Teuton archer classification using source parent Ranged. | Actual attach approach/holder rules, allied attach, native position/radius and bonus semantics. The existing immediate same-owner roster attachment remains provisional. Neutral Teuton recruitment/attachment is not enabled. |
| Tavern services | COMMANDS.XML marks Buy Food, Get Loan and Repay Loan immediate, population and investment traincommand with delays. | Separate immediate payments from the active timed tavern job; keep existing local-stock, ownership, nation, research and service availability checks and revalidate each payment at the tick boundary. HUD shows timer only for the corresponding timed action. | Immediate flag supports this distinction but does not prove that native concurrent transactions are allowed during every training job. Native debt interest and capacity semantics still need paired checks. |

The formation bonus attributes are recorded verbatim as numeric metadata (including differing attack/defence spellings). No damage or defence multiplier is inferred from them. The 150-command ledger remains 146 partial, 2 missing (Starvation and Teuton Uprising), 1 unresolved (inn transport), 1 scenario. Coverage does not establish parity. All 150 manual command evidence cases remain open.

## Verification

- Re-read and checked original scripts/attributes from the pinned local pack; recorded hashes and facts in the evidence file.
- Executed all 12 offline Python suites: **109/109 passed**. These exercise the existing offline asset and acceptance tools, not the C# simulation changes.
- Authored nine new NUnit cases across the existing shared fixtures (two spatial/nonspatial melee guard cases, ranged guard, stationary heal timing and cancellation, two tavern transactions, civilian eligibility and actual escort). Extended the existing formation roles test. NUnit/Unity execution unavailable in this environment.
- C# SDK, Unity runtime and native game runtime not available; no measured benchmark or gameplay acceptance claimed.

After a larger batch, use `dotnet test Developer/AgeOfConquest.Dev.sln -c Release` and `python tools/run-classic-acceptance.py --quick --profile --stress --repeat`. Manual side-by-side cases remain necessary. No Remastered HD work until full Classic acceptance; retain local Library and imported art by applying the version-to-version patch.
