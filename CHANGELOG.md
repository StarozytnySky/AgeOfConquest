# 0.6.7.16.61.28 — roadless skirmish and irregular woodland candidate

- Remove planned-skirmish road construction, regional spanning forest and alternate road edges. No road array is allocated, no roads or crossing candidates are rendered, and no existing-road routing discount applies.
- Preserve independent dry region checks, physical entrance reservations and navigable port approaches without road paint. Legacy prototype road fixtures and authored maps remain unchanged.
- Remove road-link HUD diagnostics in roadless worlds and reject any road data in planned-world validation.
- Replace planned checkerboard tree selection with ranked irregular nonadjacent woodland cells; preserve dry neighbor rings, settlement protection and nested density masks. Increase planned subcell position jitter without crossing cell boundaries.
- Add/update managed regression cases for zero roads, reachability, deterministic woodland density and frontend restart expectations. Managed/Unity acceptance remains open.

# 0.6.7.16.61.27 — CFR-A independent generator rework candidate

- Replace the planned-skirmish terrain branch with independent geography, relief, detail and water seeds; preserve authored/native and legacy prototype compatibility.
- Generate asymmetric family envelopes and a connected inland lake/outlet with seeded orientation; select the largest actual dry region for non-archipelago starts.
- Replace planned settlement selection with a summed-area clearance prefilter and committed regional food pads before further homes; retain existing settlement roles and rejected-seed policy.
- Replace regional road selection with a deterministic spanning forest; retain real dry-cell routing, existing port approaches and ordinary movement behavior.
- Replan civic service courts and classify defensive perimeter cells before combining wall spans; keep doors, muster and exact footprint integration.
- Separate tree and cosmetic sampling and introduce a two-scale woodland density field.
- Bump procedural generator identities and add repeatability/road-region regression tests. Python tooling and independent geometry checks passed; C#/Unity build, 2–32 seed matrix, visual and performance acceptance remain open. No exact original-game parity or new gameplay rules claimed.

# 0.6.7.16.61.26 - Unity 6000.7 compatibility hotfix

- Replace obsolete AudioListener discovery with FindAnyObjectByType and the unsorted FindObjectsByType overload without a sort-mode argument.
- Correct the integer footprint membership assertion in WorldMapValidationTests; retain its original negative-membership invariant.
- No gameplay scope changes. Unity recompilation and NUnit execution remain pending.

# 0.6.7.16.61.25 — CFR-03 civic geometry closure candidate

- Make the logical settlement coordinate the public entrance and road endpoint; offset the physical center north, with 5×3-cell town and 3×3-cell village/outpost claims.
- Claim all four 3×3-cell village wings under the center owner, preserving capture and production identities; add simple visible fallback wings when local cards are absent.
- Differentiate barracks/arena (5×3) from blacksmith/tavern/religion (3×3); retain court-facing doors, safe restoration and four original defensive circuits.
- Validate the main entrance, all village access avenues, civic/fortification non-overlap, muster cells, service access and road reservation consistency.
- Align center presentation and labels with the physical anchor; use exact cell picking when generated civic sprite cards are absent, retaining alpha-based sprite picking where available.
- Use the main doorway for village recruitment and generated garrison release; existing road/logistics destinations remain valid.
- Add NUnit regression cases for center, village wings, repair and garrison entry/exit. Python tooling: 39 suites/360 cases passed; 24 independent lattice checks passed. Managed compilation, actual seed generation and Unity acceptance remain unverified.

# 0.6.7.16.61.24 — CFR-A continuation (candidate)

- Distribute planned starts across eligible land components in SmallIslands, LargeIslands and Mediterranean; preserve a local food-village candidate during placement.
- Build independent dry road networks; prioritize shores on larger navigable basins and reject island networks lacking mutual naval connectivity.
- Add four rectangular defensive circuits with disjoint cell claims and four three-cell gates; use the same site variant for generation, reservations and simulation.
- Claim physical 3×3 service-building footprints; release on destruction; restore only when safe; use deterministic court-facing recruitment entrances and footprint-aware attack approaches.
- Extend validation and regression coverage for roster sizes 2–32, island routes, physical occupancy and 16 civic/circuit combinations.
- Python tooling: 39 suites, 360 cases passed; 16 independent lattice cases passed. Managed compilation, NUnit execution, actual map generation, Unity and visual acceptance remain unverified. Town-center logical access and decorative village wings retain prior behavior.

# 0.6.7.16.61.23 — CFR-A: original world and settlement systems (candidate)

- Verify the newly supplied .61.22 source archive and retain the existing deterministic simulation and legacy authored scenario paths.
- Include vertex heights in the complete map fingerprint; expose an independent geography fingerprint and land/water contact graph with navigable shore counts.
- Add independent nonblocking decoration density (0–100 percent, -1 preserves the previous preset); keep tree mask and road layout independent of this option.
- Record individual start access to neutral settlements, food villages, shores and forest edges; report food balance and cache nearest-home selection during neutral planning.
- Reserve conservative civic building envelopes and village wing anchors during road construction; validate all four possible civic layouts and local access to gates and service frontages.
- Find minimum total road distance in the transport graph without adding speed bonuses or modifying normal land movement.
- Correct planned town coastal search radius, exclude reserved pads and overlapping ports, require launchable shoreline and bind the runtime frontend to the validated road-plan docks.
- Add managed regression cases and an explicit 100-seed acceptance sweep. Python tooling: 360 passed; independent civic geometry: four variants passed. Managed compilation, Unity, visual and performance verification remain open.

# 0.6.7.16.61.21 — Managed regression fixture corrections (candidate)

## 0.6.7.16.61.22

- Expand procedural settlement circuits and reserved pads, vary civic assignments, increase coastal clearance and update geometry tests.

- Record owner .61.20 managed compilation and test run: 926 passed, nine failed, zero skipped.
- Correct the authored melee fixture count (four objects, including both town halls), stable carrier ID, and outpost watch fixture bounds.
- Check the manual cargo mule spawn before same-tick exit movement and allow bounded return to its admitted access point before unloading.
- Isolate starvation and mule supply tests from the expanded owned-town footprint; add two spatial/reference scan tests for nearby home stock priority.
- Distinguish an independently defending soldier from squad fan-out and verify that an unrelated moving soldier retains its command.
- No production simulation changes; 360/360 Python tooling tests passed. The owner must rerun the managed suite (expected 937 cases) and Unity acceptance before closing the regression gate.

# 0.6.7.16.61.20 — Modular random skirmish maps and extended roster foundations (candidate)

- Reserve whole fortress and village pads, grade dry interior terrain, and add independent seeded topology distortion and broader mountainous relief.
- Build a complete original modular circuit: 16 wall panels, 12 towers, 4 gates and five separated service buildings around the civic center. Gate claims are three cells wide and solid claims are independent.
- Route construction roads through gates, protect the reserved pads from trees and nearby ports, keep starting armies in a muster court, and render each wall on its own axis.
- Use explicit food villages and trade outposts, optional neutral forts on larger maps, four selectable village wings when the existing local decor atlas is available, and bounded independent placement for caves, ruins, items and Stonehenge. Animal and camp starts respect pads.
- Expose an experimental managed 16–32 participant configuration with roster-aware generation, fog masks, 32 colors and staggered AI planning; retain the Classic frontend's eight-player validation cap.
- Enlarge only the Small random skirmish dimensions to fit full settlements. Explicit infeasible site counts still fail; no silent size/family substitution.
- 360/360 existing Python tooling cases passed; 9 new NUnit cases authored (not executed). Managed and Unity compilation, map rendering and 20k acceptance require the owner environment.

# 0.6.7.16.61.19 — Random skirmish map generation (candidate)

- Plan 2–8 starting fortresses with connected clear pads before roads and vegetation; reserve at least three neutral villages.
- Vary starting orientation, land relief and inland basins by seed; remove prototype forest-free crosses for planned skirmishes.
- Validate all starting formations and route-based nearest-neutral, land area, shore and forest access balance.
- Prefer complete automatic settlement quotas; reject explicit infeasible counts and retry deterministically; add optional secondary home connections.
- Add a random-seed action and roster-aware settlement quota feedback. Authored scenarios remain untouched.
- 360/360 existing Python tooling tests passed. Ten NUnit cases authored, not executed; Unity and managed acceptance remain open.

# 0.6.7.16.61.18 — Local Scenario launch compatibility (candidate)

- Revert the .61.17 authored recipe maps and related menu/catalog changes; retain .61.16 gameplay fixes.
- Default to existing strict source review where possible, then allow an explicit local scenario compatibility path for supported rule, slot, owner and home variations.
- Support army-only starts without fabricated home settlements, preserve multiple fortresses, choose a primary home, retain local scenario season and use engine AI for other human-only slots.
- Preserve source digest checks and optional access/gate/water packs. No new maps or source map assets included.
- 360/360 Python tooling tests passed; six additional synthetic NUnit test cases authored, not executed. Full Unity runtime verification of all 22 scenarios is open.

# 0.6.7.16.61.16 — Classic gameplay repairs (candidate)

- Grant damage XP in live matches, and retain the existing commander share and kill rewards.
- Capture outposts through loyalty without mandatory health reduction; move the whole hero squad and retain nearby formation slot assignments.
- Add idle defensive acquisition, explicit stop-and-engage, neutral wildlife/camp combat, and individual move detachment.
- Add ownership accents to settlement buildings and side-house selection, strategic-map building selection and garrison transfer, field roster interaction and contextual keyboard actions.
- Freeze recruitment progress during research, automatically heal nearby friendly wounded units, extend townhall food access and hold automatic gates briefly after friendly passage.
- Eleven NUnit regression cases authored and three existing assertions updated; 360/360 Python tooling tests passed. Managed compilation, Unity playtesting, native comparison and 20k acceptance remain open.

# 0.6.7.16.61.15 — Classic audit economy, rituals, naval and AI (candidate)

- Separate manual mule acknowledgements from automatic tribute; issue a local reachable exit and select the spawned mule after authoritative success.
- Align loan timing to the borrow tick and enforce authored local population and food limits.
- Admit reachable same-owner helpers to preparing rituals and avoid prematurely concealing contributors.
- Reserve naval boarding seats, expand hero passengers, validate authored shore reachability, and reject ineligible or already committed catapult builders.
- Coordinate nearby intact AI defense groups and preserve reachable capture assignments; use an available local mage producer.
- 14 NUnit cases authored; compilation, Unity and runtime acceptance remain open.

# 0.6.7.16.61.14 — Classic audit combat, Outpost and Teuton camps (candidate)

- Retain armed-target policy for implicit hero combat and require physical authored land melee paths.
- Add deterministic WatchEye orbit sight for owned outposts and current-owner camp sight.
- Preserve incoming owner occupants during outpost capture and preflight foreign exits.
- Release sheltered Teutons through ordinary player orders with retained camp identity and roster accounting.
- Nine NUnit cases authored, 360/360 Python tooling tests passed in 39 suites. Unity/.NET and final acceptance remain open.

# 0.6.7.16.61.13 — Classic audit combat, formations and caves (candidate)

- Candidate Line attack and Block typed defense effects for assembled standing followers; raw wing, pierce and range fields remain inactive.
- Candidate reversible nation-specific hero XP share; keep fractional army kill XP unchanged.
- Limit backwards steering for nearby followers just ahead of a moving slot.
- Separate independent cave travel from selected hero-army travel, tolerate contact at the group entrance, and cancel abandoned group plans.
- Ten NUnit regression cases authored; 360/360 Python tooling tests passed in 39 suites. Compilation and runtime acceptance open.

# 0.6.7.16.61.12 — Classic audit HUD, ruins and tribute (candidate)

- Interactive ruins use the rendered body and canonical alpha mask; original Oracul portrait and reward/readiness panel.
- Suppress technical labels and neutral diagnostic strip in Classic, show visible neutral camp roster read-only, replace hero More with native ranged-wings command.
- Preserve army membership when a hero visits ruins; expose existing deterministic reward before entry.
- Use strict >100 automatic outpost threshold and independent refresh dispatch; preserve manual cargo sizes, village behavior and resource conservation.
- Nine NUnit cases authored; 360/360 Python tooling tests passed, 464 original HUD PNGs verified. Runtime and full native fidelity remain open.

# 0.6.7.16.61.11 — Gallic exit projection, HUD duplicate compatibility and gate lift (candidate)

- Use projected source doorway offsets for the Gallic arena variants and barracks; verified 106/106 original source positions are free land.
- Validate and retain identical legacy HUD duplicates, reject conflicting content, and eliminate four duplicate portraits from the new optional exporter.
- Lift Gallic gate middle layers vertically instead of horizontally compressing or discarding them; keep Roman gate behavior and simulation timing unchanged.
- Ten NUnit cases authored; 359/359 Python tooling tests passed. Unity/.NET and visual acceptance remain open. LocalArtFix retained.

# 0.6.7.16.61.10 — Classic strategic map, capture and formation (candidate)

- Preserve selected units on overview navigation; short LMB terrain click exits the map at the selected focus.
- Render Classic settlement architecture and walls on the overview, display cave endpoints and linked-exit hover, remove permanent cave text, add own starving-army markers.
- Expand authored neutral economic site proximity checks, admit eligible peasants, show current owner indicator and flash accepted explicit capture orders.
- React to recent attacks with idle heroes, improve nearby armed-threat response for AI, and pace commanders against lagging front-rank members.
- Nine NUnit cases authored; 358 Python tooling tests passed; Unity/.NET and final runtime acceptance remain open. No new art export required.

# 0.6.7.16.61.9 — Classic capture, selection and hero HUD (candidate)

- Admit a single uncontested eligible field faction into an unclaimed village or outpost immediately; keep explicit hostile capture and loyalty/defence rules.
- Live drag selection, grouped field cards, native rendered-body picking and target-tracking attack/attachment feedback.
- Compact hero HUD with direct move/attack/formation commands, inventory on portrait click, thin yellow selection ring, selected health bars.
- Wheel cycles controllable field heroes; Shift+wheel zoom; 0.5x to 10x in half-speed steps with bounded fixed-tick catch-up.
- Retain LocalArtFix and add original training/build-catapult button strips to the managed HUD extension.
- 358 Python tooling tests passed; new NUnit cases not executed; acceptance remains open.

# 0.6.7.16.61.8 — Classic combat, capture, gates and garrison hotfix (candidate)

- Bound committed strike reach by ordinary target movement; retain explicit catapult targets including construction tents.
- Admit authored outpost perimeter capture, limit capture-assault damage and discourage autonomous siege destruction of weakened outposts.
- Validate cargo routes through friendly automatic gates; admit civilian carriers in gate presence; dispatch recurring supply from 250 stock.
- Preserve gate support layers and interpolate separate gate panels; add playback cadence 0.5x–2x.
- Prefer connected arena exits and preserve paid hero in local holder on experimental missing-exit fallback; toggle holder cards and allow all-holder release on plain terrain RMB.
- 356/356 Python tooling tests passed; twelve additional NUnit cases authored, not run. Native exactness and runtime acceptance open; see checkpoint.

# 0.6.7.16.61.7 — Classic strategic HUD, supply and recruitment hotfix (candidate)

- Toggle visible field HP with backquote, with hostile-bar preference; batch overlay geometry.
- Compress paid recruitment cards, choose progress or seconds, recover a bounded connected physical service exit when an access record is empty.
- North-up Classic overview, Space/LMB return focus, tactical footprint, outlined site markers and ALT supply arrows.
- Village/outpost/camp context presentation, guarded persistent supply routes and stop, optional source HUD portrait export.
- 356/356 tooling tests passed; six NUnit cases authored, no Unity/.NET execution. Native exactness and acceptance remain open.

# 0.6.7.16.61.6 — Classic Townhall picking and recruitment hotfix (candidate)

- Use opaque body texels and the submitted layer frames for tactical architecture picking; no radius fallback for an atlas-rendered settlement.
- Native recruitment buttons enqueue; individual top queue cards cancel the exact selected job and refund unproduced costs. Retain independent service queues and Shift barracks recruitment.
- LMB-select a held class stack, RMB a held hero to attach within the same holder; stable ID order and execution-time holder/capacity checks.
- 356/356 Python tooling tests passed in 39 suites; four NUnit regression cases authored; Unity and .NET execution remain open. No new roadmap package or original-media changes.

# 0.6.7.16.61.5 — Classic Townhall holder hotfix

- Group same-class occupants while keeping each hero separate and showing roster counts instead of HP; show a full hero roster on selection.
- LMB selects a stable stack/army, RMB on ground releases that selection and moves it; preserve army membership and unrelated occupants.
- Flash visible Townhall on accepted entry request; field selection follows confirmed exit.
- Re-read original holder/entry definitions; 356/356 Python tooling tests passed. Two NUnit regressions authored, not executed. Final runtime and benchmark acceptance remain open.

# 0.6.7.16.61.4 — Acceptance allocation counter hotfix

- Measure process-wide allocations precisely at all three boundaries; do not mix approximate intermediate samples with precise totals.
- Clarify fixed population requirement versus observed natural-gameplay population, without changing validation.
- Owner 0.6.7.16.61.3: all required test groups and fresh Windows build passed, 13/13 workloads reported 1200 ticks and P99 within 50 ms, but all rejected for allocation evidence. 356/356 tooling tests passed; new runtime rerun required.

# 0.6.7.16.61.3 — Acceptance smoke test restoration

- Restore the eleven smoke-test methods and closing scopes accidentally truncated in .61.2; preserve the corrected lighting fixture.
- Owner .61.2 managed and player launcher passed; Unity blocked by CS1513. 53/53 targeted tooling tests passed; all 13 smoke test methods restored; no Unity compilation here.

# 0.6.7.16.61.2 — Acceptance runtime regression hotfix

- Correct half-open command hit bounds at fractional HUD scales, retaining original geometry.
- Correct repair polling, corridor stable identities, Euclidean speed measurement, HUD warning and additive lighting fixtures; preserve all reported test expectations and acceptance criteria.
- Owner .61.1 run: launcher passed; EditMode 1590 passed / 7 failed / 2 expected skips; PlayMode 40 passed / 2 failed; managed failed, log missing.
- 58/58 targeted tooling tests and 486 independent HUD boundary checks passed; C#/Unity rerun required. Fixed plan unchanged.

# 0.6.7.16.61.1 — Acceptance compilation hotfix

- Correct two void-return recruitment assertions and an integer roster membership assertion in shared managed/Unity tests; retain actual queue and roster checks.
- Owner run on 0.6.7.16.61 blocked by test compiler errors; player launcher passed. 35/35 targeted Python acceptance tooling checks passed; C# and Unity rerun required.
- Fixed Classic plan unchanged; no gameplay or acceptance threshold changes.

# 0.6.7.16.61 — Final performance and stability (candidate)

- Optimize owner-only and sparse direct shared vision without changing fog behavior.
- Merge active and per-faction benchmark population scans, preserving fixed-population semantics.
- Validate current-version benchmark identity, timing, population, allocation samples and required job metadata; write summary atomically.
- 354/354 Python tests passed in 39 suites; 8,960 independent mask checks; three NUnit cases authored, not run. Final runner blocked for 16 required and one optional job; acceptance remains open. Fixed roadmap unchanged.

# 0.6.7.16.60 — Original maps and scenarios (candidate)

- Re-export and verify 22 original maps, 550 payloads, 132 grids, 13,667 objects and 1,164 settlements.
- Reject mismatched scenario/world dimensions, align economic site review with simulation, show raw exploration flags separately from preview fog.
- Preserve atomic owned-unit initial inventories and equipment-adjusted health; import source prefilled decorative holders and ordinary bags through the existing interaction interface.
- 351/351 tooling tests passed in 39 suites; eight NUnit cases authored, not run. Native admission unchanged; runtime acceptance and unsupported scenario behavior remain open. Fixed roadmap unchanged.

# 0.6.7.16.59 — Classic graphics, animation, effects and terrain (candidate)

- Reject implausible observed displacements as walking, reset the visual history on discontinuity, and require consecutive motion for optional shallow-water footprints.
- Interpolate field unit bodies and flying shadows consistently on resident visible chunks, including eligible naval/flying units; keep authoritative locations and fog policy.
- Smooth observed projectile movement using one elapsed-interval clock for arrow, siege and fallback markers, without changing damage or projectile lifetimes.
- Avoid nested coverage attenuation in generated water blends; clamp explicit terrain lattice indices and preserve outer patch coordinates.
- Recheck source terrain and animation assets. Twenty NUnit cases authored, not executed; 351/351 Python tooling tests passed in 39 suites (two added). Native graphics acceptance remains open. Fixed roadmap unchanged.

# 0.6.7.16.58 — Classic HUD rework (candidate)

- Center visible native selected-unit commands with shared source-size geometry, stable semantic IDs and gap-safe input; keep diagnostic actions accessible via F7/F8.
- Separate local targeting hints from item hover; add building target cancellation and exclude floating map/diagnostic rectangles from the native feedback panel.
- Remove unrelated home stock and environment readouts from native field selection; localize target feedback and wrap fallback button labels.
- Recheck original data.pak HUD declarations. 349/349 Python tooling tests passed in 39 suites. Twelve NUnit cases authored, not executed; no native visual or runtime acceptance. Fixed roadmap unchanged.

# 0.6.7.16.57 — Classic economy, settlements, production and AI (candidate)

- Execute local AI economy independently of military recruitment, using existing profile cadence.
- Supply reachable strongholds from owned villages with food; conservatively drain full villages only. Respect source donation reserve and Hard Roman food purchase threshold.
- Choose an idle owned local producer and consider all owned strongholds for release and defence.
- Pause paid hero training when the holder is full; validate physical cargo endpoints before automatic dispatch.
- Eleven new NUnit cases authored, not run; 349/349 Python tooling tests passed. No native parity, runtime or benchmark acceptance. Fixed roadmap unchanged.

# 0.6.7.16.56 — Classic combat and unit behavior (candidate)

- Continue ordinary explicit attacks into visible autonomous engagement when the initial target is lost, preserving queued orders and the distinct hero/class-filter paths.
- Temporarily switch melee building assaults to a visible enemy after a structure strike, then resume the remembered building; no simultaneous building and unit windup.
- Respect concealed guard stance; cancel invalid committed targets while preserving recovery.
- Pure druid, priest, peasant and wagon attack selections approach without gaining a weapon.
- Interrupt training for nearby visible armed enemies; cancel reciprocal practice on external damage.
- Track attributable hostile damage to heroes from additional existing damage sources; prefer stable actual attacker IDs in same-tick ties.
- 13 new parameterized/regression NUnit cases authored, not run; 349/349 Python tooling tests passed. No runtime, benchmark or native parity acceptance. Fixed roadmap unchanged.

# 0.6.7.16.55 — Combined movement rework IX–XII (candidate)

- 0.6.7.16.52: independent full-army Protect fallback for free field soldiers, stable target IDs and relative offsets, cancellation on newer orders and source-inspired engagement; aligned columns wait before overtaking, opposing traffic uses a consistent relative side.
- 0.6.7.16.53: only nearby trailing members slow the commander; distant and ahead members retain individual paths. Narrow-gate throughput remains unmeasured.
- 0.6.7.16.54: nearby moving slots respect the local march pace and explicit terrain speed cap; no speculative source speed or pass-mask changes.
- 0.6.7.16.55: thirteen parameterized/new NUnit cases and isolated Classic traffic editor workloads for 5k, 10k and 20k units; C# and runtime benchmarks not executed.
- 349/349 Python tooling tests passed in 39 suites. Freeze the owner-approved remaining Classic plan; HD blocked, Adventure deferred.

# 0.6.7.16.51 — Classic movement rework VIII (candidate)

- M02/M05: replace the hero attack straight-line threshold with a bounded physical-route proof; use target-side staging for obstructed land approaches, and require a clear segment for early launch.
- M05: use a consistent commander-distance rank across visible army observers; preserve ordinary target acquisition and stable ID ties.
- M05: require physical connectivity for field attachment, restore previously active followers on cancelled transfers, preserve request state through holder transitions, and avoid redundant pre-movement passes outside the refresh interval.
- M01/M08: reuse conditional gate graphs across unchanged ticks and invalidate on effective occupancy, overlapping claims, debug obstacles, or eligibility changes.
- 349/349 Python tooling tests passed in 39 suites; six new NUnit cases and two existing parameterized cases extended, not executed; no C# execution or native runtime acceptance. Original source scripts re-read; Protect, teleport, native SPF, collision throughput and full-world benchmarks remain open.

# 0.6.7.16.50 — Classic movement rework VII (candidate)

- M05: pending hero attachment, source 1500-distance and same owned-holder admission, atomic field transfers, cancellation and ownership/capacity recheck.
- M05: include a commander's field roster on normal owned-garrison entry, preserve links and restore released followers.
- M05/M07: contextual SmartMove, independent retreat with source timing and regroup, defensive Sneak and bounded Engage with resumed destination; cached best squad-sight advance target. Explicit orders retain their paths.
- Six NUnit cases prepared and distributed stress capacity fixture revised; 349 Python tooling tests passed. Unity/.NET and native acceptance remain open. No new collision or terrain rules, no LocalClassicArt changes.

# 0.6.7.16.49 — Classic movement rework VI (candidate)

- M05: unify direct and tactical hero attacks, stage distant visible attacks in formation, then issue explicit Ranged/hero targets and independent Engage orders for melee. Use a provisional straight-line substitute for native PathTo.
- M05/M07: cache visible squad-sight target candidates, filter armed targets during coordinated advance, bound autonomous pursuit to army sight, preserve ordinary and class-filtered orders.
- M05: standing anchors after hero marches, compact idle reassembly, trailing late followers without replacing the active army's destination. Immediate membership admission remains provisional.
- M08: expose per-tick army sight search and observer query counters; no measured scale performance claimed.
- Reopened original source packs. 349 Python tooling tests passed; 16 NUnit cases prepared, not run. Unity/.NET and native acceptance remain open. No LocalClassicArt changes.

# 0.6.7.16.48 — Classic movement rework V (candidate)

- M05: class-specific inherited formation radii, separate physical clearance, compatible size-aware slot exchange, compact physical-radius fallback for constrained hero orders.
- M04: ordinary ground selections try distinct conventional/compact slots in the target region; reuse safe rally points if capacity is insufficient instead of dropping the entire order.
- M06: bounded whole-step disk conflict detection and nearest known blocker selection. Preserve soft release and intentional occupied destinations.
- M05: reassemble around the current commander after a tactical attack; pending orders take precedence.
- M03: reopen original data and patched terrain definitions; no invented shallow-water speed or naval rules.
- 19 NUnit cases prepared; existing geometry assertions updated. 349 Python tooling tests, 672 independent geometry combinations and 20,000 swept-disk arithmetic checks completed. Unity/.NET, native movement parity and scale benchmarks remain open.

# 0.6.7.16.47 — Classic movement rework IV (candidate)

- M01: retain parallel first-gate alternatives on minimum-gate-count routes and select the nearest approach, without changing gate opening or physical masks.
- M02: goal-aligned descending portal lanes for unweighted Classic hierarchy, stable waypoint retention until reached, and existing step-safety fallback. Legacy and weighted hierarchy policies remain unchanged.
- M06: aligned traffic prefers half/quarter forward steps over weaving; other conflicts try gentle lateral steering first. Known moving conflicts may yield briefly, with one soft release per four ticks per stable ID. Avoidance also handles exact intermediate waypoints and uses the largest active radius to bound searches.
- M05: use compatible-role slot reassignment for idle and post-combat reassembly.
- Eleven new NUnit cases prepared; Python tooling tests 349/349. Unity/.NET and original-versus-candidate runtime evidence remain unavailable here. No new art or original engine parity claim.

# 0.6.7.16.46 — Classic movement rework III (candidate)

- M04/M05: keep final destination slots within the clicked physical region, avoiding placements beyond a disconnected wall or closed gate. Ordinary Classic selections reject incomplete slot reservations rather than silently moving only part of the selected group.
- M04/M05: deterministic same-role pair swaps for small selections and armies; rank-based large-selection assignment, accepted only when total squared travel cost improves.
- M05: turn the active hero formation toward the current route waypoint in bounded fixed-point increments; preserve heading on a redirected march. Followers keep their independent terrain-aware routes when a lateral slot cannot be reached from both commander and member.
- M06: try a gentler forward deflection on the preferred passing side before the existing diagonal; keep the bounded soft fallback and terrain collision checks.
- M07: stabilize small consecutive walking-facing changes in Classic sprites; large turns and attack facing remain immediate.
- New regression fixtures; no C# or Unity execution in this environment. Original absolute turn rates, exact class spacing, true congestion handling and SPF parity remain unverified. See `docs/ck/CK-0.6.7.16.46_MOVEMENT_REWORK_CHECKPOINT.md`.

# 0.6.7.16.45 — Classic movement rework II (candidate)

- M02: shared managed/Burst/ECS integer Euclidean movement, with bounded rounding, wide coordinate support and no diagonal Manhattan penalty. Existing class speed values and terrain routing are retained.
- M04: remove the remaining synchronized march path for ordinary tactical move, patrol and attack-move selections.
- M05: march the hero immediately while nearby followers independently approach moving slots; allow a modest catch-up speed reserve without stopping the leader. Use fixed-point order headings for diagonal formation placement; preserve terrain fallback, gate routing, stable identities and explicit orders.
- M06: bounded soft avoidance for Classic land traffic on generated/authored worlds; class radii use each world's existing reference scale. Do not make units hard navigation obstacles; keep intentional occupied destinations and retain terrain-safe progress in congestion. This is a candidate policy, not the native solver.
- M07: interpolate consecutive observed land-unit sprite positions within the fixed-tick interval, without extrapolating or mutating gameplay; skip discontinuities, hidden positions, ships and wildlife.
- Regression fixtures and source-evidence notes updated. No Unity/.NET execution in this environment; original movement speed, formation geometry, native collisions and 20k performance remain unverified. See `docs/ck/CK-0.6.7.16.45_MOVEMENT_REWORK_CHECKPOINT.md`.

# 0.6.7.16.44 — Classic movement rework I (candidate)

- A04 / movement M01: plan safe approaches to friendly automatic gates through a conditional region graph while keeping closed panels physically blocked. Preserve the final destination and the existing automatic gate policy.
- T02 / M03: allow authored shallow water only where original pass bits allow traversal; preserve dry admission masks. Generated Classic maps use the existing visual 2000 mm depth threshold; road generation and naval masks remain unchanged.
- H01 / M02 / M04: remove the ordinary group assembly barrier and retain bounded, collision-checked multi-cell waypoints. Attached hero formations remain a separate system.
- Add NUnit regression cases for gate claim topology, shallow masks, independent group movement and route smoothing.
- Native steering, formation behaviour, local collision, and speed calibration remain unverified. Unity/.NET and performance acceptance remain open. See `docs/ck/CK-0.6.7.16.44_MOVEMENT_REWORK_CHECKPOINT.md`.

# 0.6.7.16.43.3 — Classic production, exits and cancellation (candidate)

- H01–H03 / A04 / 0.6.6 — Recruit at the actual service building rather than an offset around the settlement centre; preserve authored exit selection and the explicit barracks/temple holder fallback. Arena jobs with no authored exit can use a bounded provisional free-cell exit, without clearing collision bits.
- Display command-specific countdown, queue size, ready state and progress directly on the selected building's icons.
- Click a pending production icon to cancel; Shift-click adds barracks recruits where possible. Cancellation is an owned, deterministic order. Refund unproduced recruitment, unfinished research, timed tavern transactions and unfinished ship construction, subject to existing stock limits. Stop repair without undoing restored health or refunding the consumed service fee.
- Existing native art and HUD packs unchanged. See `docs/ck/CK-0.6.7.16.43.3_CLASSIC_PRODUCTION_CHECKPOINT.md`. Unity/.NET execution and actual source refund/exit fidelity remain open.

# 0.6.7.16.43.2 — Contextual Classic building HUD (candidate)

- H01/H02/H03/H04/H06 — Empty Classic top strip; contextual centered building commands and compact selected-building statistics; native rendered body picking and highlight; no service switching from the town hall. Existing simulation validation remains authoritative. Optional original command-icon extraction is local only. Runtime and fidelity acceptance remain open.
- Add local-only building command icon exporter for the original COMMANDS.XML and asset packs, plus geometry and service ownership regression cases.
- See `docs/ck/CK-0.6.7.16.43.2_CONTEXTUAL_BUILDING_HUD_CHECKPOINT.md` for validation and limitations.

# 0.6.7.16.43.1 — Centered Classic empty HUD (candidate)

- H01/H02/H06 — Center the nine native empty-selection command icons as one group across the bottom strip. Preserve 51px reference dimensions, 20px gaps, command ordering and availability. Use the same rectangles for rendering, tooltips and input; leave contextual slots unchanged. Extend layout tests to verify centering, gaps and edge hits across both skins and multiple resolutions, including the supplied screenshot sizes.
- See `docs/ck/CK-0.6.7.16.43.1_CENTERED_EMPTY_HUD_CHECKPOINT.md` for scope and verification.

# 0.6.7.16.43 — Classic frontend consolidation (candidate)

- H01/H02/H05/H06 — Shared illustrated Classic frontend for the offline screens, with responsive framed sections, ornamental action buttons and the existing menu soundtrack. Random-map setup groups world settings and participant rows; native-map setup shows declared source slots, map overview and a single start action, with technical layers in a collapsed foldout. Settings group graphics, sound, input and language, preserving draft/save/cancel behavior. Profiles show real recorded statistics for the highlighted identity and retain explicit active-profile mutations. Controls and credits are categorized; pause, confirmation and in-match settings retain the battlefield overlay. Added three 4:3 resolution presets (1024x768, 1280x960, 1600x1200). No new gameplay, save-game, multiplayer, Adventure or scenario admission semantics.
- See `docs/ck/CK-0.6.7.16.43_CLASSIC_FRONTEND_CHECKPOINT.md` for verification and remaining limitations.

# 0.6.7.16.42 — Cinematic main menu (candidate)

- H01/H05/H06: replace the old landing screen with an illustrated full-screen Classic menu, separate logo and ornamental controls, real profile statistics, English/Polish labels, keyboard navigation, scrollable responsive layout and a reduced-motion option. Retained submenu and native map start logic are unchanged.
- 0.6.10 (audio): bundle an original 48-second synthesized instrumental menu loop with independent per-profile volume/mute, master mute support, a quick toggle and a frontend-owned audio source/listener that stops before additive gameplay loading. Menu music continues between offline submenus; the existing gameplay audio pipeline is unchanged.
- Profiles: persist actual local match outcomes and simulated time using the existing atomic profile store. Existing schema-one profiles remain readable, starting with empty statistics. Unavailable multiplayer, Adventure, load and editor actions remain disabled; no rank/favorite/unit statistics or save-game support are fabricated.
- See `docs/ck/CK-0.6.7.16.42_CINEMATIC_MAIN_MENU_CHECKPOINT.md` for verification and remaining limitations.

# 0.6.7.16.41 — Unified native map start (candidate)

- A02/A05/H01: the authored-map menu exposes a single Start action. It composes the reviewed baseline with locally available, source-validated gate, access and water/port packs in that order. A missing or rejected optional pack leaves the last validated plan intact and is reported alongside the active feature status. No unreviewed scenario is admitted; blocked scenarios retain a disabled Start with an explanation. Explicit experimental scenario policies remain opt-in in a collapsed advanced section; local player selection and fog settings are retained. The load screen no longer labels the combined match a gate-only experiment. The existing frontend PlayMode test now checks a single Start action with or without a catalog, label changes when selecting a different map, and no match on browsing. LocalClassicArt and gameplay rules are unchanged; automatic use of the access pack retains its existing stricter access semantics.
- See `docs/ck/CK-0.6.7.16.41_UNIFIED_NATIVE_MAP_START_CHECKPOINT.md` for verification and limitations.

# 0.6.7.16.40 — Classic native gameplay & scenario playtest (candidate)

- A02/A05/H01/H02: authored map selection retains the map, local slot and optional policies when returning to the menu; diagnostic layer image failures no longer veto independently admitted plans, and the slot selector remains available for validated metadata even when the current slot cannot start. Explicit fog-of-war preview option survives restart; default remains off. A01/A05/U01/T03: retain the exact authored position when walkable, otherwise reconcile an inverted-axis boundary with its own free source cell (no terrain mutation or arbitrary military relocation); apply to authored land/water units and independent guards, prefer it before the existing bounded wildlife fallback. Offline scan of all 22 verified source maps found one applicable existing wildlife correction (X marks the spot, Deer #20, owner 15); no claim of newly recovered military units. A03/A04/H01: ordinary authored garrison entry now chooses a bounded statically connected approach when the center is blocked, requires arrival in the free target cell, and can retry a blocked target; explicit access pack mode remains fail-closed. Recruitment chooses the declared exit nearest the requested formation point. Native gate panels now check independent guards and outside Teuton patrols/raiders; generated gates also protect outside camp troops. 349 existing Python cases passed before final packaging; nine NUnit cases authored (eight EditMode, one PlayMode), not executed here. No new map admission, native scripts, art packs, source pass bits, calibration, or asset export changed. No Unity/.NET available; current candidate and all formal visual gates remain open. Owner-reported V01/--final pass remains historical 0.6.7.16.32.3. See the candidate gameplay verification guide.
- See `docs/ck/CK-0.6.7.16.40_NATIVE_GAMEPLAY_PLAYTEST_CHECKPOINT.md` for source evidence and the manual playtest sequence.

# 0.6.7.16.39 — Classic final visual fidelity review (candidate)

- A01/A02/A05/V02: re-reviewed all 36 roadmap gates using existing implementation entry points and recorded evidence; 21 mixed gaps, five measurement-first, eight verification-first, A06 deferred and V05 reconciliation (action categories, not completion percentages). Rehashed all 22 previously extracted original strategic BFHPs against both admission inventories; all matched. All 148 partial command representative paths exist; two Adventure commands deferred. The 45-case matrix now distinguishes eight strict, six experimental and eight blocked metadata candidates instead of fourteen blocked; no admission rules changed. F8 schema-4 captures include computer-only preview participant count; current authored pairs require the count and six scenario flags, record actual enabled flags and reject a count inconsistent with an admitted metadata profile. 349/349 Python tests in 39 suites passed; Unity/.NET unavailable, no C# execution. All 36 formal current-candidate gates remain open (29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open). Owner V01 and --final pass remains historical 0.6.7.16.32.3. No LocalClassicArt, native game mechanics or renderer calibration changed. HD remains blocked.
- See `docs/ck/CK-0.6.7.16.39_FINAL_VISUAL_FIDELITY_REVIEW.md` for detailed source/evidence register and next actions.

# 0.6.7.16.38 — Classic native terrain and architecture closeout (candidate)

- C02/A03/A04/A05/T03: local architecture streaming now computes a conservative projected overhang from the actual body and independent shadow crop dimensions, source offsets and each atlas scale, including loaded optional preview packs. The shared chunk snapshot admits a guard band beyond the normal frustum bounds and prioritizes normally visible chunks before guard-band-only chunks; cache invalidation covers preview scale changes without changing physical bounds or build/eviction budgets. Tactical settlement viewport culling also covers independent center layers and shadow crops that exceed the composite body. Fog/ownership and resident-anchor requirements remain unchanged. Strategic mode and packaged fallback art retain the previous envelope. No source media, LocalClassicArt, terrain transition or shoreline equations, gate panel/shadow semantics, camera calibration, simulation or navigation changed. 348/348 existing Python tests across 39 suites passed; seven new EditMode cases authored (three crop radius, one guard-band priority/invalidation, three invalid radius), not executed; Unity/.NET unavailable. The extra guard-band chunks can increase terrain and sprite submission work and require V03 profiling. V01 and --final remain passed only on the owner-reported 0.6.7.16.32.3 baseline. All 36 formal current-candidate gates remain open; 29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open. 148 partial core command implementations, zero missing, two Adventure deferred. Exact native terrain masks, shoreline, shadow/gate animations and occlusion remain open. HD remains blocked.

# 0.6.7.16.37 — Classic terrain, camera and architecture fidelity (candidate)

- C01/C02: clip ground-command rays to the intersection of the playable X/Z footprint and existing terrain height slab before converting endpoints to lattice indices; use double precision for slab intersection and retain both neighboring triangles at lower grid boundaries. Native and generated triangulation, water height and gameplay navigation remain unchanged. An explicit wheel order at a clamped tactical zoom now clears the previous resize-density reference even if the zoom cannot move, so a later resolution change respects the latest user choice. A03/A05: tactical settlement cards and their HUD labels wait for the anchor's terrain chunk to be resident and visible, consistent with the native decoration path; native village labels share the same body lift as their sprites. T03: the static, motion, vegetation and wreck paths share the same exploration predicate, including visible-only objects. No source textures, blend equations, gate animations, native camera calibration, simulation or LocalClassicArt changed. 348/348 existing Python tests across 39 suites passed; 16 new NUnit cases authored (8 projection, 2 camera, 6 decoration), not executed; Unity/.NET unavailable. V01 and --final remain passed only on the owner-reported 0.6.7.16.32.3 baseline. All 36 formal current-candidate gates remain open; 29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open. 148 partial core command implementations, zero missing, two Adventure deferred. Exact native terrain transitions/shoreline, camera calibration, large sprite culling at chunk edges, gate animation/occlusion and runtime fidelity remain open. HD remains blocked.

# 0.6.7.16.36 — Classic maps, architecture and world fidelity (candidate)

- A01/A02/A03/A05: map exporter and verifier now preflight original object IDs, class names, inclusive coordinates, signed Int32 attributes, settlement identity/hierarchy and XML size, before creating a catalog that the runtime cannot parse. The original 22 strategic BFHPs from CK_RageOfWar.rar were independently extracted and re-exported to a temporary catalog: 550 payloads, 132 grids, 13,667 objects and 1,164 settlement records verified; all passed. A04/A05: source service classes now select all 12 exact architecture slots, rather than the founding civilization of the enclosing settlement; The fall of Avalon contains GDruidHouse (source object 710, settlement 1, RTownhall). The same source map has 576 mixed-style wall/gate/tower records; fallback fortification art now preserves the source class civilization (directional atlas already used exact slots). Only a bound primary village center can override a settlement's native body, not another member object. C02/T03: native decoration, village label, shadow, motion, vegetation, wreck and fish crops use their own pack scale with the existing visual scale; current exporters all declare 44 px/world-unit, so this is a consistency guard, not new camera calibration. No source media, LocalClassicArt, map admission, gameplay or static collision bits changed. 348/348 Python tests across 39 suites passed. 25 NUnit cases authored (24 architecture cases and one managed-compatible primary-center case), not executed; Unity/.NET unavailable. V01 and --final remain passed only on the owner-reported 0.6.7.16.32.3 baseline. All 36 formal current-candidate gates remain open; 29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open. 148 partial core command implementations, zero missing, two Adventure deferred. Exact gate animation/static collision ownership, terrain transitions, vegetation playback, camera calibration, map admission and runtime fidelity remain open. HD remains blocked.

# 0.6.7.16.35 — Classic HUD and environment consolidation (candidate)

- H01/H02/H05/H06: focus loss and regain cancel world/minimap gestures, armed commands and stale tooltips; short selections ending over opaque HUD or outside the viewport no longer pick through it, and deliberate clamped marquee selection retains the existing eight-pixel threshold. H03: read food and real class capacities from the owned commander and currently controllable attached roster, not the current selection; no supply rules changed. H04: add fog-filtered visible living deployed Teuton troop markers (neutral tint for uprising troops) independently of camp visibility; settlement markers take precedence over moving troops at the same pixel. T02: scale the bounded presentation clock before wrapping water animation frames, preserving provisional 5 FPS; independent float32 check of 72,000 simulation samples found 7,195 delayed boundaries in the old formula and zero mismatches in the new one. T04/V04: defer ambient setting capture until the match scene is active, avoid changing the active menu during additive setup, refresh ambient light on activation and make precipitation resource disposal idempotent and constructor-failure-safe. No source media, LocalClassicArt, map admission, damage, pathfinding or simulation cadence changes. 346/346 Python tests across 39 suites passed; 23 additional EditMode cases (including one managed-compatible roster case) and one PlayMode test authored, not run; Unity/.NET unavailable. V01 remains passed only on owner-reported 0.6.7.16.32.3; no new candidate logs supplied. All 36 formal current-candidate gates remain open; 29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open. 148 partially implemented core commands, zero missing, two Adventure deferred. Exact native minimap troop marker behavior, hero-food averaging semantics, water cadence, terrain transitions, vegetation timing and weather/lighting behavior remain unverified. HD remains blocked.

# 0.6.7.16.34 — Classic units, animations and combat effects (candidate)

- U01/U02/U04/U06/E03/E04: non-legacy unit attack playback now derives phase from the authoritative windup/recovery countdown rather than the first rendered frame; structure attacks retain their explicit start and legacy units their existing observation policy. Runtime and comparison gallery share the repeat policy for active heal/teach, ritual and taunt clips; unsupported transitions and one-shot effects are not looped. When a requested native movement/attack clip is unavailable, the renderer attempts the same identity's idle (and a base-hero idle if necessary) with a stable idle phase before generic fallback. Secondary reflection timelines must also share source pixel scale; matched frames still use the same body/shadow index. Visible mage actions pre-request their effect atlas and built visible catapults pre-request stone, shadow and explosion atlases, within existing budgets; this is best-effort streaming, not a guarantee of first-frame availability. Construction frame selection uses bounded long arithmetic and handles invalid maximum health. No simulation timing, damage, pathfinding, media or map admission changes. 346/346 Python tests across 39 suites passed; 32 new parameterized NUnit cases plus an extended reflection compatibility assertion authored, not executed. Unity/.NET unavailable. V01 was passed on owner-reported 0.6.7.16.32.3; neither 0.6.7.16.33 nor this candidate has a new owner test report. All 36 formal current-candidate gates remain open; C03 complete offline, A06 deferred, 148 partial core command implementations, 0 missing and 2 Adventure deferred. Native flight/launch, missing shadows, bird transitions, reflection occlusion, ambient triggers and exact blend remain unresolved; HD remains blocked.

# 0.6.7.16.33 — Classic casualty presentation and rendering diagnostics (candidate)

- Owner-reported Windows baseline 0.6.7.16.32.3: tests-only run 20261214-211655-094259600 passed managed, player launcher, EditMode 1291 passed / 0 failed / 2 expected skips, and PlayMode 36 passed / 0 failed; owner subsequently confirmed the full --final run passed. Full raw logs and benchmark timings were not supplied. V01 is passed for that baseline; rerun required for this new candidate. U03/E06/V03: a field-death event already visible at retirement could be lost if sight expired before the renderer copied it, because the old current-visibility filter discarded the event while the renderer advanced its tick cursor. The renderer now consumes a separate observed-only history and retains obscured observations without loading art until sight returns. Never-observed deaths and concealed enemy deaths are still excluded; the current-sight query and render-time fog checks remain unchanged. Expired loaded clips are rejected before corpse admission; bounded renderer admission losses and independent Teuton history overflow are now counted. F8 combines simulation history, neutral history and renderer admission loss counters; the schema-2 rendering benchmark records corpse sprites and dropped casualty events per frame. The reviewer requires the new counters and reports nonzero loss; older schema-1 benchmark reports cannot certify this candidate. Direct prototype setup and checked-in PlayerSettings now use the canonical repository version for benchmark provenance. 346/346 Python tests across 39 suites passed; two new NUnit regression cases authored but not executed here. No C# compiler or Unity available in delivery environment. No original media, gameplay damage, native mechanics, source passability or map admission changes. V02, V03 full-render, V04 complete lifecycle/memory and V05 remain open; 148 partial core command implementations, zero missing, two Adventure deferred. No HD work.

# 0.6.7.16.32.3 — Headless NUnit acceptance hotfix (candidate)

- Windows acceptance run 20261214-210443-174547200 on 0.6.7.16.32.2: managed and player-launcher passed; EditMode 1291 passed, 0 failed, 2 skipped, root Skipped:Ignored; PlayMode 34 passed, 0 failed. The launcher intentionally uses -nographics in EditMode. Source identifies two conditional atlas skips (MatchesUnityPngDecoder and R8Upload); the supplied summary does not name the skipped cases, so the exact identities are still to be confirmed from fresh XML. Launcher, runner and final review now allow only these exact headless Ignored cases with matching reasons, require consistent totals and case identities, reject unexpected skips, inconclusive outcomes, and suite failures, and require both named graphics atlas counterparts to pass in PlayMode whenever headless skips occur. Two graphics-enabled PlayMode cases were added to test native PNG decoding and R8 upload/CPU readability; a missing GPU or unsupported R8 is explicitly a failure of these acceptance checks. No production rendering, art, gameplay or minimum count changes. Offline Python regression tests: 344/344 across 39 suites; actual Unity/.NET compilation and rerun are not available in the delivery environment. V01 is pending rerun; V02–V05 remain open; no HD work.

# 0.6.7.16.32.2 — Atlas test hotfix (candidate)

- The user-reported Windows V01 rerun on 0.6.7.16.32.1 passed managed and player-launcher tests, with Unity EditMode 1290/1291 and PlayMode 34/34. The only reported failure, AtlasFramesAreDisjoint, used a bottom-origin grid although generate-classic-units.py packs from the top of a 2048x4096 atlas with 96-pixel cells (4096 mod 96 = 64). The revised test converts UV bounds to top-origin pixel coordinates, checks the exact expected row and column, unique cells, half-texel inset on all four edges and atlas bounds for all 640 frames. Runtime UV generation, original/local art and gameplay are unchanged. Independent float32 geometry checks passed for all 640 frames against the existing atlas dimensions. The pasted diagnostics JSON references the older 204411 run, not the latest 205711 run. Unity/.NET are not installed in the delivery environment, so the corrected NUnit case must be rerun on Windows. V01 remains open; V02–V05 and the HD gate are unchanged.

# 0.6.7.16.32.1 — V01 acceptance hotfix (candidate)

- V01 hotfix for the reported Windows acceptance run: managed tests 690/691 passed; player-launcher tests passed; both Unity XML reports absent. AuthoredCaptureUsesFreeApproach now uses the interior of the authored 16-unit pass cell, avoiding the inverted-Y boundary ambiguity, and explicitly asserts the static blocked cell; all original capture assertions remain. The acceptance runner includes bounded editor/launcher log excerpts in failed Unity diagnostics, including startup and compiler errors, without relaxing NUnit requirements. 342/342 offline Python tests across 39 suites passed. C# and Unity were not available locally; the actual Unity startup failure remains undiagnosed until the editor/launcher logs are supplied. No runtime gate closed, no changes to navigation or original art.

# 0.6.7.16.32 — Classic Acceptance & Fidelity Closeout (candidate)

- V01–V04 source/evidence hardening: the runner and final reviewer now cross-check individual NUnit case identities and result totals rather than trusting aggregate counts alone. Visual review rejects byte-identical copied screenshot or motion pairs; independent capture is still a manual responsibility. The full-render reviewer flags missing CPU/GPU timing samples, missing local sprite submissions in sampled frames, and impossible local/total sprite counts; these are conservative evidence-quality checks, not native performance thresholds. ClassicSpriteArmyRenderer, ChunkVegetationRenderer and StrategicArmyRenderer clean up acquired resources after constructor failure and guard repeated disposal; sprite cleanup uses finally to release remaining resources if a cache throws. One PlayMode regression for strategic renderer ownership/repeated disposal authored, not run. 340/340 offline Python tests across 39 suites passed. No Unity/.NET compilation, actual renderer failure injection, current paired runtime evidence or 20k full-render benchmark available. No authoritative gameplay, original art, map admission or gameplay constants changed. 148 partial core commands, zero missing, two Adventure deferred; no gate closed, HD blocked.

# 0.6.7.16.31 — Classic Lifecycle & Runtime Consolidation (candidate)

- V04 lifecycle source corrections: full prototype startup and standalone restart now share terminal cleanup on failure. Generated presentation objects live under an owned root, allowing component-only removal without touching unrelated children; terminal cleanup detaches each disposable before release and continues after subsystem disposal exceptions. Generated terrain meshes are tracked independently of GameObject destruction order, including failed builds and cache eviction; borrowed meshes are not destroyed. HUD and fog constructors release their allocated resources on initialization failure. The frontend rejects missing, duplicate or inactive prototypes, captures configuration/activation errors, disables invalid candidates and unloads the failed owned scene while retaining diagnostics. 337/337 Python tests passed across 39 suites; one new PlayMode test and one expanded frontend PlayMode test authored, not executed. No Unity/.NET compilation, actual scene lifecycle, shader or paired runtime acceptance and 20k benchmark available. No original media, gameplay constants or map admission changes; 148 partial core commands, zero missing, two Adventure deferred. No acceptance gate closed; Adventure deferred and Remastered HD blocked.

# 0.6.7.16.30 — Classic Gameplay & Visual Acceptance (candidate)

- V04 lifecycle source corrections: standalone restarts stop old audio, retire the old simulation, preserve fog-edge and world-effect previews, rebuild the match-bound renderers and minimap, restore the original initial camera focus and suppress the initiating pointer frame. A failed rebuild disables the prototype with a diagnostic instead of continuing on a disposed match. Disabling the view stops audio/music, clears transient pointer and camera input and resets the tick accumulator; Update rechecks readiness and pause after input dispatch. The audio pack owns only a listener it creates, detaches completed PCM references before LRU admission, and supports idempotent disposal and an isolated loader root. Mist presentation now requires at least one living field contributor at its center; no authoritative ritual cost, timing, damage, or native semantics changed. 337/337 Python tests passed across 39 suites; three NUnit cases authored (one EditMode, two PlayMode), not executed. Unity/.NET compilation, actual audio/graphics, frontend scene unload/reload and paired original runtime comparison remain unverified. No changes to original art, native map admission or gameplay constants. 148 partial core commands, zero missing, two Adventure deferred; no acceptance gate closed. Adventure deferred; Remastered HD blocked.

# 0.6.7.16.29 — Classic Runtime & Fidelity Consolidation (candidate)

- Ordinary Teuton patrols share the existing free-exit and bounded navigation logic with disaster troops, departing and returning through a walkable point without clearing source collision bits. Sheltered troops return to the same roster. Independent attacks and player retaliation respect current land collision; stationary authored guards select a directly reachable target, and raiders prefer a directly reachable in-range enemy. Neutral projectiles are emitted only when both shooter and target are visible to the local observer. The existing bounded audio queue carries attack/death roles for Teuton patrols and raiders, authored guards (exact source class), and hunting wolves; player retaliation also records its committed attack. Optional local bindings, fog, viewport and existing playback limits remain in force. The acceptance reviewer rejects incomplete/inconsistent NUnit totals, failed cases and suite failures, and shares the runner's minimum counts. 337/337 Python tests across 39 suites passed in-process; four NUnit cases authored, not executed. Unity/.NET compilation, actual movement/combat/audio, paired runtime evidence and 20k full-render benchmarks remain unavailable. The collision/line-of-fire rule is a conservative candidate, not decoded native ranged behavior. Starvation and Teuton Uprising constants/semantics remain provisional; 148 partial core commands, zero missing, two Adventure deferred. No art pack changes, map admission unchanged, no acceptance gate closed; Adventure deferred and HD blocked.

# 0.6.7.16.28 — Classic Teuton Uprising (candidate)

- Teuton Uprising is an executable, explicitly provisional Stonehenge ritual. Original source confirms ten mages, 300 seconds, a no-tents prerequisite, cancellation when all contributors are gone, and a single native TeutonDisaster call at the deadline before the surviving mages are sacrificed. The manual describes a horde from every tent; the source constant TeutonDisasterCount=20 does not reveal its scope. This candidate creates up to 20 living independent neutral raiders per tent (including captured tents), tops up rather than stacks repeated waves, and preserves normal patrol capacity and player population. Raids choose the nearest statically reachable player-owned settlement, use bounded navigation and free camp exits without changing collision bits, fight nearby defenders, weaken outposts and reduce uncontested settlement loyalty to neutral ownership. Sites with a simultaneous player capture or player field presence cannot be seized by raiders. Exact ownership, count distribution, combat, dynamic routing, targeting and native takeover semantics remain unverified. HUD and existing Teuton sprites use shared admission and neutral tint; no art regeneration required. The pinned 150-command ledger now records 148 partial core commands, zero missing and two deferred Adventure commands. 336/336 Python tests across 39 suites passed; six NUnit cases authored (one old missing-ritual case removed), not executed. Unity/.NET, paired runtime acceptance, audio playback and 20k benchmark remain unavailable; Starvation remains provisional, map admission unchanged, Adventure deferred and HD blocked. No acceptance gate closed.

# 0.6.7.16.27.1 — Unity Startup Hotfix (candidate)

- Unity startup hotfix: select the new Input System only (existing package), move runtime IMGUI gallery click handling to Mouse.current, retain UI Toolkit battle input. Normalize empty optional JsonUtility HUD metadata and report the exact failing entry/field without relaxing resource budgets or hash checks. A fresh source HUD export (452 entries) passes offline dimension, SHA-256 and font checks; the user's actual manifest and Unity deserialization were not available. On X marks the spot, the 173 previously unbound records include 144 intentional static/visual-only objects, 26 owner-15 military guards, two Witch huts and one Deer. Add bounded independent guard previews with original position/class/owner and level-derived health, expand hut access to 1250 mm, and allow one-cell wildlife correction without clearing source pass bits. Predicted coverage 344 simulated, 144 static/visual-only, zero missing on this map; runtime verification remains open. Guard targeting/retaliation is provisional (stationary, no explicit attack order, no full native AI, no XP award or full attack timing). No new playable faction. New generated matches prefer fewer balance warnings among up to four deterministic candidates; exact-seed API and fidelity/stress modes retain original policy, and remaining real warnings remain visible. Seed 1729 may change; its final warning count is not verified. 336/336 Python tests (39 suites); 11 new NUnit cases authored, not run. Unity/.NET and 20k acceptance unavailable; no acceptance gate closed. This is a hotfix only; 0.6.7.16.28 remains pending.

# 0.6.7.16.27 — Classic Missing Mechanics & Audio (candidate)

- Starvation is now an executable, explicitly provisional Stonehenge ritual: three mages, source-script two-second pulses and 300-second deadline, with a provisional flat 20-food drain from all settlement stocks and living mule cargo (not personal food, gold or ship cargo). The native decrement is not disclosed; the manual instead gives five-second pulses over 120 seconds. The 150-command ledger now has 147 partial core commands, one missing core command (Teuton Uprising), and two deferred Adventure commands. The audio pack adds 30 decoded samples (241 total, 63 groups, 67 inherited class bindings), including the exact PCM WAV ambience and source Microsoft ADPCM click decoded against FFmpeg, and ten byte-identical Ogg Vorbis music tracks. All 211 prior PCM payloads are unchanged. Playback candidates include seasonal land/sea ambience, bounded UI feedback, committed gate/item/catapult-rotation sounds and one locally verified streamed music track at a time; forest/plain primary WAV lists are identical, and source ambient weights sum to 70/80 so unassigned probability is treated as silence. Camera-center water classification, retry cadence, mixing and music order are implementation choices, not decoded native dispatch. The optional pack retains six unresolved source references, exports Fire for future use, and does not include absent secondary ambient Ogg files. No original media is redistributed. 336/336 Python tests in 39 suites; nine additional NUnit cases authored, not executed (one obsolete missing-ritual test case removed). Unity/.NET/shader compilation, playback, paired runtime acceptance and 20k benchmark remain unavailable. Map admission unchanged; Adventure deferred, HD blocked; no acceptance gate closed.

# 0.6.7.16.26 — Classic Final Audit & Native Audio (candidate)

- Classic final audit and first native audio integration: re-run the pinned 150-command ledger against original CK (146 partial core commands, two missing core rituals, two deferred Adventure commands). Export 211 exact PCM16 sample payloads, 44 weighted groups and 67 inherited class bindings for command, die and attack roles, with six unresolved source references (one incorrect XML path and five empty Larax paths). The optional managed audio pack has a strict independent verifier; all 211 decoded source payloads, sample geometries and hashes match. A match-owned audio consumer lazily loads content-addressed samples, validates SHA-256, bounds the cache to 64 clips/32 MiB of sample data and uses one voice and one effect source. Accepted local movement/attack/approach orders receive a single acknowledgement; committed unit attacks, building attack actions, catapult launches and observed unit deaths produce tactical viewport sounds. Attack events are optional and bounded to 512, drained once, never change the authoritative state, and are omitted for hidden actors; audio skips stress/benchmark/batch sessions. Missing/corrupt audio remains silent; existing master volume and mute apply. Ambient/music, selection/UI sounds, neutral combat, full native mixing/dispatch and actual audio playback are open. Starvation and Teuton Uprising remain disabled: the wait script uses 2000 ms starvation pulses and VXCONST duration 300 s, while the manual describes 5 s/120 s; the decrement is not disclosed. TeutonDisasterCount=20 is explicit, but native ownership, spawn locations and targeting remain unresolved. 333/333 Python tests in 39 suites; seven additional NUnit cases authored, not executed. Unity/.NET/shader compilation, playback, paired visual/gameplay acceptance and 20k benchmark remain unavailable. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked; no acceptance gate closed.
- Generate the optional `audio` pack locally; no existing visual pack needs regeneration.

# 0.6.7.16.25 — Classic Core Consolidation & Final Fidelity (candidate)

- Core Classic consolidation: H02/H05/H06, U05, T01–T04, E03/E05 and V02 preparation advance. Generated Classic matches use the 12 exact VXCONST.INI default RGB player colors in declared order; authored slot colors, custom RGB555 records, neutral and non-Classic fallbacks are retained. Mesh, sprite, settlement, strategic and territory/minimap paths share the match-aware palette. Audit all 30 concrete managed unit classes against inherited source selection_radius; on authored maps, project those values into screen pixels for single click, contextual unit orders and teacher targeting, retaining visibility, nearest-hit and hero tie behavior. Clamp to 6/10–96px as a project usability proxy, not a decoded original picker. Read every paid service recruitment job in FIFO order through an owner-validated allocation-free accessor. Original-skin service and village cards paginate the actual queue, distinguish active head from waiting positions and consume pointer presses without issuing cancellation or world orders. Persist a default-off Experimental CK world graphics option per local profile for the next authored match; initialize candidate lighting, shore, terrain seams, conservative fog edges, central building layers and (unless reduced effects) combat/vegetation/watersteps previews. Individual debug toggles and unmodified benchmark defaults remain available; raw light-map diagnostics are not enabled. Source audit: 162 building entity definitions, one declared timeline (single-frame village well), 14 multirow entity definitions, both six-role cursor XML files, 13 source palette records (12 player slots implemented), and 30 selection radius records. Multirow variations and IDC resource bindings do not prove native animation or cursor dispatch. No additional art or animation invented; no pack regeneration required. 326/326 Python tests in 38 suites; 26 additional NUnit cases authored, not executed. Unity/.NET/shader compilation, paired runtime comparison and 20k benchmark remain unavailable. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked. No acceptance gate closed.
- No local pack regeneration required. `docs/ck/CK-0.6.7.16.25_CORE_CONSOLIDATION_CHECKPOINT.md` records source and runtime verification boundaries.

# 0.6.7.16.24 — Native Architecture, Unit Rendering & Visual Feedback (candidate)

- Core Classic priority: A04/A05, U05/U06, E05, H02/H05/H06 advance. Export independent central-building body/floor layers for the Gallic and Roman town halls and outposts: 11 layers per AS/W season, 22/22 decoded crops, origins and source sort metadata independently checked against the original. Six previous architecture PNG/JSON/provenance files are byte-identical. Ctrl+F9 loads the optional schema-15 atlas (16 MiB for either season) on demand, retaining old composite art, original union shadows, founding style, fog memory and default off. Draw the source z=500 floor before shadows and z=1000 body layers at their separate sort origins; depth/queue policy is experimental, not a decoded native compositor. Batch limits now cover shadow-only submissions and no longer truncate the main settlement pass. Ship reflections use source alpha and no second shadow; explicit alpha materials keep faint pixels while opaque cutouts retain their threshold. Source Feedback has seven 100 ms frames, a 700 ms one-shot, no remapping, and z=1000. Use the existing clip as a non-depth-writing overlay; accepted movement, tactical attack and approach get local feedback, with HUD fallback for rejected, hidden, strategic or unavailable art. Owned holder cards now release a single stable unit ID, preserve the existing release-all operation, show health and paginate overflow (left/right on page card), using current ownership/visibility and deterministic placement preflight. Page navigation and release gestures are project adaptations; original UIHolder geometry is verified, engine dispatch is not. F8 records center layer mode, sprites and memory. 320/320 Python tests passed in 37 suites; 9 new NUnit cases authored, not executed. Unity/.NET/shader compilation, paired runtime comparison and 20k benchmark remain unavailable. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked. No acceptance gate closed.
- See `docs/ck/CK-0.6.7.16.24_NATIVE_ARCHITECTURE_CHECKPOINT.md`.

# 0.6.7.16.23 — Native World Graphics & Environment Completion (candidate)

- Core Classic priority: T02/T03/T04 and E05 advance. Export 43 seasonal vegetation aliases (258 source crops; 108 spring, 114 autumn, 36 winter) with verified source origins and independent static shadows. Shift+F12 toggles a presentation-only preview using the 3460 ms sum of XML durations, six physical rows and a provisional padded ping-pong order; the conflicting 6200 ms declaration remains unresolved. Atlas loads on first activation (16 MiB spring/autumn, 4 MiB winter), then retains it until match disposal; old packs use static art. Remembered and reduced-motion objects use row zero, unexplored objects are not submitted. Shift+F12 also enables the source Watersteps clip (4x8, 800 ms) at visible shallow-water cells within 250 mm of observed moving land units; 400 ms staggered probe interval, fixed 512-event capacity, no navigation changes. Shift+F11 toggles conservative fog edge shading: manual bilinear alpha never below the authoritative point sample, neighbor chunk coverage and no change to simulation visibility. Existing F11/F12 and Ctrl+F12 behavior retained. 258 vegetation crops and 32 Watersteps frames checked against source evidence; all 30 earlier atlas and descriptor files byte-identical. No building layer changes, native water wave algorithm, new ship reflections, or exact CK fog blend claimed. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked.
- 319/319 Python tests passed in 37 suites; 15 additional NUnit test cases authored, not executed. Source verification: 258/258 seasonal vegetation crops (including 43 row-zero/static matches), 32/32 Watersteps crops, and 30/30 previous atlas/descriptor files identical to a clean 0.6.7.16.22 export. Unity/.NET/shader compilation and live captures unavailable.
- See `docs/ck/CK-0.6.7.16.23_NATIVE_WORLD_GRAPHICS_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.23_NATIVE_WORLD_GRAPHICS_EVIDENCE.json`.

# 0.6.7.16.22 — Native Visual & Interface Completion (candidate)

- Core Classic priority: H02/H04/H06 advance. Restore source settlement value0–3 rows (population, gold, food, loyalty), source Wagon value2/value3 cargo rows, and actual selected local inventories rather than unrelated home stocks. Render bounded read-only holder portraits and the selected service's queue head with count and remaining time; do not reveal foreign or remembered inventories. Owner-validated occupant accessor preserves simulation identity. Use source main portrait, holder and right-edge frames plus the health icon, retaining older-frame fallbacks; crop native 1600px strips at the reference pixel scale, stretching only beyond their source width. M opens a fixed right-hand minimap derived from the 273x292 source dialog and 256x256 client, with close button, camera dragging, input interception and shared fog-filtered map texture; embedded view remains available. Authored maps use a 256px maximum texture (generated maps 96px), a seasonal palette from decoded terrain VQ mean colors, and skip redundant refreshes while the tick/fog revision is unchanged (4Hz cap). Source minimap.pak has an unresolved LZSS container; palette and fixed positioning are explicit adaptations, not a decoded native minimap. Source audit verified nine class records, two infobar layouts, 48 seasonal terrain records (45 runtime colors; invalid terrain neutral), and seven new HUD textures; 445 previous textures byte-identical (452 total, within runtime limits). 316/316 Python tests in 37 suites; 16 additional NUnit cases authored and one existing garrison case strengthened, not executed. No Unity/.NET/shader compilation, visual capture or 20k benchmark. No vegetation, water animation, world fog blend or building sprite changes. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred and Remastered HD blocked.
- See `docs/ck/CK-0.6.7.16.22_NATIVE_INTERFACE_CHECKPOINT.md`.

# 0.6.7.16.21 — Native Logistics, Settlement & Visual Completion (candidate)

- Core Classic priority: A04/A05, H01/H02/H05 advance. The stable Wagon class now uses concrete Trader statistics (400 HP, speed 80, radius 40), retaining the base class reference row and existing Trader art. Right-click a visible non-hostile central building with a cargo-only selection to deliver its actual balances; ordinary eligible units enter a valid holder by default, after capture/attack and explicit targeting have been resolved. Contextual deliveries preserve independent gold/food capacity limits and retire a carrier only after a nonzero transfer leaves both balances empty. Authored land cargo chooses a currently free statically connected access cell, and authored land/boat deliveries require the destination navigation cell rather than a coarse radius. Tribute preflight and AI food-source selection use connected approaches; AI can deliver either or both balances. Source audit verified 20 records, four load commands (250/1000), four holder capacities, the 100-resource tribute threshold and three supply scripts. 310/310 Python tests in 36 suites; five new NUnit cases authored and one existing native fixture strengthened, not executed. Exact native loading internals, single-resource carrier representation, ally holder access, selection radius, source dispatch concurrency, dynamic gate routes and original runtime behavior remain open. No Unity/.NET/shader compilation, visual capture or 20k benchmark. No art regeneration required; map admission unchanged (8 strict, 6 experimental, 8 blocked). Adventure deferred and Remastered HD blocked.
- See `docs/ck/CK-0.6.7.16.21_NATIVE_LOGISTICS_CHECKPOINT.md`.

# 0.6.7.16.20 — Native Economy, Recruitment, Squads & Inventory (candidate)

- Core Classic priority: A05, U01/U02, H02/H03/H05 advance. Ordinary eligible units now use the same four visible inventory slots as heroes, with pickup, use, drop and owner-validated transfer; cursed/passive restrictions and connected approaches are enforced. Rye Spikes distributes to its holder, then military, then peaceful recipients in stable ID order. Shift recruitment queues five barracks recruits with per-order resource/population/queue validation and a queue-head progress display. Native village recruitment reuses four civilian art variants with deterministic selection, source group spacing and a village-center service anchor. Population arrivals are not deaths; zero-population holders reject population settlement pending their alternate source behavior. Retired units release live visual aliases while actual casualties retain their source model. Hero training expands to eligible roster members even when the commander is capped, and training sprites face their partner. Source audit: 20 recruitment commands, 18 managed classes, four visible ordinary inventory slots, four peasant variants and source constants verified. 308/308 Python tests in 35 suites; 14 additional NUnit cases authored and two existing cases strengthened, not executed. No Unity/.NET/shader compilation, live comparison or 20k benchmark. No art regeneration required; map admission unchanged (8 strict, 6 experimental, 8 blocked). Adventure deferred and Remastered HD blocked.

# 0.6.7.16.19 — Native Combat, Movement & Visual Completion (candidate)

- Core Classic priority: A04/A05, U02/U04 and E01/E03 advance. Catapults now turn before the first shot of an order/automatic target, play the existing 504 ms body/shadow rotation in either direction, and commit the stone at the 300 ms action marker in the 2234 ms attack clip; shot action processing runs per tick. Explicit commands aim the first turn toward the selected point, while automatic fire uses the scattered point as in the source script. Shortest 45-degree world turn steps, ceil-to-tick timing, a full-clip minimum fire interval, cancellation of unlaunched stones and projected-column fallback are explicit implementation policies. Already launched stones retain their fixed impact. Building assaults now stop at effective range, use each class's attack period/action marker, face the structure, and do not simultaneously attack a unit; authored approach cells must be statically connected, with retry of dynamically blocked approaches. Native catapult crew orders reject disconnected approaches and require arrival in a reachable entry cell. 16/16 aligned rotation endpoints uniquely match the expected idle columns (similarity ranking, not pixel equality); 24 baseline class and 13 hero timing records, 3 catapult scripts and 3 clip timings checked. 304/304 Python tests in 34 suites; 23 additional NUnit cases authored, not executed. No Unity/.NET/shader compilation, live comparison or 20k benchmark. No art regeneration required; map admission unchanged (8 strict, 6 experimental, 8 blocked). Adventure deferred and Remastered HD blocked.
- See `docs/ck/CK-0.6.7.16.19_NATIVE_COMBAT_CHECKPOINT.md`.

# 0.6.7.16.18 — Classic Mechanics & Native Hero Interface (candidate)

- Core Classic priority: H02/U01 and E01/E04/A05 advance. Restore 13 individual source portraits (65x76) and 23 class display names, including ten aliases with shared art but distinct names; preserve generated hero names and older national portraits as fallback. Keltill and Larax use explicit 500-unit sight instead of the generic 600, consistently in authored fog, tactical search and hero combat reposition. Native world distances now share the 64-source-units-per-meter conversion for catapult scatter/splash, approach, melee guard and ritual radii; generated-world distances remain unchanged. Mist uses the declared 1500 ms loop cadence and a provisional 3000 ms first pulse after the one-shot intro; exact PlayAnim blocking and native damage selection remain unknown. Hide preserves a distant squad member while its own commander remains concealed in the same ritual and in range. 13/13 new HUD PNGs independently matched to source; all 111 existing Fidelity HUD PNGs are byte-identical. 300/300 Python tests in 33 suites; 36 additional NUnit cases authored, not executed. No Unity/.NET/shader compilation or runtime acceptance. Map admission unchanged: 8 strict, 6 experimental, 8 blocked. No Adventure or HD work.
- See `docs/ck/CK-0.6.7.16.18_CLASSIC_MECHANICS_CHECKPOINT.md`.

# 0.6.7.16.17 — Native Scenario, AI & Navigation Completion (candidate)

- A01/A02/A04/A05 advance: explicit computer-only fortress preview admits one additional metadata candidate, Battle for Stonehenge (five selectable slots, source owner 8, 577 explicitly owned object records). Sparse source relation rows retain source identities; the five humans are grouped against the computer only with explicit team, layout and computer switches. The raw Gaul declaration conflicts with the Roman fortress and source scenario description; computer preview uses the fortress nation for recruitment, not proven native semantics. Eight strict candidates remain; 14 with all opt-ins, eight blocked. Immutable four-neighbour static component labels reuse the navigation queue, at most four additional bytes per cell; capture and AI sweep destinations reject disconnected approaches, multi-selection accepts reachable members, and opt-in garrison entries choose a connected declared point and reroute when blocked. Independent source audit: 22 maps, 2479 land regions, 735 economic anchors, nine with multiple approach regions, eight without any approach, 628 connected to at least one free declared local start (36/113 start points blocked). This is static geometry, not a dynamic route or gameplay result. 295/295 Python tests across 32 suites; five new NUnit cases authored, not run. No Unity/.NET/shader compilation, native engine AI interpretation, live route proof or 20k benchmark. No art regeneration required.
- See `docs/ck/CK-0.6.7.16.17_NATIVE_SCENARIO_CHECKPOINT.md`.

# 0.6.7.16.16 — Native Gameplay Completion (candidate)

- A01–A05 advance: 735/735 authored economic sites have complete, consistent inventory and capacity metadata across all 22 maps. Natural growth uses the authored target, separate stock capacities are applied across production, transfer, tribute, services and rituals; generated defaults preserved. Custom Map reports capacity coverage and blocked centers. Source capture uses a provisional free approach within 250 source units (3906 mm), separate capture intent, blocked-target reroute and AI geometric preflight; 623 blocked centers, 615 with a local free approach, 8 without. Reciprocal caves use indexed candidates; skip unsupported native gate polling. 13 opt-in candidates unchanged (8 strict, 9 blocked); no new source owner/race/AI interpretation. 290/290 Python tests in 31 suites, 9 new NUnit cases authored, not run. No Unity/.NET compilation, route proof, native engine parity, 20k benchmark or runtime acceptance. No art regeneration required.
- See `docs/ck/CK-0.6.7.16.16_NATIVE_GAMEPLAY_CHECKPOINT.md`.

# 0.6.7.16.15 — Native Units, Projectiles & Combat Continuation (candidate)

- U01/U02/U03/U04/E02/E06 advance: 11 authored hero identities (including Keltill and Larax), four native poses and matched shadows; preserve authored aliases and representative fallback. 32 placed heroes on five original scenarios audited. Catapult turn left/right gallery uses 7x8 physical grid, 504 ms, shared source with reversed row order for right; runtime turn scheduling remains open. Unit casualty presentation retention raised to 15 seconds for 14234 ms source death clips, bounded at 4096 with dropped-event diagnostics; old fog-hidden known corpses are retained until expiry without rendering through fog. Ordinary arrow fallback uses available variants without replacing fire arrows. Independent supplemental hero cache caps 240 MiB body and 144 MiB shadow; map audit peak 228 MiB body and 35.5 MiB R8 shadow (142 MiB RGBA fallback), not a whole-match GPU benchmark. 7280 body and 7280 shadow crops and origins matched; 255 previous textures unchanged. Full pack verifier: 124 body atlases/15278 frames, 110 shadow atlases/16380 frames, 111 HUD textures. 285/285 Python tests in 30 suites, 40 new NUnit cases authored, not executed. No Unity/.NET/shader or runtime acceptance result. No admission changes or gameplay projectile trajectory changes; exact hero portraits, source turn scheduling, death/flight timing, blends and dense-battle performance remain open. No acceptance gate closed.

# 0.6.7.16.14 — Native Combat Effects & Environmental Feedback (candidate)

- U02/U03/U04/U05 and E03–E06 advance: source-backed Wrath of Jupiter Lightning3 at committed targets (including lethal hits); matched Catapult idle/build/fire body and shadow clips; destruction event captured once, with owner, position and heading, in a four-second bounded presentation history. Ctrl+F12 opt-in combat preview adds catapult destruction, impact fire/smoke and building-health feedback (75% smoke, 50% fire); default off, reduced-effects/fog guarded. Physical destruction grid 10x8 per layer contradicts declared 7x1; 550 ms preview is provisional. Normal/clouds draw modes known, exact blend equations unresolved. 272/272 effect and 414/414 catapult body/shadow source crops and origins matched; prior 384 files unchanged except manifest (247 textures unchanged). Full Fidelity pack independently verified: 79 body atlases/7998 frames, 65 shadow atlases/9100 frames, 111 HUD textures. 280/280 Python tests in 30 suites; 32 new NUnit cases authored, not executed. No Unity/.NET/shader or runtime acceptance result. U01/U06/E01/E02 unchanged; U02/U03/U04/U05/E03–E06 remain partial; no acceptance closure. Original launch/flight timing, native ambient triggers, turn grids and destruction cadence remain open.

# 0.6.7.16.13 — Native Vegetation, Water & Atmospheric Effects (candidate)

- T04/E advance: render one visible Mist cloud per active ritual using Fog1 once (1500 ms) then Fog2 looping (1500 ms); simulation-tick timing, reduced-effects suppression, local-art fallback and F8 mistSprites. Original cloud blend is not established; gameplay damage/toll and fog-of-war are unchanged. T03 source audit: 43 seasonal aliases resolve to 28 unique entities; each has six stored RLE rows but eleven declared ping-pong rows, 13 positive durations totaling 3460 ms versus 6200 ms declared. 168/168 composed raw rows and origins independently checked, 28 local-only diagnostic atlases; no vegetation runtime cadence inferred. T02: 32 Watersteps source crops (4 rows × 8 directions, 800 ms) and 30 Fog crops independently matched to existing Fidelity assets; comparison gallery now previews full Mist sequence and expires Watersteps after one shot. No script reference establishes the Watersteps engine trigger; no water navigation, shader cadence, terrain seam or fog-of-war changes. 276/276 Python tests in 30 suites; ten new NUnit cases authored, not run. C03 historical offline completion retained; all 36 runtime acceptance gates remain open.

# 0.6.7.16.12 — Native Environment & Animation Continuation (candidate)

- T03 advance: separate native wreck hull/sail, reflection and shadow animation layers for all three variants (five frames, 200 ms each, 1000 ms cycle). Schema 12 optional atlas, 45 crops per season; 135/135 crops and anchors checked, all 24 previous atlas/descriptor files byte-identical. Additional 16 MiB atlas loaded only on authored wreck maps; static fallback for old packs, frozen remembered/reduced motion, hidden unexplored. F8 records actual pack and visible wreck count. 15 wrecks across four of 22 source scenarios. T01/T02/T04 evidence: 43 seasonal tree/crop timing mismatches; source Mist/Fogs share clouds art; Watersteps duration confirmed but trigger unresolved. No speculative water, terrain or fog change. 270/270 Python tests in 29 suites; 15 additional NUnit cases authored, not run. C03 historical offline completion retained, no runtime acceptance gate closed.

# 0.6.7.16.11 — Native Terrain & Environment (candidate)

- T01–T04 advance: audit all 56 original masks (224/224 corner polarity checks; rectangular edges disagree), add an opt-in F12 continuous-edge normalized blend, off by default. Correct Roman-road shore classification; 22 maps / 1,724,950 interior patches audited, 26 additional shallow-land patches (33,376 total), no pathfinding or collision changes. Expand the local decoration motion atlas to 31 frames per season, including seven oak-stump rows at 200 ms (1400 ms cycle); accept old 24-row schema and freeze reduced/remembered motion. All 93 motion crops verified against source; 72 prior crops identical, 18 static/shadow/fish files byte-identical. 195 bodies, 125 shadows and zero unsupported selected variants per season. Capture actual weather, daylight, wind and preview flags separately from configured mode; source Fogs/Watersteps declarations audited, no unsupported native weather or fog equation inferred. 269/269 Python tests in 29 suites; 13 additional NUnit cases authored, not run. C03 historical offline completion retained, changed native-decor exports reverified. All 36 runtime acceptance gates remain open.

# 0.6.7.16.10 — Native Command Layout & Input (candidate)

- H01/H02/H05/H06 advance: implement original nine-slot empty-menu order and 51×51 reference geometry with 20px gaps for both factions. Diplomacy, frontend menu and overview use existing actions; six unsupported menu actions remain disabled, and the overview is a project adaptation of the Minimap button. Direct hero formation page preserves source line/block/horse-wings declaration order, with ranged wings retained as an explicit project adaptation. Cancel local targeting through the source cancel icon or Escape without clearing authoritative queued orders; guard pointer release against page/context changes. Stonehenge no longer advertises home recruitment. Preserve ordered source command attributes and 243 child rules for all 150 declarations. 445 HUD textures decoded and hashed, all 397 previous textures byte-identical; independent Fidelity verifier passed (75 body / 61 shadow atlases, 111 HUD textures). 264/264 Python tests in 28 suites; 14 new NUnit cases authored, not run. C03 historical offline completion retained, changed HUD/Fidelity exports reverified. All 36 runtime acceptance gates remain open.

# 0.6.7.16.9 — Native Context Panels & Authoritative HUD (candidate)

- H01–H06 advance: audit both nine-slot empty menus, all 150 command declarations and 286 class contexts (26 value-row declarations, 17 classes with 70 default-command blocks / 122 command entries). Preserve declared order and source attributes without inventing class-inheritance or dispatch semantics. Shared command availability for render and pointer dispatch; source inventory geometry, separate commander and roster health, four combat values from the authoritative equipped attack/defense band, owned recruitment queues, debt, loyalty and holder summaries; visible Teuton camp markers. Five new source stat textures (397/397 decoded and hashed; 392 previous images byte-identical), clean Fidelity export verified (75 body / 61 shadow atlases). Source MinimapEmptyColor is documented, not assigned an unproven runtime role. 263/263 Python tests across 28 suites; ten new NUnit cases authored, not run. C03 historical full offline verification retained; changed HUD/Fidelity exports reverified. All 36 runtime acceptance gates remain open.

# 0.6.7.16.8 — Camera Interaction & Contextual HUD (candidate)

- C01/C02/H01/H02/H04/H06 advance: revalidated historical Riverside source hash and three exact building anchors (all four height samples per anchor), six decoration offsets and fixed-model maximum residual 0.542 px Y / 0 px X. Multi-span original calibration rejects conflicting or mirrored annotations without overwriting existing profiles. Re-anchor wheel retargeting on the visible ground point and retain unclamped density through temporary resize limits in tactical/overview modes; new explicit wheel input replaces the resize reference. Minimap clips the actual convex ground-plane footprint and uses exact world aspect for drawing and click mapping. Contextual button press snapshots semantic context and selected IDs; release after context change is cancelled, unused roster slots and non-classic no-op page switch are hidden. Source minimap colors, exact contextual arrangement and original runtime feel remain open. 261/261 Python tests across 28 suites; 12 new NUnit cases authored, not run. C03 offline complete from the previous release, no exporter changes or regeneration required. All 36 runtime acceptance gates remain open.

# 0.6.7.16.7 — Local Art Pipeline Offline Completion (candidate)

- C03 offline pipeline complete: all 25 packs clean-exported from the original source, 2,108 files / 152,649,463 bytes independently inventoried, all 1,000 PNGs verified and decoded, source SHA-256 checked, independent maps/fidelity verifiers passed. Add aggregate verification reports, deep decoding, exclusive verify/update lock and source-change detection. C02: preserve calibrated tactical density on viewport resize (including saved strategic return pose), cancel stale pointer capture. Two synthetic PlayMode loader lifecycle fixtures and three camera NUnit cases authored, not executed. 256/256 Python tests across 28 suites. No exporter signatures changed, no art regeneration required for already-current packs. C03 implementation and offline verification complete; runtime loading/fallback gate, C01/C02 paired calibration and all 36 visual acceptance gates remain open.

# 0.6.7.16.6 — Native Layout & Collision Ownership (candidate)

- A02/A04/A05 and 0.6.6 advance: retain eight strict authored preview candidates, plus three existing team candidates and two new opt-in layout candidates (North and South, The cross shaped islands). Preserve source architecture and player nation separately; allow an object-scoped owner-independent Stonehenge only under the narrow empty Computer-container rule. Nine scenarios remain blocked. Add independent opt-in parsing of bounded score/time victory rules; existing scoring is provisional and no additional victory-dependent map is admitted. Separate generated wall/gate collision claims from debug obstacles; add exact-union checked permanent/dynamic decomposition API, not activated for imported static masks. No native static bit cleared. Use authored source item distances (GiveDistance 25, BoarToothUseRadius 400) and revalidate pending interactions. Native starter armies, AI, holder GUI and static mask attribution remain open. 249/249 Python tests in 28 suites; 19 new NUnit cases unexecuted. All 36 acceptance gates remain open.

# 0.6.7.16.5 — Runtime Actions & Native HUD Preview (candidate)

- Use source ritual and Viking taunt clips with corresponding shadows in visible active gameplay states; phase and exact transition timing remain provisional. Preserve authoritative simulation effects.
- Decode 11 source AAF bitmap fonts (2454 glyphs) locally, with bounds, hash and metric checks. Add opt-in ASCII selected-title rendering and separate arrow/sword cursor previews; Unicode labels and system cursors remain fallback. Exact APF and IDC bindings unresolved.
- Use recovered plague, beast-control and mass-healing command textures; retain text fallback for unresolved icons.
- Audit vegetation timeline contradictions, item-holder interaction and source ambient classes without guessing emission rules or removing static obstacles.
- 241/241 Python tests in 27 suites; two new NUnit tests and strengthened existing ritual fixture not executed here. 381/381 existing HUD PNGs byte-identical. No visual acceptance.

# 0.6.7.16.4 — Native Item Presentation & Visual Backlog (candidate)

- Add four source HUD slot textures and two standalone CUR previews with exact hotspots; preserve all 375 previous HUD textures.
- Group visible co-located items into a paginated selection panel and display closed source leather bags for loose items, not native chest contents. Retain the existing authoritative item commands.
- Export ten special unit clip/shadow pairs (1280 body and 1280 shadow frames), plus seven leather bag frames. Additional unit action states remain gallery-only.
- Integrate exact 200ms fountain/well animations via optional separate seasonal atlas (24 frames per season). Preserve all 18 previous seasonal atlas/descriptor files.
- Audit four Gaul spearman palette tables: only idle has 64 explicit markers. No inferred team-mask or font/cursor binding changes.
- 240/240 Python cases passed; 11 additional NUnit cases authored, not run. No new Unity or visual acceptance.

# 0.6.7.16.3 — Native Shore, Source Scale & Collision Claims (candidate)

- Preserve packed authored player colors in runtime slot order throughout simulation plan copies and presentation.
- Derive region-indexed natural shore rendezvous pairs on admitted native water maps, retaining validated port-only recruitment/cargo and live collision checks.
- Use authored source projection scale for catalog speed, range, unit sight, selected wildlife and siege distances; bound structure approaches by effective strike range.
- Audit overlap of static collision hypotheses across 22 maps without clearing pass bits; confirm existing ship construction price and duration. Eleven maps, initial armies, exact native AI and static destruction remain open.
- 239/239 Python tests; six NUnit cases unrun. No local art regeneration or new runtime acceptance.

# 0.6.7.16.2 — Native Teams, Logistics & Item Holders (candidate)

- Preserve eight strict authored map candidates; add three explicitly experimental team previews with validated symmetric group patterns and local-slot remapping. No native grants or AI-script semantics inferred.
- Preserve explicit unit owner and source level information with provisional progression mapping. Native cargo and tribute use validated domain access and stock accounting. Prevent destroyed dynamic gate closure; static collision attribution remains unresolved.
- Add source-backed Witch hut item interval and neutral chest inventories with provisional ground pickup semantics; export original holder body/shadow art for all three seasons.
- Owner confirmed previous main-menu hotfix works. 236 Python tests passed; 13 new NUnit cases unrun. No new Unity compilation, rendering or gameplay acceptance. All 36 Classic visual acceptance gates remain open.

# 0.6.7.16.1 Hotfix 2 — repository release version validation (candidate)

- Replace CLR assembly-version parsing with a bounded dotted numeric repository-version parser. Preserve extended release identifiers in Unity scene preparation, Windows builds and player manifests.
- Add 21 parser test cases for managed and Unity EditMode suites and one launcher manifest case. No runtime or compiler verification in this environment; the owner must reopen the main menu and rerun tests. No art regeneration required.

# 0.6.7.16.1 Hotfix 1 — Unity projection and smoke-test diagnostics (candidate)

- Bind pixel-projection tests to explicit 4:3 and 16:9 render targets; retain authored angle and zoom checks, including an explicit 64 px/world-unit assertion. Match the calibration test camera aspect to its target texture.
- Register exact expected generated-map diagnostics before the seven strict PlayMode fixture runs. Independently validate the deterministic fixture and compare its fingerprint and warning count with the scene; failed overall generation and unexpected logs still fail. No production logger or map generator changes.
- Owner reported managed and player launcher tests passed, Unity EditMode 867 passed/2 failed and PlayMode 20 passed/7 failed. Only the first failure in each mode was supplied. Remaining failures require the full diagnostic report. Unity rerun unavailable here; acceptance open.

# 0.6.7.16.1 — Classic Landmark & Interaction Backlog (candidate)

- Preserve all living authored Stonehenge landmarks and both source variants, with per-site selection, visibility, mage range and ritual targeting. The existing single global ritual restriction remains.
- Correct native cave radius and exit projection; search bounded walkable approaches for caves and ruins without clearing pass bits. Interrupted cave orders cancel when their selected entrance is blocked; native ruin occupants wait for safe release.
- Export original Stonehenge2 and interactive Ruins1 (Oracul) body/shadow pairs; sample original terrain for the fog-filtered HUD minimap. Palette and exit selection remain provisional.
- Source audit: 22 maps, 34 Stonehenge, 123 ruins and 110 reciprocal cave endpoints; eight existing eligible previews contain 20 Stonehenge, 36 ruins and 48 cave endpoints. No new map admission.
- Python regression 230/230 across 25 suites; 64 body and 51 shadow atlases verified. Six new NUnit cases authored, not executed. Unity and .NET not available; previous owner results remain historical. All acceptance gates remain open.

# 0.6.7.16 Hotfix 2 — acceptance diagnostics (candidate)

- Add `--tests-only` for managed, player launcher and Unity EditMode/PlayMode regression without repeating benchmarks or building a player.
- Extract NUnit XML counts, failed cases, suite failures, messages and stack traces into `unity-test-diagnostics.json`; missing, invalid or incomplete reports fail the Unity gate even if the child returns zero.
- Prevent test-only evidence from qualifying as a standard final run. Four new Python cases; all 230 tests across 25 suites passed. No new managed or Unity run completed here; the local toolchain is unavailable. Hotfix 1 runtime confirmation remains open.

# 0.6.7.16 Hotfix 1 — runtime regression fixes (candidate)

- Preserve authoritative unit state after direct-order cancellation, preventing cancelled invisibility contributors from becoming hidden again. Cover the same stale-state pattern in move, attack and transport.
- Repair the naval boarding test fixture to pass the explicit field-spawn argument. Preserve existing assertions and confirm the original ritual caster remains channeling.
- Record owner managed tests, simulation benchmarks and Windows build results; Unity detailed results and post-fix runtime verification remain open.

# 0.6.7.16 — Complete Visual Acceptance (candidate; OPEN)

- Correct authored zoom and sprite-scale sliders in Fidelity Lab; separate authored/generated profile save targets and export measured original identity, season, mode and optional world span.
- Record actual authored map catalog ID, source owner code and experimental flags in schema-4 F8 reports. Keep generated map fingerprints separate.
- Add benchmark JSON metadata with source version, hardware, editor/player identity, warmup and SHA-256 binding to CSV; review measured population, timings, atlas failures and dropped visuals without certifying a full workload.
- Add 45-case visual/lifecycle matrix and evidence reviewer; require separate decoded PNG pairs, matching map identity/season/mode, recordings for motion and supporting logs for lifecycle; preserve unresolved observations.
- Owner reported 25/25 local packs verified on 0.6.7.15; seven available packs reverified on this version. 226 Python tests passed across 25 suites, 13 new. Standard final runner blocked in this environment (dotnet not executable); no C#/Unity runtime, paired capture or actual rendering benchmark claims. All Classic visual acceptance gates remain open.

# 0.6.7.15 — Camera Calibration & Complete Local Art Pipeline (candidate)

- Support authored measured profiles, preserve startup pixel density within zoom limits, use authored terrain lab projection and capture actual camera pixel dimensions.
- Recompute the recorded Riverside anchor residuals without claiming new screenshot or runtime evidence.
- Add 25-pack local art manager with full inventory receipts, source and exporter dependency hashes, read-only status, verification, targeted updates, staging, backup and rollback. Existing unmanaged local packs remain untouched until explicit update.
- Seven real packs / 1,057 files regenerated and verified; repeat update skipped all seven. 213 Python tests across 24 suites passed. Seven new NUnit cases authored, not run; Unity/.NET unavailable. All C01–C03 remain partial. Next: 0.6.7.16.

# 0.6.7.14 — Terrain, Water, Vegetation & Environment (candidate)

- Extend terrain lab to 96 source mask, layer and shoreline patches; audit all 22 maps, all 56 masks and three seasonal layer catalogues.
- Add an optional authored shallow-water wave band (F10), independent raw light diagnostic (F11), and capture counters; no native blend/cadence or light equation is claimed.
- Export a separate 80-frame fish atlas and render source-direction animation with current visibility, reduced-motion freeze and bounded chunk batches. Existing static artwork is byte-identical; native fish movement and tree timing remain open.
- 198 Python tests passed; two new NUnit cases authored and unexecuted. All T01–T04 remain partial. Next: 0.6.7.15.

# 0.6.7.13 — Native Contextual HUD & Input (candidate)

- Extend local HUD to 375 original textures; preserve all 266 previous hashes, add source selection health/name geometry, structure and Teuton portraits, town actions and all six Stonehenge ritual icon states.
- Add fog-filtered minimap camera click/drag capture, clipped camera footprint and delayed command tooltips; preserve command dispatch, fallback labels and selection identity.
- Audit original INI, command, cursor and font metadata; 194 Python tests passed, 13 new NUnit cases authored and unexecuted. All H01–H06 remain partial; native context ordering, minimap projection, font/cursor and Unity acceptance open.

# 0.6.7.12 — Native Combat & World Effects (candidate)

- Decode 22 native feedback/ambient clips with strict RGB555 type-5 and compact boundary handling; retain four declared-versus-frame duration mismatches, add matched Gule shadow.
- Route bounded presentation feedback from existing heal, learn, siege impact and selected item actions. Honor inherited ranged building fire-arrow art, use deterministic cosmetic Arrow1/2/3 variants and distinct 10/11-tick traces. No authoritative damage or flight changes.
- Extend comparison gallery, F8 capture and benchmark effect counters; independent effect atlas budget. Native compositing, trajectories, ambient triggers and full ritual parity remain open.
- 190 Python tests in 21 suites passed; 272 effect crops and six siege shadow crops independently compared. Full local fidelity pack verification passed. Eight NUnit cases authored, not run; Unity/.NET unavailable. Next implementation: 0.6.7.13.

# 0.6.7.11 — Unit Animations, Palettes & Shadows (candidate)

- Preserve authored civilian identities and the source Teuton rider entity alias.
- Restore four original mage action body/shadow clips and read-only action timing, with bounded real field casualty history.
- Decode compact empty shadow frames, restoring three base death shadows and Crow/death; verify matching ship reflection timelines and restrict alpha-254 indexed remapping.
- Audit 72 base directional clip pairs; 1,348 new crop comparisons and 186 Python tests passed. Unity/NUnit runtime acceptance remains open.

# 0.6.7.10.11 — Native Map Closeout & Naval Object Foundations (candidate)

- Replace two-map frontend whitelist with the strict common preview review, allow local source-slot selection without altering source ownership or starts.
- Add optional authored water navigation, identity-checked port pairs, supported owned ship initialization, complete neutral ordinary bag import and initial source-facing presentation.
- Add optional static fish visual; no fish behavior or new fishing resource. Audit 22 original maps, 8 shipyard classes and 17 random settlement templates. Keep original static masks immutable and generated worlds unchanged.
- 183 Python tests across 21 suites passed (one environment-dependent case passed on rerun); 4 NUnit cases authored, not executed. Unity and .NET not available here. Carry outstanding map acceptance into later validation; next independent implementation batch 0.6.7.11.

# 0.6.7.10.10 — Native Scenario Rules, Object Integration & Map Expansion (candidate)

- Implement an authored-only direct barracks holder fallback when no candidate exit is free, preserving paid recruitment, unit identity and ordinary release checks.
- Review all 22 original strategic map declarations; 8 satisfy the limited metadata policy, with explicit blockers for the rest. Add a separate four-player Mountain Battlegrounds preview alongside Riverside.
- Log unbound authored classes by role at world initialization, distinguish source metadata readiness from actual gameplay, and retain immutable static pass masks.
- 179 Python tests in 20 suites passed, including 5 new admission cases; 9 NUnit cases authored, not executed. Unity and native runtime remain unverified.

# 0.6.7.10.9 — Native Settlement Entrances, Object Lifecycle & Map Admission (candidate)

- Audit 16 seasonal building classes and 1,149 source buildings; export a local source-bound type-2 access candidate pack.
- Add opt-in Riverside building access preview, actual service-building recruitment and candidate-based garrison movement; preserve gate-only and baseline modes.
- Preflight authored holder release before capture, avoid blocked-center placement, and explicitly preserve static wall pass bits.
- 174 Python tests passed in 19 suites; three new NUnit cases authored but not executed. Native point selection, full destruction ownership, additional map admission and runtime remain open.

# 0.6.7.10.8 — Native Gate States & Authored World Navigation (candidate)

- Hotfix 1: correct over-escaped XML literals in the experimental gate NUnit fixture and replace the obsolete editor object lookup. No simulation or version changes; Unity compilation still requires verification.

- Derive bounded source-backed experimental gate panel candidates for all 423 gates on 22 strategic maps; check 4,538 originally free land samples.
- Add an explicit opt-in Riverside gate preview with strict source identity, occupancy-safe closures, dynamic footprint ownership, gate policies and route invalidation; never remove original static map bits.
- Audit contextual native entrance and exit script calls; exact selection and static destruction semantics remain open.
- 170 Python tests passed across 18 suites; three new NUnit cases authored, not executed. Unity and original runtime acceptance remain open.

# 0.6.7.10.7 — Native Fortifications, Navigation & Scenario Integration (candidate)

- Measure Y-inverted nearest-cell source fortification placement on all 22 strategic maps and provide optional local mask comparison in Custom Map.
- Add independent reference-counted multi-cell navigation footprints with one cache invalidation per effective change; do not activate unverified native gate collision ownership.
- Validate Riverside scenario/player declarations, use original slot camera start and expose gate command unavailability.
- Audit original gate scripts and elimination constants; 164 Python tests pass across 17 suites; four NUnit tests authored, execution pending.

# 0.6.7.10.6 — Native Terrain, Decoration & Architecture Completion (candidate)

- Decode observed kind-0 direct-color RGB555 RLE2 frames, including 16/32-bit row offsets; recover all 33 missing seasonal decoration variants.
- Preserve all original authored terrain layer IDs and validate duplicate texture metadata. Add opt-in F9 source-light preview with capture state; Random Map mapping unchanged.
- Audit original static pass masks for 32 directional walls/gates and four towers, all 22 strategic maps and scenario declarations. No speculative dynamic collision changes.
- 159 Python tests passed; five new NUnit cases authored, not executed. Unity, native lighting/transition blend, dynamic gates and scenario acceptance remain open.

# 0.6.7.10.5 — Native Projection, Settlement Art & Decoration Grid (candidate)

- Calibrate authored camera, sprite scale and terrain height against three original building anchors; keep generated camera independent.
- Add source-backed seasonal decoration packs and static object placements, native tower/village art and separate terrain texel density.
- Hide permanent structure labels by default; retain contextual selection/hover and F7 diagnostics.
- Verify 825 exported crops and pass 153 Python tests in 16 suites; add 13 unexecuted NUnit cases. Runtime visual acceptance, missing image variants, gates, scenario rules and native lighting remain open.

# 0.6.7.10.4 — Authored Match & Riverside Development Preview (candidate)

- Add explicit source ownership and source-to-runtime bindings, authored settlement inventory and structure initialization without procedural starting objects.
- Use fine 250 mm source pass masks, provisional source-height chunk rendering and matching input/overlay geometry; retain legacy random construction.
- Add experimental Riverside menu admission, original directional wall/service variant selection and three unexecuted NUnit regression cases. All 150 Python tests in 15 suites passed.
- Dynamic gate footprints, native scenario rules, remaining object classes and Unity acceptance are open. See the map checkpoint.

# 0.6.7.10.3 — Native World Assembly, Terrain Chunks & Topology (candidate)

- Preserve original object attributes, direction/health, settlement economy and cave destination references; validate all original scenario/player payloads.
- Assemble projected native world records, source class roles, unique settlement anchors and exact wall/gate joints; keep unresolved joints and owner codes unchanged.
- Add native-resolution terrain chunk data with explicit height conversion, fine source land queries and a conservative diagnostic NavigationGrid adapter.
- Add authored topology and fine/coarse land previews; keep Custom Map gameplay Start disabled and Random Map unchanged.
- Independently verify all 22 original BFHPs, 550 payloads, 173 recognized source classes and 32 wall/gate point definitions. 150 Python tests passed; five NUnit tests authored, not run.

# 0.6.7.10.2 — Native DIRG Decoding & Source World Preview (candidate)

- Decode all six native grids in engine-independent C# and mirror the packed sample reader in Python.
- Load checksum-verified source snapshots with native object identity, coordinates, owner codes, settlement membership and preserved object XML.
- Show terrain-ID colors and starts plus six diagnostic preview modes in the Custom Map browser; preserve existing local schema-1 packs.
- Add a reproducible grid inspection report; verify 22 BFHPs against 550 catalog files, 132 grids and 46,891,008 samples. 147 Python tests passed; five NUnit cases authored, not run.
- Keep gameplay loading blocked: original world projection, native semantics, authoritative Match assembly and navigation still require integration. Random Map unchanged.

# 0.6.7.10.1 — Native Custom Map Catalog & HPFS Import (candidate)

- Separate Custom Map browsing from Random Map generation in the frontend.
- Decode observed HPFS direct and single-indirect sector tables, reconstruct complete map XML, player definitions and six original DIRG layers; reject malformed references and unsupported maps.
- Prepare and verify a local map catalog with native metadata and schematic position previews. No original files are distributed. Custom Map start remains disabled until authoritative world loading is implemented.
- Default settlement inspection now uses exact HPFS reconstruction; retain the historical fragment scanner as explicit `--raw-scan`.
- Verify all 22 original skirmish maps (550 preserved data files, 13,667 script-object records, 1,164 settlement elements, 111 fortified layouts). 143 Python cases passed; one PlayMode test authored, not run.
- Reorder the architecture work to authored-map-first (A01–A06). Grid semantics, projection, scripted rules, world assembly, collision and rendering acceptance remain open.

# 0.6.7.10 — Classic Settlement Sources, Gate States & Service Layers (candidate)

- Recover readable native HPFS settlement records, class IDs, relative anchors and wall/gate connection candidates from local original skirmish maps; report malformed or fragmented blocks.
- Correct the classification of native long-wall classes: `GGate0–7` and `RWallL00–07` derive from `Gate`. Render their static open state without the original blocking panel, retaining supporting layers and prior fallback.
- Export and render twelve seasonal service variants with independent source layers and silhouettes; correct the old Roman tavern mapping and avoid duplicate service rendering.
- Record service and gate submissions in F8 and service atlas memory in the benchmark. 133 Python tests passed; 16 NUnit cases authored, not run.
- Native map-to-world calibration, connected simulation perimeters, gate motion, exact depth sorting and final runtime acceptance remain open.

# 0.6.7.9 — Classic Projectile Coverage & Structure HUD (candidate)

- Record visible ordinary arrow traces for tower shots, independent Teuton camp archers and ranged attacks on structures; use source-declared FireArrow art for battleships.
- Load ordinary and fire arrow clips independently and retain the existing bounded presentation ring and combat damage clock.
- Add an explicit port repair action, correct tower repair label, show command availability and suppress unrelated recruitment for military structure selections.
- All 128 Python tests passed across 14 suites; add 14 C# regression cases, not executed. Exact launch/impact synchronization, native geometry, gate animation and paired runtime acceptance remain open.

# 0.6.7.8 — Classic Layered Fortifications & Timed Gate Commands (candidate)

- Export independent source wall layers and render them with provisional projected sort depth; keep the composite and shadow fallback.
- Implement ten-second temporary gate overrides and source O/C/R hotkeys; separate repair and suppress unintended recruitment in gate context.
- Verify 144 original source layer crops and legacy atlas compatibility; 128 Python tests passed, eleven C# cases authored but not executed.
- Native fortress geometry, actual gate animation, arrow synchronization and paired visual acceptance remain open.

# 0.6.7.7 — Classic Runtime Visuals & Audit (candidate)

- Record visible committed bow attacks in optional bounded presentation history; submit original Arrow1 sprites and shadows with a provisional ten-tick trace, leaving combat timing and damage unchanged.
- Use matching seasonal directional short-wall atlases for the existing independent wall sample; preserve old-pack fallback and navigation.
- Report arrow and directional wall submissions, overflow and nominal wall atlas bytes in visual captures and rendering benchmarks. Synchronize version markers and retain the visual acceptance gate.
- 127 Python tests passed; nine C# cases authored, not run. Runtime fidelity remains open.

# 0.6.7.6 — Classic Fortification References & Gate Controls (candidate)

- Export all original short/long directional wall bodies and matched silhouettes for both seasons into isolated reference packs, retaining source layer and connection metadata.
- Extend the architecture comparison gallery with four directional wall pages; keep gameplay atlas contracts unchanged.
- Replace cyclic gate HUD action with explicit automatic, keep-open and keep-closed policies. No simulation or balance changes.
- 127 Python tests passed; four Unity EditMode cases authored, not executed. Runtime wall geometry, gate animation, arrows and paired visual acceptance remain open.

# 0.6.7.5 — Classic Shoreline Transitions & Airborne Shadows (candidate)

- Activate original shore rock and wave textures and build a separate global water transition lattice. Blend shallow/deep water and shore materials with original masks; wave timing and blend remain provisional.
- Expand the terrain comparison gallery to include both newly used layers.
- Ground airborne bird and siege-stone shadows; unify native/fallback siege presentation without changing simulation.
- Preserve local pack compatibility and reduced motion. 125 Python tests passed; new Unity cases authored but not executed.

# 0.6.7.4 — Classic Mule, Camp Shadows & Projectile Preview (candidate)

- Export original Trader idle, walk and death bodies and matched shadows, and bind the Wagon class to the new visual slot; preserve packaged fallback and original unit slots.
- Record recent successful cargo retirements to prevent false death animations after delivery; do not change resource transfer or combat rules.
- Append the source Teuton camp shadow to each seasonal architecture atlas; keep the twelve legacy slots valid and omit unsupported cave shadows.
- Load four native 32-direction arrow atlases and shadows in the common loader and comparison gallery. Flight, launch and impact timing in live gameplay remain open.
- Add independent cache budgets and regression coverage. No Adventure or HD work.

# 0.6.7.3 — Classic Projectile Source Art & Neutral Death Presentation (candidate)

- Export four native 32-direction arrow variants and matching shadows in the local fidelity pack, with source hashes and timing metadata. Verify projectile grid sizes independently; runtime flight remains open.
- Record explicit Teuton casualty snapshots at death, retain for the original 8800ms timeline, and render death clips and shadows only on visible terrain. Preserve damage and active roster semantics.
- Add Pillow requirements and actionable missing-dependency diagnostics to image tools; list unmatched shadows by ID, pose and reason. Older fidelity packs remain supported.
- Add four Python regression tests and one Unity EditMode fixture. No HD or Adventure implementation; runtime acceptance remains open.

# 0.6.7.2 — Classic Teuton Sprites & Wildlife Combat Presentation (candidate)

- Export original idle, walk, attack and death bodies and matched shadows for TeutonArcher and TeutonMetal, using the existing local fidelity format. Add dedicated bounded atlas budgets; no original asset bytes are distributed.
- Render visible independent Teuton field troops with stable camp/local identity, actual movement direction and strike timing; retain the old label when art is missing or pending. Death clips are available in the gallery, not yet as independent camp casualty snapshots.
- Render original wolf attack frames after observed neutral strikes; suppress neutral wildlife placeholder labels only when a body is submitted. The presentation still follows the simplified instantaneous neutral combat model.
- Extend the unit gallery and regression cases; correct inconsistent VERSION and bundle version metadata. No changes to damage, recruitment, movement rules or balance. No HD or Adventure implementation.

# 0.6.7.1 — Classic Terrain, Water & Map Objects (candidate)

- Export all ten native shallow/deep water frames, validate and bind shared frame textures from the existing presentation clock. Preserve static schema-1 local packs and reduced-motion behavior; cadence and ordering remain provisional.
- Extend optional architecture packs with original Teuton camps and both cave orientations; render visible resident objects and expose the additional samples in the gallery. Preserve the existing shadow and legacy descriptor contracts.
- Record loaded animated-water and map-object support in F8 capture. Verify source exports for all terrain, foliage and architecture seasons, and add regression cases.
- No gameplay, HD, or campaign changes. Native coastal blending, object sorting, shadows, and paired runtime acceptance remain open.

# 0.6.7 — Complete Classic Visuals (candidate)

- Match the original upper/command-bar and nation-specific portrait reference geometry in the optional local Classic HUD; preserve responsive layout, fallback skin and shared input geometry. Fit the minimap without distorting its aspect ratio.
- Add capture schema 3 with explicit ground-axis span and HUD rectangle measurements, plus backward-compatible normalized comparison and regression tests.
- Preserve the existing provisional camera orientation; exact original runtime geometry, complete art and visual acceptance remain open. No gameplay or HD changes.

# 0.6.6.7 — Complete Gameplay Audit (candidate)

- Re-extract the original data.pak and regenerate the pinned 150-command ledger. Resolve transport and transport_request as Adventure-only party travel through an open inn, retaining both in the inventory.
- Record the owner's Adventure deferral in the acceptance scope. Keep 148 core command cases mandatory, including cave travel and strategic cargo; 146 have partial implementations, two rituals remain missing.
- Report command coverage, observed matches and pending differences separately, per area and globally. Prevent imported evidence from changing the recorded Adventure scope; observed differences remain pending.
- Record remaining source/runtime evidence gaps and keep the Classic and Remastered HD gates open/blocked respectively. No new gameplay effects are invented; this batch changes audit tools, source inventory and documentation, not simulation logic.

# 0.6.6.6 — Classic map objects, wildlife & AI profiles (candidate)

- Generate optional Teuton camps with original size-dependent count bounds and bounded deterministic placement; expose four original map restriction toggles.
- Seed complete source-sized groups of terrestrial animals and birds; add local wolf pack splitting, tower/tent avoidance and preliminary crow following.
- Add source-backed Easy/Normal/Hard profiles per opponent, combined planner dispatch cadence, ground recruitment cap, mage ratio, distinct goal limit and Hard healing item use; do not claim native planner parity.
- Record 13 source entries and add eight shared NUnit cases. Native rituals, full AI, visuals and acceptance remain open.

# 0.6.6.5 — Classic Teuton camps, wildlife & AI (candidate)

- Wire explicitly authored Teuton tents into Match without extending faction-indexed player arrays; validate positions, initialize shelter rosters, deploy bounded field troops, respawn, retire, return, feed and provisionally transfer ownership after the roster is exhausted.
- Add provisional two-way neutral field combat and wolf pursuit of nearby deer and vulnerable land units using reference class damage and cooldowns. Ordinary player combat has priority; exact native target ranking, animation, rewards and combat simultaneity remain open.
- Preserve existing independent AI hero rosters, and assign secondary hero groups distinct known capture objectives where available.
- Show visible camp and field troop labels. No automatic random placement, native tent art, direct player control of captured camp units or guessed global ritual effects are enabled.
- Record source hashes, add four NUnit cases and retain all manual Classic acceptance gates.

# 0.6.6.4 — Classic siege, naval & wildlife (candidate)

- Retain legal automatic catapult targets and use the original one-second idle search interval; preserve explicit stop and projectile behavior.
- Support non-hostile boarding requests with reserved seats, common dock, cancellation and relation revalidation; ordinary ship control remains owner-only.
- Apply inherited Wagon unload lifecycle to ShipS; allow provisional non-hostile port deliveries while retaining overflow and restricting withdrawals to the owner.
- Extend neutral deer grazing, recovery, movement and threat-centroid avoidance; add wolf follower recovery and avoidance of armed land threats.
- Add isolated source-backed Teuton camp roster/respawn/capture component; live neutral combat, placement and global ritual integration remain open.
- Extend AI fleet targeting, compatible cargo boat creation, pending crew reservation and closed-gate siege priorities; restore direct relation changes in the normal diplomacy HUD rather than requiring unverified mutual offers.
- Preserve all open acceptance gates; record 36 original source entry hashes, three new NUnit cases and passing offline tooling tests.

# 0.6.6.3 — Classic cargo, diplomacy & victory (candidate)

- Support per-order 250/1000 cargo loads and return-to-origin after loading; keep remaining cargo at full destinations, retire a wagon after a successful complete unload.
- Permit land deliveries to active non-hostile players without permitting foreign withdrawals; allow outpost tribute under ceasefire and revalidate delivery at arrival.
- Add independent queued diplomatic offers, bilateral agreement resolution, unilateral downgrades and immediate ceasefire cleanup. Show both offers in the HUD; AI acceptance is still open.
- Expose the native 80% score warning threshold and rival elimination countdown using existing provisional rating and elimination state.
- Preserve source hashes, document unverified semantics, add shared regression cases and retain all manual Classic acceptance gates.

# 0.6.6.2 — Classic guard, escort & services (candidate)

- Use the original 120-reference-unit melee stand-ground acquisition radius, return to the anchor on target loss, preserve ranged stationary attacks and validate target visibility and bounds at strike time.
- Add stationary mage healing for actual tactical stand-ground plans, with stable local target selection, action timing, cancellation and no pursuit or auto-reveal.
- Support inherited civilian hero attachment and central formation placement; distinguish the original Ranged TeutonArcher class from its cavalry visual archetype.
- Separate immediate tavern transactions from timed service jobs, revalidate stock at execution and display the timer only on its corresponding action.
- Record source hashes and observed formation/command attributes; retain unmeasured native behavior and all open Classic acceptance gates.

# 0.6.6.1 — Classic commands and scenario caves (candidate)

- Replace positional approach with visible-target refresh, finite stopping radius, hidden-target cancellation and queued-order continuation.
- Add native-research-gated late ritual contributors for an existing same-owner ritual, including invisibility on arrival and reveal on cancellation. Allow explicit per-player scenario grants; no automatic skirmish unlock is invented.
- Add immutable authored linked cave endpoints, both original orientations, tick-queued group travel with hero roster preservation, deterministic provisional exit placement and visible contextual UI markers. Preserve chunk counts and clear stale navigation hints.
- Add shared NUnit regression cases and an offline ledger regression. Refresh command audit to 146 partial, 2 missing, 1 unresolved, 1 scenario. Original cave/ritual behavior, runtime and all remaining Classic gates remain open.

# 0.6.6 — Complete Classic Gameplay (candidate)

- Add typed hostile unit attack with deterministic visible same-class retargeting and visible-unit positional approach, and hero-only combat reposition with a seven-second hold, using existing tactical command queues. Bind Ctrl-right-click on units in tactical view; exact behavior and approach shortcut remain open.
- Request full infrastructure in managed 4/8-faction benchmarks and corresponding warmup; require enabled infrastructure in acceptance reports.
- Add six NUnit cases and one Python regression method; refresh original command ledger (144 partial, 2 missing, 3 unresolved, 1 scenario).
- Record user-reported 0.6.5.1 test success and extend Classic-only roadmap. Block Remastered HD until full original parity. No original assets or cache are shipped; no C# or Unity execution claimed for this candidate.

# 0.6.5.1 — Classic Acceptance continuation (candidate)

- Guard invalid/eliminated recruitment requests and add three shared regression cases.
- Explicitly enable full infrastructure for the two-faction managed and classic rendering fixtures; preserve multi-faction limitation.
- Repeat natural 20k gameplay and compare observable snapshot hashes outside timed ticks.
- Record available Unity device CPU/GPU frame timings and missing-sample counts.
- Record visual comparison evidence and validate imported manual review records.
- Use unique final build output, run-linked manifest/log and validated clean source extraction.
- Implement three partial manual-backed global rituals (Wind of Wisdom, Golden Rain, Death Wish), expose all six HUD entries, revise command coverage and author eight shared regression cases. Two rituals remain unavailable. Runtime and manual acceptance remain open.

# 0.6.5 — Final Classic Acceptance candidate

- Re-run the original command audit against the supplied Celtic Kings data.pak; unchanged ledger.
- Execute Unity EditMode and PlayMode independently, with fresh XML and per-run logs.
- Add standard final runner mode, player-launcher tests, Windows build and run provenance.
- Report actual benchmark infrastructure/fog settings.
- Add source archive and player manifest checks, 150 command comparison cases and manual gate template.
- Preserve missing/unresolved command classifications and explicit scope decisions. Acceptance remains open.

# 0.6.4.3 — Performance finalization candidate

- Extend world stress fixtures to multiple factions and add battle convergence, repeated movement and recruitment request workloads.
- Report bounded tick spikes, GC deltas, net population changes and periodic memory samples.
- Extend Unity render benchmark with observed FPS and memory counters.
- Add multi-faction regression cases; C# and Unity execution pending.

# 0.6.4.2 — Performance diagnostics

- Separate natural gameplay and boundary-replenished stress workloads; include replenishment and population accounting in measured tick time.
- Add isolated warmup, optional phase timings, budget spike counts and actionable runner output.
- Add short runs, optional extreme workloads and selectable soak duration; fix nullable launcher warning.
- Managed/Unity compilation and new runtime measurements pending.

# 0.6.4.1 — Performance diagnostics continuation

- Prune redundant faction-presence and friendly food-carrier cell scans.
- Record benchmark wall and simulated time; add local acceptance runner.
- Runtime verification and 0.6.5 acceptance remain open.

# 0.6.4 — Performance & Stability (source candidate)

- Skip spatial cells without hostile factions during target selection, retaining exact distance, visibility and stable-ID tie rules.
- Add a generated-world Classic managed benchmark reporting actual on-field population, timing percentiles, allocations and GC; nonzero exit on unmet population or tick budget.
- Add a spatial mask regression case and explicit final acceptance gates.
- Existing Python regression suite: 90/90 passed. C# compilation, runtime measurements, soak, rendering and original comparison remain unverified; 0.6.5 is not accepted.

# 0.6.3 — Visual & Interface Fidelity

- Add local original civilian variants, Stonehenge, feedback and siege stone art, ship reflections and matched additional shadows.
- Correct fortress/outpost center mapping without changing existing pack IDs.
- Integrate original tactical icons, 23 item icons, extra portraits and selected service/structure command states.
- Add independently bounded atlas budgets and offline validation for the local fidelity pack. Existing packs remain compatible.
- Actual export: 21 body atlases, 28 shadow atlases, 111 HUD textures; 90 Python tests passed. Unity, exact city layouts, unsupported effects and paired visual acceptance remain open.

# 0.6.2 — Economy & Strategic Fidelity

- Add Gallic and Roman outpost economy, capture, garrisons, tribute and AI integration.
- Add Roman Scout Area with paid temporary visibility and settlement center repair.
- Add a partial Bloodlust ritual and source-backed metadata for remaining global rituals.
- Update command ledger to 138 partial, five missing, six unresolved and one scenario. Runtime acceptance open.

# 0.6.1 — Combat & Unit Fidelity

- Use original per-class attack duration and action timing for land combat and training; preserve provisional damage formula and unsupported ship fallback.
- Implement mage Learn, personal experience transfer-free gain, class-specific Teach timing and timed targeted healing.
- Call five peasants from towns/villages, reserve local population, allow resettlement and exclude civilians from military capture presence without blocking friendly gates.
- Cancel stale attack windups and learning on replacement orders; reveal attackers/healers.
- Update command ledger (132 partial, 11 missing, six unresolved, one scenario), timing verifier and acceptance backlog. Runtime verification remains open.

# 0.6.0 — Gameplay Fidelity Audit

- Start CK-13.14 with a pinned inventory of all 150 original commands and a staged discrepancy/acceptance backlog.
- Align direct move and hero march stance, clear obsolete order state, and prevent cancelled or partial tribute deliveries from blocking new dispatches.
- Reveal concealed captors, stop capture approaches on ceasefire, reject eliminated diplomacy participants and invalid visibility queries.
- Correct score/time countdown and eliminated rating display; label native score formula as provisional.
- Add Battle tactics research and double combat kill XP after the global unlock.
- All 90 offline Python tests and two original reference verifiers passed; nine new NUnit cases authored, not executed. Unity/.NET and 20k acceptance open.

# 0.5.10 — Classic Logistics & Fidelity Preparation

- Separate coastal shipyards into independent capturable settlement identities with local stocks and no population growth.
- Add bounded persistent physical tribute routes with source/destination validation, same-water-region boats, land mules and removal after complete automatic unloading.
- Apply native per-type stock caps to production and unloading; direct diplomacy grants separate vision, food support and tactical control.
- Adapt AI port funding, cargo routing, HUD, fog, recruitment and elimination checks.
- Author six NUnit cases; runtime, native parity and measured 20k performance remain open.

# 0.5.9 — Classic Gameplay & Asset Integration

- Add optional local supplemental sprites, neutral wildlife behavior, and loaded cargo creation commands.

# 0.5.8 — Classic Gameplay Final Expansion

- Add optional team-scoped tactical Shared Control with command-time checks and revocation when alliance ends.
- Add Beast Control research, neutral wildlife records, four animal classes and direct aerial movement.
- Add catapult ground/unit targeting, stop, delayed scattered splash impacts and provisional projectile markers.
- Extend AI with bounded siege construction and cargo routing between reachable owned ports.
- Author five regression cases; Unity/.NET compilation, runtime tests, original parity and performance verification remain open.

# 0.5.7 — Classic Gameplay Completion

- Add three score/time victory modes with provisional ratings and reference sudden-death settings.
- Add optional direct allied visibility, three health-funded religious rituals, and the Ghoul class.
- Add scenario cargo boats and port-to-port cargo orders; reinforce catapult crews.
- Extend AI with basic warship production, naval combat, healing, researched rituals and catapult reinforcement.
- Author eight regression cases. No Unity/.NET compilation, runtime tests or parity/performance sign-off. Beast Control, Shared Control, exact native scores, formation bonuses and other completion gates remain open.

# 0.5.6 — Classic Structures, Siege & Naval Gameplay

- Add independent service buildings with health, explicit attacks, repair and paused service jobs; sample walls, automatic/manual gates and defensive towers.
- Add crew-built stationary catapults, construction/decay, target selection and disbanding.
- Add coastal shipyard proxies, timed warship construction, water-only movement, boarding, unloading and sinking cleanup.
- Integrate structure fog, contextual controls and reuse existing fortification sprites; ship hull and structure labels remain provisional.
- Author three regression cases; no C# execution, Unity compilation, parity or performance verification. Full fortification layouts, cargo boats, remaining rituals and native score/time modes are still open.

# 0.5.5.1 — Compilation hotfix

- Fix CS0136 in the Explore order fallback by using a distinct local variable name.
- Scope UAL0010/UAL0013 exemptions to fixed item and research catalogs; retain engine-free .NET compatibility and static lookup performance.
- No gameplay changes. Unity compilation and analyzer output require local confirmation.

# 0.5.5 — Classic Infrastructure implementation batch

- Add 36 original scoped research commands and five independent service categories; timed recruitment, equipment and training prerequisites.
- Add local tavern loans and food tax, Mass Heal and Wrath of Jupiter, team setup and optional allied food support.
- Integrate town services and ritual buttons into the HUD and extend AI to release recruits and pursue upgrades.
- Author five regression cases; runtime, parity and performance verification remain open. Independent buildings, fortifications, naval gameplay, additional rituals and score modes remain incomplete.

# 0.5.4 — Complete Classic Gameplay implementation batch

- Generalize offline classic matches to 2–8 participants with independent nations, fog, economy, territory, rendering palette and bilateral diplomacy.
- Add elimination grace period, town-hall garrisons and ejection, ruin visits and rewards, targeted druid/priest healing and three local economic commands.
- Extend the existing strategic AI to each opponent. Keep legacy two-player benchmark behavior.
- Author focused regression cases and verify package reconstruction; runtime, parity, balance and performance tests deferred. Individual buildings, rituals, score modes and network multiplayer remain open.

# 0.5.3 — Combined classic gameplay expansion

- Add four-slot hero inventory, 23 original item records and core behavior of ten active item scripts, with stable IDs, pickup/transfer approaches, passive stats and use budgets.
- Replace classic proximity capture with explicit conquest orders and interval-based settlement loyalty; preserve local economy and legacy capture.
- Add two-player diplomacy integrated with combat, pursuit, target validation, items and AI. F5 diplomacy, Ctrl+F5 restart.
- Add bounded Explore and expand classic AI recruitment, hero squads, visible defense, known-site capture and local food transport.
- Verify original source item metadata and package integrity; defer full runtime tests and parity acceptance. Eight-player support and complete original infrastructure remain open.

# 0.5.2 — Advanced formations and orders

- Add simulation-owned Move, Attack Move, Patrol, Stand Ground and targeted attack plans with Shift queueing.
- Distinguish ordinary movement from sight-based pursuit and stationary combat; resume the destination after contact.
- Assemble attached troops and reform complete hero squads after explicit target loss.
- Approach friendly training partners automatically; preserve independent movement and terrain blockers.
- Add contextual order controls and regression cases. Original formation bonus interpretation, Explore and broader parity remain open. Unity and .NET runtime verification pending.

# 0.5.1.3 — Formation march and precise ground orders

- Coordinate hero squads and ordinary selections of up to 128 units using local assembly and shared displacement while space permits. Preserve ordinary movement through bottlenecks, combat interruption, newer individual orders and permanent hero membership.
- Prefer bounded exact direct segments on unweighted classic land; preserve safe grid fallback, dynamic obstacle invalidation and reference speed. Single selections preserve exact click coordinates; small group lattices anchor at the requested point where clearance permits.
- Tighten tactical right-click hit radii and show a short retained green/red ground pulse. No original art changes or re-export.
- Author six NUnit regression cases; all 88 existing Python tool tests passed. Unity compilation, C# execution, in-game acceptance and large-army performance remain open.

# 0.5.1.2 — Uniform land movement and road-neutral routing

- Remove generated main/local road speed boosts and highland speed penalties; all walkable land uses the unit's normal movement speed and unweighted routing.
- Preserve road geography, transportation links, terrain restrictions and the prior nonblocking unit movement. Explicit custom weighted navigation remains available for isolated tests only; the old benchmark-roads command is a uniform formation benchmark alias.
- Update map validation, add five NUnit regression cases and extend the seven map-family cases. Unity/.NET and in-game routing verification remain open.

# 0.5.1.1 — Hero selection, contextual attach and nonblocking movement

- Select soldiers, then right-click a friendly hero to attach or transfer eligible members; retain authoritative capacity and ownership validation.
- Selecting a hero expands the actual selection to its current living roster. Preserve independent selection, group recalls, formation movement, attacks and the existing contextual buttons.
- Disable inter-unit local avoidance in classic matches, including old scene settings; retain terrain/dynamic obstacle checks and distinct formation destinations. Legacy avoidance remains explicitly available for comparison.
- Add eight shared NUnit cases and extend the full-roster test; run 88 existing Python tool tests. Unity/.NET execution and large-army performance remain unverified.

# 0.5.1 — CK-13.8 experience, levels and specialities

- Add cumulative personal XP, level-based maximum health, reversible hero XP bonus and fractional squad-to-hero experience; credit a kill once after simultaneous damage.
- Replace classic random flat-defense damage with manual-based twenty-level interpolation; implement typed first-hit blocks, attack chains, charge, death blow, spread, non-recursive spike/trample, vampire restoration and Freedom.
- Add queued nearby friendly training to level four, nonlethal health floor, cancellation and HUD progression details; preserve legacy combat and existing art packs.
- Recheck 15 original constants, hero leadership property and 20 class records; author 37 NUnit cases and run 88 Python tool/reference regressions. C# and gameplay validation remain open.

# 0.5.0 — CK-13.7 hero squads

- Add independent 50-member hero rosters, tick-ordered attach/transfer/detach/disband and stable-ID casualty cleanup.
- Add four provisional role-aware formations, common march-speed cap, coordinated move and attack with support staging.
- Add contextual hero HUD controls, counts and optional original icons while retaining old HUD pack compatibility.
- Author 27 shared NUnit cases; execute 83 Python tool regressions and verify all 266 exported HUD textures. C# runtime and 20k measurements remain open.

# 0.4.7 — CK-12.12 classic rendering performance

- Prepare bounded, SHA-verified unit and shadow atlas payloads on CPU workers; publish at most one body and one shadow per frame on the Unity thread. Preserve packaged fallback, exact alpha markers, dimensions, and legacy PNG compatibility.
- Upload supported original shadows as linear R8, including architecture; leave gallery alpha display and RGBA fallback intact. Verify 143 actual exported atlas files offline with an independent image reader.
- Cache animation timelines and camera basis, avoid per-unit shadow path construction and redundant selection lookups; preserve sprite depth, fog and GPU instancing.
- Add optional 20k full-roster generated-world classic benchmark, A/B loading and format control, CSV/TXT frame and sprite CPU metrics, and live cache diagnostics.
- Record user-confirmed 0.4.6 local operation. Execute 82 Python tests; author 11 new Unity EditMode cases. Unity compilation, GPU/shader validation and measured 20k gameplay performance remain open.

# 0.4.6 — CK-12.10 visual fidelity lab and local foliage

- Add an editor-only comparison lab, deterministic gameplay-renderer fixture, initial-tick freeze, tactical camera and bounded local body/shadow scale preview, and explicit measured profile export.
- Add native-pixel screenshot overlay, manual basis/object/HUD measurements, aligned RGB ROI diff and capture schema 2 diagnostics.
- Export 36 original static seasonal foliage cards across four plant groups, retain original XML anchors and independent fallback; integrate local foliage atlas and shader path without changing navigation or simulation.
- Preserve user-confirmed clipping and frontend text hotfixes; execute 77 Python tests and verify 36/36 source-derived atlas crops. Author 10 new Unity EditMode cases; Unity compilation, original screenshot acceptance and the 20k benchmark remain open.

# 0.4.5.2 — Frontend text visibility hotfix

- Explicitly select the Unity built-in runtime font and Standard text generator for the frontend menu, including nested text controls on screen rebuild.
- Add a Play Mode regression checking actual label/button font styles and glyph metrics across navigation; GPU rendering and Unity compilation remain unverified here.
- Record user confirmation of the previous sprite clipping fix for buildings and units. No changes to tactical renderer, local artwork or gameplay.

# 0.4.5.1 — Tactical sprite depth hotfix

- Reserve a conservative common camera-depth band ahead of terrain for tactical 2.5D buildings, units and foliage; retain relative anchor ordering and screen geometry.
- Keep ground shadows and selection rings in the normal depth range; preserve known-object filtering and approximate remembered-object dimming by anchor.
- Add depth-band and below-anchor regression tests; fix stale VERSION marker. Unity compilation and visual acceptance remain open.

# 0.4.5 — CK-12.9 local original HUD

- Export 233 original local HUD textures including two faction skins, 65 three-state command strips, 26 portrait samples and six stat icons.
- Integrate retained HUD skins, class-aware recruitment icons, health, local resource stock and a bounded fog-filtered minimap; preserve independent packaged fallback and input routing.
- Add ultrawide resolution presets and an isolated HUD comparison scene.
- Execute 62 Python tests; verify all exported images against source BMPs and check nine layout resolutions. Unity/.NET compilation, exact original layout and performance remain open.

# 0.4.4 — CK-12.8 original shadows, palette masks and depth foundations

- Export 69 matched unit shadow clips (8,084 frames) and 24 building silhouettes across AS/W; keep three unsupported death clips explicit.
- Mark observed reserved palette indices in explicitly player-color images without modifying non-team pixels; preserve backward-compatible body atlases.
- Add bounded, lazy shadow caches, ground projection, alpha blending, separate selection rings, corpse faction tint and common local body origin depth.
- Extend comparison galleries; execute 55 Python tests and independently inspect all generated atlases. Unity compilation, exact original palette/alpha semantics, terrain relief, multi-layer occlusion and 20k performance remain open.

# 0.4.3 — CK-12.7 original unit animation integration

- Export 18 local original body-art class variants from class/entity XML and RLE2, 72 clips and 8,708 directional frames; retain source timing, crop and anchor metadata.
- Add validated lazy per-clip texture cache, grouped instancing, 8/12 directions, simulation-tick playback and bounded visible retirement death snapshots with independent fallback.
- Add a selectable local animation comparison gallery and HUD counters; retain existing selection and provisional shadows, no simulation or package changes.
- Execute 48 Python regression tests and validate all real exports; Unity compilation, exact source scale/timing, first-use performance and CK-12.8 visual semantics remain open.

# 0.4.2 — CK-12.6 local original architecture

- Decode external RLE2 frames with 32-bit row offsets; exercise 216 of 260 observed wide frames, leaving unsupported headers tracked.
- Build two local-only architecture atlases from original entity XML and sprite layers; retain crop, layer and sort metadata.
- Integrate six settlement visual samples with stable founding style, common provisional scale, original projected anchors, shared instanced draws and independent fallback.
- Add a twelve-object comparison gallery including walls, towers and gate samples; do not add gameplay structures or modify simulation.
- Run 39 Python regression tests; Unity/shader compilation, shadow/remap and visual scale/order remain open.

# 0.4.1 — CK-12.4/12.5 local terrain integration

- Add local season manifests, original transition mask atlas and two static water frames per season, exported only from the user's authorized original game.
- Integrate match-scoped texture validation, world-aligned corner blending, local pack selection/fallback and optional measured camera profiles.
- Add a 70-cell isolated terrain comparison scene and identify the active renderer in F8 capture reports.
- Verify all three actual season exports, 48 layer references, 192 atlas fields and 31 Python regression tests; author Unity EditMode cases.
- Keep gameplay, independent bundled art and the 20k-unit target unchanged; Unity/shader compilation and original visual calibration remain open.

# 0.4.0 — CK-12.1–12.3 local classic asset decoding

- Add bounded HMMSYS payload reader and local VQ/RLE2 decoder with PNG and metadata output.
- Verify six indexes, all 40 VQ records, 69,593 structurally valid frames across 1,449 MMP records, and full pixel decoding of 1,235 selected frames.
- Add 17 passing synthetic importer tests; document unsupported layouts and local Unity inspection workflow.
- Pause gameplay expansion; preserve existing simulation, dependencies, and placeholder art.
- No original assets included; Unity runtime integration and visual parity not yet verified.

# 0.3.7 — CK-13.5/13.6 individual supply and physical transport

- Add per-unit food, reference meal/hunger intervals, bounded healing and provisional starvation floor; refill from owned local inventories and friendly stocked mules.
- Enable the common Wagon base as a provisional recruitable mule with shared gold/food cargo, arrival-based load/unload orders, ownership revalidation, movement cancellation, and no attack/capture.
- Add cargo commands and food/cargo display to the classic HUD; use a temporary cavalry sprite for mules.
- Separate mule cell chains from combat queries; preserve legacy and isolated combat benchmarks.
- Author 17 shared regression cases; Unity/.NET execution, original formulas, AI logistics, final mule art and naval transport remain open. Prior Entities Graphics editor exception is not changed.

# 0.3.6.2 — Unity screen capture and static lifecycle hotfix

- Restore the built-in screen capture module for `ClassicVisualCapture` (CS0103); report the actual player version.
- Declare lifecycle policy for `PreferenceRuntime` and `LocalText`; keep manual subsystem reset and reset the cached initial quality value.
- Annotate fixed Prototype lookup tables and profiler markers individually, without disabling analyzer diagnostics globally.
- No gameplay changes. Unity import, analyzer execution, Play Mode lifecycle and F8 screenshot verification remain pending.

# 0.3.6.1 — Unity compilation hotfix

- Restrict classic settlement and sprite army rendering methods to the prototype assembly to match the internal terrain renderer (CS0051).
- Document and narrowly suppress UAL0010/UAL0013 for the immutable world prototype and reference-only unit catalog; keep the engine-free simulation assembly and .NET compatibility.
- No changes to gameplay, assets, public renderer helpers or benchmark logic. Unity compilation and analyzer validation pending.

# 0.3.6 — CK-13.3/13.4 local economy and recruitment

- Store gold, food, population and production remainders per settlement in classic matches; produce at reference two-second intervals and grow at twenty-second intervals.
- Select 50/100/150 initial home population; start with 2500 local gold. Neutral stocks/population, food and growth amount are provisional.
- Recruit at an owned fort/city using its own gold and civilian population; revalidate queued requests, preserve minimum population, bound placement to connected nearby cells and charge only after spawn.
- Inspect owned settlement stocks in HUD, mark unavailable roster commands; keep legacy simulation unchanged.
- Add 16 shared regression cases; actual .NET/Unity execution and original economy parity remain open. Building upgrades and equipment prerequisites are deferred.

# 0.3.5 — CK-13.1/13.2 classic roster and combat

- Add typed 25-entry reference catalog with two fixed playable nations, 17 land classes including common Hero and separate presentation archetypes.
- Activate classic HP, movement/sight conversion, gold recruitment, deterministic typed damage and delayed attack actions in menu matches; preserve legacy benchmarks by default.
- Add paged recruitment, actual class labels and health, original roster icon; religious units do not attack directly.
- Add 13 shared regression cases; exact original damage, timing and distance calibration remain open. No Unity/.NET execution claimed.

# 0.3.4 — CK-11/12 classic interface and visual measurement

- Split retained HUD into top selection/status and bottom command bars; original command icons, stable control-group bookmarks, known-site inspection and shared pointer geometry.
- F8 capture with PNG/JSON, projection metrics and reference comparison script. No original-game runtime parity claimed.
- Add 11 Unity EditMode cases; runtime verification pending. Gameplay economy, units and AI unchanged.

# Changelog

## 0.3.3 — Classic settlements and unit identity
- CK-09: six independent baked settlement sprites for Gallic and Roman villages, forts and cities; one bounded instanced batch, stable founding style, remembered/current owner tint, strategic markers retained.
- CK-10: upgrade the original unit atlas to 640 sampled frames at 96-pixel cell size; distinguish five existing archetypes per visual nation with equipment, shield shapes and garment details. Prototype simulation and balance unchanged.
- Preserve existing mesh/material overrides for settlements, legacy fallback and fog visibility; update tactical label anchors.
- Nine new EditMode cases; extend existing atlas-indexing tests to both nations. Unity runtime, full roster and visual fidelity remain open.

## 0.3.2 — Classic terrain and foliage foundations
- Eight original diffuse terrain textures, three grass layers, independent earth/road/shore/rock blending and restrained seasonal lighting; legacy PBR remains a fallback.
- Original 15-card foliage atlas, five plant kinds with three variants each, camera-aligned depth-tested cutouts and near tree ground shadows. Strategic canopy and optional legacy/custom mesh path remain.
- Preserve world generation, fog filtering, movement, terrain streaming and simulation. Add 17 Unity EditMode cases; runtime compilation and visual acceptance pending.

## 0.3.1 — Classic presentation foundations
- Configurable closer orthographic camera calibration; original camera measurements remain open.
- Original 320-frame prototype unit atlas, instanced directional cutout cards, separate ground shadows, tick-based animation and legacy renderer opt-out.
- Replace battle IMGUI with retained UI Toolkit HUD; upgrade generated Forward renderer to Forward+.
- Add 15 Unity EditMode cases; no local Unity or C# execution claimed. Gameplay unchanged.

## 0.3.0 — Celtic Kings fidelity audit

- Deliver CK-01/02/03 source inventory, mechanics baseline, discrepancy register and prototype gap audit.
- Add a read-only HMMSYS pack index inspector and reference unit/map data.
- Pause ART/RTS feature expansion until fidelity gates. No gameplay, shader, HUD or simulation changes.
- Runtime verification and original-game camera calibration remain pending.

## 0.2.18 — Unity assembly reference hotfix
- Reference `Unity.Mathematics.Extensions` from `Aoc.Prototype` to resolve the `AABB` type used by Entities Graphics render bounds (reported CS0012/CS0246).
- Preserve the existing rendering behavior and package pins. Unity reimport, compilation and tests remain pending.

## 0.2.17 — Launcher verification hotfix
- Increment the attempted-file count independently of the optional progress observer; retain manifest validation, SHA-256 checks and error reporting.
- Cover verification with and without progress, changed content and a missing manifest entry on disk. Expected launcher discovery: 17 cases. User-reported baseline: 14/15 passed; rerun pending. No gameplay or art changes.

## 0.2.16 — ART-04 vegetation art pack
- Replace radial prototype foliage with species-specific original meshes, overlapping oak lobes, tiered pines, hanging willow crowns, tapered trunks, shrubs and curved grass blades. Add low-detail crowns and bounded strategic patches.
- Ship two reproducible linear 256px detail textures, integrate shared animated materials while preserving catalog overrides, and report submitted vegetation triangles in F7.
- Add an unsaved dense woodland preview and 14 EditMode cases. No simulation changes; Unity shader, import, visual and performance verification remain pending.

## 0.2.15 — ART-03 terrain surface pack
- Ship four original periodic 512px albedo/packed PBR texture pairs for grass, earth, rock and snow, with explicit import settings and a reproducible offline authoring tool.
- Blend terrain and road coverage in a shared world-space URP material with seasonal variation and normal/roughness/AO response. Preserve logical geography, terrain streaming, water materials and explicit custom material overrides.
- Add an unsaved terrain showcase, F7 surface-path diagnostics and 12 Unity EditMode cases. Shader import, visual approval and measured GPU performance remain pending.

## 0.2.14 — ART-01/02 art foundation
- Define original historical stylized-realism art direction, asset contracts, provisional LOD budgets and acceptance gates.
- Add optional world art catalog, editor creation/validation, shared unit LOD/mesh resolution, settlement and vegetation overrides, shared tintable material templates, terrain UVs/tangents and provenance ledger.
- Add eight Unity EditMode cases. No production art or simulation behavior changes; Unity verification pending. Synchronize stale VERSION/README metadata from 0.2.13.

## 0.2.13 — RTS-02 verification hotfix
- Correct three combat-dependent regression fixtures: order both armies to adjacent stationary ranks instead of allowing the throughput benchmark to march them through each other. Preserve automatic target acquisition, casualty assertions and production gameplay behavior.
- Check incremental chunk population after every tick and give the stale-order reference match identical meeting orders.
- User-reported .NET verification on 0.2.12: 185/188 passed; all three failures were the casualty precondition. Independent horizontal-combat model reproduces 100 survivors with crossing orders and 76 with meeting orders after 180 ticks. C# rerun, launcher and Unity verification remain pending.

## 0.2.12 — RTS-02.14 map generation validation
- Validate the composed terrain, hydrology, forest, settlement, road, navigation and initial territory layers, including start formation placements, transport connectivity, dry pads and off-road access. Report hard failures separately from capacity and fairness warnings.
- Introduce deterministic bounded retries for known map feasibility and invariant failures, preserve requested/effective seeds and expose diagnostics in the prototype and loading failure path. Do not retry on subjective imbalance or unexpected programming failures.
- Add single-map and exact-seed batch validation commands, JSON reports with a versioned geography fingerprint and Rider profiles. Evaluate home area, neutral access, shore access and forest-edge access; no invented resource economy metrics.
- Author 23 shared NUnit cases including injected retry failures, extend frontend restart assertions, fix the inaccessible NavigationGrid.CellCount used by generated-world stress and align discovery thresholds. Source audit and independent arithmetic checks documented; .NET/Unity execution and profiling remain open.

## 0.2.11 — RTS-02.13 world rendering optimization
- Share conservative camera visibility, prioritize resident chunks near the screen center, cap geometry builds at eight per frame and cache eviction at sixteen per frame; retain up to 24 inactive terrain tiles after transitions settle.
- Share streamed overlay geometry between fog and territory passes; replace per-region geometry and materials with static region/edge indices and a small revision-driven palette. Skip fully visible fog chunks and unchanged palette uploads.
- Coalesce exact planar, uniform terrain blocks without changing heights, normals, roads or water coverage. Batch strategic woodland instances across visible resident chunks, add tactical LOD hysteresis and avoid unchanged ECS transform writes.
- Add F7 rendering diagnostics, Unity Profiler markers and a generated-world 20k–50k stress fixture with normal simulation and distinct extra spawn cells. Author eight EditMode cases (two shared) and one PlayMode case; extend mesh/cache coverage. Runtime compilation, GPU appearance and performance remain unverified.

## 0.2.10 — RTS-02.12 seasons and environment
- Add independently versioned deterministic environment calendar with four fixed seasons, five weather modes, optional eight-minute day/night cycle and seeded automatic weather. Match tick controls time; restart resets it and pause freezes it.
- Add seasonal terrain and species palettes, instanced foliage animation, shared water ripple shader and bounded rain/snow mesh; strategic view and reduced-effects settings suppress costly animation, with static shader fallback.
- Add localized scenario controls, HUD and persistent effects/bright-lighting preferences; preserve movement, fog, terrain geometry and gameplay balance.
- Author 11 shared and one PlayMode case, extend restart/profile coverage, fix stale terrain submesh assertion and synchronize test discovery gates. Runtime compilation, shader validation and profiling remain pending.

## 0.2.9 — RTS-02.11 fog of war
- Add independently versioned two-faction exploration, remembered terrain and current sight, sampled every four simulation ticks, with co-located source aggregation and integer row spans.
- Gate explicit attacks and hidden-target pursuit, filter both tactical renderers and strategic groups, remember discovered settlement ownership and suppress live unseen capture/territory details.
- Add terrain/water fog meshes and revision-driven texture, exploration-filtered vegetation, localized skirmish toggle and HUD; retain developer full-information mode.
- Author ten shared tests and one PlayMode test, extend restart coverage. Unity/.NET compilation, GPU appearance and real 20k gameplay profiling remain pending.

## 0.2.8 — RTS-02.10 roads and transportation
- Add independently versioned main/local road generation over existing walkable land, a connected settlement transport tree, slope-sensitive construction costs and dry port/bridge candidates.
- Keep off-road movement legal and apply road/highland speed modifiers in the shared movement phase. Add weighted small-map and local fields plus approximate weighted coarse routing.
- Add transport route and current territorial exposure queries; render road cells in pooled terrain materials and hide decorative ground cover on roads.
- Author 15 shared cases, extend restart PlayMode coverage and update verification gates; runtime validation remains pending.

## 0.2.7 — RTS-02.9 territory and ownership
- Add deterministic four-connected settlement catchments, stable region IDs and constant-time ownership/dispute area accounting. Exclude water, rock and land without a reachable settlement.
- Update region control at the authoritative settlement capture boundary; preserve movement, income and home-only victory rules.
- Add lazy terrain-aligned transparent region meshes with colored boundaries, orange dispute outlines and separate tactical/strategic T toggles; localized land statistics.
- Author 11 shared cases and extend two existing strategic PlayMode cases. Compilation, shader validation and profiling remain pending.

## 0.2.6 — RTS-02.8 settlements and world distribution
- Add independently versioned settlement distribution: configurable density or explicit 5–96 target, neutral cities, forts and villages with stable IDs, connected clear sites, gentle relief, seeded spacing and mild home-balance scoring. Preserve the existing five sites and unchanged terrain topology.
- Integrate all sites with capture, prototype income, vegetation clearance, tactical models, strategic markers and localized menu/HUD; preserve home-only victory and restart configuration.
- Author 12 shared cases, expand restart PlayMode coverage, update verification gates; independently model 140 dense configurations. Unity/.NET compilation and runtime validation remain pending.

## 0.2.5 — RTS-02.7 forests and vegetation
- Add independently versioned deterministic chunk-local vegetation: oak, pine, willow, shrub and grass, four forest density presets and terrain-aware clustering.
- Combine terrain and isolated tree obstacles in skirmish navigation; preserve settlement clearances, coast access and four-connected land regions.
- Render static vegetation using shared meshes and chunk-local GPU instances, tactical crown LODs, ground-cover distance culling and strategic canopy patches; no per-plant GameObjects or colliders.
- Add localized density selection and restart persistence, 10 shared and one PlayMode regression case, and update verification gates. Compilation and runtime profiling remain pending.

## 0.2.4 — RTS-02.6 hydrology
- Add generator version 3 with seeded inland lakes and river outlets, logical sea/river/lake depth, shore distances and connected water regions. Preserve dry settlement corridors and previous coastal topologies.
- Add independent draft-filtered water navigation, shore candidates and short river crossings; naval entities, ports and bridges are not yet playable.
- Carve submerged lattice vertices and render independent, pooled shallow/deep water surfaces with shared chunk edges; pick the visible water surface instead of the bed.
- Author 14 shared and one Unity-only case; adapt existing terrain, pooling and restart tests and update verification gates. Independently check 308 numerical configurations; runtime verification pending.

## 0.2.3 — RTS-02.5 classic map families
- Added seven deterministic classic-inspired map families, stable map-family identifiers and generator version 2. Continental terrain retains its previous height algorithm; mountains add stronger ridge relief.
- Added five seeded land/water topologies, immutable water blocking, flat sea-level mesh cells and a shared water material. Disconnected islands retain their local land navigation.
- Place the current five settlements on the largest connected landmass with 14 m clear pads and at least 12 m separation in water families; start/recruit near the appropriate fortress. Naval transport and balanced natural distribution remain future work.
- Added the localized map-family selector to skirmish setup and the Inspector; seed, size and family survive restart.
- Authored 19 shared regression cases and extended the existing PlayMode restart test; updated managed/Unity/Rider gates. Independently checked topology and settlement clearance; no C# runtime execution.

## 0.2.2 — RTS-02.4 seeded procedural land terrain
- Added a versioned integer height lattice with three fixed-point noise octaves, prototype settlement corridors, slope classification and connected land navigation.
- Replaced flat tiles in normal skirmishes with pooled, seamless chunk meshes; added elevation-aware tactical rendering, strategic marker clearance and exact triangle-based ground picking.
- Added signed seed and four world-size presets to offline skirmish setup (EN/PL); restart retains both. Reference benchmarks remain flat.
- Authored nine shared terrain, four Unity-only ray-picking and one PlayMode configuration/restart case; strengthened the existing chunk smoke test. Runtime compilation, rendering and performance verification remain open.

## 0.2.1 — RTS-02.3 world scalability completion
- Decoupled permanent unit IDs from dense slots, retire casualties after capture and destroy authoritative ECS entities; stale commands cannot alias recruits.
- Added deterministic chunk-region portal routing, multiple crossing lanes, bounded per-tick cache misses, retained per-unit waypoints and fair deferred-query rotation.
- Replaced quadratic formation reservations with a unique clearance-checked lattice; added 20k/50k distributed-formation benchmark variants and route counters.
- Added pooled flat terrain tiles, conservative chunk frustum culling for both tactical renderers, and sparse epoch-based avoidance grid clearing.
- Added five shared, one ECS EditMode and one PlayMode regression case; updated docs, roadmap and verification thresholds.
- Source foundation complete; Unity/.NET compilation, actual timings, congested formations and generated-content streaming remain verification or later stages.

## 0.2.0 — RTS-02.3 dynamic world foundation
- Added immutable per-match world dimensions, four presets, exact chunk extents and incremental faction population.
- Adapted spatial indexing, navigation, avoidance, camera, settlements, terrain chunks and strategic markers to world size.
- Removed fixed recruitment and lifetime slot rejection; grow simulation buffers geometrically, retain stable append-only IDs.
- Extended stress scenarios to 10k/20k/30k/50k, added 13 authored regression cases and updated verification thresholds.
- Runtime verification, retirement/compaction, hierarchical pathfinding and efficient large formations remain open.

## 0.1.9 — RTS-02.2 strategic world view
- Added full-map orthographic fit with HUD margins, aspect refit and exact tactical pose restoration via Space.
- Added reusable cell/faction groups and a batched marker mesh with ownership and selection cues; suspend detailed renderers during overview.
- Added strategic marker selection, additive/drag selection, representative attack, ground orders and hover counts without changing simulation ticks.
- Added eight EditMode cases (including 20k/50k synthetic aggregation) and two PlayMode round trips; runtime verification and actual full-match scalability remain open.
- Updated release version, controls, roadmap and verification gates.

## 0.1.8 — RTS-02.1 classic isometric-style camera
- Added fixed 60° pitch / 45° yaw orthographic rig with map-bounded focus, smooth screen-relative movement, proportional edge scrolling, cursor-anchored zoom and profile sensitivity.
- Added Home/Space recentering on the home fortress (Space is temporary until RTS-02.2), F focus on selected living units, stable drag projection and cancellation on pause/focus loss.
- Resolved camera projection before orders, matched HUD hit testing to its visible area and replaced repeated linear selection membership scans with a hash set.
- Added nine authored Unity EditMode camera tests and strengthened existing PlayMode orientation checks; raised EditMode gate to 51.
- Updated roadmap, EN/PL controls and release version. Actual camera visual tuning and Unity verification remain open; strategic overview and 20k simulation scalability are not implemented here.

## 0.1.7 — RTS-01.3 settings and local profiles
- Added isolated settings drafts in main/pause menus with save, cancel and reset; applied Unity display, quality, VSync, FPS cap, master volume and camera/input preferences.
- Added local profiles with stable IDs, bounded names/count, per-profile settings, atomic JSON replacement and backup recovery; unknown schema/corrupt unrecoverable data stays read-only.
- Added English/Polish catalog for the frontend, loading, confirmations and temporary HUD; technical diagnostics may remain English. Explicit launcher screen overrides take precedence during startup.
- Added 12 authored PlayMode cases (9 storage/validation/localization and 3 lifecycle), isolated tests from real player data and raised verification threshold to 17 PlayMode cases.
- Runtime verification pending; individual audio channels, arbitrary key rebinding, advanced URP tuning and save games are deferred. Camera geometry and 20k scalability work remain open.

## 0.1.6 — RTS-01.2 game frontend
- Added a separate UI Toolkit frontend scene, boot/loading panels, antique-inspired main menu, controls and credits with original vector artwork.
- Added offline Borderlands scenario selection, asynchronous additive loading/unloading, progress, duplicate transition guards and recoverable errors.
- Added explicit simulation pause/resume and confirmations for restart, return and exit; preserve direct prototype testing.
- Added Rider play-menu profile and frontend-first Windows build; kept the player launcher manifest contract.
- Added three authored PlayMode cases, updated verification workflow and roadmap. Unity/.NET compilation, UI QA, test execution and Windows player verification remain pending.

## 0.1.5 — RTS-01.1 player launcher
- Added standalone Avalonia 12.2.1 / .NET 10 player launcher and separate Rider solution; preserve the developer launcher.
- Added local x64 player discovery, typed display overrides, persistent settings, logs, process monitoring and offline release notes.
- Added versioned Unity build manifest generation, SHA-256 verification, 15 launcher regression cases and win-x64 publishing script.
- Updated design and roadmap for a Celtic Kings-inspired single-player-first experience, classic camera and map families, and 20,000 active units (30,000/50,000 stress tiers).
- Runtime verification pending; no player binaries, multiplayer or online updater included.

## 0.1.4 — RTS-01 foundations and verification gate
- Added exclusive ECS unit storage with stable handles and an authoritative-world Burst movement job; retain managed storage and movement as reference.
- Added optional Entities Graphics prefab instancing, shared mesh/material resources, screen-size LOD and GameObject fallback.
- Added dynamic obstacle invalidation, O(1) bounded navigation cache lookup, local avoidance and formation slot clearance.
- Extended navigation and storage benchmark matrix, headless navigation profile and frame-time stress mode.
- Added nine EditMode regression cases, two PlayMode smoke cases and a Windows verification script.
- Remaining non-movement ECS phases, actual Unity compilation, rendering validation, generated settings and measured performance are open.

## 0.1.3 — RTS-01 continuation
- Added deterministic cached reverse-grid navigation, visible static obstacles and blocked-destination handling.
- Added optional isolated ECS/Burst movement slice with persistent entities and native buffers; Match remains authoritative.
- Added editor-generated URP baseline and retained Lit material without replacing existing scenes.
- Updated Unity 6.7 package candidates and benchmark matrix; added ten regression cases shared where possible with Rider.
- Source and patch validation only; Unity/.NET compilation, benchmark measurements, full ECS migration and Entities Graphics rendering remain open.

## 0.1.2 — Rider development workspace
- Added a versioned .NET 10 development solution and launcher with Play, editor, Windows build/player, Unity tests, headless simulation and benchmark profiles.
- Added Unity Rider Editor integration (3.0.40) and command-line scene/build entry points.
- Linked the original simulation and shared NUnit tests directly into SDK-style projects; Jobs-specific tests remain Unity-only.
- Added setup and troubleshooting instructions; preserved gameplay, Unity assembly layout and previous history.
- Rider, .NET SDK and Unity runtime verification remain open; no executable build is included.

## 0.1.1 — simulation foundation
- Added bounded spatial indexing with deterministic target tie-breaking and a reference full-scan mode.
- Added two-phase movement and optional Burst/Jobs backend with persistent buffers.
- Added reusable living counts and selection membership cache.
- Added synthetic simulation benchmark suite for 100 to 5000 units and 14 new NUnit cases.
- Managed movement stays default; Unity compilation, executed benchmarks, ECS migration and URP remain open.

## 0.1.0 — initial source prototype
- Independent Unity/C# workspace targeting Unity 6.7 LTS.
- Pure C# fixed-tick simulation, five unit archetypes, two factions, two forts and three villages.
- Movement/attack/recruitment commands, simultaneous combat damage, capture, income and simple AI.
- Unity prototype view, camera, selection, generated scene and Windows build menu.
- Nine authored EditMode tests, test runner script, GDD and architecture.
- No executed Unity compilation or runtime tests in authoring environment.
- No original Imperivm assets or code included.
