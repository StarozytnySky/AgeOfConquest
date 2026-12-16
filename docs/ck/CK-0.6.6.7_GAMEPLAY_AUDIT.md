# 0.6.6.7 — Complete Gameplay Audit (candidate)

Base: 0.6.6.6. Reference: uploaded original Celtic Kings: Rage of War only.
This is a source inventory and gap audit, not a paired playtest. Simulation code is unchanged.

## Scope decision

The owner stated on 2026-12-12 that Adventure campaign is deferred to the end as an optional add-on.
Only confirmed party-only features are removed from the core acceptance gate. The original 150 declarations remain in the inventory.
Strategic cargo, naval boarding, caves, map/scenario editor, saving, tutorial, audio and original multiplayer remain within the planned Classic scope. No HD work until full core parity is verified.

## Reproduced inventory

Original data.pak SHA-256: `763580361887d7a330cf3f332e406303734412d85e23fca22365452246f3a7d4`.
COMMANDS.XML SHA-256: `ed62dd6faea1d3d3a45297122a6d6992f936caf3828193f57d043412cc1eebbd`.
Re-extracted data.pak from CK_RageOfWar.rar and regenerated the old ledger: exact structural match before reclassification.
The new ledger retains the same original command inventory and records additional INN_TRANSPORT_REQUEST.VS evidence.

| Ordinal | Command | Source observation | Decision |
| --- | --- | --- | --- |
| 006 | transport_request | INN_TRANSPORT_REQUEST.VS checks open inn and PartyQuery/Party; shows party transportation UI | Deferred Adventure |
| 009 | transport | UNIT_TRANSPORT_VERIFY.VS requires an open Inn and GetParty; UNIT_TRANSPORT.VS/HERO_TRANSPORT.VS dispatch transport_request | Deferred Adventure |
| 016 | teleport | Separate linked cave command; not a party-only inn transition | Required Classic, partial |
| 001 | starvation | Three mage requirement and native spell call; native food decrement/timing unresolved | Required Classic, missing |
| 005 | teuton_disaster | Ten mage requirement and native spell call; exact neutral troop behavior unresolved | Required Classic, missing |

Totals: 146 partial, 2 missing, 0 unresolved classifications, 2 scenario/deferred. Core 146/148 have a source counterpart (98.65%); none of these numbers is a behavioral completion percentage.

## Current gaps and acceptance plan

| System | Candidate source | Open acceptance / implementation work |
| --- | --- | --- |
| Tactical combat and formations | Match.cs, Match.TacticalOrders.cs, Match.FormationMarch.cs, Match.HeroSquads.cs | Native target priority, hit and defense formulas, formation bonuses, escort geometry, simultaneous strikes and XP |
| Economy and services | ClassicEconomy.cs, Match.TownActions.cs, Match.Recruitment.cs, Match.Loans.cs | Native stock rates, recruitment and research timing, loans, concurrent services and holder geometry |
| Cargo and naval | Match.cs, Match.NavalCargo.cs, Match.Naval.cs, Match.Tribute.cs | Exact capacity and delivery semantics, mixed cargo, allied vessels and boarding geometry |
| Religion and rituals | Match.Stonehenge.cs, Match.Rituals.cs | Missing Starvation and Teuton Uprising; exact duration, pulses, targets, mage grants and group sacrifice |
| Neutral camps and wildlife | Match.TeutonCamps.cs, ClassicTeutonCamp.cs, Match.Wildlife.cs, Match.WolfHunting.cs | Native tent placement, captured troops controllable by player, full combat and rewards, fish, flight, pack behavior |
| Siege and structures | Match.Catapults.cs, Match.SiegeProjectiles.cs, Match.Structures.cs | Native siege trajectory/targeting, structure geometry and damage timing |
| AI | Match.ExtendedAI.cs, Match.cs | Separate scheduler timing, native army/transport state machines, score caps and difficulty behavior |
| Diplomacy and victory | Match.DiplomaticPolicy.cs, Match.Victory.cs | Native grants, team grouping, Allied Victory and score formulas |
| Caves and map generation | Match.Caves.cs, ClassicMapTopology.cs | Random placement, pair/exit geometry and native placement restrictions |
| Runtime | Developer/Aoc.Launcher, tools/run-classic-acceptance.py | Fresh current-version tests, 20k full Unity game, profiler, soak, deterministic repeat and clean build |

These source paths and candidate gaps were reviewed against the current roadmap and command ledger. This is not a line-by-line behavioral proof of every C# method or every original script.

## Acceptance tool changes

`review-classic-acceptance.py` reports all 150 command cases with an explicit scope field, per-area implementation and pending cases, and a separate gameplay progress status. A recorded difference remains pending, not equivalent to a match. Imported evidence cannot change the approved Adventure decision or command scope. Deferred rows remain in the review but do not require evidence for core acceptance. The overall final acceptance remains open and still requires paired observations, full runtime evidence and remaining gates.

Run from project root:

```powershell
python tools/review-classic-acceptance.py --output TestResults/gameplay-audit-0.6.6.7.json
dotnet test Developer/AgeOfConquest.Dev.sln -c Release
python tools/run-classic-acceptance.py --quick --profile --stress --repeat
```

For reference re-audit, extract original data.pak locally and use `python tools/audit-ck-gameplay.py --source <original-folder> --output <new-ledger.json>`.

No guessed ritual effect or new gameplay approximation is enabled. Current C# and Unity tests are not executed in this authoring environment. Previous user-reported 0.6.5.1 results remain historical. The 0.6.6 source audit is delivered, but gameplay is not accepted. The next visual implementation batch can start without hiding the two ritual gaps or accepting the 146 partial cases.

## Verification performed

- 112/112 offline Python unit tests passed (12 suites, three new review regressions).
- Original command inventory re-read directly from the uploaded original archive; two party-only command classifications updated, no simulation code changed.
- C#/.NET and Unity runtime execution unavailable in this environment.
