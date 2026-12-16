# CK-13 — Classic infrastructure implementation (0.5.5)

## Source and scope

Exclusive reference: original Celtic Kings: Rage of War. The adjacent evidence JSON records the original `data.pak` record hashes and research operations. Original scripts and art are not distributed. This is a source implementation batch, not a 1:1 acceptance release.

## Services and research

Five virtual service categories per owned town hall: Barracks, Blacksmith, Tavern, Arena, Religion. 36 supported original research commands preserve their COMMANDS.XML gold costs, seconds, prerequisites and local/player flag effects. Same service work is serialized. Global research cannot be commissioned twice concurrently. Local completed effects follow the site; global effects stay with the commissioning player. Pending work is cancelled without refund at conquest (provisional). Physical building selection, damage and location are not modeled yet.

Research covers equipment unlocks, steel weapons, barracks training speed reductions (50/75/87%), Free Beer/Wine, imported horses, map purchase, food tax, trade-route gear, arena research, personal training caps (4/8/12, nation-dependent), elite training and two religious sacrifices. Omitted from the runtime: Ghoul Summoning, Beast control, Invisibility, Cloud of Plague and Battle tactics. Native experience modifier semantics for Battle tactics require verification. Map purchase reveals remembered terrain, not permanent sight; radius conversion uses the existing 25 mm/reference-unit model and requires calibration.

## Recruitment

17 class entries preserve original recruitment costs, population and durations. Arena Liberati are purchased in groups of ten with an aggregate cap of 20; Viking Lords cap at four. Hero, religious and elite recruitment does not debit civilian population. Queue capacity is 16 jobs per service (implementation limit), reserved at issue time. Local research controls equipment and initial levels. Gear is attached to recruit inventory and applies passive stats; nonhero inventory management UI is absent. Group spawning is staggered, placement uses existing land navigation, and safe recruits receive a garrison entry order. AI releases garrisons and pursues research prerequisites; the safe-area radius and elite level progression require original runtime comparison. Mule recruitment uses the prior immediate transport service. Legacy unconfigured matches preserve previous recruitment and training behavior for test fixtures and benchmarks.

## Economy and rituals

Gaul loans require Free Beer: 4000 gold, 10% interest per 180 seconds (compounding outstanding debt is a provisional interpretation), partial repayment from local stock. Debt remains with the settlement, another unverified ownership choice. Rome investment requires Free Wine. Food tax adds a local production rate of 10 per hundred civilians per existing production tick; original native timing is not verified. Local service exclusivity applies to research and tavern operations.

Mass Heal distributes a 500 HP budget on death of a researched druid outside a holder. Targets are nearby living non-hostiles, processed by stable ID; no resurrection. Wrath of Jupiter sacrifices a researched priest after approaching a visible hostile target, for 300 damage to ordinary units or 50 to heroes. Target eligibility, range, ordering and timing are provisional native-engine interpretations. Both use authoritative simulation, not UI-only effects. No special animation added.

## Teams

Offline strategic setup supports team IDs 1–8 displayed in the menu (internal 0–7). Same initial team creates an alliance. Shared support optionally permits food from allied initial-team settlements and mules, both grid and scan lookup. A broken alliance revokes support. Gold, population, ownership and fog remain independent. The existing Elimination rule is used for teams; exact team defeat and diplomacy semantics need acceptance. Shared control, multiplayer networking and remaining native score/time modes are not implemented. Menu requires at least two opposing teams, and legacy Home Capture is restricted to distinct teams.

## Controls

Select owned town hall → Town services → cycle category → click research row. Existing roster queues recruits. Research and recruitment state are shown in text, not original building panels. Select a researched druid or priest to show sacrifice commands. Wrath requires a subsequent right-click on a hostile unit. Gaul settlement actions include Take Loan and Repay Loan. Team setup and Shared support are in Strategic Game. No local graphics re-export needed.

## Verification and remaining scope

Five NUnit cases authored (catalog, prerequisite/payment, delayed recruitment, loan, team mask). Unity and .NET compilation and all runtime tests are deferred, not passed. Package integrity and clean patch reconstruction are checked separately. Individual physical structures, fortifications and repairs, naval gameplay, additional religious abilities, remaining tavern services, native score/time victory modes, quest item sources, full diplomacy/AI and formation bonuses remain open. No 20,000-unit benchmark executed for this batch. The additional service loops and recruit/death target scans need profiling.
