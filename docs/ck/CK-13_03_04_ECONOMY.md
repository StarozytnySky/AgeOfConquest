# CK-13.3/13.4 — Local economy and civilian recruitment (0.3.6)

## Reference and scope
The exclusive reference is original Celtic Kings: Rage of War, as recorded in `CK-02_MECHANICS.md` (Manual pp. 10–11, 14–19, 30 and VXCONST.INI). Local gold and food, gold production in forts, food in villages, 50/100/150 starting fortress population, 2500 initial gold, 2000 ms production, 24 gold / 20 food per 100 population, 20000 ms growth interval and minimum population 10 are observed reference values. The exact combined production and growth formulas have not been verified. No Imperivm rules or original assets are included.

## Implementation
- `SettlementEconomy` stores a local inventory, civilian population and two integer production remainders, separate from visible/remembered site ownership. `Match` initializes one entry per stable settlement ID. Capture retains that inventory and population; no teleportation of resources.
- At tick multiples of 40, gold is produced by forts/cities and food by villages, with fractional carry at population below 100. At tick multiples of 400, grow one civilian **after** production. Neutral sites also produce/grow. Gold and food cap at one million; population cap is a defensive numeric bound, not an original gameplay rule.
- Starting home population preset is passed through `ShellView`, `GameShell`, `PrototypeView` into `Match` and preserved on restart. Initial home food 220, neutral population 50 and empty inventories, +1 growth per interval, city production identical to fort, neutral production and numeric caps are provisional. Starting soldiers are separate from civilian population.
- Classic recruiting consumes gold and one resident from one owned city/fort. It cannot consume food or other settlements' stocks. A request is checked when queued and again at execution. Population cannot fall below 10. Debit follows successful placement; navigation search uses a 9x9 local cell window and cardinal connectivity from the settlement center. It does not search the entire map. With no navigation grid, the existing clamped local spawn offset is used. Unit occupancy and precise original recruitment exit behavior remain open.
- `GetStock` is a read-only aggregate compatibility API for classic matches, not a spending account. Legacy matches and benchmark setup keep existing rules.
- Classic HUD shows home stock with no selected site, otherwise only the selected owned site's inventory. Selected foreign/neutral sites cannot recruit or leak their inventories. Roster labels mark unavailable actions with ×. UI selection is not an authoritative permission check.
- The current two-faction assignment and recruitment roster stay unchanged; captured architecture remains independent of recruiting faction. AI still recruits from its home and does not model trade.

## Validation
16 new shared NUnit cases: presets, invalid preset, production by kind, fractional carry, growth ordering, saturation, local-only debit, queued overspend prevention, population floor, invalid/foreign/village status, blocked placement with no debit, and legacy comparison. Existing exact-class recruitment test uses an unauthorized enemy site rather than an obsolete 300-gold starting budget for its rejected Hero case; separate new test covers insufficient local gold. Expected discovery: 217 shared, 339 Unity EditMode, 25 PlayMode, 17 launcher. No actual NUnit or Unity execution in authoring environment.

Run:
```powershell
dotnet test Developer/AgeOfConquest.Dev.sln -c Release --filter FullyQualifiedName~ClassicEconomyTests
dotnet test Developer/AgeOfConquest.Dev.sln -c Release
```

In Unity open Main Menu, start a strategic game with population 50, select home and recruit units, compare gold and population. Select neutral/enemy site and verify inventory stays private and recruiting is rejected. Capture a village, inspect its stored food; restart with the same population preset. Compare with the original reference game at matching game speed.

## Open gates
Actual population growth formula, production modifiers, physical building-specific recruitment, equipment, upgrades, training, civilian group orders and exact initial neutral inventory need further reference work. Food consumption/healing and mule/boat transport are CK-13.5/13.6. Loyalty/capture mechanics and AI remain CK-13.11/13.13. Full gameplay and visual parity remain open. This package is a foundation, not completed original economy parity.
