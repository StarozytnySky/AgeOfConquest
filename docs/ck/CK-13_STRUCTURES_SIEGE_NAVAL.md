# CK-13 — Structures, siege and naval gameplay (0.5.6)

Source implementation batch on 0.5.5.1. Exclusive reference: original Celtic Kings: Rage of War. No original art or scripts redistributed. Runtime acceptance deferred by the user; no Unity or .NET SDK available here.

## Independent structures and services

Stable structure IDs, settlement-derived owners, per-structure health and fog visibility; five service kinds map to the existing research/recruitment queues. Destroyed services pause work. Generated locations are provisional and maps without room retain the logical service. Sample wall/gate/tower placements are not full original city walls. Wall and closed gate cells block land movement; gate closure waits for an empty cell. Gate checks every 500 ms use radius 350 reference units, hostile presence closes, own/allied presence opens; manual modes are available. Base building health 5000; tower health 1500. Tower range 500, minimum 250, nominal delay 400 ms from XML; actual polling every 500 ms. Tower currently deals fixed 40 damage and unit attacks use maximum attack, not the original defense/animation calculation. Repair costs 500 gold with 250 HP per 2 s, a provisional design (not confirmed original). Destruction and restoration alter obstacles; ownership follows the site, not separate building capture. No full architectural footprint collision, collapse animation or separate original service sprite yet.

## Siege

Stationary catapult with stable structure ID, 1000 HP, 1–10 crew. Selected eligible soldiers approach dry ground and enter; building gains integer-rounded 15% health per second at full crew, empty decay 10%/s after 20 s. Damage 60, range 800, minimum range 301 in reference units. Nominal shot count formula 40 + 28 times crew per 600 s; current integer cadence and half-second polling are provisional. Automatic hostile unit/building selection, explicit structure targeting and crew release/disband. No original projectile, ground-target scatter, splash, refill/rotation or accurate destruction semantics; crew released on destruction by current policy. Construction removes existing squad links; stable unit IDs, health, XP and items persist.

## Naval

Water-only NavigationGrid built from existing hydrology. Cardinal shore/water pairs and same-region routing. Generated coastal shipyard belongs to nearby town site and uses its economy (not original independent shipyard settlement). ShipL costs 1000 gold, takes 20 s, 3000 HP, capacity 60. Catalog now uses literal XML defense spellings 10 slash/15 pierce for ShipL, 5 pierce for ShipS; native handling of spelling unverified. Ships cannot use land group/Explore/capture orders. Boarding selects own land troops and routes ship and troops to shared shore pair; unload requires dry shore within 4 world units of clicked point. Water move uses direct routing where possible; shore targets can be attacked only from weapon range, no shore pursuit. Sinking kills embarked passengers (provisional). Boarding detaches hero links; no original attached squad persistence. No ShipS cargo boat, standalone shipyard capture/trade, automatic naval AI, ship repair, boarding enemy vessels or naval formations. Static region lookup may not fully reflect draft connectivity; dock reachability and placement need runtime validation. Unload uses shared land point, consistent with nonblocking units. A ship hull mesh is provisional; no art re-export. Existing fortification atlas cards and shadows are reused when local art is available.

## Controls

Select building label: services/repair/gate policy/build ship/disband. RMB on hostile visible building: attack. B then RMB dry ground: create catapult from selected crew. Select catapult and RMB hostile building: explicit attack. Select land troops and RMB friendly ship: board. Select ship and RMB water: sail; RMB nearby dry shore: unload. Text labels and hull are provisional. Existing settlement composite art remains. All original art remains local.

## Verification and outstanding work

Three NUnit cases authored, not executed. Patch reconstruction and archive checks only. Full C# compilation, Unity gameplay, original comparison, performance and 20k-active-unit target not verified. Remaining four religious abilities, native score/time modes, Shared Control, formation bonuses, siege/naval AI, full independent buildings, cargo boats, tavern services and quest items remain open. Do not claim 1:1 or complete functionality.
