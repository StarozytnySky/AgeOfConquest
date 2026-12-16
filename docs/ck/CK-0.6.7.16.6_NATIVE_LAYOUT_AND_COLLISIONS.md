# 0.6.7.16.6 — Native layout and collision ownership

A02/A04/A05 and 0.6.6 advance: retain eight strict authored preview candidates, plus three existing team candidates and two new opt-in layout candidates (North and South, The cross shaped islands). Preserve source architecture and player nation separately; allow an object-scoped owner-independent Stonehenge only under the narrow empty Computer-container rule. Nine scenarios remain blocked. Add independent opt-in parsing of bounded score/time victory rules; existing scoring is provisional and no additional victory-dependent map is admitted. Separate generated wall/gate collision claims from debug obstacles; add exact-union checked permanent/dynamic decomposition API, not activated for imported static masks. No native static bit cleared. Use authored source item distances (GiveDistance 25, BoarToothUseRadius 400) and revalidate pending interactions. Native starter armies, AI, holder GUI and static mask attribution remain open. 249/249 Python tests in 28 suites; 19 new NUnit cases unexecuted. All 36 acceptance gates remain open.

## Map admission

- Strict admission remains unchanged (8/22). Existing opt-in teams: Island War, Shattered Lands, Volcano.
- North and South: six slots; zero-based slots 2 and 5 have a fortress of a different nation. Keep source building type and slot race separate. Recruitment parity not established.
- The cross shaped islands: four slots; Stonehenge1 object 1109 in container 18 with source owner 14. The exception applies solely to a lone Stonehenge in an empty non-playable Computer container. Raw source ownership remains recorded; no generic owner mapping.
- The nine remaining scenarios are blocked by owner, home, AI, start, or control metadata. See the accompanying evidence JSON for per-map reasons.
- Optional victory parsing recognizes exact source script names and positive score/time limits up to 1,000,000. Empty elimination threshold also requires opt-in. The existing rating/scoring logic is not verified against CK; Avalon remains blocked for other reasons.

## Collision safety

Generated walls and gates register independent dynamic owners. Opening, destruction and repair change only that owner's claim; overlapping debug blockers persist. Repair preflights land occupancy. The new separated-mask constructor requires exact reconstruction of the observed mask, unique valid owner claims, and keeps overlapping claims reference counted. Exact reconstruction is necessary but does not establish true source ownership. Native static masks remain intact; no imported passability bits removed.

## Items

VXCONST.INI: GiveDistance=25 and BoarToothUseRadius=400. At the authored 64 source units/metre these become 391 mm and 6250 mm. Generated maps retain their previous distances. Revalidate pending item actions against current ownership, visibility, item and actor state. HERO_GETITEMS.VS confirms approach then OpenItemHolder; exact GUI, opening animation and native approach offsets remain unresolved.

## Verification

249 Python tests / 28 suites passed; 22 original map metadata audits. 19 new NUnit cases authored, not run: Unity and .NET are unavailable here. No new renderer benchmark, visual acceptance or gameplay parity claim. Prior user evidence is historical. No art exporter changes.

## Next

Continue unresolved owner/settlement binding, source AI and starter generation, permanent-mask evidence, holder GUI and effects. Do not start HD or count Adventure toward core Classic acceptance.
