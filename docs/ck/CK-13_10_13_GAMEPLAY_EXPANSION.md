# CK-13.10–13.13 — Gameplay expansion (0.5.3)

## Scope and evidence

This larger delivery intentionally combines hero inventory, explicit conquest, two-player diplomacy, a stronger opponent baseline and the remaining core Explore command. Implementation is not synonymous with runtime verification or 1:1 parity. Full test execution and interactive original comparison are deferred at the user's request. The only reference is the original Celtic Kings: Rage of War archive, not Imperivm. No original code, scripts, artwork or PDF are included in the release.

Reopened `ITEMS.XML`, `VXCONST.INI`, the ten item scripts, `UNIT_CAPTURE.VS`, `UNIT_CAPTURE_VERIFY.VS`, `HERO_CAPTURE.VS`, `UNIT_EXPLORE.VS` and the relevant manual sections (physical pages 11, 27–31 and 35). `tools/verify-ck-conquest.py --source <original-folder>` compares all 23 catalog entries, seven numeric bonus fields, use budgets, active/targeted/cursed flags, and records the six relevant constants plus 14 script SHA-256 values in `CK-13_10_13_SOURCE_EVIDENCE.json`. This verifies the reference data, not the C# execution.

## CK-13.10 inventory

- Four slots per hero, allocated only when acquired. Permanent item IDs prevent duplicate pickups; queued slot actions recheck the expected item identity. Ground items retain charge counts during drop, death and transfer. Cursed items cannot voluntarily be dropped or transferred. Nearby pickup and targeted transfer/Boar Tooth approach through normal navigation; new ordinary orders cancel item approaches. Enemy targeting requires visibility. Full inventory never destroys an item.
- Ground item distribution is explicitly provisional: one deterministic ordinary item near each neutral settlement. No quest gems are seeded. Scenario-authoring `PlaceItem` is internal. Original item holders, chest/ruin interactions, trade, selected starting bonus, scripted rewards and ordinary non-hero inventories remain open. No original item textures are shipped or required; HUD uses readable text slots and visible ground labels. Ground items currently dropped at one point can overlap in the UI.
- Reversible equipment stats are reflected in health, typed defense/attack and effective combat level, not permanent XP. Preserve missing absolute health on equip/unequip (minimum 1 living HP), cap effective level to the existing guard. `ItemAttack` adds to both endpoints of the existing interpolation; item XP/levels affect combat level, not inherent-level health. These interpretations require original runtime comparison. Existing training retains its inherent-level damage model. There are seven extra integer fields (28 bytes raw per unit) and sparse per-hero item storage. No new per-unit item objects.

| Item | Original-data behavior implemented |
| --- | --- |
| Bear teeth amulet | +4 max attack |
| Herb amulet of luck | +4 pierce defense |
| Belt of might | +4 slash defense |
| Rye spikes | 200 food budget; restore nearby food, owner first, capped at supported food capacity / 20 |
| Snake skin | +10 attack |
| Belt of snakes | +30 attack |
| Eagle feather | +200 max HP |
| Feather amulet | +400 max HP |
| King's belt | +600 max HP; +10 slash/pierce defense |
| Poison mushroom | one use, strictly >90% HP; permanent inherent level +1; reduce HP to 10% + 5 |
| Healing herbs | one use; full heal |
| Healing water | 1000 HP budget, owner first; distribute only missing HP |
| Boar tooth | +16 reversible XP; repeatable hostile target, approach within 400 reference units, transfer damage while preserving owner's 20% HP and enemy hero's 50% HP floor |
| Boar teeth | +5 reversible combat levels |
| Horn of victory | 10 uses; up to 12 nearby enemies take 60 damage; script, unlike manual, does not harm owner |
| Ash of druid heart | 10 uses; heal up to eight targets, counting wounded owner as one as in script |
| Finger of death | six uses; choose up to three nearby non-hero enemies; damage after five seconds |
| Fur gloves of health | +1200 HP; repeatable health transfer to nearby nonhostile unit, preserve owner's 10% HP |
| Concentration stone | +60 max attack; repeatable target-based health drain from nonhostile unit, preserve donor hero's 20% HP |
| Bloodstone | data-only, no script |
| Faded gem / Glowing gem / Gem of power | data-only, cursed quest items; campaign-specific effects not implemented |

Random target selection uses a deterministic permutation of stable IDs and tick/item seed instead of the original engine's RNG. Original sight enumeration ordering, exact item reach and feedback, special curse/death semantics, active effects' XP credit and order of food priority classes remain unverified. Item spells do not use the normal attack reward pipeline. All active scripts have a C# equivalent core behavior, not an engine script interpreter. Concentration Stone currently permits target selection of own units from UI; simulation supports nonhostile recipients. Transfer is own-hero only. There is no shared vision or enemy-item theft.

## CK-13.11 conquest

Classic mode no longer captures merely by standing near a settlement. A Capture order is validated on tick boundary, expands an eligible hero's roster, and directs combatants to the target. An ordinary new command cancels intent. At each 2-second interval reduce loyalty by 1 per capturing unit, capped at 10 across all attackers. If capture is interrupted or both sides present, recover up to 10 each interval; transfer ownership at 0, reset to 100 and preserve local stocks/population. The per-capturer decrement and taunt interval come from original `UNIT_CAPTURE.VS`; cap is from VXCONST. Regeneration +10, 4.5 m radius, defender presence approximation and reset-to-100 are implementation assumptions. The original hero script permits explicit capture of allied settlements; ordinary contextual right-click only targets hostile/neutral sites. Explicit C can target a known non-owned site. A new ceasefire cancels existing owned-site capture intents. The legacy prototype retains its prior automatic capture. Home-fort victory remains unchanged for now.

Original settlement structures, garrisons, ejection threshold 151, building-specific capture eligibility, multiplayer instant neutral village/outpost rule, walls/gates and repairs are not yet represented. These are separate fidelity gates, not silently replaced by the current abstract settlement center.

## CK-13.12 diplomacy and players

Enemy / Neutral / Ally relation for current Gaul and Roman players. F5 opens a small diplomacy panel; Ctrl+F5 retains restart. At the authority boundary, ceasefire clears explicit target tracking and committed attacks; spatial and non-spatial enemy selection, hero attacks, queued attacks, AI, item targeting and ordinary contextual capture use the relation. Relations are bilateral in this implementation. The original editor can set each directional relation separately. There is no negotiation, shared sight, allied supply, team victory, colors/nations setup, or multiplayer networking yet. **The simulation still supports two factions only**: fog, spatial presence bits, stock/living arrays, chunk population, map starts, strategic grouping, AI and renderers all require coordinated migration to up to eight participants. Do not mark CK-13.12 complete.

## CK-13.13 AI

Replace the classic-mode scripted repeated movement baseline with local-resource recruitment (40-unit normal target), hero replacement and recruitment of mule if own village food is available and the home needs food. Existing local cargo commands perform load/unload; no stock teleportation. A free Roman scout explores when fog is enabled. Form army via existing attach orders, defend owned fortress against visible nearby enemy, then prioritize known neutral/hostile settlements by distance with neutral preference, otherwise use attack-move sweeps. Do not repeatedly reset an active identical capture or attack-move. Explicit diplomacy respected. Normal AI planning still runs every five seconds; bounded selection of 128 combatants and 8 mules avoids a huge formation request on stress maps. This is a new bounded baseline, not a reconstruction of original AI scripts. Large-army multi-group scheduling, separate difficulty profiles, strategic goals, scouting reachability, defense formations, inventory/ritual use, retreat, raids, economy balance and full original AI parity remain open. Stress workload should be re-baselined because AI no longer issues a movement order to every opponent unit at each planning interval.

## CK-13.9 Explore

E then right-click a starting point. With fog enabled, a unit approaches the start and selects a nearby unexplored walkable cell; on lack of progress it rejects the previous target and searches again. Stop after no reachable candidate in the bounded local search. Source `UNIT_EXPLORE.VS` refuses a hero with an army; same guard here. Eight exploration-plan updates per tick; bounded 24-cell local radius; remote exploration, exact path reachability, original ordering, UI and spell-based exploration (`EXPLORE_AREA.VS`) remain open. Does not implement queueing of all command types.

## Controls

- LPM hero: select hero and army as before. PPM friendly hero with soldiers: attach as before.
- Hero inventory: four slots below the top bar. Right-click a visible item label on the map with one hero selected to pick it up. LPM slot uses active item; targeted item then PPM on target. Shift+LPM slot then PPM friendly hero transfers, automatically approaching recipient. PPM slot drops item. Passive items apply when held.
- PPM known hostile/neutral settlement issues Capture if no unit target takes precedence. C then PPM settlement explicitly selects Capture, including non-owned allied sites. Loyalty is displayed for current selected settlement; no stale hidden capture progress is shown.
- E then PPM map: Explore (fog required). F5: diplomacy; Ctrl+F5: restart. Legacy mode and end-of-match F5 restart remain.
- Existing LocalClassicArt directories remain compatible; no re-export.

## Verification and next combined batch

Six new NUnit cases are authored and the earlier supply/capture integration fixture is adapted to explicit loyalty. The reference catalog verifier and packaging checks ran; no Unity compilation, .NET test, Python regression suite, original gameplay comparison or benchmark was run for this release. Static source authoring may contain defects. The next batch should prioritize coordinated eight-player migration, full settlement substructures/ownership and production, religious rituals and remaining original mechanics, plus original scenario and victory options. Preserve all remaining CK-13.7–13.13 and visual acceptance gates in ROADMAP. CK-13.14 runtime acceptance is deliberately deferred, not passed.
