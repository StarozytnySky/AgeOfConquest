# CK-13.14 — Economy & Strategic Fidelity (0.6.2)

Base: 0.6.1. Exclusive reference: Celtic Kings: Rage of War. Source implementation, not runtime acceptance.

## Outposts

`OUTPOST_IDLE.VS`, `GOUTPOST_SELLFOOD.VS`, the outpost class definitions and `VXCONST.INI` define the two-second exchange interval, Gallic exchange (20 food for 10 gold, food strictly above 20), Roman return (8 gold at a reserve of at least 2000), initial gold 500, and separate stock capacity of 10000. Both types have no civilian production or recruitment. A Gallic owner toggles food sales in the settlement panel; Roman interest is automatic. Outposts accept garrisons and physical cargo. Tribute preserves Roman reserve and suppresses food exports while selling; the retained single-carrier limit and reserve policy are deliberate bounded approximations. Capture requires weakening the center to half health before the existing loyalty process; neutral outposts can be attacked. AI toggles sales and links owned outposts to home. Outposts use up to two spare neutral village pads, retaining at least one village; some maps therefore have fewer or none. Their art is a village placeholder, not the original watchtower/eye. Native guard/watch behavior and exact tribute rules remain open.

## Scout Area

Roman tavern, Free Wine, 200 local gold; click Scout area and right-click terrain. The original duration is 30000 ms. Paid temporary sight is faction-private, respects existing shared vision, expires, and leaves remembered exploration. Six fog cells (12 m) is a provisional radius, and the 20 Hz simulation samples fog every four ticks. No fog means the command is unavailable.

## Settlement repairs

Village and townhall commands cost 500 gold and specify 60000 ms execution delay. Main buildings now have independent health, target identities and timed repairs. Select an owned settlement and press R. Alt+right-click a hostile center to attack rather than capture. Main centers have a one-HP floor until native destruction/ownership and population consequences are established. Full health restoration at completion is an explicit approximation of native repair. Tower repair costs 250; its actual native processing, village automatic repair and population-dependent repair remain open. No new central building artwork is included.

## Stonehenge

The neutral site is placed on an available nearby land position; actual scenario layouts and graphics remain open. Select the marker and use Bloodlust with eight eligible nearby mages. The ritual lasts 360 seconds, applies the maximum equipped damage to direct classic unit attacks globally, and sacrifices the remaining contributors at expiry. Replacement orders, death and loss of control remove contributors; no contributors ends the ritual. Exact native scope, loss-of-contributor rules and effects on indirect attacks require comparison. The other five rituals are metadata only:

| Ritual | Mages | Duration (seconds) | Status |
|---|---:|---:|---|
| Wind of wisdom | at least 1 | 0 | Native XP effect unknown |
| Starvation | 3 | 300 | Native effect unknown; description says 120 seconds |
| Golden rain | 5 | 120 | Native gain rate unknown |
| Death wish | 6 | 60 | Native drain rate unknown |
| Bloodlust | 8 | 360 | Partial executable effect |
| Teuton uprising | 10 | 300 | Native tent behavior missing |

## Acceptance and residual backlog

The pinned command ledger now records 138 partial equivalents, five missing, six unresolved and one adventure-specific command. This is coverage, not fidelity. Negotiated diplomacy, shared economic control, inventory story effects, native scores, other five rituals and exact AI remain open. Previous combat/formations issues remain open. Next scheduled package: 0.6.3 Visual & Interface Fidelity, without closing these strategic gates.

`tools/verify-ck-strategic-fidelity.py` validates 20 constants and selected command attributes against the local pack; the evidence JSON records 33 source hashes. Fifteen NUnit cases are authored for policy/stock, ritual metadata, maximum equipped damage and temporary visibility. Unity/.NET compilation and execution, original comparison, and measured 20k acceptance require a suitable environment.
