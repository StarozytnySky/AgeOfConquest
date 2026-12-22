# Roadmap — Age of Conquest

Version: 0.6.7.16.61.50 (based on the uploaded .49 AgeOfConquest.7z)

## .50 — Classic computer opponents

The supplied .49 changes the starting roster and the active planner. This release keeps empty skirmish starts. Use this archive as the patch base. The older published .49 ZIP differs.

| Area | Implementation | Evidence |
| --- | --- | --- |
| Mobilization | Separate economy, strategy, production and garrison clocks. Exit held recruits. Keep arenas and barracks productive while upgrades are unavailable. | Empty-start expansion passed on Easy, Normal, Hard and Expert. |
| Field orders | Dispatch small forces, attach eligible escorts, reserve independent objectives, keep capture and outpost assault orders active. | Both civilizations expanded on Continent seed 1729 under fog within four minutes. |
| Defense | Respond to visible combatants near owned sites and field forces. Send complete groups and leave remaining forces available. | A lone defender responded before the first production cycle. Simultaneous multi-front defense remains unverified. |
| Reconnaissance | Survey unexplored landmark coordinates. Require current or remembered ownership for capture. Choose accessible perimeter cells outside closed gates. | An initially unknown fortress sustained gate damage in the Roman fog regression. |
| Siege and support | Reconnect the existing logistics, research, spells, siege, item and naval planners. Check physical access to gate strike positions. | Gate damage verified. Full conquest of a generated fortress, sea invasions, camp strategy and support balance remain open. |

Reference material from the supplied data.pak includes AI/AI.INI, CALCGAIKAPRIORITY.VS and GETARMYNEED.VS. Hard uses ten attention points. Expert remains a project extension. The distance and settlement weights are adapted to the simulation. The defense planner estimates strength by unit count. Native army evaluation, all strategy states and exact Classic parity remain open.

Managed Release validation with .NET 10.0.100 passed 20 of 20 selected cases, including eight new scenarios. The full baseline passed 753 of 989 with 236 failures. This version passed 762 of 997 with 235 failures. The Hard profile case recovered and no additional test names failed. Existing failures include fixtures expecting an initial roster and map validation. No test was disabled. Unity EditMode, PlayMode, Windows player and 20k performance acceptance remain unverified.

Reproduce with `dotnet test Developer/Aoc.Tests -c Release --filter "FullyQualifiedName~ClassicInfrastructureTests.Ai|FullyQualifiedName~DifficultyProfilesPreserveReferenceParameters"`.

## .49 — Huge skirmishes, large islands and overview clicks

| Area | Implemented | Verification |
| --- | --- | --- |
| Classic roads | Reserve service buildings only for the selected town. Keep walls solid and gates open to route planning. Show underlying validation errors on generation failure. | An independent local flood reached the exterior for all four plans. The previous Roman II union was enclosed. |
| Large islands | Six deterministic layouts with variable straits, orientation and three scales of coastal noise. Planned games retain dock connectivity checks. Authored maps and legacy masks are unchanged. | An independent geometry probe of 129 Huge masks found at least two major land masses and eight separated dry 23 × 23 pads per mask. This does not check full playability. |
| Strategic map | First left click selects and moves the tactical frame. Repeat on the same target to exit. Dragging or reopening clears the sequence. | Camera regression added. In-game input and marker checks pending. |

New EditMode coverage includes the four service masks, six coastline patterns and Huge seed 685072142 for 4 through 8 alternating Gallic and Roman players. Unity and .NET were unavailable during packaging. Full generator and runtime acceptance remain open. Generated map fingerprints change with layout revision 13. The coastline rules are project-specific. The supplied randommap.BFHP contains a flat base and does not establish the original generator algorithm.


## .48 — Original scenario layouts in Classic skirmishes

The existing Classic town layouts and streets option now uses source data. The default square layouts, village count and authored scenario loader remain unchanged.

| Plan | Source and settlement ID | Towers | Walls | Gates | Interior road samples |
| --- | --- | ---: | ---: | ---: | ---: |
| Gaul I | Battle for Stonehenge 9 | 17 | 13 | 4 | 159 |
| Gaul II | Four kingdoms 1 | 18 | 14 | 4 | 235 |
| Roman I | Four kingdoms 3 | 19 | 15 | 4 | 273 |
| Roman II | Four kingdoms 5 | 19 | 15 | 4 | 322 |

- Village groups come from Islands war 19 and Battle for Stonehenge 12. Each has four original house anchors and classes.
- The extraction tool reads map.obj.xml and Terrain.terrain.grid from original BFHP files. Reproduce the checked-in table with `python tools/extract-classic-towns.py <Scenarios-directory> --check`. The game uses the embedded table at runtime.
- Source x,y offsets from the hall project to (x-y,-x-y) in simulation space. Towns use 13 mm per axis unit and villages use 12 mm to fit reserved land. Local art uses matching density. Missing local assets retain fallback rendering.
- Original interior terrain IDs 7 and 14 are clipped at the perimeter and rasterized at 0.5 m for local art. Packaged terrain uses coarser navigation cells. No intercity roads or speed changes.
- Navigation uses disjoint projected claims, with generated service exits and reserved gate paths. Original passability, props, elevations and external roads are outside this transplant.
- Checked source archive hashes against the local catalog, regeneration, closed circuits, four gates per town independently, service access, muster clearance and both village layouts. Added NUnit coverage.
- Pending Unity and .NET runs, shader compilation, visual seams, gate movement, recruitment and screenshot parity. Neither runtime was available in the build environment.

## .47 — Optional Classic skirmish layouts

| Area | Status |
| --- | --- |
| Skirmish | Classic town layouts and streets is off by default. Existing square courts keep their placements and grass. The barracks exit moves one grid step on both axes toward the hall. |
| Classic option | Two Gallic and two Roman arrangements estimated from the supplied views, with clipped corners, four gates, alternate arena and tavern artwork where available and an asymmetric village layout. Original authored maps are unaffected. |
| Streets | Both terrain rendering paths paint the central court and routes to gates and service entrances. Local art uses Gallic and Roman road layers. No change to movement cost. |
| Food | Preserved .46 allocation. Map icons alone cannot establish food balance. |
| Checked | Independent lattice model for four layouts, nine muster points, gates and service doors. Projected central and service artwork bounds checked against summer and winter metadata. |
| Pending | NUnit coverage added. No Unity or .NET runtime available. Verify gate seams, exits during training, street blending, skirmish generation and screenshot fidelity in Unity. Exact visual parity remains unverified. |

## .46 — Food supply and strategic overview

| Task | Status |
| --- | --- |
| Planned skirmish roles | One food village per five neutral holdings rounded up, retaining at least one per inhabited region. Remaining minor sites alternate between Gallic and Roman outposts. Automatic and explicit totals preserved. Authored placement unchanged. |
| Overview | Center icons and hit targets use the physical building location. Cached alpha outlines show a dark rim and the current owner. Remembered sites are dimmed. Full village assemblies remain in tactical view. Walls and services stay visible on the overview. |
| Local art | Shipyards use supplemental port frames. Caves and camps use local crops. Missing artwork or alpha masks retain fallback markers. Smaller army diamonds and local overview land shading added. |
| Checks | Independently sampled 28 alpha silhouettes and modeled three 64-site rosters. Example with eight players and two food reservations yields 12 villages instead of 30 at full placement. |
| Pending | NUnit tests added. Unity, .NET and shader compilation unavailable. In-engine visibility, performance, actual seed distribution, food balance and visual comparison remain open. |

## Previous release

Version: 0.6.7.16.61.45 (based on .44)

## .45 — More villages and trade outposts

| Generated skirmish | Sparse | Normal | Dense |
| --- | ---: | ---: | ---: |
| Small | 7 | 12 | 16 |
| Medium | 14 | 26 | 35 |
| Large | 36 | 64 | 88 |
| Huge | 51 | 92 | 96 |

Automatic targets include starting towns and exclude individual houses, services and ports. The roster floor is twice the player count plus three. Actual placement depends on dry land and connectivity. Classic five, explicit counts and authored worlds retain their prior rules.

| Task | Verification |
| --- | --- |
| Area-based targets and role mix | Implemented. All twelve two-player budgets checked independently. |
| Second pass for villages and trade outposts | Implemented. Existing town positions stay fixed during infill. Large and Huge initially reserve 88 m between town centers, 44 m between a town and a minor site in the second pass, and 24 m between minor sites along at least one axis. Constrained starts can still use the roster fallback. |
| Geometry | Separate simplified packing model reached 64 sites on three idealized masks. This excludes terrain noise, height, navigation, ports and gameplay. |
| Regression coverage | Added NUnit budget, role, access and clearance tests. Unity and .NET unavailable. Actual seed counts, island access, visual density and performance remain unverified. |

## Previous release

Version: 0.6.7.16.61.44 (based on .43)

## .44 — Town spacing and woodland

| Area | Implementation and checks |
| --- | --- |
| Town circuit | Fixed 16-cell side length. Two faction layouts, four tower variants. Independent flat geometry and AS/W body bounds checked. |
| Gaul | Barracks on the left, druid house at upper left, tavern below. Recruits exit toward the hall. Roman service slots unchanged. Muster cells moved for both factions. Fixed artwork unchanged. |
| Large and Huge | First pass requires 88 m town-to-town, 56 m town-to-village and 40 m village-to-village along at least one axis. Retry with 5, 2 and 0 extra cells if capacity requires it. Medium starts at 4 extra cells. Small keeps prior spacing. |
| Landmarks | Increased clearances for landmarks and camps. Large and Huge prefer ports near 38 m when possible. |
| Woodland | Deterministically remove approximately 40% of selected trees in generated skirmishes. Existing authored vegetation unchanged. |
| Pending | NUnit and Unity unavailable. Verify seed coverage, actual spacing, navigation, performance, facade appearance and port access in a new match. |

## Previous release

Version: 0.6.7.16.61.43 (branch from the restored 0.6.7.16.61.28 archive).

## Restored skirmish generator — .43

| Scope | Evidence |
| --- | --- |
| Large 512 × 344 and Huge 768 × 640 world units, unchanged density budget | Implemented. Seed sweeps and runtime performance pending. |
| Hall-centered circuits, faction courts, inward recruitment exits | Independent geometry check passed for two styles and four circuits. |
| Generated hall and service cards, hit matrices and shadows | Flat 45-degree projection checked using AS and W body descriptors. Runtime terrain, zoom and wall occlusion pending. |
| Regression tests | Updated NUnit cases. No Unity or .NET runner available here. |

Fixed facade art is unchanged. The service exit determines where recruits appear. No authored layouts, campaigns or HD assets changed. Start a new skirmish for the revised layout. This delivery does not merge versions .29 through .42.

## Historical baseline

Version: 0.6.7.16.61.28 (roadless skirmish and irregular woodland candidate; acceptance open). Age of Conquest is an original RTS; historical reference informs broad gameplay goals, not a reconstruction of another game.
Status: implemented means source exists; verified means actually executed in a suitable environment.

## CFR — Classic systems rework (current)

| Package | Scope | Status |
|---|---|---|
| A / CFR-01 | Audit uploaded .61.22, integration inventory, baseline and verification limits | Source audit complete; runtime baseline unavailable |
| A / CFR-02 | Layer identity, region graph, cosmetic isolation, roster access metrics, road graph costs, planner optimization | Island starts, local food, roadless dry reachability and navigable dock access implemented; C#/Unity acceptance pending |
| A / CFR-03 | Civic reservation and access validation, village-wing-aware access, coastal eligibility, validated runtime docks | Original center, village wings, differentiated services, four circuits and entrances implemented; C#/Unity acceptance and visual art calibration pending |
| B / CFR-04–06 | Unit movement, formations, units and combat | Pending |
| C / CFR-07–10 | Economy, production, AI, world interactions | Pending |
| D / CFR-11–12 | Presentation, controls, scenarios, save | Pending |
| E / CFR-13 | Final acceptance and 20k profile | Pending |

### 0.6.7.16.61.28 — roadless world correction

| Work area | Status |
|---|---|
| A.09 — geography composition | Previous independent geography retained; further visual work open |
| A.10 — irregular woodland | New ranked nonadjacent blocker selection and jitter implemented; runtime acceptance open |
| A.11 — inter-settlement roads | Superseded by user requirement: no generated roads, no road cells, no road graph in planned skirmishes; dry land and port access retained |
| A.12–A.14 — integrated civic architecture, footprints, internal infrastructure | Further work open; existing independent geometry retained |
| A.15 — integration | Road construction removed from planned branch; legacy fixture compatibility retained, tests updated |
| A.16 — acceptance | Managed/Unity and visual acceptance pending |

This correction does not reproduce original game assets, maps, code or exact algorithms. Historic rows below describe their respective releases and do not override the roadless requirement.

### 0.6.7.16.61.27 — CFR-A.01–A.08 rework candidate

| Work area | Implementation status |
|---|---|
| A.01 — architecture and reproducibility | Separate planned-skirmish branch, independent layer seeds; legacy/native compatibility retained |
| A.02 — geography and relief | New land envelopes, relief and largest-dry-region selection |
| A.03 — waters and land regions | New lake/outlet orientation and dry-region classification; existing depth/navigation contract retained |
| A.04 — starts and settlement placement | New clearance prefilter, regional allocation and committed food reservations |
| A.05 — civic architecture | New service courts and cell-classified defensive circuits; existing physical footprint and entrance integration retained |
| A.06 — road/port network | New region-restricted spanning forest, existing physical routing and port validation retained |
| A.07 — environment | Independent woodland and decoration samples; preserve protected cells and navigation |
| A.08 — integration and validation | New managed tests authored; Python tooling and independent geometry checks executed; managed/Unity acceptance open |

The labels above organize this release's source work. They are not a claim of exact original-game algorithm parity. The 2–32 roster matrix, runtime acceptance, map balance, visual verification and performance remain unverified. No new gameplay rules or original-game assets are introduced.

### 0.6.7.16.61.26 - Compatibility hotfix

Owner-reported Unity 6000.7 compiler diagnostics: three CS0618 warnings and one CS1503 error. All reported source call sites corrected; managed/Unity compilation remains unverified. CFR package scope unchanged.

### 0.6.7.16.61.25 — CFR-03 implementation closure candidate

| Criterion | Status |
|---|---|
| Town center and village/outpost collision | Implemented; separate body and walkable main doorway |
| Four village wings | Implemented as 3×3 cell claims, shared settlement ownership and fallback geometry |
| Service footprint differentiation | Implemented 5×3 and 3×3; matching entrance calculations and physical claims |
| Roads, gates, entrances and muster court | Shared reservations and 24 independent lattice checks passed |
| Recruitment/repair/garrison access | Integrated; new regression tests authored, execution pending |
| Presentation and picking | Center anchor, wing fallback and exact non-sprite claim picking implemented; Unity visual test pending |
| Acceptance | 39 Python suites / 360 cases passed; C#/Unity not available |

CFR-03 source implementation is complete for the listed original procedural geometry scope. Asset-specific silhouette calibration, actual runtime and visual acceptance remain open; the extended-roster menu belongs to CFR-02 and is not changed here. See `docs/CFR-03-CLOSURE.md`.

### 0.6.7.16.61.24 — Historical implementation and acceptance

| Criterion | Status |
|---|---|
| CFR-02 Island start allocation and food reservation | Implemented; map seed acceptance pending |
| CFR-02 Island-local roads and navigable dock graph | Implemented; runtime tests pending |
| CFR-02 Rosters 2–32 | Quota and representative regression cases plus explicit all-size matrix authored; not executed |
| CFR-03 Four defensive circuit variants | Implemented; 16 independent civic/circuit geometry combinations passed |
| CFR-03 Solid service footprints and doorway points | Implemented for five services; managed movement, recruitment, destruction/repair tests pending |
| CFR-03 Center and decorative village wings | Logical center remains navigable; wings remain reserved decoration; art-specific silhouette and collision audit open |
| Acceptance | 39 Python suites / 360 cases passed; .NET and Unity unavailable |

See `docs/CFR-A-CONTINUATION.md` for current evidence and limits.

### 0.6.7.16.61.23 — CFR-A implementation evidence

| Criterion | Current evidence | Verification |
|---|---|---|
| T11-01–05 | Existing simulation architecture retained; generated roads must reference the actual terrain instance; archive baseline checked | Source audit only; handle, save schema, headless hashes and 20k not newly verified |
| T12-01 | Full fingerprint now includes actual vertex heights; separate geography fingerprint | New C# assertions authored, execution pending |
| T12-02 | Conservative service envelopes, center reservation and village wing anchors; road reservations cover every possible civic variant | Independent geometry check for four variants passed; runtime collision bounds and sprite measurements pending |
| T12-03 | Local courtyard flood verifies all gates and service frontage in each variant | Independent lattice geometry passed; actual unit movement and entrance interaction pending |
| T12-04 | Land/water contact graph and launchable shore checks; actual procedural frontend uses validated dock locations | Runtime and island test matrix pending; starts remain on one connected land component |
| T12-05 | Existing experimental roster retained; cached nearest-home computation; explicit quota policy unchanged | 16/32-player acceptance not run |
| T12-06 | Per-player nearest neutral, food, shore and forest distances; food warning/absence diagnostics; route graph minimum physical distance | C# regression pending; balance thresholds are project design defaults |
| T12-07 | Explicit 100-seed acceptance sweep with seed diagnostics | Authored, not executed |
| T12-08 | Optional cosmetic density independent of tree presence, terrain and roads | New regression authored, not executed |
| CFR-03 ports | Planned towns consider shore outside full reserved pad; port separation and navigable shoreline enforced | C# runtime regression pending |

Historical .61.23 checkpoint: the planned map generator used one connected dry start component. See the .61.24 section above for implementation progress. Player-facing extended-roster UI and final art measurements still require work. No claim of identical behavior to another game is made. Campaign Adventure and Remastered HD remain deferred.

Verification: uploaded archive fully extracted (2,997 files); internal version confirmed .61.22; 360 Python tool tests passed; four independent civic geometry checks passed; C# and Unity unavailable in this environment. See `docs/CFR-A-REPORT.md` for details.

## 0.6.7.16.61.22 — Settlement spacing

| Scope | Implementation | Verification |
|---|---|---|
| RMG-01/08 | Conservative anchor spacing, not measured sprite footprints | Static geometry only |
| RMG-02/03 | Four service assignment variants, shared circuit | Partial |
| RMG-04/07 | Larger circuit, two-cell exterior pad, larger small/medium worlds | Static geometry only |
| RMG-05 | Existing gate-aware roads retained; interior network open | Partial |
| RMG-06 | Increased port clearance and search distance | Runtime pending |
| RMG-09 | Wider village house anchors, reflected/transposed variants | Runtime pending |
| RMG-10 | Updated circuit and four new anchor tests | .NET/Unity pending |

## 0.6.7.16.61.21 — Managed regression corrections

| Scope | Implementation | Verification |
|---|---|---|
| .61.20 owner managed run | Successful C# compilation; 926/935 tests passed | Owner log, nine failures, no skipped tests |
| Native melee object count and cargo spawn phase | Correct test data and observe physical spawn before automatic exit movement; retain wall strike and stock conservation checks | Fixed test source; rerun pending |
| High-bit food carrier identity and outpost eye map bounds | Correct test data without weakening validation, masks or fog | Fixed test source; rerun pending |
| Isolated starvation and cargo supply; nearby home stock priority | Isolate from town supply; two new home-priority cases | Fixed test source; rerun pending |
| Hero attack fan-out vs independent defensive response | Verify autonomous response and preservation of a separate movement order | Fixed test source; rerun pending |
| Python tooling regression | 360/360 existing cases / 39 suites passed | Executed here |
| Managed rerun (expected 937 cases), Unity and 20k acceptance | Open | No local .NET SDK or Unity available |

Production gameplay remains unchanged in this patch. The owner log lists no failures in the new modular layout and 16/32-player managed planning/one-tick tests; this is evidence for those smoke cases only, not extended match, performance or Unity acceptance.

See `docs/ck/CK-0.6.7.16.61.21_MANAGED_REGRESSION_CHECKPOINT.md`.

## 0.6.7.16.61.20 — Random Map Generator Overhaul and extended roster foundations

| Scope | Implementation | Verification |
|---|---|---|
| Original generator evidence | Source XML roles, algorithms and aggregate counts analyzed; independently designed procedural system | Local archive checked; packed LZIS and exact engine algorithm remain unresolved |
| Whole town/village pads, spacing, dry grading | Implemented | Independent arithmetic/placement probe; owner .61.20 generated-layout smoke cases passed; Unity pending |
| Full modular fortifications, gate claims, service building layout and roster muster court | Implemented | 56 unique perimeter cells checked independently; owner .61.20 modular circuit and layout cases passed; Unity/manual review pending |
| Terrain family distortion, mountain valleys, expanded Small random world | Implemented | Seed feasibility probe and owner .61.20 generated-layout cases; all-family/size acceptance pending |
| Roads through gates, tree/port clearances | Implemented | Owner .61.20 generated-layout cases passed; traffic and cargo runtime review pending |
| Explicit village/outpost roles, optional neutral towns; local selectable village wings | Implemented when required local atlas is available | Unity visual verification pending |
| Independent seeded landmarks, reciprocal caves, items, wildlife/camp separation | Implemented with bounded placement | Runtime placement, cave travel, AI review pending |
| Extended roster: 16/32 engine-only configuration, high-bit vision/support, capacity, palette, AI scheduling | Implemented as experimental; live frontend remains 2–8 | Palette arithmetic checked; owner .61.20 16/32-player planning and one-tick cases passed; bit-31 food fixture corrected in .61.21, rerun pending |
| Dynamic extended lobby, persistent saves, multiplayer, extra map dimensions | Deferred until extended acceptance | Open |
| 20k units; 8/16/32 faction performance and full graphics validation | Open | No new benchmark executed |
| Python tooling regression | 360/360 existing cases / 39 suites passed | Executed here |

The random generator uses independent geometry, not extracted original map shapes or town layouts. All home sites still require a connected dry land component; disconnected-island starts and naval AI remain open. No original source assets are distributed. Native Scenario maps, legacy fixtures and benchmark geometry retain their own paths. Remastered HD and Adventure remain deferred.

See `docs/ck/CK-0.6.7.16.61.20_RANDOM_MAP_OVERHAUL_CHECKPOINT.md`.

## 0.6.7.16.61.19 — Random skirmish map generation (existing Classic scope)

| Scope | Implementation | Verification |
|---|---|---|
| All 2–8 home forts chosen before roads/vegetation | Implemented | NUnit authored, not run |
| Neutral quota and exact requested count feasibility | Implemented | NUnit authored, not run |
| Seed-varying start coordinates, relief, basin geometry and vegetation | Implemented | Deterministic design, runtime visual review pending |
| Dry connected pads/initial formations, alternate home road links | Implemented | NUnit authored, playtest pending |
| Route-distance and roster-wide land/resource balance | Implemented | Runtime statistical audit pending |
| Random seed and roster-aware count feedback in menu | Implemented | Unity visual verification pending |
| Regression tooling | 39 suites / 360 cases passed | Managed and Unity tests not available here |

All settlements remain on one connected dry land component; disconnected islands remain explorable but multi-island starts requiring naval AI are not added. No claim of all-family/all-size runtime acceptance or 20k performance. Existing local Scenario maps are untouched.

See `docs/ck/CK-0.6.7.16.61.19_RANDOM_MAP_GENERATION_CHECKPOINT.md`.

## 0.6.7.16.61.18 — Local Scenario launch compatibility (correction)

The .61.17 authored recipe-map package is fully reverted. No new maps are added. Existing locally installed strategic scenarios continue through the verified source loader; strict admission is retained and a default-on, independently labeled compatibility fallback is added.

| Scope | Implementation | Verification |
|---|---|---|
| Roll back .61.17 custom recipe maps/menu | Complete | Version-to-version patch checks |
| Empty elimination thresholds, known score/time rules and seasons | Source implemented | Synthetic NUnit cases authored, not run |
| Selectable human-only slots, computer participants and local AI | Source implemented | Synthetic NUnit cases authored, not run |
| Multiple/mixed fortress homes and army-only starts | Source implemented | Synthetic NUnit cases authored, not run |
| Extra source owners and confirmed mutual teams | Source implemented with provisional policies | Runtime review required |
| Source integrity, optional packs and one Start button | Existing integrity checks retained; compatibility policy composed | 360/360 existing Python tooling tests passed |
| All 22 cataloged strategic scenarios | Prior metadata audit: 8 strict candidates, 14 with blockers; generic fallback addresses known policy categories | 0/22 newly runtime-verified; full Unity launch/playtest required |

Known limits: engine AI, score and relations are provisional; source scripts, bonus grants and custom UI semantics are not executed. Invalid source records still block launch. No native level layouts or art are included or recreated. Adventure and HD remain deferred; no change to the prior gameplay audit status.

See `docs/ck/CK-0.6.7.16.61.18_LOCAL_SCENARIO_COMPATIBILITY_CHECKPOINT.md`.

## 0.6.7.16.61.16 — Reported gameplay repairs (existing scope)

All 17 reported issues have source changes; none are newly runtime-accepted. Python tooling: 360/360 passed across 39 suites; 11 NUnit cases authored, not executed. This is a repair iteration within the fixed Classic scope, not a new roadmap package.

| # | Reported issue | Status / verification still needed |
|---:|---|---|
| 1 | Unit/hero XP and levels | Damage XP and existing kill/share rewards; verify rates and UI in a match. |
| 2 | Outpost capture | Direct loyalty, perimeter approach; verify on authored maps, no mandatory HP reduction. |
| 3 | Hero squad capture | Whole roster marches, armed members capture; verify dense approach geometry. |
| 4 | Minor destination corrections | Translate stable slots rather than reorder; verify turning and obstacle fallback. |
| 5 | Idle defensive response | Staggered ordinary unit/hero engagement; verify defensive radius and 20k load. |
| 6 | Captured settlement colors | Owner accent on building layers plus existing palette masks; visual acceptance open. |
| 7 | Village side buildings | Site selection and shared economy panel; verify authored links and fallback. |
| 8 | Mules at gates | Wider clearance band and hold timer; congested route/gate playtest required. |
| 9 | Strategic map interaction | LMB selects building without closing; RMB supply link or selected garrison transfer. |
| 10 | Wildlife/Teuton attack | Explicit neutral identity, attacks and target feedback; verify selection and animation. |
| 11 | Swords button | Stop and engage visible nearby hostiles (X); verify squad behavior. |
| 12 | Keyboard actions | Dynamic shortcuts for visible enabled HUD slots; check all contexts in Unity. |
| 13 | Research priority | Freeze paid training head, resume FIFO with retained progress. |
| 14 | Automatic druid healing | Stationary allied healing with existing action timing; verify healing and formation. |
| 15 | Townhall food | Town footprint plus local buffer; verify stock and boundary behavior. |
| 16 | Attached unit management | Top field roster class/representative selection and detachment. |
| 17 | Individual movement | Independent move detaches from commander; verify all command paths. |

See `docs/ck/CK-0.6.7.16.61.16_GAMEPLAY_REPAIRS_CHECKPOINT.md`. Previous 20/28 audit candidates retain their reported state; no extra audit findings are declared completed on this source-only delivery. Adventure remains deferred; HD and 0.7.0 remain gated.

## 0.6.7.16.61.15 — Existing Classic audit remediation IV

Fixed roadmap scope unchanged. 20/28 audit findings have source candidates across .61.12–.61.15 (3 prepared, 17 partial, 8 untouched in this audit cycle; no new runtime acceptance).

| Finding | Current status |
|---|---|
| ECO-04 | Manual mule selection after a successful authoritative spawn, local exit order, separate automatic dispatch path; native creation fee, exact building-radius exit, insufficient-stock behavior and paired delivery tests remain open. |
| ECO-05 | Loan interest timer measured from borrowing tick; partial repayment retains due tick; town population/food caps use authored site limits. Exact native interest, capture with debt, production/research parity remain open. |
| SPC-04 | Same-owner researched helpers may join a preparing ritual, disconnected authored casters rejected, invisibility contributors hide only after reaching the site; native HP distribution, global ritual formulas and visuals remain open. |
| SPC-05 | Hero boarding includes eligible army members, en-route seats reserved, reachable land/water rendezvous checked, heroes and water units excluded from catapult construction, duplicate build reservations blocked. Exact boarding order, sinking, unloading placement, projectile trajectory and splash remain open. |
| AI-01 | Candidate nearby intact-squad defense, retained reachable expansion targets, distinct secondary goals, local mage producer selection; headcount proxy is not native GAIKA evaluation. Full difficulty/nation comparison, defence/retreat behavior and decision traces remain open. |

14 NUnit cases authored in a new regression suite, not compiled or executed. No new runtime or performance measurements. Original source checks and patch-context validation only. See `docs/ck/CK-0.6.7.16.61.15_AUDIT_ECONOMY_RITUALS_NAVAL_AI_CHECKPOINT.md`. No art changes, no change to benchmark thresholds, no new packages. Adventure remains deferred, HD and 0.7.0 remain gated.

Untouched findings in this audit cycle: HUD-05, HUD-06, MAP-01, MAP-02, VIS-01, VIS-02, VIS-03, QA-01.

## 0.6.7.16.61.14 — Existing Classic audit remediation III

Fixed roadmap scope unchanged. 15/28 audit findings touched (3 prepared, 12 partial, 13 untouched; no new runtime acceptance). This update changes five findings, four previously untouched.

| Finding | Current status |
|---|---|
| COM-04 | Implicit hero idle/Engage armed-target policy and concealed-idle guard; explicit orders retained. Native guard/AI and full order matrix open. |
| COM-05 | Authored land melee physical path at commitment, impact and pursuit stop; exact damage, specialities and projectile behavior open. |
| ECO-02 | Candidate WatchEye fixed integer orbit with source radius 1000 and sight 550; owner visibility refresh. Native reversal, random interval, blindness and loyalty eject threshold still open. |
| ECO-03 | Incoming-owner outpost occupants retained; foreign exit transaction preflight. Native hero-linked policy and loyalty scale/taunts open. |
| HUD-04 | Player-owned camp sheltered class/all release into ordinary unit store with camp identity association and roster/death tracking; camp sight. Return, active patrol commandeering and playtest open. |

360/360 Python tooling tests passed in 39 suites; nine new NUnit cases authored, not run. No art changes, no change to benchmark thresholds, no new roadmap packages. See `docs/ck/CK-0.6.7.16.61.14_AUDIT_COMBAT_OUTPOST_TEUTONS_CHECKPOINT.md`. Final acceptance and HD gate remain open.

## 0.6.7.16.61.13 — Existing Classic audit remediation II

Fixed roadmap scope unchanged. Previous seven audit findings remain at their .61.12 candidate statuses. Four additional findings have source changes (11/28 findings touched, none newly runtime-accepted).

| Finding | Current status |
|---|---|
| COM-01 | Standing Line attack +50% and Block typed defense +100% candidate from source descriptions; exact native formula, wing/pierce/range fields and slot readiness still open |
| COM-02 | Bounded local forward-overshoot correction; 10/25/50-member march, turns and congestion still open |
| COM-03 | Candidate nation-dependent reversible borrowed XP (Gaul 25, Roman 37); native meaning of heroarmyexpgain still open |
| SPC-03 | Separate independent cave journeys and selected hero-army plans, bounded entrance tolerance and leader cancellation guard; native holder/advance sequence, interrupted plans and exit placement still open |
| COM-04, COM-05 and remaining 15 untouched findings | No new implementation in this release; retain original audit status |

360/360 Python tooling tests passed in 39 suites; ten NUnit cases authored, not run. No changes to original art, LocalArtFix, benchmark thresholds or deferred Adventure/HD scope. See `docs/ck/CK-0.6.7.16.61.13_AUDIT_COMBAT_FORMATIONS_CAVES_CHECKPOINT.md`. C# compilation, new NUnit cases and paired playtests remain required.

## 0.6.7.16.61.12 — Existing Classic audit remediation

Original independent 28-finding audit retained in `docs/ck/CK-0.6.7.16.61.11_CLASSIC_FIDELITY_AUDIT.md` with `docs/ck/CK-0.6.7.16.61.11_AUDIT_EVIDENCE.json`; fixed package scope unchanged.

| Finding | Current status |
|---|---|
| HUD-01 | Body-based ruin LMB/PPM, original portrait and panel candidate; runtime open |
| HUD-02 | Technical ruin/camp labels and neutral diagnostics hidden in Classic; runtime open |
| HUD-03 | Ranged-wings replaces text More; remaining native context matrix open |
| HUD-04 | Neutral visible camp roster read-only; controllable Teuton identity model still missing |
| SPC-01 | Army roster preserved across ruin visit candidate; runtime open |
| SPC-02 | Same deterministic reward exposed before entry; source RNG and lifecycle open |
| ECO-01 | Outpost >100 and parallel dispatch candidate; village threshold and paired runtime open |
| Other 21 | Unchanged from independent audit |

360/360 Python tooling tests, 464 original HUD PNGs verified; nine NUnit cases authored, not compiled or executed. No new roadmap package. See `docs/ck/CK-0.6.7.16.61.12_AUDIT_HUD_RUINS_TRIBUTE_CHECKPOINT.md`.

## 0.6.7.16.61.11 — Gallic recruitment, HUD and gate acceptance fixes

Corrected Gallic arena and barracks doorway projection: 106/106 original free source points across 22 maps, versus 0/106 before. Avoid arbitrary side exits and preserve collision. Base and optional HUD exports no longer overlap; identical legacy duplicates are verified and ignored, conflicting duplicates still rejected. Gallic gate middle remains visible when lifted, without horizontal compression. Ten NUnit cases authored; 359/359 Python tooling tests passed. Unity/.NET and visual gate acceptance remain open. No new roadmap package. See `docs/ck/CK-0.6.7.16.61.11_GALLIC_EXITS_HUD_GATE_CHECKPOINT.md`.

## 0.6.7.16.61.10 — Strategic map, capture and formation acceptance fixes

Strategic short-click camera navigation no longer clears the selected army and exits the overview immediately; native architecture and walls render on the overview, with cave endpoints, linked-exit hover and own hungry-army markers. Neutral economic capture includes eligible peasants and a candidate wider authored proximity radius; owner indicators update, and accepted explicit capture requests flash the target. Idle hero threat response, local AI defence and front-rank formation pacing are revised. Nine NUnit cases authored, 358/358 Python tooling tests passed; C# compilation, playtests, map rendering cost, native formation fidelity and final benchmarks remain open. No new roadmap package, no new artwork required; LocalArtFix retained. See `docs/ck/CK-0.6.7.16.61.10_STRATEGIC_CAPTURE_FORMATION_CHECKPOINT.md`.

## Local art manager maintenance (.61.8 tooling-only fix)

The managed `fidelity` pack now stages `building-hud` before independent verification and replacement, tracks the exporter and research catalog, and includes the extension in the receipt. Existing manual exports are rebuilt on the next fidelity update. This changes neither game version nor the approved scope. Targeted pipeline regression tests and 273 original building HUD PNGs independently verified; full local-art update and Unity runtime remain owner-side checks.

## Fixed remaining Classic plan (approved by owner, 2026-12-15)

Scope is frozen; combine related packages but do not add new planned scope or treat source candidates as accepted. Runtime fixes discovered during acceptance belong to the relevant existing package, not additional roadmap packages.

| Package | Scope | State |
|---|---|---|
| 0.6.7.16.52 | Native Protection & Local Collision | Source candidate; native exactness and runtime open |
| 0.6.7.16.53 | Formations, gate throughput and congestion | Source changes; gate throughput and collision measurement open |
| 0.6.7.16.54 | Speed, smooth movement and terrain behavior | Local pace and profile regression candidate; native speed and terrain observations open |
| 0.6.7.16.55 | Movement tests, determinism and 20,000-unit performance | Tests and benchmark workloads authored; C# and performance acceptance open |
| 0.6.7.16.56 | Combat and unit behavior | Source candidate; paired combat, exact engine rules and C# acceptance open |
| 0.6.7.16.57 | Economy, settlements, production and AI | Source candidate; native economy, logistics, AI and C# acceptance open |
| 0.6.7.16.58 | In-game HUD overhaul | Townhall class stacks and roster exit in .61.5; alpha-aware building picking, exact queue-card cancellation and shared-holder assignment in .61.6; .61.7 compressed queue, HP settings, village/outpost/camp panels and strategic return focus; .61.9 live drag roster, rendered body picking, target feedback, native hero strip and playback controls; owner playtest, exact command matrix, fonts/cursors and remaining native UI acceptance open |
| 0.6.7.16.59 | Classic graphics, animation, effects and terrain | Source candidate; paired visual, native playback/blend and Unity acceptance open |
| 0.6.7.16.60 | Original map and scenario fidelity | Source candidate; unsupported owners/scripts and runtime acceptance open |
| 0.6.7.16.61 | Final performance and stability audit | Owner .61.3: all 13 workloads completed 1200 ticks within P99 budget; fixed population sustained; evidence rejected for allocation mismatch; .61.4 fixes sampling, rerun open |
| 0.6.7.16.62 | Final Classic Acceptance | Owner .61.3: managed, launcher, Unity 1597+42 passed (2 expected skips), Windows build passed; benchmark evidence rejected; .61.4 allocation fix retained; .61.5–.61.9 Townhall, production, strategic map, supply, combat, capture, gate, selection and hero HUD interaction candidates; current-version tests, benchmark and manual parity/rendering gates open |

0.7.0 Classic Complete follows only after positive acceptance of the agreed Classic core. Remastered HD remains blocked; Adventure remains deferred until the end. No additional scope is scheduled.

**0.6.7.16.61.9 — Classic Capture, Selection & Hero HUD (within existing .56/.58/.62):** Uncontested neutral villages/outposts admit eligible field presence immediately, hostile capture remains explicit; live drag selection and grouped field roster, rendered sprite bounds with bounded tolerance and visible-unit targeting priority, attack/attachment pulse, wheel hero cycling and Shift-wheel zoom, 0.5x–10x fixed-tick playback, compact numeric hero stats, thin yellow native selection ring and direct source-backed hero controls. LocalArtFix integrated; 285 extension PNGs verified. 358/358 Python tooling tests passed in 39 suites before final C# cleanup; ten new NUnit cases authored, not run; paired visual and runtime acceptance open. See `docs/ck/CK-0.6.7.16.61.9_CAPTURE_SELECTION_HERO_HUD_CHECKPOINT.md`.

**0.6.7.16.61.8 — Classic combat, capture, gates and garrison hotfix (within existing .52–.62):** Bounded committed strike reach, explicit catapult body picking and target retention, authored outpost capture perimeter and half-health capture-assault limit, cargo routing through friendly automatic gates, 250 stock recurring supply trigger, layered gate presentation, adjustable simulation playback cadence, connected arena exit/fallback and holder deselect/all-release. 356/356 Python tooling tests passed in 39 suites; twelve additional NUnit cases authored, not run; native exactness, current runtime and full acceptance open. See `docs/ck/CK-0.6.7.16.61.8_COMBAT_CAPTURE_GATE_GARRISON_CHECKPOINT.md`.

**0.6.7.16.61.7 — Classic Strategic HUD, Supply & Recruitment Hotfix (within existing .57–.62):** Backquote visible unit HP and hostile filter; single-row compressed queue and optional progress/seconds; bounded service exit when exported access is empty; flat overview with saved return focus, compact markers, footprint and ALT supply arrows; village/outpost/camp presentation; guarded recurring supply endpoints and stop; local HUD source portraits and stop-tribute exporter. 356/356 Python tooling tests passed; six new NUnit cases authored, not run; native raster/engine and runtime acceptance open. See `docs/ck/CK-0.6.7.16.61.7_STRATEGIC_HUD_SUPPLY_HOTFIX.md`.

**0.6.7.16.61.6 — Classic Townhall Picking & Recruitment Hotfix (within .57/.58/.62):** Use actual body-atlas alpha hit masks including layered centers and exclude atlas-rendered settlements from the radius fallback in tactical mode. In the native HUD, recruitment commands always enqueue when eligible; individual queue cards cancel their exact paid job using a stable token; independent services, existing prerequisites, refund arithmetic and caps retained. Right-click a held hero card with a selected stack to attach eligible occupants in stable ID order up to capacity, with shared-holder revalidation at order execution. 356/356 Python tooling tests passed in 39 suites; four NUnit cases authored, not executed. See `docs/ck/CK-0.6.7.16.61.6_TOWNHALL_RECRUITMENT_HOTFIX.md`. No new roadmap package; runtime and original UI engine parity remain open.

**0.6.7.16.61.5 — Classic Townhall Holder Hotfix (within .58/.62):** Owner reports movement now reasonably good in playtests. Original holder and entry definitions re-read; class stacks, distinct hero cards with blank empty-roster count, expanded grouped army, stable selection and explicit ground exit with preflight, confirmed field selection, accepted-entry flash. No original media, gameplay balance or acceptance-threshold changes. Two NUnit cases authored, not executed; 356/356 Python tooling tests passed in 39 suites. Native UI engine details and owner playtest open. See `docs/ck/CK-0.6.7.16.61.5_TOWNHALL_HOLDER_HOTFIX.md`. No new roadmap package.

**0.6.7.16.61.4 — Acceptance Allocation Counter Hotfix (within .61–.62):** Owner .61.3 final run 20261215-190725-153628000: managed, launcher, Unity and fresh Windows build passed; all thirteen workloads completed 1200 ticks with P99 9.26–25.99 ms, fixed populations sustained, observable repeat matched, all benchmark evidence rejected for intermediate allocation estimate exceeding precise total. Consistent precise allocation sampling outside timed ticks; population diagnostic distinguishes fixed requirement from natural gameplay observation; no relaxed checks. 356/356 Python tooling tests passed in 39 suites. No .NET/Unity execution here; rerun with current version required. See `docs/ck/CK-0.6.7.16.61.4_ACCEPTANCE_ALLOCATION_HOTFIX.md`. Manual acceptance and 0.7.0 gate remain open.

**0.6.7.16.61.3 — Acceptance Smoke Test Restoration (within .61–.62):** Owner .61.2 run: managed and launcher passed; Unity blocked by CS1513 in truncated PlayMode test. Restore eleven methods and closing scopes byte-for-byte from .61.1, preserving .61.2 lighting fix. All 13 UnityTest methods present, seven changed C# files lexically balanced, 53/53 targeted Python tooling tests passed; no C# or Unity rerun. See `docs/ck/CK-0.6.7.16.61.3_ACCEPTANCE_SMOKE_RESTORE.md`. Fixed plan unchanged.

**0.6.7.16.61.2 — Acceptance Runtime Regression Hotfix (within .61–.62):** Owner Windows run 20261215-185129-885588000: Unity compilation succeeded; EditMode 1590 passed, 7 failed, 2 expected skips; PlayMode 40 passed, 2 failed; launcher passed; managed failed (full log absent). Explicit rounded half-open HUD hit bounds; repair polling, stable-ID corridor, Euclidean speed, optional warning and isolated additive scene test corrections. 58/58 targeted Python tooling checks, 486 independent float32 boundary samples; no actual C# rerun here. See `docs/ck/CK-0.6.7.16.61.2_ACCEPTANCE_RUNTIME_HOTFIX.md`. Existing acceptance and scope unchanged; 0.7.0 remains blocked.

**0.6.7.16.61.1 — Acceptance Compile Hotfix (within .61–.62):** Owner Windows run 20261215-183741-138532800: managed failed (log not supplied), player launcher passed, Unity EditMode/PlayMode compilation blocked by five CS1503 diagnostics. Correct two void recruitment assertions and integer roster containment assertion without weakening test checks. 35/35 targeted Python acceptance tooling checks passed; no actual C# compilation or Unity execution here. Rerun required. See `docs/ck/CK-0.6.7.16.61.1_ACCEPTANCE_COMPILE_HOTFIX.md`. No new roadmap scope.

**0.6.7.16.61 — Final Performance & Stability Audit:** Owner-only fog fast path and sparse direct-share masks; merged managed benchmark population scans; versioned evidence, shared strict report validation and atomic summary writes; strict planned-job checks. 354/354 Python tests in 39 suites; 8,960 independent mask cases; three NUnit cases authored, not run. Actual `--final` attempted: sixteen required and one optional job blocked by unavailable .NET execution; no measured performance, C# or Unity acceptance. 0.6.7.16.62 remains open; 0.7.0 not released. See `docs/ck/CK-0.6.7.16.61_FINAL_PERFORMANCE_CHECKPOINT.md`.

**0.6.7.16.60 — Original Maps & Scenarios:** A01/A05: all 22 source BFHP hashes match the existing admission inventory; fresh export and validation of 550 payloads, 132 grids, 13,667 objects and 1,164 settlements. Reject scenario/assembly envelope mismatch, align economic settlement admission with actual runtime classes, show source fog flags separately. Atomic initial ordinary owned-unit inventory with item-adjusted health; prefilled source decorative holders and mapped ordinary bags through existing ground-item interface. Eight NUnit cases authored, not executed; 351/351 Python tooling tests passed in 39 suites. Native disabled owner/AI/exploration/score/holder semantics and runtime verification remain open; no new map admissions or source-media changes. See `docs/ck/CK-0.6.7.16.60_ORIGINAL_MAPS_SCENARIOS_CHECKPOINT.md`. Next fixed package 0.6.7.16.61.

**0.6.7.16.59 — Classic Graphics, Animation, Effects & Terrain:** Re-audited original terrain and animation (22 maps, 56 masks, 43 seasonal aliases, 168 vegetation rows, 62 effect crops). Bound observed movement to the existing presentation-only speed allowance; reset discontinuities, prevent water-step emissions from stale samples, interpolate resident visible field units including ship/flying bodies and aligned shadows. Shared elapsed-interval projectile interpolation for native sprites and siege fallback. Generated water coverage normalization and explicit large-lattice boundary clamp; no native transition equation, original media, LocalClassicArt or simulation changes. Twenty NUnit cases authored, not executed; 351/351 Python tooling tests passed in 39 suites (two added). See `docs/ck/CK-0.6.7.16.59_CLASSIC_GRAPHICS_CHECKPOINT.md`. Fixed plan unchanged; visual acceptance remains open.

**0.6.7.16.58 — Classic HUD Rework:** Centered source-size selected-unit command groups with shared semantic hit geometry, compact native selection data, context-safe targeting/cancellation, localized hints and wrapped fallback buttons. No new gameplay commands, no source media or LocalClassicArt changes. See `docs/ck/CK-0.6.7.16.58_CLASSIC_HUD_REWORK_CHECKPOINT.md`. 349/349 Python tooling tests passed; twelve NUnit cases authored, not executed; native ordering and full visual acceptance remain open. Fixed plan unchanged.

**0.6.7.16.57 — Economy, Settlements, Production & AI:** Independent difficulty-profile economic cadence; reachable village food supply and conservative full-village drain; source reserve and purchase thresholds; idle local recruitment selection, all-owned-stronghold release and field defence; hero recruitment capacity pause and preflight physical tribute dispatch. Eleven NUnit cases authored, 349/349 Python tooling tests passed in 39 suites, no C# execution. Native economic and AI exactness and runtime acceptance remain open. See `docs/ck/CK-0.6.7.16.57_ECONOMY_SETTLEMENTS_PRODUCTION_AI_CHECKPOINT.md`.

**0.6.7.16.56 — Combat & Unit Behaviour:** Source-backed ordinary attack-to-engage continuation, melee building assault interruption/resume, concealed guard restraint, passive unit attack approaches, hostile training interruption, reciprocal external-damage cancellation and attributable hostile hero-threat updates. Source archive scripts re-read; 13 NUnit cases authored, 349 Python tooling tests passed in 39 suites. Native engine target weights, exact damage/formation modifiers, timing, other unverified combat rules and runtime acceptance remain open. No scope expansion. See `docs/ck/CK-0.6.7.16.56_COMBAT_UNIT_BEHAVIOR_CHECKPOINT.md`.

**0.6.7.16.52–0.6.7.16.55 — Combined Classic Movement Rework IX–XII:** Source candidate: full-army independent protection fallback for free field units (no roster slot), explicit order cancellation, commander sight engagement and offset refresh; aligned traffic waits before overtaking and opposing traffic prefers a consistent relative side; formation pace only slows for nearby trailing members and near-slot followers respect local march pace. Explicit terrain profiles retained; native speeds/terrain unmodified. Regression tests and isolated Classic traffic benchmark workloads for 5k/10k/20k prepared. 349/349 Python tooling tests passed in 39 suites; no C# runtime, native paired comparison, or performance acceptance. See `docs/ck/CK-0.6.7.16.55_MOVEMENT_REWORK_CHECKPOINT.md`.

**0.6.7.16.51 — Classic Movement Rework VIII (Native Pathfinding & Combat Fidelity):** Bounded physical-route proof for hero attack staging, target-side staging fallback, one shared commander-distance ranking for visible army targets, physical-region attachment admission, cancelled transfer follow restoration, reduced redundant pending-attachment passes, and conditional gate graph reuse across unchanged topology/eligibility/ownership. 349/349 Python tooling tests passed in 39 suites. Six new NUnit cases authored and two existing parameterized cases extended, not executed. Exact native PathTo and target weighting, teleport/Protect, collision throughput and full-world runtime remain open. See `docs/ck/CK-0.6.7.16.51_MOVEMENT_REWORK_CHECKPOINT.md`.

**0.6.7.16.50 — Classic Movement Rework VII (Native Command Lifecycle & Army Membership):** Pending distance/holder-based attachment, ordinary owned-garrison army entry and membership preservation, contextual SmartMove/Sneak/Engage/Retreat candidate with source thresholds, stable army sight target capture. Six NUnit cases authored, 349 Python tooling tests passed, no C# execution. Native teleport/Protect, full damage-source timing and paired movement acceptance remain open. See `docs/ck/CK-0.6.7.16.50_MOVEMENT_REWORK_CHECKPOINT.md`.

**0.6.7.16.49 — Classic Movement Rework VI (Combat Movement & Navigation Stabilization):** Staged hero approach, explicit ranged/commander targets and autonomous melee engagement, approximate shared squad sight and armed advance filtering, standing anchors, compact idle reassembly and late follower tracking. Source packs reopened; 349 tooling tests passed, 16 NUnit cases authored, no C# execution. Native attack path distance, retreat/sneak and attachment admission remain open. See `docs/ck/CK-0.6.7.16.49_MOVEMENT_REWORK_CHECKPOINT.md`.

**0.6.7.16.48 — Classic Movement Rework V (Formation Physics & Navigation Fidelity):** Inherited class-specific formation radii, separate physical clearance, compact target reservations, whole-step soft collision detection and commander-centered tactical reassembly. Original water evidence refreshed without speculative speed changes. No native parity or runtime acceptance claimed. See `docs/ck/CK-0.6.7.16.48_MOVEMENT_REWORK_CHECKPOINT.md`.

**0.6.7.16.47 — Classic Movement Rework IV (Traffic & Pathfinding):** Goal-aligned descending portal lanes, retained safe waypoints, parallel conditional gate alternatives, forward spacing for aligned traffic, bounded soft yielding and role-compatible post-combat reassembly. Candidate only; no native SPF or collision parity claimed. See `docs/ck/CK-0.6.7.16.47_MOVEMENT_REWORK_CHECKPOINT.md`.

**0.6.7.16.46 — Classic Movement Rework III:** Connected target-region reservation, deterministic slot reassignment, gradual route-heading rotation, independent fallback near obstructed formation slots, gentler steering and walking-facing stabilization. Candidate implementation only; exact original motion and congestion still require runtime evidence. See `docs/ck/CK-0.6.7.16.46_MOVEMENT_REWORK_CHECKPOINT.md`.

**0.6.7.16.45 — Classic Movement Rework II (priority before further HUD work):** Candidate Euclidean movement, independent tactical selections, moving hero formations, per-class soft land steering and consecutive-tick visual interpolation. Native class scales retained; no claim of engine identity. See `docs/ck/CK-0.6.7.16.45_MOVEMENT_REWORK_CHECKPOINT.md`.

**0.6.7.16.44 — Classic Movement Rework I:** Native script/configuration audit and 22-map pass-grid review. Candidate changes to conditional gate routing, land shallows, ordinary group orders and bounded waypoint smoothing. No claim of original engine implementation parity. See `docs/ck/CK-0.6.7.16.44_MOVEMENT_REWORK_CHECKPOINT.md`.

| Movement closeout | State | Remaining acceptance |
|---|---|---|
| M01 Automatic gates | Candidate implemented | Parallel shortest-gate-count approaches retained; reverse gate fields reused across unchanged eligibility, physical topology and exclusive claim revision; one-click passage, multiple gates, hostile presence, manual closure, occupied exits and throughput require playtests |
| M02 Route steering | Candidate partial | Euclidean kernel, bounded smoothing, retained safe waypoints and goal-aligned descending hierarchy portals; bounded hero attack path-length proof and target-side staging added; original absolute speeds, individual turning, native PathTo and native SPF require runtime comparison |
| M03 Terrain traversal | Candidate land mask | Original shallow/deep definitions verified in earlier candidate; explicit terrain speed profile regression authored; crossing tests, naval shallows, slopes and native speed rules open |
| M04 Ordinary selection | Candidate advanced | Independent orders, connected slots, cost-improving reassignment, compact physical-radius fallback and shared safe rally points implemented; live redirection, dense target overlap and mixed-size placement require runtime validation |
| M05 Hero formations | Candidate advanced | Moving-slot catch-up, gradual waypoint-oriented rotation, compatible role reassignment and safe independent fallback implemented; class radii verified and applied with separate physical clearance, compact march fallback, and commander-centered post-combat reassembly with queued-order priority; staged unit-target approach, ranged/engage split, shared sight, standing anchors and late follower tracking added; distance/owned-holder-based pending admission, normal army holder membership, source-inspired smart move/retreat/sneak/engage phases added; physical admission guard, cancelled-transfer follow restoration and consistent army-target rank added; independent full-army Protect candidate and local catch-up/pace added; native radius/offset interpretation, narrow-gate throughput, exact attack path distance, teleport, exact Protect, full attack timing and combat behavior remain open |
| M06 Local collision | Candidate partial | Bounded soft steering with reference class radii, forward step reduction for aligned traffic, lateral alternatives and deterministic periodic soft release; whole-step disk checks and nearest known blocker added; aligned waiting and opposing relative-side preference added; actual opposing-column throughput, native yielding, congestion and overlap semantics remain open |
| M07 Movement fidelity | Candidate partial | Consecutive-tick interpolation, walking-facing stabilization and renewed source combat script and command lifecycle audit; native turn timing, paired observations, Managed/Burst/ECS and Unity tests remain open |
| M08 Scale | Open | Army-wide sight search and observer-query counters exposed; bounded route probe, reduced attachment passes, cross-tick gate-field reuse; 5k/10k/20k isolated Classic traffic determinism tests and benchmark variants authored; full-world gameplay and rendering benchmarks, determinism execution and allocation review still open |

The full in-game HUD overhaul is postponed until movement behaviour is playable. Existing Classic release and Remastered HD gates remain unchanged.

**0.6.7.16.43.3 — Classic Production & Cancellation:** H01/H02/H03, A04, 0.6.6 — Actual service-building recruitment origin; bounded arena exit fallback when no authored candidate is available; preserve the source-backed direct holder fallback for genuinely unavailable barracks/temple exits. Command-specific countdown, queued count and progress; deterministic cancellation for recruitment, research, timed tavern actions, ship construction and repairs. Existing art unchanged; source refund proportions and exact original exit semantics require confirmation. Regression tests prepared; Unity/.NET and manual acceptance remain open. See `docs/ck/CK-0.6.7.16.43.3_CLASSIC_PRODUCTION_CHECKPOINT.md`.

**0.6.7.16.43.2 — Contextual Classic Building HUD:** H01/H02/H03/H04/H06 — Empty Classic top strip; contextual centered building commands and compact selected-building statistics; native rendered body picking and highlight; no service switching from the town hall. Existing simulation validation remains authoritative. Optional original command-icon extraction is local only. Runtime and fidelity acceptance remain open. See `docs/ck/CK-0.6.7.16.43.2_CONTEXTUAL_BUILDING_HUD_CHECKPOINT.md`.

**0.6.7.16.43.1 — Centered Classic Empty HUD:** H01/H02/H06 — Center the nine native no-selection icons as a single group, preserving source dimensions, spacing, order and command availability. The shared layout supplies draw, tooltip and hit geometry; contextual commands and the remaining HUD are unchanged. Extend existing EditMode geometry assertions and add both screenshot sizes. Runtime visual and input confirmation remains open. See `docs/ck/CK-0.6.7.16.43.1_CENTERED_EMPTY_HUD_CHECKPOINT.md`.

**0.6.7.16.43 — Classic Frontend Consolidation:** H01/H02/H05/H06 — Shared illustrated Classic frontend for the offline screens, with responsive framed sections, ornamental action buttons and the existing menu soundtrack. Random-map setup groups world settings and participant rows; native-map setup shows declared source slots, map overview and a single start action, with technical layers in a collapsed foldout. Settings group graphics, sound, input and language, preserving draft/save/cancel behavior. Profiles show real recorded statistics for the highlighted identity and retain explicit active-profile mutations. Controls and credits are categorized; pause, confirmation and in-match settings retain the battlefield overlay. Added three 4:3 resolution presets (1024x768, 1280x960, 1600x1200). No new gameplay, save-game, multiplayer, Adventure or scenario admission semantics. Source implementation complete for this package; Unity layout, focus, audio continuity and 4:3 runtime validation remain open. See `docs/ck/CK-0.6.7.16.43_CLASSIC_FRONTEND_CHECKPOINT.md`.

**0.6.7.16.42 — Cinematic Main Menu:** H01/H05/H06: full-screen original illustrated main menu with independent UI Toolkit controls, profile panel, retained navigation, translated controls, animated mist/glow/motes and a reduced-motion preference. Audio/0.6.10: original bundled menu soundtrack, dedicated volume/mute, lifecycle isolation from gameplay. Local profiles now persist recorded outcomes and simulation time, with no fabricated rank or historical statistics. This is a frontend improvement, not a new fidelity acceptance or playable scenario. Original-map start from 0.6.7.16.41 is preserved; Adventure, multiplayer, load and editor remain unavailable. New PlayMode tests prepared for imported assets, audio lifetime, profile migration and statistics. See `docs/ck/CK-0.6.7.16.42_CINEMATIC_MAIN_MENU_CHECKPOINT.md`.

**0.6.7.16.41 — Unified Native Map Start:** A02/A05/H01: the authored-map menu exposes a single Start action. It composes the reviewed baseline with locally available, source-validated gate, access and water/port packs in that order. A missing or rejected optional pack leaves the last validated plan intact and is reported alongside the active feature status. No unreviewed scenario is admitted; blocked scenarios retain a disabled Start with an explanation. Explicit experimental scenario policies remain opt-in in a collapsed advanced section; local player selection and fog settings are retained. The load screen no longer labels the combined match a gate-only experiment. The existing frontend PlayMode test now checks a single Start action with or without a catalog, label changes when selecting a different map, and no match on browsing. LocalClassicArt and gameplay rules are unchanged; automatic use of the access pack retains its existing stricter access semantics. Scenario admission remains eight standard and six experimental metadata candidates, eight blocked; no new native fidelity or runtime acceptance claimed. See `docs/ck/CK-0.6.7.16.41_UNIFIED_NATIVE_MAP_START_CHECKPOINT.md`.

**0.6.7.16.40 — Classic Native Gameplay & Scenario Playtest:** A02/A05/H01/H02: authored map selection retains the map, local slot and optional policies when returning to the menu; diagnostic layer image failures no longer veto independently admitted plans, and the slot selector remains available for validated metadata even when the current slot cannot start. Explicit fog-of-war preview option survives restart; default remains off. A01/A05/U01/T03: retain the exact authored position when walkable, otherwise reconcile an inverted-axis boundary with its own free source cell (no terrain mutation or arbitrary military relocation); apply to authored land/water units and independent guards, prefer it before the existing bounded wildlife fallback. Offline scan of all 22 verified source maps found one applicable existing wildlife correction (X marks the spot, Deer #20, owner 15); no claim of newly recovered military units. A03/A04/H01: ordinary authored garrison entry now chooses a bounded statically connected approach when the center is blocked, requires arrival in the free target cell, and can retry a blocked target; explicit access pack mode remains fail-closed. Recruitment chooses the declared exit nearest the requested formation point. Native gate panels now check independent guards and outside Teuton patrols/raiders; generated gates also protect outside camp troops. 349 existing Python cases passed before final packaging; nine NUnit cases authored (eight EditMode, one PlayMode), not executed here. No new map admission, native scripts, art packs, source pass bits, calibration, or asset export changed. No Unity/.NET available; current candidate and all formal visual gates remain open. Owner-reported V01/--final pass remains historical 0.6.7.16.32.3. See the candidate gameplay verification guide. See `docs/ck/CK-0.6.7.16.40_NATIVE_GAMEPLAY_PLAYTEST_CHECKPOINT.md`.

**0.6.7.16.39 — Classic Final Visual Fidelity Review:** A01/A02/A05/V02: re-reviewed all 36 roadmap gates using existing implementation entry points and recorded evidence; 21 mixed gaps, five measurement-first, eight verification-first, A06 deferred and V05 reconciliation (action categories, not completion percentages). Rehashed all 22 previously extracted original strategic BFHPs against both admission inventories; all matched. All 148 partial command representative paths exist; two Adventure commands deferred. The 45-case matrix now distinguishes eight strict, six experimental and eight blocked metadata candidates instead of fourteen blocked; no admission rules changed. F8 schema-4 captures include computer-only preview participant count; current authored pairs require the count and six scenario flags, record actual enabled flags and reject a count inconsistent with an admitted metadata profile. 349/349 Python tests in 39 suites passed; Unity/.NET unavailable, no C# execution. All 36 formal current-candidate gates remain open (29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open). Owner V01 and --final pass remains historical 0.6.7.16.32.3. No LocalClassicArt, native game mechanics or renderer calibration changed. HD remains blocked. See `docs/ck/CK-0.6.7.16.39_FINAL_VISUAL_FIDELITY_REVIEW.md` for all 36 gates, map profiles and closeout sequence.

**0.6.7.16.38 — Classic Native Terrain & Architecture Closeout:** C02/A03/A04/A05/T03: local architecture streaming now computes a conservative projected overhang from the actual body and independent shadow crop dimensions, source offsets and each atlas scale, including loaded optional preview packs. The shared chunk snapshot admits a guard band beyond the normal frustum bounds and prioritizes normally visible chunks before guard-band-only chunks; cache invalidation covers preview scale changes without changing physical bounds or build/eviction budgets. Tactical settlement viewport culling also covers independent center layers and shadow crops that exceed the composite body. Fog/ownership and resident-anchor requirements remain unchanged. Strategic mode and packaged fallback art retain the previous envelope. No source media, LocalClassicArt, terrain transition or shoreline equations, gate panel/shadow semantics, camera calibration, simulation or navigation changed. 348/348 existing Python tests across 39 suites passed; seven new EditMode cases authored (three crop radius, one guard-band priority/invalidation, three invalid radius), not executed; Unity/.NET unavailable. The extra guard-band chunks can increase terrain and sprite submission work and require V03 profiling. V01 and --final remain passed only on the owner-reported 0.6.7.16.32.3 baseline. All 36 formal current-candidate gates remain open; 29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open. 148 partial core command implementations, zero missing, two Adventure deferred. Exact native terrain masks, shoreline, shadow/gate animations and occlusion remain open. HD remains blocked.

**0.6.7.16.37 — Classic Terrain, Camera & Architecture Fidelity:** C01/C02: clip ground-command rays to the intersection of the playable X/Z footprint and existing terrain height slab before converting endpoints to lattice indices; use double precision for slab intersection and retain both neighboring triangles at lower grid boundaries. Native and generated triangulation, water height and gameplay navigation remain unchanged. An explicit wheel order at a clamped tactical zoom now clears the previous resize-density reference even if the zoom cannot move, so a later resolution change respects the latest user choice. A03/A05: tactical settlement cards and their HUD labels wait for the anchor's terrain chunk to be resident and visible, consistent with the native decoration path; native village labels share the same body lift as their sprites. T03: the static, motion, vegetation and wreck paths share the same exploration predicate, including visible-only objects. No source textures, blend equations, gate animations, native camera calibration, simulation or LocalClassicArt changed. 348/348 existing Python tests across 39 suites passed; 16 new NUnit cases authored (8 projection, 2 camera, 6 decoration), not executed; Unity/.NET unavailable. V01 and --final remain passed only on the owner-reported 0.6.7.16.32.3 baseline. All 36 formal current-candidate gates remain open; 29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open. 148 partial core command implementations, zero missing, two Adventure deferred. Exact native terrain transitions/shoreline, camera calibration, large sprite culling at chunk edges, gate animation/occlusion and runtime fidelity remain open. HD remains blocked.

**0.6.7.16.36 — Classic Maps, Architecture & World Fidelity:** A01/A02/A03/A05: map exporter and verifier now preflight original object IDs, class names, inclusive coordinates, signed Int32 attributes, settlement identity/hierarchy and XML size, before creating a catalog that the runtime cannot parse. The original 22 strategic BFHPs from CK_RageOfWar.rar were independently extracted and re-exported to a temporary catalog: 550 payloads, 132 grids, 13,667 objects and 1,164 settlement records verified; all passed. A04/A05: source service classes now select all 12 exact architecture slots, rather than the founding civilization of the enclosing settlement; The fall of Avalon contains GDruidHouse (source object 710, settlement 1, RTownhall). The same source map has 576 mixed-style wall/gate/tower records; fallback fortification art now preserves the source class civilization (directional atlas already used exact slots). Only a bound primary village center can override a settlement's native body, not another member object. C02/T03: native decoration, village label, shadow, motion, vegetation, wreck and fish crops use their own pack scale with the existing visual scale; current exporters all declare 44 px/world-unit, so this is a consistency guard, not new camera calibration. No source media, LocalClassicArt, map admission, gameplay or static collision bits changed. 348/348 Python tests across 39 suites passed. 25 NUnit cases authored (24 architecture cases and one managed-compatible primary-center case), not executed; Unity/.NET unavailable. V01 and --final remain passed only on the owner-reported 0.6.7.16.32.3 baseline. All 36 formal current-candidate gates remain open; 29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open. 148 partial core command implementations, zero missing, two Adventure deferred. Exact gate animation/static collision ownership, terrain transitions, vegetation playback, camera calibration, map admission and runtime fidelity remain open. HD remains blocked.

**0.6.7.16.35 — Classic HUD & Environment Consolidation:** H01/H02/H05/H06: focus loss and regain cancel world/minimap gestures, armed commands and stale tooltips; short selections ending over opaque HUD or outside the viewport no longer pick through it, and deliberate clamped marquee selection retains the existing eight-pixel threshold. H03: read food and real class capacities from the owned commander and currently controllable attached roster, not the current selection; no supply rules changed. H04: add fog-filtered visible living deployed Teuton troop markers (neutral tint for uprising troops) independently of camp visibility; settlement markers take precedence over moving troops at the same pixel. T02: scale the bounded presentation clock before wrapping water animation frames, preserving provisional 5 FPS; independent float32 check of 72,000 simulation samples found 7,195 delayed boundaries in the old formula and zero mismatches in the new one. T04/V04: defer ambient setting capture until the match scene is active, avoid changing the active menu during additive setup, refresh ambient light on activation and make precipitation resource disposal idempotent and constructor-failure-safe. No source media, LocalClassicArt, map admission, damage, pathfinding or simulation cadence changes. 346/346 Python tests across 39 suites passed; 23 additional EditMode cases (including one managed-compatible roster case) and one PlayMode test authored, not run; Unity/.NET unavailable. V01 remains passed only on owner-reported 0.6.7.16.32.3; no new candidate logs supplied. All 36 formal current-candidate gates remain open; 29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open. 148 partially implemented core commands, zero missing, two Adventure deferred. Exact native minimap troop marker behavior, hero-food averaging semantics, water cadence, terrain transitions, vegetation timing and weather/lighting behavior remain unverified. HD remains blocked.

**0.6.7.16.34 — Classic Units, Animations & Combat Effects:** U01/U02/U04/U06/E03/E04: non-legacy unit attack playback now derives phase from the authoritative windup/recovery countdown rather than the first rendered frame; structure attacks retain their explicit start and legacy units their existing observation policy. Runtime and comparison gallery share the repeat policy for active heal/teach, ritual and taunt clips; unsupported transitions and one-shot effects are not looped. When a requested native movement/attack clip is unavailable, the renderer attempts the same identity's idle (and a base-hero idle if necessary) with a stable idle phase before generic fallback. Secondary reflection timelines must also share source pixel scale; matched frames still use the same body/shadow index. Visible mage actions pre-request their effect atlas and built visible catapults pre-request stone, shadow and explosion atlases, within existing budgets; this is best-effort streaming, not a guarantee of first-frame availability. Construction frame selection uses bounded long arithmetic and handles invalid maximum health. No simulation timing, damage, pathfinding, media or map admission changes. 346/346 Python tests across 39 suites passed; 32 new parameterized NUnit cases plus an extended reflection compatibility assertion authored, not executed. Unity/.NET unavailable. V01 was passed on owner-reported 0.6.7.16.32.3; neither 0.6.7.16.33 nor this candidate has a new owner test report. All 36 formal current-candidate gates remain open; C03 complete offline, A06 deferred, 148 partial core command implementations, 0 missing and 2 Adventure deferred. Native flight/launch, missing shadows, bird transitions, reflection occlusion, ambient triggers and exact blend remain unresolved; HD remains blocked.

**0.6.7.16.33 — Classic Casualty Presentation & Rendering Diagnostics:** Owner-reported Windows baseline 0.6.7.16.32.3: tests-only run 20261214-211655-094259600 passed managed, player launcher, EditMode 1291 passed / 0 failed / 2 expected skips, and PlayMode 36 passed / 0 failed; owner subsequently confirmed the full --final run passed. Full raw logs and benchmark timings were not supplied. V01 is passed for that baseline; rerun required for this new candidate. U03/E06/V03: a field-death event already visible at retirement could be lost if sight expired before the renderer copied it, because the old current-visibility filter discarded the event while the renderer advanced its tick cursor. The renderer now consumes a separate observed-only history and retains obscured observations without loading art until sight returns. Never-observed deaths and concealed enemy deaths are still excluded; the current-sight query and render-time fog checks remain unchanged. Expired loaded clips are rejected before corpse admission; bounded renderer admission losses and independent Teuton history overflow are now counted. F8 combines simulation history, neutral history and renderer admission loss counters; the schema-2 rendering benchmark records corpse sprites and dropped casualty events per frame. The reviewer requires the new counters and reports nonzero loss; older schema-1 benchmark reports cannot certify this candidate. Direct prototype setup and checked-in PlayerSettings now use the canonical repository version for benchmark provenance. 346/346 Python tests across 39 suites passed; two new NUnit regression cases authored but not executed here. No C# compiler or Unity available in delivery environment. No original media, gameplay damage, native mechanics, source passability or map admission changes. V02, V03 full-render, V04 complete lifecycle/memory and V05 remain open; 148 partial core command implementations, zero missing, two Adventure deferred. No HD work.

**0.6.7.16.32.3 — Headless NUnit Acceptance Hotfix:** Windows acceptance run 20261214-210443-174547200 on 0.6.7.16.32.2: managed and player-launcher passed; EditMode 1291 passed, 0 failed, 2 skipped, root Skipped:Ignored; PlayMode 34 passed, 0 failed. The launcher intentionally uses -nographics in EditMode. Source identifies two conditional atlas skips (MatchesUnityPngDecoder and R8Upload); the supplied summary does not name the skipped cases, so the exact identities are still to be confirmed from fresh XML. Launcher, runner and final review now allow only these exact headless Ignored cases with matching reasons, require consistent totals and case identities, reject unexpected skips, inconclusive outcomes, and suite failures, and require both named graphics atlas counterparts to pass in PlayMode whenever headless skips occur. Two graphics-enabled PlayMode cases were added to test native PNG decoding and R8 upload/CPU readability; a missing GPU or unsupported R8 is explicitly a failure of these acceptance checks. No production rendering, art, gameplay or minimum count changes. Offline Python regression tests: 344/344 across 39 suites; actual Unity/.NET compilation and rerun are not available in the delivery environment. V01 is pending rerun; V02–V05 remain open; no HD work.

**0.6.7.16.32.2 — Atlas Test Hotfix:** The user-reported Windows V01 rerun on 0.6.7.16.32.1 passed managed and player-launcher tests, with Unity EditMode 1290/1291 and PlayMode 34/34. The only reported failure, AtlasFramesAreDisjoint, used a bottom-origin grid although generate-classic-units.py packs from the top of a 2048x4096 atlas with 96-pixel cells (4096 mod 96 = 64). The revised test converts UV bounds to top-origin pixel coordinates, checks the exact expected row and column, unique cells, half-texel inset on all four edges and atlas bounds for all 640 frames. Runtime UV generation, original/local art and gameplay are unchanged. Independent float32 geometry checks passed for all 640 frames against the existing atlas dimensions. The pasted diagnostics JSON references the older 204411 run, not the latest 205711 run. Unity/.NET are not installed in the delivery environment, so the corrected NUnit case must be rerun on Windows. V01 remains open; V02–V05 and the HD gate are unchanged.

**0.6.7.16.32.1 — V01 Acceptance Hotfix:** V01 hotfix for the reported Windows acceptance run: managed tests 690/691 passed; player-launcher tests passed; both Unity XML reports absent. AuthoredCaptureUsesFreeApproach now uses the interior of the authored 16-unit pass cell, avoiding the inverted-Y boundary ambiguity, and explicitly asserts the static blocked cell; all original capture assertions remain. The acceptance runner includes bounded editor/launcher log excerpts in failed Unity diagnostics, including startup and compiler errors, without relaxing NUnit requirements. 342/342 offline Python tests across 39 suites passed. C# and Unity were not available locally; the actual Unity startup failure remains undiagnosed until the editor/launcher logs are supplied. No runtime gate closed, no changes to navigation or original art.

**0.6.7.16.32 — Classic Acceptance & Fidelity Closeout:** V01–V04 source/evidence hardening: the runner and final reviewer now cross-check individual NUnit case identities and result totals rather than trusting aggregate counts alone. Visual review rejects byte-identical copied screenshot or motion pairs; independent capture is still a manual responsibility. The full-render reviewer flags missing CPU/GPU timing samples, missing local sprite submissions in sampled frames, and impossible local/total sprite counts; these are conservative evidence-quality checks, not native performance thresholds. ClassicSpriteArmyRenderer, ChunkVegetationRenderer and StrategicArmyRenderer clean up acquired resources after constructor failure and guard repeated disposal; sprite cleanup uses finally to release remaining resources if a cache throws. One PlayMode regression for strategic renderer ownership/repeated disposal authored, not run. 340/340 offline Python tests across 39 suites passed. No Unity/.NET compilation, actual renderer failure injection, current paired runtime evidence or 20k full-render benchmark available. No authoritative gameplay, original art, map admission or gameplay constants changed. 148 partial core commands, zero missing, two Adventure deferred; no gate closed, HD blocked.

**0.6.7.16.31 — Classic Lifecycle & Runtime Consolidation:** V04 lifecycle source corrections: full prototype startup and standalone restart now share terminal cleanup on failure. Generated presentation objects live under an owned root, allowing component-only removal without touching unrelated children; terminal cleanup detaches each disposable before release and continues after subsystem disposal exceptions. Generated terrain meshes are tracked independently of GameObject destruction order, including failed builds and cache eviction; borrowed meshes are not destroyed. HUD and fog constructors release their allocated resources on initialization failure. The frontend rejects missing, duplicate or inactive prototypes, captures configuration/activation errors, disables invalid candidates and unloads the failed owned scene while retaining diagnostics. 337/337 Python tests passed across 39 suites; one new PlayMode test and one expanded frontend PlayMode test authored, not executed. No Unity/.NET compilation, actual scene lifecycle, shader or paired runtime acceptance and 20k benchmark available. No original media, gameplay constants or map admission changes; 148 partial core commands, zero missing, two Adventure deferred. No acceptance gate closed; Adventure deferred and Remastered HD blocked.

**0.6.7.16.30 — Classic Gameplay & Visual Acceptance:** V04 lifecycle source corrections: standalone restarts stop old audio, retire the old simulation, preserve fog-edge and world-effect previews, rebuild the match-bound renderers and minimap, restore the original initial camera focus and suppress the initiating pointer frame. A failed rebuild disables the prototype with a diagnostic instead of continuing on a disposed match. Disabling the view stops audio/music, clears transient pointer and camera input and resets the tick accumulator; Update rechecks readiness and pause after input dispatch. The audio pack owns only a listener it creates, detaches completed PCM references before LRU admission, and supports idempotent disposal and an isolated loader root. Mist presentation now requires at least one living field contributor at its center; no authoritative ritual cost, timing, damage, or native semantics changed. 337/337 Python tests passed across 39 suites; three NUnit cases authored (one EditMode, two PlayMode), not executed. Unity/.NET compilation, actual audio/graphics, frontend scene unload/reload and paired original runtime comparison remain unverified. No changes to original art, native map admission or gameplay constants. 148 partial core commands, zero missing, two Adventure deferred; no acceptance gate closed. Adventure deferred; Remastered HD blocked.

**0.6.7.16.29 — Classic Runtime & Fidelity Consolidation:** Ordinary Teuton patrols share the existing free-exit and bounded navigation logic with disaster troops, departing and returning through a walkable point without clearing source collision bits. Sheltered troops return to the same roster. Independent attacks and player retaliation respect current land collision; stationary authored guards select a directly reachable target, and raiders prefer a directly reachable in-range enemy. Neutral projectiles are emitted only when both shooter and target are visible to the local observer. The existing bounded audio queue carries attack/death roles for Teuton patrols and raiders, authored guards (exact source class), and hunting wolves; player retaliation also records its committed attack. Optional local bindings, fog, viewport and existing playback limits remain in force. The acceptance reviewer rejects incomplete/inconsistent NUnit totals, failed cases and suite failures, and shares the runner's minimum counts. 337/337 Python tests across 39 suites passed in-process; four NUnit cases authored, not executed. Unity/.NET compilation, actual movement/combat/audio, paired runtime evidence and 20k full-render benchmarks remain unavailable. The collision/line-of-fire rule is a conservative candidate, not decoded native ranged behavior. Starvation and Teuton Uprising constants/semantics remain provisional; 148 partial core commands, zero missing, two Adventure deferred. No art pack changes, map admission unchanged, no acceptance gate closed; Adventure deferred and HD blocked.

**0.6.7.16.28 — Classic Teuton Uprising:** Teuton Uprising is an executable, explicitly provisional Stonehenge ritual. Original source confirms ten mages, 300 seconds, a no-tents prerequisite, cancellation when all contributors are gone, and a single native TeutonDisaster call at the deadline before the surviving mages are sacrificed. The manual describes a horde from every tent; the source constant TeutonDisasterCount=20 does not reveal its scope. This candidate creates up to 20 living independent neutral raiders per tent (including captured tents), tops up rather than stacks repeated waves, and preserves normal patrol capacity and player population. Raids choose the nearest statically reachable player-owned settlement, use bounded navigation and free camp exits without changing collision bits, fight nearby defenders, weaken outposts and reduce uncontested settlement loyalty to neutral ownership. Sites with a simultaneous player capture or player field presence cannot be seized by raiders. Exact ownership, count distribution, combat, dynamic routing, targeting and native takeover semantics remain unverified. HUD and existing Teuton sprites use shared admission and neutral tint; no art regeneration required. The pinned 150-command ledger now records 148 partial core commands, zero missing and two deferred Adventure commands. 336/336 Python tests across 39 suites passed; six NUnit cases authored (one old missing-ritual case removed), not executed. Unity/.NET, paired runtime acceptance, audio playback and 20k benchmark remain unavailable; Starvation remains provisional, map admission unchanged, Adventure deferred and HD blocked. No acceptance gate closed.

**0.6.7.16.27.1 — Unity startup hotfix:** Unity startup hotfix: select the new Input System only (existing package), move runtime IMGUI gallery click handling to Mouse.current, retain UI Toolkit battle input. Normalize empty optional JsonUtility HUD metadata and report the exact failing entry/field without relaxing resource budgets or hash checks. A fresh source HUD export (452 entries) passes offline dimension, SHA-256 and font checks; the user's actual manifest and Unity deserialization were not available. On X marks the spot, the 173 previously unbound records include 144 intentional static/visual-only objects, 26 owner-15 military guards, two Witch huts and one Deer. Add bounded independent guard previews with original position/class/owner and level-derived health, expand hut access to 1250 mm, and allow one-cell wildlife correction without clearing source pass bits. Predicted coverage 344 simulated, 144 static/visual-only, zero missing on this map; runtime verification remains open. Guard targeting/retaliation is provisional (stationary, no explicit attack order, no full native AI, no XP award or full attack timing). No new playable faction. New generated matches prefer fewer balance warnings among up to four deterministic candidates; exact-seed API and fidelity/stress modes retain original policy, and remaining real warnings remain visible. Seed 1729 may change; its final warning count is not verified. 336/336 Python tests (39 suites); 11 new NUnit cases authored, not run. Unity/.NET and 20k acceptance unavailable; no acceptance gate closed. This is a hotfix only; 0.6.7.16.28 remains pending.

**0.6.7.16.27 — Classic missing mechanics and audio:** Starvation is now an executable, explicitly provisional Stonehenge ritual: three mages, source-script two-second pulses and 300-second deadline, with a provisional flat 20-food drain from all settlement stocks and living mule cargo (not personal food, gold or ship cargo). The native decrement is not disclosed; the manual instead gives five-second pulses over 120 seconds. The 150-command ledger now has 147 partial core commands, one missing core command (Teuton Uprising), and two deferred Adventure commands. The audio pack adds 30 decoded samples (241 total, 63 groups, 67 inherited class bindings), including the exact PCM WAV ambience and source Microsoft ADPCM click decoded against FFmpeg, and ten byte-identical Ogg Vorbis music tracks. All 211 prior PCM payloads are unchanged. Playback candidates include seasonal land/sea ambience, bounded UI feedback, committed gate/item/catapult-rotation sounds and one locally verified streamed music track at a time; forest/plain primary WAV lists are identical, and source ambient weights sum to 70/80 so unassigned probability is treated as silence. Camera-center water classification, retry cadence, mixing and music order are implementation choices, not decoded native dispatch. The optional pack retains six unresolved source references, exports Fire for future use, and does not include absent secondary ambient Ogg files. No original media is redistributed. 336/336 Python tests in 39 suites; nine additional NUnit cases authored, not executed (one obsolete missing-ritual test case removed). Unity/.NET/shader compilation, playback, paired runtime acceptance and 20k benchmark remain unavailable. Map admission unchanged; Adventure deferred, HD blocked; no acceptance gate closed.

**0.6.7.16.26 — Classic final audit and native audio:** Classic final audit and first native audio integration: re-run the pinned 150-command ledger against original CK (146 partial core commands, two missing core rituals, two deferred Adventure commands). Export 211 exact PCM16 sample payloads, 44 weighted groups and 67 inherited class bindings for command, die and attack roles, with six unresolved source references (one incorrect XML path and five empty Larax paths). The optional managed audio pack has a strict independent verifier; all 211 decoded source payloads, sample geometries and hashes match. A match-owned audio consumer lazily loads content-addressed samples, validates SHA-256, bounds the cache to 64 clips/32 MiB of sample data and uses one voice and one effect source. Accepted local movement/attack/approach orders receive a single acknowledgement; committed unit attacks, building attack actions, catapult launches and observed unit deaths produce tactical viewport sounds. Attack events are optional and bounded to 512, drained once, never change the authoritative state, and are omitted for hidden actors; audio skips stress/benchmark/batch sessions. Missing/corrupt audio remains silent; existing master volume and mute apply. Ambient/music, selection/UI sounds, neutral combat, full native mixing/dispatch and actual audio playback are open. Starvation and Teuton Uprising remain disabled: the wait script uses 2000 ms starvation pulses and VXCONST duration 300 s, while the manual describes 5 s/120 s; the decrement is not disclosed. TeutonDisasterCount=20 is explicit, but native ownership, spawn locations and targeting remain unresolved. 333/333 Python tests in 39 suites; seven additional NUnit cases authored, not executed. Unity/.NET/shader compilation, playback, paired visual/gameplay acceptance and 20k benchmark remain unavailable. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked; no acceptance gate closed.

**0.6.7.16.25 — Classic core consolidation:** Core Classic consolidation: H02/H05/H06, U05, T01–T04, E03/E05 and V02 preparation advance. Generated Classic matches use the 12 exact VXCONST.INI default RGB player colors in declared order; authored slot colors, custom RGB555 records, neutral and non-Classic fallbacks are retained. Mesh, sprite, settlement, strategic and territory/minimap paths share the match-aware palette. Audit all 30 concrete managed unit classes against inherited source selection_radius; on authored maps, project those values into screen pixels for single click, contextual unit orders and teacher targeting, retaining visibility, nearest-hit and hero tie behavior. Clamp to 6/10–96px as a project usability proxy, not a decoded original picker. Read every paid service recruitment job in FIFO order through an owner-validated allocation-free accessor. Original-skin service and village cards paginate the actual queue, distinguish active head from waiting positions and consume pointer presses without issuing cancellation or world orders. Persist a default-off Experimental CK world graphics option per local profile for the next authored match; initialize candidate lighting, shore, terrain seams, conservative fog edges, central building layers and (unless reduced effects) combat/vegetation/watersteps previews. Individual debug toggles and unmodified benchmark defaults remain available; raw light-map diagnostics are not enabled. Source audit: 162 building entity definitions, one declared timeline (single-frame village well), 14 multirow entity definitions, both six-role cursor XML files, 13 source palette records (12 player slots implemented), and 30 selection radius records. Multirow variations and IDC resource bindings do not prove native animation or cursor dispatch. No additional art or animation invented; no pack regeneration required. 326/326 Python tests in 38 suites; 26 additional NUnit cases authored, not executed. Unity/.NET/shader compilation, paired runtime comparison and 20k benchmark remain unavailable. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked. No acceptance gate closed.

**0.6.7.16.24 — Native architecture, unit rendering and visual feedback:** Core Classic priority: A04/A05, U05/U06, E05, H02/H05/H06 advance. Export independent central-building body/floor layers for the Gallic and Roman town halls and outposts: 11 layers per AS/W season, 22/22 decoded crops, origins and source sort metadata independently checked against the original. Six previous architecture PNG/JSON/provenance files are byte-identical. Ctrl+F9 loads the optional schema-15 atlas (16 MiB for either season) on demand, retaining old composite art, original union shadows, founding style, fog memory and default off. Draw the source z=500 floor before shadows and z=1000 body layers at their separate sort origins; depth/queue policy is experimental, not a decoded native compositor. Batch limits now cover shadow-only submissions and no longer truncate the main settlement pass. Ship reflections use source alpha and no second shadow; explicit alpha materials keep faint pixels while opaque cutouts retain their threshold. Source Feedback has seven 100 ms frames, a 700 ms one-shot, no remapping, and z=1000. Use the existing clip as a non-depth-writing overlay; accepted movement, tactical attack and approach get local feedback, with HUD fallback for rejected, hidden, strategic or unavailable art. Owned holder cards now release a single stable unit ID, preserve the existing release-all operation, show health and paginate overflow (left/right on page card), using current ownership/visibility and deterministic placement preflight. Page navigation and release gestures are project adaptations; original UIHolder geometry is verified, engine dispatch is not. F8 records center layer mode, sprites and memory. 320/320 Python tests passed in 37 suites; 10 new NUnit cases authored, not executed. Unity/.NET/shader compilation, paired runtime comparison and 20k benchmark remain unavailable. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked. No acceptance gate closed.

**0.6.7.16.23 — Native world graphics and environment completion:** Core Classic priority: T02/T03/T04 and E05 advance. Export 43 seasonal vegetation aliases (258 source crops; 108 spring, 114 autumn, 36 winter) with verified source origins and independent static shadows. Shift+F12 toggles a presentation-only preview using the 3460 ms sum of XML durations, six physical rows and a provisional padded ping-pong order; the conflicting 6200 ms declaration remains unresolved. Atlas loads on first activation (16 MiB spring/autumn, 4 MiB winter), then retains it until match disposal; old packs use static art. Remembered and reduced-motion objects use row zero, unexplored objects are not submitted. Shift+F12 also enables the source Watersteps clip (4x8, 800 ms) at visible shallow-water cells within 250 mm of observed moving land units; 400 ms staggered probe interval, fixed 512-event capacity, no navigation changes. Shift+F11 toggles conservative fog edge shading: manual bilinear alpha never below the authoritative point sample, neighbor chunk coverage and no change to simulation visibility. Existing F11/F12 and Ctrl+F12 behavior retained. 258 vegetation crops and 32 Watersteps frames checked against source evidence; all 30 earlier atlas and descriptor files byte-identical. No building layer changes, native water wave algorithm, new ship reflections, or exact CK fog blend claimed. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked. 319/319 Python tests passed in 37 suites; 15 additional NUnit test cases authored, not executed. Source verification: 258/258 seasonal vegetation crops (including 43 row-zero/static matches), 32/32 Watersteps crops, and 30/30 previous atlas/descriptor files identical to a clean 0.6.7.16.22 export. Unity/.NET/shader compilation and live captures unavailable.

**0.6.7.16.22 — Native visual and interface completion:** Core Classic priority: H02/H04/H06 advance. Restore source settlement value0–3 rows (population, gold, food, loyalty), source Wagon value2/value3 cargo rows, and actual selected local inventories rather than unrelated home stocks. Render bounded read-only holder portraits and the selected service's queue head with count and remaining time; do not reveal foreign or remembered inventories. Owner-validated occupant accessor preserves simulation identity. Use source main portrait, holder and right-edge frames plus the health icon, retaining older-frame fallbacks; crop native 1600px strips at the reference pixel scale, stretching only beyond their source width. M opens a fixed right-hand minimap derived from the 273x292 source dialog and 256x256 client, with close button, camera dragging, input interception and shared fog-filtered map texture; embedded view remains available. Authored maps use a 256px maximum texture (generated maps 96px), a seasonal palette from decoded terrain VQ mean colors, and skip redundant refreshes while the tick/fog revision is unchanged (4Hz cap). Source minimap.pak has an unresolved LZSS container; palette and fixed positioning are explicit adaptations, not a decoded native minimap. Source audit verified nine class records, two infobar layouts, 48 seasonal terrain records (45 runtime colors; invalid terrain neutral), and seven new HUD textures; 445 previous textures byte-identical (452 total, within runtime limits). 316/316 Python tests in 37 suites; 16 additional NUnit cases authored and one existing garrison case strengthened, not executed. No Unity/.NET/shader compilation, visual capture or 20k benchmark. No vegetation, water animation, world fog blend or building sprite changes. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred and Remastered HD blocked.

**0.6.7.16.21 — Native logistics, settlement and visual completion:** Core Classic priority: A04/A05, H01/H02/H05 advance. The stable Wagon class now uses concrete Trader statistics (400 HP, speed 80, radius 40), retaining the base class reference row and existing Trader art. Right-click a visible non-hostile central building with a cargo-only selection to deliver its actual balances; ordinary eligible units enter a valid holder by default, after capture/attack and explicit targeting have been resolved. Contextual deliveries preserve independent gold/food capacity limits and retire a carrier only after a nonzero transfer leaves both balances empty. Authored land cargo chooses a currently free statically connected access cell, and authored land/boat deliveries require the destination navigation cell rather than a coarse radius. Tribute preflight and AI food-source selection use connected approaches; AI can deliver either or both balances. Source audit verified 20 records, four load commands (250/1000), four holder capacities, the 100-resource tribute threshold and three supply scripts. 310/310 Python tests in 36 suites; five new NUnit cases authored and one existing native fixture strengthened, not executed. Exact native loading internals, single-resource carrier representation, ally holder access, selection radius, source dispatch concurrency, dynamic gate routes and original runtime behavior remain open. No Unity/.NET/shader compilation, visual capture or 20k benchmark. No art regeneration required; map admission unchanged (8 strict, 6 experimental, 8 blocked). Adventure deferred and Remastered HD blocked.

**0.6.7.16.20 — Native economy, recruitment, squads and inventory:** Core Classic priority: A05, U01/U02, H02/H03/H05 advance. Ordinary eligible units now use the same four visible inventory slots as heroes, with pickup, use, drop and owner-validated transfer; cursed/passive restrictions and connected approaches are enforced. Rye Spikes distributes to its holder, then military, then peaceful recipients in stable ID order. Shift recruitment queues five barracks recruits with per-order resource/population/queue validation and a queue-head progress display. Native village recruitment reuses four civilian art variants with deterministic selection, source group spacing and a village-center service anchor. Population arrivals are not deaths; zero-population holders reject population settlement pending their alternate source behavior. Retired units release live visual aliases while actual casualties retain their source model. Hero training expands to eligible roster members even when the commander is capped, and training sprites face their partner. Source audit: 20 recruitment commands, 18 managed classes, four visible ordinary inventory slots, four peasant variants and source constants verified. 308/308 Python tests in 35 suites; 14 additional NUnit cases authored and two existing cases strengthened, not executed. No Unity/.NET/shader compilation, live comparison or 20k benchmark. No art regeneration required; map admission unchanged (8 strict, 6 experimental, 8 blocked). Adventure deferred and Remastered HD blocked.

**0.6.7.16.19 — Native combat, movement and visual completion:** Core Classic priority: A04/A05, U02/U04 and E01/E03 advance. Catapults now turn before the first shot of an order/automatic target, play the existing 504 ms body/shadow rotation in either direction, and commit the stone at the 300 ms action marker in the 2234 ms attack clip; shot action processing runs per tick. Explicit commands aim the first turn toward the selected point, while automatic fire uses the scattered point as in the source script. Shortest 45-degree world turn steps, ceil-to-tick timing, a full-clip minimum fire interval, cancellation of unlaunched stones and projected-column fallback are explicit implementation policies. Already launched stones retain their fixed impact. Building assaults now stop at effective range, use each class's attack period/action marker, face the structure, and do not simultaneously attack a unit; authored approach cells must be statically connected, with retry of dynamically blocked approaches. Native catapult crew orders reject disconnected approaches and require arrival in a reachable entry cell. 16/16 aligned rotation endpoints uniquely match the expected idle columns (similarity ranking, not pixel equality); 24 baseline class and 13 hero timing records, 3 catapult scripts and 3 clip timings checked. 304/304 Python tests in 34 suites; 23 additional NUnit cases authored, not executed. No Unity/.NET/shader compilation, live comparison or 20k benchmark. No art regeneration required; map admission unchanged (8 strict, 6 experimental, 8 blocked). Adventure deferred and Remastered HD blocked.

**0.6.7.16.18 — Classic mechanics and native hero interface:** Core Classic priority: H02/U01 and E01/E04/A05 advance. Restore 13 individual source portraits (65x76) and 23 class display names, including ten aliases with shared art but distinct names; preserve generated hero names and older national portraits as fallback. Keltill and Larax use explicit 500-unit sight instead of the generic 600, consistently in authored fog, tactical search and hero combat reposition. Native world distances now share the 64-source-units-per-meter conversion for catapult scatter/splash, approach, melee guard and ritual radii; generated-world distances remain unchanged. Mist uses the declared 1500 ms loop cadence and a provisional 3000 ms first pulse after the one-shot intro; exact PlayAnim blocking and native damage selection remain unknown. Hide preserves a distant squad member while its own commander remains concealed in the same ritual and in range. 13/13 new HUD PNGs independently matched to source; all 111 existing Fidelity HUD PNGs are byte-identical. 300/300 Python tests in 33 suites; 36 additional NUnit cases authored, not executed. No Unity/.NET/shader compilation or runtime acceptance. Map admission unchanged: 8 strict, 6 experimental, 8 blocked. No Adventure or HD work.

**Priority clarification:** Core gameplay elements, mechanics, visuals and interaction matching original Celtic Kings: Rage of War now take precedence over admitting every source scenario. Existing scenario candidates and their blockers remain tracked, not waived. Campaign/Adventure remains deferred; Remastered HD remains blocked until agreed Classic core acceptance.

**0.6.7.16.17 — Native scenario, AI and navigation:** A01/A02/A04/A05 advance: explicit computer-only fortress preview admits one additional metadata candidate, Battle for Stonehenge (five selectable slots, source owner 8, 577 explicitly owned object records). Sparse source relation rows retain source identities; the five humans are grouped against the computer only with explicit team, layout and computer switches. The raw Gaul declaration conflicts with the Roman fortress and source scenario description; computer preview uses the fortress nation for recruitment, not proven native semantics. Eight strict candidates remain; 14 with all opt-ins, eight blocked. Immutable four-neighbour static component labels reuse the navigation queue, at most four additional bytes per cell; capture and AI sweep destinations reject disconnected approaches, multi-selection accepts reachable members, and opt-in garrison entries choose a connected declared point and reroute when blocked. Independent source audit: 22 maps, 2479 land regions, 735 economic anchors, nine with multiple approach regions, eight without any approach, 628 connected to at least one free declared local start (36/113 start points blocked). This is static geometry, not a dynamic route or gameplay result. 295/295 Python tests across 32 suites; five new NUnit cases authored, not run. No Unity/.NET/shader compilation, native engine AI interpretation, live route proof or 20k benchmark. No art regeneration required.

**0.6.7.16.16 — Native gameplay:** A01–A05 advance: 735/735 authored economic sites have complete, consistent inventory and capacity metadata across all 22 maps. Natural growth uses the authored target, separate stock capacities are applied across production, transfer, tribute, services and rituals; generated defaults preserved. Custom Map reports capacity coverage and blocked centers. Source capture uses a provisional free approach within 250 source units (3906 mm), separate capture intent, blocked-target reroute and AI geometric preflight; 623 blocked centers, 615 with a local free approach, 8 without. Reciprocal caves use indexed candidates; skip unsupported native gate polling. 13 opt-in candidates unchanged (8 strict, 9 blocked); no new source owner/race/AI interpretation. 290/290 Python tests in 31 suites, 9 new NUnit cases authored, not run. No Unity/.NET compilation, route proof, native engine parity, 20k benchmark or runtime acceptance. No art regeneration required.

**0.6.7.16.15 — Native units and projectiles:** U01/U02/U03/U04/E02/E06 advance: 11 authored hero identities (including Keltill and Larax), four native poses and matched shadows; preserve authored aliases and representative fallback. 32 placed heroes on five original scenarios audited. Catapult turn left/right gallery uses 7x8 physical grid, 504 ms, shared source with reversed row order for right; runtime turn scheduling remains open. Unit casualty presentation retention raised to 15 seconds for 14234 ms source death clips, bounded at 4096 with dropped-event diagnostics; old fog-hidden known corpses are retained until expiry without rendering through fog. Ordinary arrow fallback uses available variants without replacing fire arrows. Independent supplemental hero cache caps 240 MiB body and 144 MiB shadow; map audit peak 228 MiB body and 35.5 MiB R8 shadow (142 MiB RGBA fallback), not a whole-match GPU benchmark. 7280 body and 7280 shadow crops and origins matched; 255 previous textures unchanged. Full pack verifier: 124 body atlases/15278 frames, 110 shadow atlases/16380 frames, 111 HUD textures. 285/285 Python tests in 30 suites, 40 new NUnit cases authored, not executed. No Unity/.NET/shader or runtime acceptance result. No admission changes or gameplay projectile trajectory changes; exact hero portraits, source turn scheduling, death/flight timing, blends and dense-battle performance remain open. No acceptance gate closed.

**0.6.7.16.14 — Combat effects:** U02/U03/U04/U05 and E03–E06 advance: source-backed Wrath of Jupiter Lightning3 at committed targets (including lethal hits); matched Catapult idle/build/fire body and shadow clips; destruction event captured once, with owner, position and heading, in a four-second bounded presentation history. Ctrl+F12 opt-in combat preview adds catapult destruction, impact fire/smoke and building-health feedback (75% smoke, 50% fire); default off, reduced-effects/fog guarded. Physical destruction grid 10x8 per layer contradicts declared 7x1; 550 ms preview is provisional. Normal/clouds draw modes known, exact blend equations unresolved. 272/272 effect and 414/414 catapult body/shadow source crops and origins matched; prior 384 files unchanged except manifest (247 textures unchanged). Full Fidelity pack independently verified: 79 body atlases/7998 frames, 65 shadow atlases/9100 frames, 111 HUD textures. 280/280 Python tests in 30 suites; 32 new NUnit cases authored, not executed. No Unity/.NET/shader or runtime acceptance result. U01/U06/E01/E02 unchanged; U02/U03/U04/U05/E03–E06 remain partial; no acceptance closure. Original launch/flight timing, native ambient triggers, turn grids and destruction cadence remain open.

**0.6.7.10.8 hotfix 1:** Corrected the reported C# syntax errors in `ClassicMapTests.ExperimentalGateFixture` and the obsolete editor lookup in `ClassicFidelityLab.DrawLive`. Both fixture XML variants were independently parsed. Owner subsequently reported no remaining Unity compilation errors after Hotfix 1. NUnit and runtime acceptance remain open; no acceptance statuses changed.

**0.6.7.16 Hotfix 2 — acceptance diagnostics:** Added targeted `--tests-only` regression and structured NUnit XML diagnostics. Offline: 230/230 Python tests in 25 suites (4 new). Managed and Unity test execution remains blocked in the assistant environment; no post-Hotfix 1 owner test result supplied. Owner baseline 530/532 managed, 13/13 simulation benchmark jobs, successful Windows build, failed Unity modes remain historical evidence only. V01–V05 stay open; no new rendering or visual evidence. Test-only runs cannot close the final gate.

**0.6.7.16.1 — return to implementation backlog:** A05 / H02 / H04 and 0.6.6 cave, ruin and Stonehenge mechanics advanced. Source audit: 34 Stonehenge, 123 interactive ruins and 110 reciprocal cave endpoints across 22 maps. The eight eligible preview maps contain 20 Stonehenge (previous first-only binding could bind seven), 36 ruins and 48 cave endpoints. All living sites now have stable bindings and per-site ritual selection. Original Stonehenge2 and Ruins1 graphics/shadows exported; minimap samples authored terrain. Bounded cave/ruin access and correct native scale, without clearing pass bits. Original path selection and exit formula, exact minimap palette, concurrent global rituals and two missing ritual effects remain open. 230/230 Python tests passed; five new NUnit cases unexecuted. 64 body and 51 shadow atlases verified. Subsequent owner runtime results are recorded in the Unity regression hotfix below. No change to 8/22 preview admission, 30 partial visual implementation tasks, four verification tasks or 36 open acceptance gates. Next implementation priority: remaining authored starts, diplomacy, object behavior and source-backed command semantics; A06 remains deferred, HD blocked.

**0.6.7.16.1 Hotfix 1 — Unity regression:** Owner supplied a new tests-only result: managed and player launcher PASS, EditMode 867 passed/2 failed, PlayMode 20 passed/7 failed. This supersedes the older managed-failure status for the tested owner checkout (exact revision not logged). Authored projection failure 0.942808926 versus 0.707106769 is consistent with the 16:9 versus 4:3 mismatch. Bind measurement fixtures to explicit render targets, retain projection assertions, and cover both aspects. Seven strict generated-map smoke cases now expect exact quality diagnostics from an independently validated playable fixture (including bounded deterministic fallback if necessary), verify actual map identity and preserve `LogAssert.NoUnexpectedReceived`. No simulation changes or art changes. Only the first failure per mode was provided; other failure causes and Unity rerun remain open. V01/V04 advanced, no acceptance gate closed.

**0.6.7.16.1 Hotfix 2 — repository version:** Owner reported `InvalidDataException` in `PlayerBuildManifest.ReadVersion` during Open Main Menu. Replaced four-component CLR version validation with the repository-specific dotted numeric parser (64-character manifest limit). Preserve the canonical version in scene preparation and Windows manifest output. Added 21 parser cases and one launcher case; not executed here. V01/V04 remain open until the owner reruns Unity and tests. No simulation, art or acceptance status change.

**0.6.7.16.2 — native teams, logistics and item holders:** Owner confirmed the previous main-menu hotfix works. A01/A02/A04/A05 and 0.6.6 advanced: eight strict scenario candidates unchanged, three additional opt-in team previews (Island war, Shattered lands, Volcano). Eleven remain blocked even with opt-in. Preserve explicit unit owner and raw level mapping provisionally; no generated initial armies or native AI profile invented. Native cargo uses validated access/docks; dynamic destroyed gates cannot re-close, static collisions remain open. Witch hut source interval 300000 ms / Rye spikes; initial delay and ground-item pickup provisional; neutral chest contents imported. All three native-decor exports succeeded (195 bodies, 125 shadows, 80 fish frames each, zero unsupported). 236/236 Python cases; 13 new NUnit cases unrun. No acceptance gate closed. See `docs/ck/CK-0.6.7.16.2_NATIVE_BACKLOG.md`.

**0.6.7.16.3 — native shoreline, source scale and collision claims:** A04/A05/U05/H04/C01 and 0.6.6 advanced. Preserve packed player RGB555 colors through slot remapping and renderer; 111/113 slot values match the declared palette, two custom Riverside values retained. Region-indexed natural shore rendezvous and current passability checks; port-only creation/cargo retained. Native catalog speed/range/sight and selected siege/wildlife distances use the authored projection; attack approach stays within effective strike range. 4584 fortification masks, 5393 other masks, 89487 overlapping blocked cells, 197283 single-claim blocked cells, 2240 free cells; static ownership unproven, no source bit removed. Confirm existing 1000 gold / 20000 ms ship cost/delay. Eight strict + three opt-in previews unchanged; eleven blocked. 239/239 Python tests, six new NUnit cases unrun. See `docs/ck/CK-0.6.7.16.3_NATIVE_SHORE_AND_COLLISIONS.md`. All 36 acceptance gates stay open.

**0.6.7.16.4 — visual and contextual backlog:** U02/U04/U05/H02/H03/H05/T03/E05 advanced. 381 HUD textures (375 unchanged), including four source inventory frames and two standalone cursors. Ground item groups expose a paginated picker using current visibility and authoritative pickup; closed source bags exclude native chest contents. Ten new source body/shadow gallery pairs (1280 frames each), seven bag frames, and exact 24-frame seasonal fountain/well atlases (72 pixel-verified frames, 18 old atlas/descriptor files unchanged). Gaul spearman palette audit preserves existing marker rules: three non-idle tables match all 256 RGB555 values, idle has 64 explicit markers. Font metrics, live cursor bindings, source container GUI, gameplay transition triggers, vegetation timing, fire/smoke emission and palette ramp remain open. 240/240 Python tests in 27 suites; 11 extra NUnit cases unrun. See `docs/ck/CK-0.6.7.16.4_VISUAL_BACKLOG.md`. No change to 8 strict + 3 experimental previews, 30 partial implementation tasks, four verification tasks, or 36 open acceptance gates. Next priority: source-backed gameplay action transitions and contextual interface; native map and collision blockers remain recorded.

**0.6.7.16.5 — runtime actions and native HUD preview:** U02/U04/H02/H03/H05 advanced. Source ritual and Viking taunt clip/shadow pairs now selected for visible arrived casters and uncontested idle capture; original phase, random global ritual pauses and bird transitions remain open. Local HUD grows to 392 textures (381 byte-identical), with 11 AAF atlases / 2454 glyphs. Independent opt-in cursor and ASCII title previews, Unicode fallback and validated cursor hotspots; source Tahoma14b.apf and exact IDC mapping remain unresolved. Plague, beast control and mass healing reuse recovered command icons. T03 and E05 source audit: tree/crop timeline mismatch, unknown emission triggers; original holder opening after approach remains open. A04 static claim ownership not established; no source collision bit removed. 241/241 Python tests (27 suites), two new NUnit tests plus existing ritual fixture assertions unexecuted. See `docs/ck/CK-0.6.7.16.5_RUNTIME_VISUAL_BACKLOG.md`. No change to 8 strict + 3 experimental previews, 30 partial tasks, four verification tasks, or 36 open acceptance gates. Next priority: authored gameplay blockers, source map admission, exact visual timing and static obstacle ownership.

**0.6.7.16.6 — native layout and collision ownership:** A02/A04/A05 and 0.6.6 advance: retain eight strict authored preview candidates, plus three existing team candidates and two new opt-in layout candidates (North and South, The cross shaped islands). Preserve source architecture and player nation separately; allow an object-scoped owner-independent Stonehenge only under the narrow empty Computer-container rule. Nine scenarios remain blocked. Add independent opt-in parsing of bounded score/time victory rules; existing scoring is provisional and no additional victory-dependent map is admitted. Separate generated wall/gate collision claims from debug obstacles; add exact-union checked permanent/dynamic decomposition API, not activated for imported static masks. No native static bit cleared. Use authored source item distances (GiveDistance 25, BoarToothUseRadius 400) and revalidate pending interactions. Native starter armies, AI, holder GUI and static mask attribution remain open. 249/249 Python tests in 28 suites; 19 new NUnit cases unexecuted. All 36 acceptance gates remain open. See `docs/ck/CK-0.6.7.16.6_NATIVE_LAYOUT_AND_COLLISIONS.md`.

**0.6.7.16.7 — Local art pipeline offline completion:** C03 offline pipeline complete: all 25 packs clean-exported from the original source, 2,108 files / 152,649,463 bytes independently inventoried, all 1,000 PNGs verified and decoded, source SHA-256 checked, independent maps/fidelity verifiers passed. Add aggregate verification reports, deep decoding, exclusive verify/update lock and source-change detection. C02: preserve calibrated tactical density on viewport resize (including saved strategic return pose), cancel stale pointer capture. Two synthetic PlayMode loader lifecycle fixtures and three camera NUnit cases authored, not executed. 256/256 Python tests across 28 suites. No exporter signatures changed, no art regeneration required for already-current packs. C03 implementation and offline verification complete; runtime loading/fallback gate, C01/C02 paired calibration and all 36 visual acceptance gates remain open.

**0.6.7.16.8 — camera interaction and contextual HUD:** C01/C02/H01/H02/H04/H06 advance: revalidated historical Riverside source hash and three exact building anchors (all four height samples per anchor), six decoration offsets and fixed-model maximum residual 0.542 px Y / 0 px X. Multi-span original calibration rejects conflicting or mirrored annotations without overwriting existing profiles. Re-anchor wheel retargeting on the visible ground point and retain unclamped density through temporary resize limits in tactical/overview modes; new explicit wheel input replaces the resize reference. Minimap clips the actual convex ground-plane footprint and uses exact world aspect for drawing and click mapping. Contextual button press snapshots semantic context and selected IDs; release after context change is cancelled, unused roster slots and non-classic no-op page switch are hidden. Source minimap colors, exact contextual arrangement and original runtime feel remain open. 261/261 Python tests across 28 suites; 12 new NUnit cases authored, not run. C03 offline complete from the previous release, no exporter changes or regeneration required. All 36 runtime acceptance gates remain open. See `docs/ck/CK-0.6.7.16.8_CAMERA_HUD_CHECKPOINT.md`.

**0.6.7.16.9 — native context panels and authoritative HUD:** H01–H06 advance: audit both nine-slot empty menus, all 150 command declarations and 286 class contexts (26 value-row declarations, 17 classes with 70 default-command blocks / 122 command entries). Preserve declared order and source attributes without inventing class-inheritance or dispatch semantics. Shared command availability for render and pointer dispatch; source inventory geometry, separate commander and roster health, four combat values from the authoritative equipped attack/defense band, owned recruitment queues, debt, loyalty and holder summaries; visible Teuton camp markers. Five new source stat textures (397/397 decoded and hashed; 392 previous images byte-identical), clean Fidelity export verified (75 body / 61 shadow atlases). Source MinimapEmptyColor is documented, not assigned an unproven runtime role. 263/263 Python tests across 28 suites; ten new NUnit cases authored, not run. C03 historical full offline verification retained; changed HUD/Fidelity exports reverified. All 36 runtime acceptance gates remain open. See `docs/ck/CK-0.6.7.16.9_NATIVE_HUD_CHECKPOINT.md`.

**0.6.7.16.11 — native terrain and environment:** T01–T04 advance: audit all 56 original masks (224/224 corner polarity checks; rectangular edges disagree), add an opt-in F12 continuous-edge normalized blend, off by default. Correct Roman-road shore classification; 22 maps / 1,724,950 interior patches audited, 26 additional shallow-land patches (33,376 total), no pathfinding or collision changes. Expand the local decoration motion atlas to 31 frames per season, including seven oak-stump rows at 200 ms (1400 ms cycle); accept old 24-row schema and freeze reduced/remembered motion. All 93 motion crops verified against source; 72 prior crops identical, 18 static/shadow/fish files byte-identical. 195 bodies, 125 shadows and zero unsupported selected variants per season. Capture actual weather, daylight, wind and preview flags separately from configured mode; source Fogs/Watersteps declarations audited, no unsupported native weather or fog equation inferred. 269/269 Python tests in 29 suites; 13 additional NUnit cases authored, not run. C03 historical offline completion retained, changed native-decor exports reverified. All 36 runtime acceptance gates remain open. See `docs/ck/CK-0.6.7.16.11_NATIVE_ENVIRONMENT_CHECKPOINT.md`.

**0.6.7.16.10 — native command layout and input:** H01/H02/H05/H06 advance: implement original nine-slot empty-menu order and 51×51 reference geometry with 20px gaps for both factions. Diplomacy, frontend menu and overview use existing actions; six unsupported menu actions remain disabled, and the overview is a project adaptation of the Minimap button. Direct hero formation page preserves source line/block/horse-wings declaration order, with ranged wings retained as an explicit project adaptation. Cancel local targeting through the source cancel icon or Escape without clearing authoritative queued orders; guard pointer release against page/context changes. Stonehenge no longer advertises home recruitment. Preserve ordered source command attributes and 243 child rules for all 150 declarations. 445 HUD textures decoded and hashed, all 397 previous textures byte-identical; independent Fidelity verifier passed (75 body / 61 shadow atlases, 111 HUD textures). 264/264 Python tests in 28 suites; 14 new NUnit cases authored, not run. C03 historical offline completion retained, changed HUD/Fidelity exports reverified. All 36 runtime acceptance gates remain open. See `docs/ck/CK-0.6.7.16.10_NATIVE_COMMAND_CHECKPOINT.md`.

## Active Classic-only release sequence (supersedes historical next-stage labels)

User reported that all requested 0.6.5.1 tests passed. No individual logs were supplied in that message; do not infer manual, GPU or soak acceptance. Complete remaining 0.6.x stages without per-stage approval. Classic fidelity is a hard prerequisite for Remastered HD. On 2026-12-12 the project owner deferred Adventure/campaign as an optional add-on. Only confirmed campaign-exclusive features are excluded; original multiplayer modes are included in eventual Classic acceptance, while new online features are outside it.

| Stage | Remaining scope | Status |
| --- | --- | --- |
| 0.6.6 | Complete Classic Gameplay | All 148 in-scope command equivalents implemented at least partially; Starvation and Teuton Uprising provisional; all 148 paired observations open; runtime acceptance open |
| 0.6.7 | Complete Classic Visuals | 0.6.7.16.35 candidate; 8/22 strict previews + 6 opt-in experimental candidates; 29 partial implementation tasks + C03 complete offline (runtime open). V01 passed on owner baseline 0.6.7.16.32.3; candidate rerun pending. V02–V04 remain open; A06 deferred, V05 open. No current-candidate visual gate certified. |
| 0.6.8 | Save, Load & Replay | Open; authoritative state, command boundary, schema, integrity, autosave, replay and migrations |
| 0.6.9 | Map & Scenario Editor | Open; original map/scenario semantics, validation, trigger and event editing |
| 0.6.10 | Audio, Tutorial & Classic Polish | Partial: command, attack, death, seasonal ambience, UI, gate/item/rotation effects and local music runtime candidates implemented; 241 samples and 10 tracks verified offline; original bundled cinematic menu music and per-profile controls implemented in 0.6.7.16.42; actual playback, secondary ambience, remaining effects, tutorial and original multiplayer modes open |
| 0.6.11 | Final Classic Release Audit | Open; original-versus-candidate evidence, 20k full game, soak, clean packaging and license audit |
| 0.7.x | Remastered HD | BLOCKED until full in-scope Classic acceptance |
| Optional expansion | Adventure | Deferred by owner; no core acceptance dependency |

### 0.6.7 — Complete Classic Visuals — consolidated remaining work (audit 2026-12-13)

**Baseline:** 0.6.7.9 consolidated re-audit; current source candidate 0.6.7.16.42. The owner prioritizes core mechanics and visual fidelity to Celtic Kings over admission of every authored scenario or the random generator. All 36 acceptance tasks remain open (six architecture/map tasks, replacing the former five); A01–A05, U01–U06, E01–E06, H01–H06, T01–T04, C01–C02 have partial implementation (29/36); C03 is implemented and verified offline (1/36), with runtime fallback still open; A06 is deferred until Custom Map loading works. V01 passed on owner baseline 0.6.7.16.32.3; the current candidate has no new runtime acceptance. V02–V04 evidence remains open; V05 remains open.
**Status:** Source implementation and offline checks are not runtime acceptance. Original streams 0.6.7.1–0.6.7.7 remain acceptance categories. Continuation batches below are implementation packages; use larger batches when practical. The additional map task is a scope clarification, not a new game mode or a visual parity percentage.

**Scope:** original Celtic Kings: Rage of War only. Adventure is optional and deferred. Remastered HD is blocked. Gameplay-dependent corrections (e.g. fortress collision, authoritative projectile impacts, rituals, neutral control) must be tracked against 0.6.6 as well; do not silently change simulation balance in a graphics-only patch. New graphics technologies or HD assets are not required here. Full multi-hour soak and cross-system release acceptance remain in 0.6.11; 0.6.7 still requires its own visual/runtime evidence and representative 20k full-render verification.

#### Current verified-source / authored baseline (not runtime sign-off)

| Original stream | Already present in the 0.6.7.9 source or prior verified exports | Unresolved IDs |
| --- | --- | --- |
| 0.6.7.1 Camera & World Scale | Fixed orthographic rig, measured-profile lab, PNG/JSON schema 3 and comparison tools; default 45°/45° is provisional | C01–C02 |
| 0.6.7.2 Terrain, Water & Vegetation | Original seasonal textures, 20 water frames per terrain pack, shoreline masks and wave/rock textures, 12 foliage samples per season | T01–T04 |
| 0.6.7.3 Settlements, Buildings & Fortifications | Original camp/cave and service art, 64 directional wall bodies/shadows, 144 verified source layers; short-wall samples and long-wall gate proxy in renderer; timed gate orders | A01–A06 |
| 0.6.7.4 Units, Animations & Shadows | Base/supplement/fidelity atlas loaders; original villagers, wildlife, ships, Teutons and Trader; Teuton death events, Trader retirement fix, shared texture caches | U01–U06 |
| 0.6.7.5 Combat Effects & Projectiles | Ordinary/FireArrow art and shadows, bounded cosmetic traces from bow/tower/ship/camp attacks; siege stone and accepted-order effects | E01–E06 |
| 0.6.7.6 Classic HUD & Interface | Nation-specific 80/53px reference bars, portraits, original icon states, inventory and tactical/service actions, contextual gate/port/repair routing, read-only minimap | H01–H06 |
| 0.6.7.7 Complete Visual Audit | Comparison galleries, Fidelity Lab, F8, pair recorder, renderer benchmark, offline exporters and verifiers | C03, V01–V05 |

#### Active continuation sequence (36 tracked tasks)

| Batch | Scope | Open tasks | Main completion condition |
| --- | --- | ---: | --- |
| 0.6.7.10 (+ follow-ups) | Native maps, settlement topology, architecture & gates | 6 (5 partial) | Major implementation checkpoint reached; residual native semantics/runtime acceptance carried forward; Random Map remains deferred |
| 0.6.7.11 | Unit animations, palettes & shadows | 6 (6 partial) | Source candidate; remaining unit mapping, poses, native palette and runtime acceptance open |
| 0.6.7.12 | Native combat & world effects | 6 (6 partial) | Source candidate; feedback and decoded art wired, native flight/compositing/ambient rules and runtime open |
| 0.6.7.13 | Native contextual HUD & input | 6 (6 partial) | Source candidate; geometry, contextual art, minimap and tooltips; complete native layout/input acceptance open |
| 0.6.7.14 | Terrain, water, vegetation & environment | 4 (4 partial) | Source candidate; shoreline/lighting diagnostics, fish animation and source audit; native compositing/wind/runtime open |
| 0.6.7.15 | Camera calibration & complete local art pipeline | 3 (2 partial, C03 offline complete) | All 25 clean exports and deep checks complete; calibrated viewport resize implemented; paired camera and runtime fallback evidence open |
| 0.6.7.16 | Complete visual acceptance & regression closure | 5 | In progress: offline regression and source audit; 45-case evidence matrix, F8 identity and benchmark metadata; owner managed compilation and Windows build passed; 2 managed failures addressed in Hotfix 1; Unity tests failed, paired captures and render acceptance open |

**Execution order:** finish authored-map import/selection, then establish native grid projection and object mapping alongside C01/C02 and E01 before geometry or timing-dependent changes; finish calibration after the other implementation batches. Independent HUD/decoder/asset work may proceed in parallel. Large implementation batches are preferred. Run targeted compile/regression checks whenever available; reserve the complete paired runtime pass for V01–V05. A source change is not a PASS until its criteria are actually observed. If native semantics are not established, retain the blocker explicitly rather than invent a substitute or endlessly export gallery assets.

#### Detailed actionable checklist

##### 0.6.7.10 — Native Custom Maps, Settlement Topology, Architecture & Gates (0.6.7.3)

- [ ] **A01 — Classic Map Importer:** Reconstruct original BFHP/HPFS containers and preserve native metadata, object records, grids and player slots.
  - **0.6.7.16.36:** Object-index structural preflight in exporter/verifier; all 22 original strategic maps, 550 payloads, 132 grids, 13,667 objects and 1,164 settlement records re-exported and verified. No additional runtime admission.
  - **0.6.7.16.17:** 22 source maps re-audited with sparse player/owner metadata; one additional opt-in candidate, no default admission change.
  - **0.6.7.16.16:** Complete capacity audit of 735 economic source sites; preflight rejects malformed/inconsistent stocks and caps. Remaining native grid/rule semantics open.
  - **0.6.7.10.1:** Partial, core sector decoding verified. `prepare-ck-maps.py` reconstructs direct and single-indirect sector layouts. All 22 supplied strategic maps pass; 25 native data files per map (550 total), 132 grid payloads and 352 player definitions verified. Original XML is complete, not scanned fragments. Interpret grid ordering/terrain and passability semantics, height units and transition/decor payloads; investigate remaining sequences, notes, resources and scenario rules. Unsupported multi-map scenarios and unknown sector depths are rejected.
  - **0.6.7.10.2:** All 132 DIRG layers decoded in Python (46,891,008 raw samples); matching C# decoder authored. Low-nibble-first evidence across 22 maps and native object correlations recorded. All 550 payloads rechecked against original BFHPs. Height scale, transition/decor/light meaning and complete scenario data remain open.
  - **0.6.7.10.3:** Typed authored economy/object attributes and scenario/player XML validation; 550 payloads rechecked. The diagnostic coordinate and height policy is explicit; native calibration and remaining source semantics open.
  - **0.6.7.10.4:** Fine mask at 250 mm and explicit source-height projection are implemented for the authored path. Remaining native calibration and semantics are open.
  - **Acceptance:** Lossless in-scope source decoding and consistent native metadata; establish authoritative grid semantics and source-backed map geometry; no invented missing data.
  - **0.6.7.10.5:** Source decoration bit fields and screenshot-based projection fit recovered; complete source semantics still open.
  - **0.6.7.10.6:** Re-audited terrain, transition and light grids for all 22 strategic maps; 1,736,704 transition samples all zero, light bytes 0–21. Exact light/transition blend and source rule semantics remain open.
  - **0.6.7.10.7:** Audited 113 selectable slots and home candidates in all 22 maps; 104 unique candidate owner homes, only 96 with matching race. Source rule scripts and timeout hashes recorded; general owner/start mapping remains open.
  - **0.6.7.10.8:** Source gate components and type-10 declarations compared across three seasons; original static bits retained. Contextual entrance/exit API usage audited, exact semantics remain open.
  - **0.6.7.10.9:** 16 seasonal building classes and 3,335 type-2 point declarations across 22 maps audited. 2,080 free candidates; exact native point semantics open.
  - **0.6.7.10.10:** Reviewed actual scenario and slot properties across all 22 maps, including self-only relations, difficulty, AI, bonus, source owners and unique economic anchors; 8 metadata candidates. Raw relation flags, original start_player semantics and complete scripts remain open.
  - **0.6.7.10.11:** All 22 maps re-audited for explicit unit records, relation profiles, fish, ordinary bags and shipyard source points; eight candidate scenarios have no explicit selectable-player army records. Engine-created armies and relation-bit meanings remain unknown.
- [ ] **A02 — Classic Map Selection:** Browse installed authored maps with source description, size, player slots and preview. Separate from Random Map.
  - **0.6.7.16.17:** Computer-only fortress toggle and warnings; local slots stay human-capable. 14 metadata candidates with all switches.
  - **0.6.7.16.16:** Custom Map reports authored capacity coverage and blocked center samples. No change to strict or opt-in admission; source AI and slot blockers remain.
  - **0.6.7.10.1:** Partial. Local integrity-checked catalog; menu separates Random Map from Custom Map. Native XY schematic preview and actual slot metadata; three maps have human-only declared slots. Start is disabled; no silent generated fallback. Unity UI validation, actual terrain preview, configuration and ready-state gating remain open.
  - **0.6.7.10.2:** Source-space terrain-ID preview with native player starts and six diagnostic alternatives authored; existing local catalogs compatible. Unity UI verification and launch remain open; this is not the native isometric map render.
  - **0.6.7.10.3:** Ten diagnostic preview modes, including exact source topology and fine/coarse land masks, with source scenario validation. Unity runtime and Start remain open.
  - **0.6.7.10.4:** Separate experimental Riverside preview action connected to the scene loader; normal Custom Map launch remains disabled. No Unity execution evidence.
  - **0.6.7.10.7:** Optional eleventh Custom Map diagnostic compares native fortification mask candidate samples to map pass bits. Riverside admission validates explicit scenario/player metadata; normal Start remains disabled.
  - **Acceptance:** List all installed compatible maps; accurate terrain preview and native player/AI restrictions; selection and options actually launch the chosen map once A05 is implemented.
  - **0.6.7.10.8:** Separate opt-in Riverside gate panel experiment requires a complete identity- and digest-checked local pack. The existing preview remains available; normal Custom Map Start disabled.
  - **0.6.7.10.9:** Separate opt-in Riverside building-access experiment with identity, season, class and payload validation. Other authored maps are not admitted.
  - **0.6.7.10.10:** Custom Map displays a conservative metadata review for every selected map. Mountain Battlegrounds (four slots) is the only additional explicitly admitted development preview; gate/access pack checks apply. Normal Start remains disabled, no generated fallback.
  - **0.6.7.10.11:** Strict shared preview admission replaces two-map whitelist; selectable source slot maps to local faction zero with race/owner/start preserved. Eight metadata-compatible maps eligible in source; normal Start remains disabled.
  - **0.6.7.16.2:** Three opt-in team previews with complete symmetric groups; strict eight unchanged. Native diplomacy flags, grants and full AI remain open.
  - **0.6.7.16.6:** Two more opt-in layout previews; eight strict + five experimental total. Nine blocked. Score/time parsing is experimental; no new timed map admitted.
- [ ] **A03 — Native Settlement Topology:** Recover real layouts, classes, connected perimeters and gates from authored maps before designing random templates.
  - **0.6.7.16.16:** Unique reciprocal cave linking now uses indexed settlement membership; wall joints and static ownership still open.
  - **0.6.7.10.1:** Partial. Exact settlement inspection is now the default (`--raw-scan` retains historical fragment scan). Across all 22 maps: 1,164 settlement elements, 111 layouts containing walls/gates, 4,568 connection endpoints, 4,439 unique exact tower matches, zero settlement parse failures. Non-exact joints, coordinate transform, authoritative topology and collisions remain open. Previous 182-record fragment audit is historical.
  - **0.6.7.10.2:** Source object index authored (native ID, class, X/Y, owner, settlement membership, complete XML retained). Independently checked 13,667 object records and 1,164 settlement identities. Native footprints, projection, connected geometry and collisions remain open.
  - **0.6.7.10.3:** Source-backed object and settlement membership, 1,164 unique anchors; all 173 observed source class names recognized statically. 32 wall/gate offsets checked against source; 4,439 exact joints, 129 unresolved. No snapping. Full native footprints and rendering remain open.
  - **0.6.7.10.4:** Authored economic sites and runtime object identity bindings preserve source positions; walls/gates select exact atlas direction. Remaining objects, topology and footprints are open.
  - **Acceptance:** Source-backed layout, object identity, real joints/entry gaps and full footprints; render, targeting, collision and navigation agree.
  - **0.6.7.10.5:** Source positions and optional native static architecture, tower and village variants restored where decoded. Runtime wall connections still require paired capture.
  - **0.6.7.10.6:** All 192 selected static/decor variants decode for each season. Exact source footprints audited for 36 wall/gate/tower classes; placement transform and dynamic panel rasterization are unverified.
  - **0.6.7.10.7:** Measured fixed local-Y inversion and nearest-cell anchor candidate over 4,584 fortifications: 376,999/379,292 sample overlaps (99.40%). Dynamic ownership and missing samples remain open.
  - **0.6.7.10.8:** 423/423 gate candidates across 22 maps; all 4,538 emitted samples verified as nearby originally free land. Panel rasterization is inferred, not native proof.
  - **0.6.7.10.9:** 832/1,149 audited buildings have at least one provisional free access point; source coordinates preserved, no snapping.
  - **0.6.7.10.10:** Preflight checks all economic anchor identities and source owners; per-class unbound object diagnostics on actual initialization. No additional unverified static ownership or topology inferred.
  - **0.6.7.10.11:** Source port geometry candidates for 29 objects across eight classes; 9 have a free land/water pair. Original static destruction and 129 unresolved wall joints remain open; no invented corrections.
- [ ] **A04 — Architecture, Gates & Navigation:** Native service/building variants, independent source layers, seasonal states, gate motion/shadows and navigation footprints.
  - **0.6.7.16.36:** Exact 12 source service variants and source-style fallback fortifications. Source audit found one cross-civilization service and 576 mixed-style fortifications in The fall of Avalon; this does not establish map playability or new collision ownership.
  - **0.6.7.16.24:** Independent source-backed central layers for four building styles; optional depth compositor, exact layer metadata and old shadows retained.
  - **0.6.7.16.17:** Static connected components and connected garrison approach/reroute; 2479 regions and nine multi-region anchors audited. No native dynamic route acceptance.
  - **0.6.7.16.16:** Capture approaches preserve static pass bits; dynamic blocked-target rerouting; skip polling unsupported gates. 8 blocked centers lack local candidates. Exact gate/route semantics open.
  - **0.6.7.10:** Partial. Existing gate classes `GGate0–7` and `RWallL00–07` use native layer 3 for the blocking panel; static state only. The optional service pack includes 32 layers and 11 silhouettes per season; ten base service variants are wired and two alternates await layout selection. Preserve original classes, correct Roman tavern and retain old atlas fallback.
  - **0.6.7.10.1:** No new runtime architecture changes. Source-specific footprints, connected perimeters, depth sorting, motion and shadow transitions remain open; do not infer them from the schematic preview.
  - **0.6.7.10.2:** No new gate/building renderer or navigation changes. Source mask evidence (animals on bit 0, outposts on bit 1) informs later footprint work; do not treat it as the complete dynamic navigation model.
  - **0.6.7.10.3:** Native-resolution land query and conservative existing NavigationGrid bridge. Riverside 781/4,096 clear coarse cells vs 128,335/262,144 clear fine samples under tentative mask semantics; coarse navigation cannot be treated as authoritative. Gate footprint/state and native routes remain open.
  - **0.6.7.10.4:** Fine land routing, source structure variant selection and bounded placement implemented. Native gates intentionally cannot modify static source bits; source exits, naval routes and performance are open.
  - **Acceptance:** Original classes, state sprites, matching gate collision and depth order for both nations and seasons, no duplicates or invented shadows.
  - **0.6.7.10.5:** Corrected authored visual scale and tower variants; native gate animation, footprint and runtime routes remain open.
  - **0.6.7.10.6:** 108 seasonal footprint references decoded (36 classes, identical across seasons); all 16 gate classes declare three type-10 points. Centered mask overlap on six Riverside gates is incomplete. Do not clear original map pass bits or enable dynamic gates from this evidence alone.
  - **0.6.7.10.7:** Reference-counted multi-cell navigation ownership and atomic cache invalidation authored; 72 orientation/origin hypotheses for each of six Riverside gates select local Y flip. Three Roman gates fully overlap; three Gallic gates do not. Dynamic gate commands remain disabled; UI reports that explicitly.
  - **0.6.7.10.8:** Opt-in runtime candidate footprint ownership, occupied-cell closing deferral, gate orders, 500 ms polling and original source-scale look radius connected. Static bits cannot be removed; true geometry/animation, building destruction, entrances/exits and actual routes remain open.
  - **0.6.7.10.9:** Candidate service exits, garrison entry and release connected in source; occupied/blocked targets are checked. Static destruction ownership remains open; authored capture waits for safe release. Track gameplay changes against 0.6.6.
  - **0.6.7.10.10:** Source-backed BARRACK_TRAIN holder fallback for access experiments; held unit created atomically, full holder defers paid work, ordinary release checks preserved. Arena/village fallback not inferred. Static pass bits and unresolved destruction ownership unchanged. Track gameplay correction against 0.6.6.
  - **0.6.7.10.11:** Separate opt-in fine water mask and region connectivity; validated port endpoints do not erase static land or gate occupancy. Native berth clearance, exact movement, gate animation and static destruction remain unverified.
  - **0.6.7.16.2:** Destroyed dynamic panels cannot close; cargo access uses validated land/water endpoints. Static collision attribution and destruction remain open.
  - **0.6.7.16.3:** Map-wide overlap audit separates multi-claim and single-claim blocked cells; neither proves exclusive static ownership. Correct authored attack approach and siege range; no static clearing.
  - **0.6.7.16.6:** Generated fortifications now have independent dynamic claims; exact-union decomposition API checks supplied masks, but native permanent/owner masks remain unproven and inactive.
- [ ] **A05 — Native Map Integration:** Provide a distinct authored-world input to simulation, navigation and renderer. Preserve terrain, heights, paths, units, buildings, ownership, starts and scenario rules. Connect exact native data, without regenerating the map.
  - **0.6.7.16.36:** Bound-primary identity is required for native village body override. All 316 original village records in the source audit matched their settlement primary class; the regression protects additional or edited records. No default admission change.
  - **0.6.7.16.24:** Owned individual garrison exit uses stable ID, execution rechecks holder ownership, no altered native pass masks.
  - **0.6.7.16.17:** Source owner 8 admitted only in explicit computer fortress policy; AI uses fortress nation on mixed home, sparse provisional teams, connected capture/sweep. Named AI scripts and disabled-owner armies remain blocked.
  - **0.6.7.16.16:** Authored growth and stock capacities are wired to production/logistics/services. Capture intent preserves separate approach and target identity; AI skips no-approach targets. Runtime parity, source armies and AI still open.
  - **0.6.7.16.1:** All living Stonehenge bind independently; native cave/ruin approach search preserves static pass bits. Correct authored cave radius and axis inversion. Native exit rules, reachability and runtime verification remain open.
  - **0.6.7.10.1:** Partial groundwork. Local source payload contract and catalog are available; no gameplay world constructed from it. Establish projection/scale, authoritative grids, native class mappings, neutral factions, ownership and start/scenario rules, then connect world loading, restart identity and error handling. Human-only maps must not be silently offered as AI scenarios. Save/replay persistence follows 0.6.8.
  - **0.6.7.10.2:** `NativeWorldSource` C# source-space snapshot and checksum-gated frontend loader authored; all six grids plus object XML. It is not a playable world. Riverside remains blocked until source-backed projection, class/owner mapping, scenario rules and actual Match/render/navigation construction are integrated. No random substitute.
  - **0.6.7.10.3:** NativeWorldAssembly provides projected source objects and mesh-ready native-resolution terrain chunks with explicit height parameters. Raw owner codes remain separate from player IDs. Match construction, gameplay renderer, dynamic navigation, actual scenario execution and Riverside launch remain blocked; no generated substitution.
  - **0.6.7.10.4:** Match.CreateAuthored, source terrain chunk meshes, picking and overlays connected in source. Riverside development preview has no generated substitute; scenario rules, object coverage and runtime validation remain open.
  - **Acceptance:** At least one real authored map loaded and compared end-to-end before expanding to all supported maps; no procedural substitute and no accidental AI or object changes; deterministic map identity and verified navigation. Unsupported authored map rules must be explicit blockers.
  - **0.6.7.10.5:** Native decoration renderer attached to authored world; runtime validation, unsupported objects and scenario rules remain open.
  - **0.6.7.10.6:** Source/import coverage of 41,198 grid placements and 5,455 selected static records across all 22 maps; only Riverside is admitted as a development preview. Scenario declarations audited; runtime starts, ownership/AI and victory behavior remain open.
  - **0.6.7.10.7:** Riverside preview now validates explicit elimination/start/player declarations and uses source slot camera position rather than townhall center at initialization. Existing elimination implementation matches 180-second source constant; runtime and full scripts/AI/relations remain open.
  - **0.6.7.10.8:** Only Riverside gate experiment admitted; original source start and scenario restrictions preserved. Full native scenario/AI/start-army semantics and broader admission remain open.
  - **0.6.7.10.9:** Only Riverside building-access experiment added; gate plan composition and exact source identity preserved. Missing points defer actions; broader map admission and scenario execution remain open.
  - **0.6.7.10.10:** Mountain Battlegrounds four-player development preview with source homes and starts, explicit slot-zero local policy and existing provisional AI. Eight metadata-compatible maps do not imply eight playable maps. Unbound classes logged, no generated starter armies, no additional unsupported object subsystem enabled.
  - **0.6.7.10.11:** Native item holders and initial unit facing connected; owned ship candidate binding and port docks enabled only with verified local pack, cargo creation blocked; static first-frame fish visual optional. AI, starting armies, diplomacy and full object behavior not implemented; runtime open.
  - **0.6.7.16.2:** Preserve explicit unit ownership and provisional level mapping; native logistics, Witch hut interval and neutral chest support. Native initial-army generation, exact item holder behavior and full object binding remain open.
  - **0.6.7.16.3:** Native natural shore pairs by water component and authored source distance conversion. Launch animation, land route/clearance, exact initial armies and AI still open.
  - **0.6.7.16.6:** Native item distances and pending validation corrected; mixed-home and single landmark previews remain experimental. Source holder GUI and initial armies remain open.
- [ ] **A06 — Classic Random Map Generator:** Retain the existing separate generated world route, then adapt it to source-backed native settlement templates, object placement and map restrictions after A01–A05.
  - **0.6.7.10.1:** No generator changes. Existing playable random route preserved; no new speculative layouts.
  - **0.6.7.10.2:** Random generator unchanged; deferred behind the authored world path.
  - **0.6.7.10.3:** No random changes; deferred behind native authored Match.
  - **0.6.7.10.4:** Random Map remains separate; no generator fidelity changes in this candidate.
  - **Acceptance:** Deterministic generated maps using validated templates and source-supported placement rules; existing random-only options, map validation and performance preserved.
  - **0.6.7.10.11:** Source audit: 17 unique-anchored settlement templates, 239 members, placement groups 8192/16384/32768 with 16/22/23 declarations. No generator code changed; implementation deferred pending authored acceptance.

##### 0.6.7.11 — Unit animations, palettes & shadows (0.6.7.4)

- [ ] **U01 — Investigate + implement:** Audit all in-scope playable, neutral and transport class-to-entity mappings; replace remaining representative hero/civilian/ship/neutral mappings where native selection is established; distinguish campaign-only characters.
  - **0.6.7.11:** Exact authored civilian visual IDs and TeutonWolf entity alias; other hero variants and generated civilian selection remain.
  - **Acceptance:** Coverage matrix by class and pose, no silent fallback for a supported original class when complete packs are installed.
- [ ] **U02 — Investigate + implement:** Resolve five recorded source timeline discrepancies (Viking attack/death, druid/priest defence, Roman spearman idle), direction mapping, transition timing and special poses including heal/teach, catapult construction/fire, ship action and bird takeoff/landing.
  - 0.6.7.16.14: Matched Catapult idle/build/fire source layers exported; turning grids and other cadence discrepancies remain open.
  - **0.6.7.16.4:** Ten exact extra source clip timelines paired with shadows in the unit gallery; no unverified gameplay triggers.
  - **0.6.7.16.5:** Three clips now selected in active ritual/capture contexts; exact phase and seven bird transitions remain open.
  - **0.6.7.11:** 72/72 base row maps checked, five declared-row discrepancies retained; four mage Heal/Teach body/shadow clips wired to current in-range actions. Transitions, remaining poses and native playback open.
  - **Acceptance:** Source timelines, action markers, direction and pose comparisons with original recordings; preserve known decoder constraints.
- [ ] **U03 — Implement + verify:** Make visible casualty/retirement presentation reliable for all relevant classes, including off-screen/strategic switches and fog-safe reappearance where native behavior requires it; audit existing bounded death caches. Retain the distinct successful Trader retirement path and Teuton casualty events.
  - 0.6.7.16.14: Catapult destruction captured once with stable position/heading/owner; experimental presentation only; retirement/fog reappearance acceptance still open.
  - **0.6.7.11:** Actual field casualty history (4096 entries, ten-second retention), fog and holder filters, no false delivery or wildlife release deaths; runtime acceptance open.
  - **Acceptance:** No false corpses after transport; actual combat death, no hidden enemy leaks, bounded cache and correct corpse lifetime.
- [ ] **U04 — Investigate + implement:** Resolve three historically unsupported base death shadows (RPrinciple/death, RScout/death, HeroRoman/death; revalidate current manifest), Crow/death unmatched shadow, and remaining source-backed unit/service shadows; synchronize body and shadow frames, offsets, opacity, ground slope and airborne placement.
  - 0.6.7.16.14: Matched Catapult body/shadow clips for idle/build/fire, and physical destruction grid in diagnostics; earlier missing death shadows remain open.
  - **0.6.7.16.4:** All ten additional clip shadow counts match body counts; compare offsets and timing in Unity.
  - **0.6.7.16.5:** Runtime action selection retains the corresponding source shadows.
  - **0.6.7.11:** Compact empty records restore all three base death shadows and Crow/death; all 72 base clip frame counts match. Runtime opacity, slope and other shadows open.
  - **Acceptance:** Verified manifest coverage, no substituted frames for incompatible sources; compare both original silhouette and runtime placement.
- [ ] **U05 — Investigate + implement:** Calibrate original team-color palette/ramp, drawmode/remapping, alpha and shadow opacity. Current alpha-254 indexed mask and tint are inferred; preserve non-team RGB and selection behavior.
  - **0.6.7.16.25:** Exact default RGB palette from VXCONST.INI now used for generated Classic; authored packed colors retain precedence. Native indexed palette ramp and blend still open.
  - **0.6.7.16.24:** Explicit source-alpha layers preserve faint pixels; opaque team-index cutout retained. No native blend equation inferred.
  - 0.6.7.16.14: Normal/clouds draw modes distinguished; exact native blend still unverified.
  - **0.6.7.16.4:** Idle has 64 explicit reserved entries; walk/fight/death have duplicate palette blocks but all 256 table words are RGB555. No guessed recoloring.
  - **0.6.7.11:** 69/72 base marker checks match; three Gaul spearman clips require more evidence. Exact alpha-254 mask; native ramp remains open.
  - **0.6.7.16.3:** Packed source colors follow slot identity for units, buildings and minimap; 111/113 match declared palette quantization. Exact ramp and in-game appearance remain open.
  - **Acceptance:** Paired palette swatches and unit/building crops for multiple owners; no color bleeding or transparent artifacts.
- [ ] **U06 — Implement + verify:** Complete ship reflection layering, water occlusion and native unit depth ties; check body/shadow size, anchor, direction, selection and animation cadence at near/far zoom.
  - **0.6.7.16.24:** Ship reflections use source alpha, do not request duplicate shadows; central body/floor comparison and bounded batches.
  - **0.6.7.11:** Six ship reflection/body timing grids agree; cached compatibility gate added. Water occlusion, depth ties and runtime playback open.
  - **Acceptance:** Both ships, wildlife, Trader, Teutons and regular units in dense overlapping scenes; no terrain clipping or off-ground shadows.

##### 0.6.7.12 — Native combat & world effects (0.6.7.5)

- [ ] **E01 — Investigate + implement:** Measure native bow launch, impact and flight from original playback; distinguish source animation duration (495/528 ms) from travel time. Replace the existing post-damage ten-tick trace only after the actual model is established.
  - **Acceptance:** Deterministic release/impact tests with and without visual consumer, moving/dead target cases and unchanged gameplay unless a documented 0.6.6 correction is required.
  - **0.6.7.12:** Separate ordinary and fire cosmetic lifetimes (10 and 11 ticks at 20 Hz) derived from 495/528 ms art durations. Authoritative hit/flight timing, scatter, projectile elevation and moving target behavior unchanged and unverified.
- [ ] **E02 — Investigate + implement:** Resolve ordinary Arrow1/2/3 variant selection, launcher and target anchor/height, fire-arrow timing and arc; retain source class mapping for archers, tower, camp and battleship.
  - **Acceptance:** Per-source shot/impact captures; optional missing clip does not change simulation, fog privacy and no hidden endpoint leakage.
  - **0.6.7.12:** Ordinary Arrow1/2/3 are selected using a deterministic presentation-only endpoint/tick hash; native variant rule unknown. Ranged inherits building_projectile_class=Fire_Arrow, now applied to structure-target presentation. All four original body/shadow grids retained; source anchors and arc still open.
- [ ] **E03 — Investigate + implement:** Decode and connect original damage and catapult effect entities (Damage1/2, Gule explosion/fire/smoke/shadow); determine which are used in each native event, including catapult placement and impact.
  - **0.6.7.16.25:** Combined preview respects reduced environmental effects for experimental damage/siege visuals.
  - 0.6.7.16.14: Catapult body/shadows and destruction audited; impact fire/smoke experimental, default off; source event scheduling unresolved.
  - **Acceptance:** Source/script or observed event mapping and render tests; correct lifetime/position, no fake damage or double hit.
  - **0.6.7.12:** Source Gule shadow aligned with six stone frames; indexed explosion triggered on actual existing siege impact. Damage1/2 connected to script-backed mushroom, concentration stone and horn events. Fire/smoke source assets decoded, not automatically spawned; placement, native flight, blending and precise impact behavior open.
- [ ] **E04 — Investigate + implement:** Extend the decoder for unsupported Heal/Teach visual IMGRLE and remaining ritual/magic resources; inventory Death Magic, Lightning variants and other effects, map only to confirmed in-scope spells/items and actual action timing.
  - 0.6.7.16.14: Wrath of Jupiter Lightning3 now emitted on committed targets; other ritual/IMGRLE gaps remain.
  - **Acceptance:** Independent pixel/frame validation and original event playback; Starvation drain and Teuton Uprising raid semantics remain provisional; native visual and gameplay acceptance open.
  - **0.6.7.12:** Strict local type-5 RGB555 sample decode (including three empty boundary records in Damage1/2). Heal/Teach feedback and selected item lightning events connected to existing action moments. Finger of Death visual precedes its unchanged five-second delayed hit. Type-5 additive compositing is provisional; other magic/ritual triggers open.
- [ ] **E05 — Investigate + implement:** Audit and integrate confirmed ambient/context effects (fire, smoke, chimney smoke, water steps, item bag, exclamation marks, feedback) not yet mapped or only partially covered; exclude campaign-only use.
  - **0.6.7.16.25:** Combined preview enables existing vegetation and Watersteps only when reduced effects are off.
  - **0.6.7.16.24:** Source 700 ms Feedback timeline verified; one-shot no-depth-write marker on admitted movement, attack and approach.
  - 0.6.7.16.14: Optional damage smoke/fire thresholds are modern preview choices, not source rules; ambient feedback remains incomplete.
  - **0.6.7.16.4:** Seven original leather bag rows recovered; one closed bag per visible loose-item position, not chest contents. Fire/smoke triggers remain open.
  - **0.6.7.16.5:** Source classes and item-holder opening audited; exact automatic emitters and interaction animation remain open.
  - **Acceptance:** Source-to-event coverage table, visibility and lifetime checks, no unbounded object allocation.
  - **0.6.7.12:** Gallery expanded with 22 source clips (272 image rows/directions), including fire, smoke, chimney, fog and water steps. No authored instances of audited effect classes found in the 22 strategic object lists; source ambient spawn/attachment rules remain open, so no guessed ambient triggers enabled. Four duration inconsistencies explicitly retained in export evidence; use sum of positive frame durations for preview.
- [ ] **E06 — Verify + correct:** Stress bounded projectile, casualty and effect histories with dense battles, missing art, tactical/strategic switches and fog; check dropped counters and presentation independence.
  - 0.6.7.16.14: Four-second bounded presentation history and new NUnit cases; dense runtime tests remain pending.
  - **Acceptance:** No unexplained losses or gameplay divergence; profiler and deterministic test evidence.
  - **0.6.7.12:** Optional 4,096-entry effect ring, two-second retention, chronological overflow counter and fog/chunk checks; per-effect GPU cap 32 MiB, F8 and benchmark counts. 190 Python cases passed and 8 NUnit cases authored (not executed). Native visual parity, 20k full-battle performance, shader compilation, fog and lifecycle runtime tests open.

##### 0.6.7.13 — Native contextual HUD & input (0.6.7.6)

- [ ] **H01 — Investigate + implement:** Derive exact context panel geometry and ordered command slots from COMMANDS.XML, CMDBAR/INFOBAR and class-specific INIs for Gaul/Rome; use one layout for rendering and hit tests instead of generic shared positions.
  - **0.6.7.16.9:** Both native empty-menu sequences and source command attributes audited; shared availability for draw/dispatch. Dynamic context inheritance and exact order remain open.
  - **0.6.7.16.10:** Original empty-menu order/geometry and direct formation page implemented; unsupported actions disabled. Exact generated contextual order still open.
  - **0.6.7.13:** Audited 17 INIs/68 numeric rectangles and 150 command declarations. Source selection name/health geometry and 51px button art integrated; exact per-context command ordering and widescreen comparison open.
  - **0.6.7.16.8:** Context-sensitive button press retains semantic context and exact selected IDs; shared visibility for draw/press/release; unused roster slots hidden. Exact native order remains open.
  - **Acceptance:** Per-context table with source refs, slot rectangles, icon states, valid hotkeys and selection rules; both nations.
- [ ] **H02 — Implement + verify:** Finish single/multi-unit, hero/squad, civilian, mage, transport/naval, building, town/village/fortress/outpost, camp, ruin and Stonehenge panels as supported by gameplay; audit portraits and roster cards.
  - **0.6.7.16.25:** Owner-validated FIFO recruitment cards now expose all jobs via independent pagination; no invented cancellation gesture.
  - **0.6.7.16.24:** Interactive owned holder portraits with 59 px health strip and paginated overflow, release individual or all.
  - **0.6.7.16.9:** Separate commander and army bars, four native inventory cards, contextual owned queues and holder counts. Exact holder GUI and complete per-context behavior open.
  - **0.6.7.16.10:** Direct hero formation selection; no home recruitment in Stonehenge context. Holder GUI still open.
  - **0.6.7.16.4:** Live paginated item picker for co-located visible items; source chest content marker kept separate from inventory. Exact original container panel still open.
  - **0.6.7.16.5:** Optional source AAF selection-title preview with full Unicode fallback.
  - **0.6.7.16.1:** Site-specific Stonehenge panel and ritual dispatch; one global ritual remains enforced. Full native contextual behavior open.
  - **0.6.7.13:** Added building/Teuton portraits, exact authored civilian portraits, visible structure health and Stonehenge portrait. Full queue/holder, class-specific panels and inventory geometry open.
  - **0.6.7.16.8:** Cancel stale contextual button release rather than reinterpret after selection or page changes.
  - **Acceptance:** Every in-scope context shows only relevant commands and authoritative values; no selection/ownership leaks or unintended actions.
- [ ] **H03 — Implement + verify:** Complete original icon states, item/skill/research/ritual/learn/explore/tribute and command coverage, health/food/XP/loyalty/garrison gauges where native; retain honest disabled state for unavailable mechanics and audit missing Roman mule and generic hero portraits.
  - **0.6.7.16.9:** Five new stat icons; source value rows and authoritative equipment statistics. Full native icon/action coverage and two missing rituals remain open.
  - **0.6.7.16.4:** Four source inventory slot frames (normal/glow for each nation), preserve authoritative use/drop/transfer/pickup.
  - **0.6.7.16.5:** Reuse recovered mist, possess and mass-healing command icons; unresolved commands retain text.
  - **0.6.7.13:** 375 exported textures (109 additions; 266 unchanged), town/ritual/food-sales states connected to existing actions. Missing Roman mule/attach art and complete source command matrix open; two unsupported rituals remain disabled.
  - **Acceptance:** Command matrix linked to 148 core audit cases (no campaign travel); click/Shift/hotkey/state parity, no fake XP or active unavailable actions.
- [ ] **H04 — Investigate + implement:** Match original minimap projection, camera footprint, click/pan and any additional verified native interactions. ClassicHudMinimap is fog-filtered at 4 Hz and supports experimental click/drag centering; preserve fog and world/strategic controls.
  - **0.6.7.16.9:** Fog-visible Teuton camp markers; source empty-color constant documented without assigning unverified meaning. Native palette remains open.
  - **0.6.7.16.1:** Sample authored terrain, invert source Y and retain fog filtering; add source-backed black cave/ruin markers. Native colors and projection acceptance remain open.
  - **0.6.7.13:** Camera click/drag on the fitted image, input capture and clipped ground footprint. 4 Hz fog refresh unchanged; source projection/window behavior and runtime input/fog tests open.
  - **0.6.7.16.8:** Clip the actual ground-plane quadrilateral against the map, use true world aspect for click and drawing, with pooled buffers. Native minimap projection and palette still require original comparison.
  - **Acceptance:** Click position maps correctly to world, no unintended order or hidden-unit reveal; compare native behavior and profile refresh.
- [ ] **H05 — Investigate + implement:** Match original fonts/metrics, labels, tooltips, cursors/targeting/selection feedback, drag and selection hit regions, panel states and transitions; retain the historical text/clipping fixes.
  - **0.6.7.16.25:** All 30 class selection radii source-verified; authored click hit proxy uses class and camera scale; exact native pick, cursor dispatch and drag remain open.
  - **0.6.7.16.24:** Current-visible holder click dispatch; stable queued IDs, page left/right navigation, admission-aware attack and approach feedback.
  - **0.6.7.16.9:** Raw command metadata and declared shortcuts retained in audit; no speculative rebinding. APF/IDC and runtime comparisons remain open.
  - **0.6.7.16.10:** Source cancel art/target cancellation and pointer semantic guard; source command child rules preserved. Original APF/IDC and full shortcut binding remain open.
  - **0.6.7.16.4:** Two 32px standalone CUR images decoded with hotspots; gallery only until IDC mappings confirmed. 28 font files inventoried; no glyph export.
  - **0.6.7.16.5:** Eleven AAF fonts decoded, 2454 glyphs; opt-in two cursor preview with exact hotspots, but APF/IDC role binding unresolved.
  - **0.6.7.13:** 350ms delayed command tooltip and fallback labels. Three CUR directories (seven images) and 28 font files audited; source cursor mapping and font rendering not established.
  - **Acceptance:** Original-size comparisons and click/keyboard tests; both languages where supported and both faction skins.
  - **0.6.7.10.5:** Contextual selected/hovered structure labels; F7 diagnostic labels retained. Original fonts, cursors and full HUD remain open.
- [ ] **H06 — Verify + correct:** Validate geometry/input at 4:3 (1024x768), FHD, QHD, ultrawide and 4K. Distinguish native reference layout from deliberate wide-screen adaptation.
  - **0.6.7.16.25:** Queue cards use existing bounded holder layout and overflow page; actual resolution and interaction tests pending.
  - **0.6.7.16.24:** Holder page size uses existing layout slots; clamp after roster shrink or resolution change. Runtime resolution checks remain open.
  - **0.6.7.16.9:** Seven resolution cases covering both skins and shared inventory/value geometry, plus one reference geometry case; NUnit not run.
  - **0.6.7.16.10:** Seven empty-menu geometry cases, four command availability cases and three interaction/mapping cases; NUnit not run.
  - **0.6.7.13:** Seven resolution arithmetic checks, 13 NUnit cases authored (not run). Actual UI Toolkit rendering, DPI, clipping and pointer acceptance open.
  - **0.6.7.16.8:** Added camera resize round-trip and minimap geometry regression cases; actual Unity UI Toolkit interaction and DPI still open.
  - **Acceptance:** No overlap, invisible text, stretched minimap, click-through or inaccessible commands; screenshot and interaction evidence.

##### 0.6.7.14 — Terrain, water, vegetation & environment (0.6.7.2)

- [ ] **T01 — Investigate + implement:** Calibrate source terrain texel density, mask polarity/family/ordering, road and ground transitions; current renderer has additional world-aligned water masks but the blend is provisional.
  - **0.6.7.16.25:** Persisted default-off combined native seam, shore and lighting candidates; keep individual diagnostics.
  - **Acceptance:** Aligned terrain patch comparisons, chunk seams and correct map-type/season transitions.
  - **0.6.7.10.5:** Separate authored texel density (64,46); exact transitions and mask semantics remain open.
  - **0.6.7.10.6:** Preserve IDs 0–15 in authored corner lattice and bind source Ground 2 separately (67,443 ID-1 samples across maps). Layer 2 retains its original priority and texture alias. All original transition-grid values are zero; actual mask blend/phase remains open.
  - **0.6.7.14:** 96 comparison patches, 16 uniform source IDs and eight shoreline cases. All 56 masks, all 22 maps and all 1,736,704 zero transition samples audited; source blend and phase remain open.
  - **0.6.7.16.11:** All 224 mask corner samples confirm black coverage at occupied corners; 512 rectangular neighbor pairs audited. F12 opt-in edge-normalized blend, no modification of source masks. Exact native projection, priority blend and runtime remain open.
- [ ] **T02 — Investigate + implement:** Measure actual shallow/deep water cadence and shoreline wave behavior; provisional 5 FPS water, four-second wave cycle and 35% maximum blend are not native measurements.
  - **0.6.7.16.25:** Combined profile can enable experimental shore and Watersteps without changing navigation.
  - **Acceptance:** Paired sequence comparisons across seasons, clear coast/river/lake boundaries; reduced-motion behavior remains deliberate.
  - **0.6.7.14:** Source layer 12 → 10 wave association confirmed; F10 opt-in authored shallow/land wave band, 33,350 interior matching patches. Native blend/cadence and runtime open; no navigation changes.
  - **0.6.7.16.11:** Correct layer 14 as Roman-road land; layer 15 is invalid. 22 authored maps / 1,724,950 interior patches checked; 26 additional shallow/land patches. Wave and water cadence still provisional.
  - **0.6.7.16.13:** Watersteps source four rows, eight directions, 800 ms; all 32 crops and origins matched prior Fidelity export. One-shot gallery expiry/replay. Exact engine trigger, shore/water cadence and runtime remain open.
- [ ] **T03 — Investigate + implement:** Complete native natural-object/vegetation coverage and variant placement where supported; original 12 static foliage samples per season coexist with fallback grass and provisional scales. Determine actual wind/tree motion and ground shadows.
  - **0.6.7.16.36:** Native vegetation, motion and static decor use their own atlas pixel scale; playback semantics and actual culling remain open.
  - **0.6.7.16.25:** Combined profile respects reduced environmental effects for vegetation motion.
  - **0.6.7.16.4:** Three source-exact fountain/well loops, 24 frames per season, all 72 source crops verified; trees and crop ping-pong remain open.
  - **0.6.7.16.5:** Source declares mismatched animation steps/frames and timing; no guessed loop activated.
  - **Acceptance:** Three seasons, native variants/anchors and wind/grass if present, fog/terrain overlap, no collision changes without gameplay review.
  - **0.6.7.10.5:** Source DECORS offsets and optional seasonal atlas packs; 159 body/116 shadow entries per season, 33 unsupported variants. Animations remain open.
  - **0.6.7.10.6:** 192 bodies/123 shadows, zero unsupported entries per seasonal selected catalog; all 945 atlas crops checked. 40 direct-color frames independently decoded; Riverside coverage 1,223/1,223 grid and 133/133 selected static records. Animation, depth and runtime acceptance remain open.
  - **0.6.7.14:** 80 source fish frames (720 ms loop), 240 verified seasonal crops, optional separate atlas, visible-only instanced animation and reduced-motion freeze; all previous static art byte-identical. 26/27/14 multi-row seasonal decoration declarations audited; 18/19/6 timing mismatches retained. Tree wind, fish movement and native shadow parity open.
  - **0.6.7.16.11:** Oak stump: seven source frames at 200 ms; 31 motion rows per season, old 24-row atlas remains accepted. Verified all 93 crops, including 72 prior crops; 18 existing other atlas files identical. Source trigger and wreck/tree/crop behavior remain open.
  - **0.6.7.16.12:** All three wrecks now use 45 independently exported body/reflection/shadow crops per season, shared 1000 ms clock and static fallback. 135/135 crops verified; 24 previous files identical. Exact native depth/blend, GPU and paired runtime comparison remain open. Tree/crop mapping remains unproven (43 seasonal declarations).
  - **0.6.7.16.13:** 43 aliases / 28 unique entities, 6 stored RLE rows vs 11 XML logical rows; 168/168 composed raw crops verified and row zero matches static art. Optional local diagnostic atlases; 13 nonzero times sum to 3460 ms vs 6200 declared. No guessed playback.
- [ ] **T04 — Verify + correct:** Compare terrain elevation/relief, fog explored/unexplored presentation, territory/strategic overlay, weather and day/night only as supported by original Classic; identify deliberate AoC-only presentation rather than silently treating it as native.
  - **0.6.7.16.25:** Combined profile includes conservative fog and candidate lighting; no raw light-map debug view or simulation changes.
  - **Acceptance:** Paired map scenes, tactical/strategic transitions, no private information leaks, no invented native effects.
  - **0.6.7.10.5:** Raw height conversion 22 mm/sample fitted to original screenshot; native light and remaining presentation acceptance open.
  - **0.6.7.10.6:** Exact source light bytes attached to authored mesh vertices; F9 toggles a provisional 16-neutral visualization (off by default), F8 records the mode. No claim of original light equation or sprite lighting parity.
  - **0.6.7.14:** 6,946,816 light samples audited (0–21); independent F11 raw light visualization, F8 capture flags. Actual light equation, sprite/environment lighting, fog and Unity acceptance open.

  - **0.6.7.16.11:** F8 captures sampled weather, day/night, wind, brightness, precipitation, reduced effects and F12 mode. Fogs and Watersteps are source-declared visual entities; native weather and fog-of-war equations remain unverified. No minimap BMP reference resolved in the two source packs.

  - **0.6.7.16.13:** Visible active Mist uses the original intro then looping sequence; 30 source crops match prior Fidelity. F8 count, reduced-effects suppression, gallery replay; clouds blend and fog-of-war equation remain open.

##### 0.6.7.15 — Camera calibration & complete local art pipeline (0.6.7.1 + shared)

- [ ] **C01 — Measure + correct:** Measure original orthographic projection and zoom from known equal-length perpendicular ground axes and common world distance. Current pitch/yaw 45°, zoom 10–32/default 18 and 44 px/world-unit source art scale remain provisional.
  - **0.6.7.15:** Recomputed prior Riverside anchors with fixed model (0 px X, max 0.542 px Y); new authored profile limits 5–32 and explicit sprite scale. No new independent capture.
  - **0.6.7.16.8:** Historical source anchors revalidated from actual Riverside BFHP: 3/3 positions and elevations, 6/6 decor bytes; 4/4 source hashes match. Multi-span profile fitter validates consistency of 3–64 manually annotated pairs at one viewport height. No new reference PNG.
  - **Acceptance:** Measured original PNG/JSON, fit residual and valid known span; calibrate defaults only from reproducible evidence.
  - **0.6.7.10.5:** Three original building matches support authored pitch 45/yaw 0, reference 64 px/m and resolution-based zoom. New paired runtime capture required.
- [ ] **C02 — Measure + correct:** Compare unit/building/vegetation/terrain scale, anchor, panning/edge behavior, selection and tactical-to-overview restore at matched resolution; adjust shared transform rather than independent arbitrary offsets.
  - **0.6.7.16.36:** Native object bodies, labels and shadows now use their pack-specific pixel scale rather than inheriting the settlement atlas scale; original exporters agree at 44, no new projection fit.
  - **0.6.7.15:** Reference-height-aware initial zoom, authored terrain lab profile, F8 actual camera pixel dimensions; seven NUnit cases authored, not run. Matched runtime scale, controls and resizing remain open.
  - **0.6.7.16.7:** Preserve calibrated tactical pixel density on viewport resize and overview return; cancel stale pointer capture. Three new NUnit cases authored, not run. Original paired calibration remains open.
  - **0.6.7.16.8:** Correct visible anchor on wheel retarget and retain pre-clamp density through resize round trips; original map comparison, input feel and native runtime remain open.
  - **Acceptance:** Matching silhouettes and ground scale, no clipping or projection/selection mismatch; retain reference and measured profile.
  - **0.6.7.10.5:** Authored visual scale 44/64, separate calibration file and corrected source anchors; unit scale and full runtime measurements open.
- [ ] **C03 — Implement + verify:** Build a consolidated local-pack preparation/verification procedure for terrain S/A/W, architecture AS/W, units, supplement, shadows, foliage, HUD, fidelity, directional composite/layer packs. Validate dependency, version/schema, full pack inventory, optional features, clean old/absent/corrupt fallbacks and atomic replacement.
  - **0.6.7.15:** 25-pack central manager with source/dependency hashes, complete inventory receipts, optional candidate packs, staged replacement and backups. Seven real packs / 1,057 files regenerated and verified here in 0.6.7.15. Owner supplied a subsequent 25/25 current, source-checked verify log for 0.6.7.15. The seven available packs also verified unchanged with 0.6.7.16; runtime loading/fallback acceptance remains open.
  - [x] **C03 offline implementation and verification (0.6.7.16.7):** Clean 25/25 export; 2108 files, 1000 PNGs fully decoded; source SHA-256 and independent maps/fidelity verifiers passed. Structured evidence and logs retained.
  - [ ] **C03 runtime acceptance:** Actual Unity loading, old/absent/damaged pack fallback and retry, including new isolated HUD/terrain PlayMode fixtures, remain unexecuted.
  - **Acceptance:** One repeatable documented sequence (or orchestration tool); complete export/verify logs, source and manifest hashes, no distributed original assets or Library changes.

##### 0.6.7.16 — Complete visual acceptance & regression closure (0.6.7.7)

- [ ] **V01 — Verify + correct:** Owner baseline 0.6.7.16.32.3 passed managed/player launcher, EditMode 1291 + two expected skips, PlayMode 36, and owner-reported full --final. Current 0.6.7.16.39 requires rerun; no newer owner results after 0.6.7.16.32.3 have been supplied. Keep actual test logs and fix compile/runtime regressions.
  - **Acceptance:** All required tests discovered and pass, clean logs for relevant code/shaders; no historical Python result substituted for C# execution.
  - **0.6.7.16:** 226/226 offline Python regression tests passed across 25 suites (13 new); the standard `--final` runner was attempted but all 17 jobs were blocked because `dotnet` was not executable here. Unity/NUnit and shaders not compiled; no runtime pass.
- [ ] **V02 — Verify + correct:** Execute paired original-vs-candidate visual matrix: camera, all seasons/maps, both nations, cities/fortifications, all unit/pose groups, effects, HUD/controls, color/shadows/fog. Use Fidelity Lab/F8 and video for timing.
  - **0.6.7.16.25:** Explicit baseline/candidate profile comparison procedure in checkpoint; no paired runtime capture yet.
  - **Acceptance:** Per-case PASS/FAIL/BLOCKED/NOT RUN, original/candidate PNG+JSON or recorded sequence with settings, reproducible steps and discrepancy closure.
  - **0.6.7.16:** 39 comparison cases (22 authored maps, 17 thematic groups), including 14 authored gameplay previews blocked by admission. F8 schema 4 records actual map ID, player owner code and experimental flags. Fidelity Lab exports reference identity, mode, season and optional world span; correct authored profile/slider limits. No new paired originals or timing recordings supplied.
- [ ] **V03 — Verify + correct:** Run actual full-render 5k/10k/20k active-unit Unity and Windows player workloads with real AI/economy/combat, dense visible fight, fog and tactical/strategic switches; verify steady >=20k actual living units for final workload, report dropped effects.
  - **Acceptance:** CPU/GPU P95/P99/max, memory/VRAM, allocations, sprite/atlas diagnostics and no unexplained overflow. Do not infer performance from nominal atlas bytes.
  - **0.6.7.16:** New JSON metadata bound to the fixture CSV by SHA-256; review recomputes 300-frame actual living-count, frame timing and overflow diagnostics, separates editor and Windows player 5k/10k/20k coverage. No actual render samples; current fixture is tactical only and does not prove a long soak or dense fight.
- [ ] **V04 — Verify + correct:** Validate fresh startup, asset load failure/retry, repeated match start/end, scene switching, fallback, memory release and original clipping/text regressions. Confirm clean package and local-only originals. 0.6.7.16.30 adds source-level restart, disable, audio disposal and isolated reload regressions; 0.6.7.16.31 adds startup/scene failure cleanup, explicit generated mesh ownership and component-removal regression. PlayMode tests pending execution.
  - **Acceptance:** Actual logs/profiler and Windows player run; no source art redistribution.
  - **0.6.7.16:** Six explicit lifecycle evidence cases and source archive validation. Actual clean import, pack fallback/retry, repeated match cleanup, player launch and memory tests still open.
- [ ] **V05 — Acceptance:** Reconcile all above and earlier FA-V01–V04/CK-12.10 visual gates. Close only source-backed implemented and executed cases. Carry independent gameplay gaps to 0.6.6 and final integration to 0.6.11; no Adventure requirement.
  - **Acceptance:** Signed-off evidence checklist with no unresolved mandatory 0.6.7 defects; Remastered HD still blocked until all Classic gates close.
  - **0.6.7.16:** OPEN. No 1:1 visual certification or automatic acceptance; the new review tool checks evidence completeness and descriptive statistics only. Remaining A/U/E/H/T/C defects and gameplay gaps are not waived.

#### Evidence and re-audit findings

- Current source inspected from the 0.6.7.9 ZIP, including `ClassicCameraRig`, `ClassicSettlementRenderer`, `ClassicSpriteArmyRenderer`, `ClassicHudMinimap`, `PrototypeView` and its Conquest/Structures partials, `ChunkTerrainRenderer`, `ChunkVegetationRenderer`, `LocalClassicHudPack`, `ClassicVisualCapture`, `ClassicRenderBenchmark`, and the local art preparation scripts. `ClassicSettlementRenderer.RenderDirectionalWalls` explicitly retains the single-cell sample and long-wall closed-gate proxy. `ClassicSpriteArmyRenderer.DrawArrows` consumes ten-tick committed-attack visual snapshots; no native flight model is established. `ClassicHudMinimap.Refresh` remains throttled to 0.25 seconds; the main HUD draws its image without a native minimap click/pan path.
- Reopened the original CK `data.pak` (SHA-256 `763580361887d7a330cf3f332e406303734412d85e23fca22365452246f3a7d4`) and `assets.pak` (SHA-256 `b37056cbb45dad69bef5b7f670756131bc3d376cefbda5888b3982d064a5c810`). `CLASSES/GATE.SC.XML` declares native `CVXGate`; `SUBAI/GATE_OPEN.VS`/`GATE_CLOSE.VS` call `OpenNow`/`CloseNow` then sleep 10000ms. The named entity index exposes directional walls, but does not establish a separate gate animation resource. `CLASSES/ARROW.SC.XML` and `FIRE_ARROW.SC.XML` point to visual entities, not authoritative travel timing. `assets.pak` contains Heal/Teach, Damage1/2, Gule explosion/fire/smoke/shadow, Death Magic and Lightning entity definitions; presence alone is not proof of when/how the original engine uses them. Heal/Teach XML durations are 1800/2000ms respectively; visual decoding remains a separate task. `data.pak` contains faction command bar and class-specific infobar INIs; use them in H01. No original executable or new export was run for this re-audit.
- Recover overlooked legacy issues from `docs/ck/CK-12_07_UNITS_ANIMATIONS.md`, `CK-12_08_SHADOWS_PALETTE_DEPTH.md` / `CK-12_08_VALIDATION.json`, `CK-12_09_HUD.md`, `CK-12_10_VISUAL_FIDELITY.md`, `CK-12_12_RENDERING_PERFORMANCE.md`, `CK-13_ASSET_INTEGRATION.md`, `CK-13_14_VISUAL_INTERFACE_FIDELITY.md`, and the 0.6.7 through 0.6.7.9 visual checkpoints. Legacy statements such as gallery-only walls, unimplemented mule sprites or all-source projectile assets not used in runtime are historical, superseded by later source changes. The tasks above carry forward only the residual gap or verification requirement.
- Latest recorded offline regression: 128/128 Python tests across 14 suites in 0.6.7.9; 14 new NUnit cases authored, not run there. This re-audit does not rerun or certify those tests. No current paired original screenshots, native motion recordings, C#/Unity runtime logs or 20k GPU measurements were provided for this audit.
- Use `docs/ck/CK-0.6.7.7_VISUAL_AUDIT.md` and `CK-12_10_ACCEPTANCE_TEMPLATE.md` as evidence worksheets, updating them as tasks close. Use `tools/record-classic-visual-pair.py`, `compare-ck-capture.py`, `compare-ck-images.py`, `run-classic-acceptance.py` and the Classic Rendering benchmark as appropriate. For V02, do not mark a screenshot-only test as proving motion timing.
- The historic 150-command ledger remains 148 core plus 2 deferred Adventure commands. The 146 partial and two missing core gameplay cases are still tracked in 0.6.6. No gameplay or HD acceptance is claimed here.

#### 0.6.7.10 source checkpoint

- `docs/ck/CK-0.6.7.10_SOURCE_EVIDENCE.json` records source hashes and counts; `docs/ck/CK-0.6.7.10_VISUAL_CHECKPOINT.md` records changes and local import commands. The previous finding that long segments were only an unconfirmed gate proxy is superseded: actual original class declarations identify them as native gates, with static panel layers.
- 133/133 Python tests passed across 14 suites; 16 NUnit cases authored, not executed. Both seasonal service packs were exported and all 64 body layer crops and 22 shadows verified against source decoding. No original game or Unity runtime was executed.
- Historical continuation after 0.6.7.10.4: compile and validate Riverside development preview, recover scenario/start rules and native dynamic gate footprints, integrate unbound objects and source geometry, and calibrate before expanding authored map admission. A01–A05 remain partial; A06 is deferred. No source-only changes count as runtime acceptance.
- Historical continuation after 0.6.7.10.5: recover remaining decoration encodings, native lighting/transitions, footprints and scenario rules.
- Historical continuation after 0.6.7.10.6: compare regenerated decoration packs and full terrain layers in Riverside (F8 with F9 off/on), resolve exact blend/lighting and source gate placement/closure, then scenario rules and authored admission. 0 accepted / 11 partial / 25 other open tasks. 159 Python tests passed; five NUnit cases not executed. Remastered HD blocked.
- Historical continuation after 0.6.7.10.7: verify the local footprint comparison and original camera start in Unity; recover the dynamic gate-panel ownership/closed-open mask and native approach/exit rules without clearing unrelated static cells; validate original scenario starts, AI and victory runtime before expanding authored admission. 0 accepted / 11 partial / 25 other open. 164 Python tests passed; four new NUnit tests authored, not executed. Remastered HD blocked.
- Historical continuation after 0.6.7.10.8: compile and play-test both Riverside preview modes, validate experimental gate routes, animation and source panel geometry; recover actual entrance/exit and static destruction ownership, native scenario start/AI semantics and broader authored map admission. 0 accepted / 11 partial / 25 other open; 170 Python tests passed, three new NUnit tests authored and unexecuted. Remastered HD blocked.
- Historical continuation after 0.6.7.10.9: validate actual Riverside building access, gate routing, candidate point semantics and holder fallback, then recover static collision ownership, scenario/AI starts and broader map admission. 0 accepted / 11 partial / 25 other open; 174 Python tests passed, three new NUnit tests authored and unexecuted. Remastered HD blocked.
- Historical continuation after 0.6.7.10.10: compile and validate Riverside and Mountain Battlegrounds, including held recruitment, release and four-player performance. Resolve original initial armies, diplomacy/AI rules and unsupported source object subsystems, exact access/fortification ownership, then expand admission. 0 accepted / 11 partial / 25 other open; 179 Python tests passed, nine new NUnit cases authored and unexecuted. Remastered HD blocked.
- Historical continuation after 0.6.7.10.11: proceed to **0.6.7.11 — Unit Animations, Palettes & Shadows** (U01–U06). A01–A05 remain partial, A06 deferred. Explicit acceptance blockers: native starts/AI/relations, static footprint ownership, actual gate/access/naval paths, full object behavior, all eight preview launches and remaining map admission. Do not equate phase transition with map acceptance. 0 accepted / 11 partial / 25 other open. 183 Python tests passed; four new NUnit tests authored and unexecuted. Remastered HD blocked.
- Historical continuation after 0.6.7.11: proceed to **0.6.7.12 — Native Combat & World Effects**. U01–U06 remain partial; original hero variants, transitions, palette ramp, occlusion, paired runtime and 20k tests remain open. See `docs/ck/CK-0.6.7.11_UNIT_CHECKPOINT.md`. 0 accepted / 17 partial / 19 other open. 186 Python tests passed, ten new NUnit cases authored and not executed. Remastered HD blocked.
- Historical continuation after 0.6.7.12: proceed to **0.6.7.13 — Native Contextual HUD & Input**. E01–E06 remain partial; native flight, variant selection, compositing, ambient spawn/attachment rules, full ritual coverage and large-battle runtime remain open. See `docs/ck/CK-0.6.7.12_EFFECT_CHECKPOINT.md`. 0 accepted / 23 partial / 13 other open. 190 Python tests passed; eight NUnit cases authored and unexecuted. Remastered HD blocked.

#### Historical source checkpoint record (0.6.7 to 0.6.7.9)

The checked records below are preserved for provenance. Their older statements about open work were true at the recorded release, not the current backlog. The consolidated checklist above is authoritative for 0.6.7 continuation.

- [x] 0.6.7.1/0.6.7.6 first source batch: use original 53px command-bar rectangle, 80px upper bar, separate 104px frame and 70x76 thumbnail, nation-specific x positions and 114px info start in local Classic skin. Preserve the existing responsive policy and command meanings; fit minimap without stretching. Native frame is clipped to the upper bar and current assets remain compatible.
- [x] Record explicit ground-axis world span and HUD rectangles in capture schema 3; compare normalized horizontal/vertical scale only when both sides specify a known span. Keep legacy capture comparisons supported. Add three Python and seven Unity EditMode regression cases (Unity cases not executed).
- [x] 0.6.7.2/0.6.7.3 source batch: export all 20 water frames, validate and animate using shared textures; preserve schema-1 packs and reduced motion. Export both Teuton camp seasonal bodies and both original cave entrances; integrate fog-aware chunk rendering and extend architecture gallery. Report upgraded pack availability in captures.
- [x] 0.6.7.4/0.6.7.5 source batch (0.6.7.2): export eight original Teuton body and eight matched shadow clips (1320 frames each), all eight source body timelines exact according to exporter metadata. Render visible independent Teuton field troops with observed facing/movement/strike metadata and camp-local identity; preserve labels until actual body submission. Extend gallery and bounded atlas budgets. Neutral wolf attack presentation uses the existing strike clock and faces prey. No gameplay timing changes.
- [x] 0.6.7.4/0.6.7.5 source batch (0.6.7.3): retain bounded neutral Teuton casualty snapshots at death; render original one-shot death clips and matching shadows when visible, with an exclusive 8800ms expiry and original ownership/facing. Export and independently verify four 32-direction arrow grids and matching shadows (2048 body frames and 2048 shadow frames); source-only until native trajectories are established. Add explicit Pillow dependency instructions and report unmatched shadow identity/reason.
- [x] 0.6.7.3/0.6.7.4/0.6.7.5 source batch (0.6.7.4): export and independently verify Trader's three native body and three shadow grids (504 frames each); use the Wagon visual slot with fallback. Suppress false corpses after successful cargo delivery via short-lived retirement evidence. Append the original camp silhouette to both seasonal architecture shadow atlases; keep legacy 12-entry packs valid. Load original 32-direction arrow assets and shadows in the shared atlas loader and gallery. No invented live trajectories or cave silhouettes.
- [x] 0.6.7.2/0.6.7.5 source batch (0.6.7.5): use original wave and shore-rock layers from existing complete terrain packs, with a second world-aligned water lattice, shared shallow/deep threshold, shoreline and depth blending, and a provisional frozen/looping wave phase. Add two comparison patches. Separate airborne bird and siege-stone body and shadow anchors; share the existing stone arc between native and fallback rendering. No simulation or map geometry changes.
- [x] 0.6.7.3/0.6.7.6 source batch (0.6.7.6): export all 32 directional wall bodies and silhouettes per season into independent schema-3 reference packs; retain connection points and layer sort metadata. Add a paginated gallery and explicit gate policy actions with original open/close icons. No runtime wall-direction mapping, gate animations, native temporary gate commands or gameplay changes.
- [x] 0.6.7.3/0.6.7.5 source batch (0.6.7.7): use optional directional short-wall bodies and matched silhouettes for the existing prototype wall sample, with a provisional projection-to-axis mapping and fallback to the legacy architecture pack; record and render bounded visible bow action traces from original Arrow1 art without altering damage. Record actual arrow/wall submissions in F8 diagnostics and nominal additional atlas bytes.
- [x] 0.6.7.5/0.6.7.6 source batch (0.6.7.9): source-backed ordinary/fire projectile classification; extend presentation traces to neutral camp combat, tower attacks, battleships and ranged strikes against structures. Independently request optional Arrow1/FireArrow clips; preserve damage and bounded history. Add port repair, correct tower price and suppress unrelated settlement recruitment for military structure contexts.
- [x] 0.6.7.3/0.6.7.6 source batch (0.6.7.8): export and independently verify 72 source body layers per season with original sort metadata; prefer the optional schema-4 atlas in the existing short-wall and closed-gate placeholder renderer. Preserve the composite fallback and union shadows. Implement source ten-second temporary gate overrides, distinct repair action, original O/C/R hotkeys and gate-context recruitment guards.

0.6.7.9: 128/128 Python tests passed across 14 suites; 14 new C# NUnit cases authored, not run; see `docs/ck/CK-0.6.7.9_VISUAL_CHECKPOINT.md`. Full native perimeter geometry, gate animation, impact synchronization, complete contextual HUD and paired acceptance remain open.

Offline regression for 0.6.7.8: 128/128 Python tests across 14 suites; 144 original body layer crops pixel-verified in both seasons; previous composite and shadow files unchanged. Eleven C# cases authored, not run. See `docs/ck/CK-0.6.7.8_VISUAL_CHECKPOINT.md`. Arrow timing, full geometry and visual acceptance remain open.

Offline regression for 0.6.7.6: 127 Python tests passed across 14 suites; real exports and independent PNG verification passed for four seasonal fortification atlases (64 bodies and 64 silhouettes total). Four Unity EditMode cases authored, not executed. See `docs/ck/CK-0.6.7.6_VISUAL_CHECKPOINT.md`. Native wall geometry, runtime sorting, gate animation and paired visual acceptance remain open.

Offline regression for 0.6.7.5: 125 Python cases passed across 14 suites; source VQ decoding and pixel comparison validated all six wave/shore-rock references in the three seasonal packs. Fifteen new Unity EditMode cases authored, not executed; shader compilation and GPU/paired acceptance remain open. See `docs/ck/CK-0.6.7.5_VISUAL_CHECKPOINT.md`.

Offline regression for 0.6.7.4: 125 Python cases passed across 14 suites (the new Trader suite passed after correcting a test-file syntax error). Targeted real source exports and independent PNG verification passed for three Trader body and three shadow clips and two seasonal architecture shadow atlases. Ten additional Unity EditMode cases authored and an existing cargo test extended; Unity and C# execution remain open. See `docs/ck/CK-0.6.7.4_VISUAL_CHECKPOINT.md`. Full pack re-export and paired runtime acceptance remain open.

Offline regression for 0.6.7.1: 117/117 Python tests passed across 12 suites, run separately; real CK source exports succeeded for three terrain seasons, two architecture seasons and three foliage seasons. Seven additional Unity cases authored, not executed. No Unity or C# execution. See `docs/ck/CK-0.6.7.1_VISUAL_CHECKPOINT.md`. Prior 0.6.7 results remain documented in `docs/ck/CK-0.6.7_VISUAL_CHECKPOINT.md`.

Offline regression for 0.6.7.3: 123/123 Python tests passed across 14 suites; real source arrow export and independent verification passed (four body and four shadow atlases). One new Unity EditMode fixture authored, not executed. See `docs/ck/CK-0.6.7.3_VISUAL_CHECKPOINT.md`. No complete pack re-export, Unity execution, paired visual acceptance or gameplay gate closure.

Offline regression for 0.6.7.2: 119/119 Python tests passed across 13 suites, including two new exporter cases; eleven Unity cases authored, not executed. See `docs/ck/CK-0.6.7.2_VISUAL_CHECKPOINT.md`. New Teuton source body and shadow exports were verified independently; C# and Unity execution remain open. No gameplay fidelity gate is closed.

### 0.6.6 — Complete Classic Gameplay

- [x] Re-read original COMMANDS.XML and Stonehenge scripts; implement partial `attack_unit_type`, positional unit `approach` and `moveinfight` (hero-only combat reposition with seven-second hold). Stable IDs, visibility and hostile checks, selection ownership and existing tactical queues retained. Ctrl modifier for typed attack is source-backed; approach binding is provisional.
- [x] Enable infrastructure in all managed stress faction counts and matching warmup; require it in runner and review. Add four tactical and two multi-faction NUnit cases and one Python regression method. All 108 offline Python tests passed; new managed benchmarks not measured here.
- [x] 0.6.6.1 source batch: moving-unit approach with visibility revalidation and queue continuation, Help Sacrifice late join for same-owner active ritual (requires explicit scenario research grant), authored linked cave travel including selected hero army and cancellation. Added shared regression coverage. No random-map cave placement or inferred default ritual unlock.
- [ ] 0.6.6.1 remaining: exact typed attack/approach/combat reposition semantics, allied ritual joining and native Help Sacrifice unlock/contribution behavior, native cave holder/exit geometry and random placement, Starvation amount/timing and Teuton tent behavior; paired observation required.
- [x] 0.6.6.2 source batch: melee stand-ground 120-reference-unit guard area, target-loss return and strike revalidation; stationary mage healing with original animation timing; civilian escort/central placement and mounted ranged class role; separate immediate tavern transactions from timed service jobs and correct HUD timer labels. Source-backed constants and provisional behavior documented.
- [ ] 0.6.6.2: exact native guard target ranking, queued-command exit, path/animation semantics, mage target ranking and hero stance behavior; combat, formation bonuses, hero command and progression parity still require paired original observations.
- [x] 0.6.6.3 source batch: 250/1000 loads and return to origin, full successful land unload retires wagon, partial delivery preserves overflow; ceasefire-gated foreign outpost tribute and land unloading (not foreign withdrawals); revalidate relation on arrival.
- [ ] 0.6.6.3 remaining: economy, settlements, garrisons, services, cargo, recruitment and research parity; native cargo holder geometry, mixed cargo, overflow, allied naval routes, unrestricted dispatch frequency, debt timing and native concurrency still open.
- [x] 0.6.6.3 historical diplomacy batch: queued offers, provisional mutual consent, ceasefire cleanup and victory warnings.
- [x] 0.6.6.4 correction: normal HUD uses existing direct relation change instead of unverified mandatory mutual consent; queued offer API retained for compatibility, not exposed by the standard HUD. No invented AI treaty negotiation.
- [ ] 0.6.6.4 remaining: paired original diplomacy interaction, actual relation and grant semantics, Allied victory toggle and team grouping, native score formulas, original multiplayer semantics. AI treaty responses are not a requirement unless verified in the original.
- [x] 0.6.6.4 siege/naval/wildlife source batch: retain valid automatic catapult targets, one-second idle search; non-hostile passenger boarding with reservations and cancel/revalidate; ShipS inherited full unload retirement, provisional same-water non-hostile port delivery; deer grazing/long movement/flee centroid, wolf avoidance/rest healing.
- [x] 0.6.6.4 neutral camp component: native roster limits, initial spawn credit, pair respawn, reserve/patrol roster, retirement and capture guard implemented in isolated `ClassicTeutonCamp` and regression cases.
- [x] 0.6.6.5 source batch: authored Teuton camp options, independent live roster, initial shelter, bounded field deployment/return, pair respawn, shelter feeding value, casualty retirement, provisional capture, basic typed combat/retaliation and visible HUD labels; wolf hunting against deer and vulnerable land targets; protect existing secondary hero rosters and assign separate known AI capture sites. Four NUnit cases added, not executed here.
- [ ] 0.6.6.5 remaining: native random placement, tent art/selection, neutral unit targeting and player control after capture, full patrol/holder/feeding/hunger and combat timing/rewards, Teuton Uprising and Starvation (native effects and timing unresolved), wolf pack engagement/split/towers and bird flight, siege geometry and allied vessel edge cases. New neutral combat is provisional and not covered by existing 20k benchmarks unless authored camps are supplied.
- [x] 0.6.6.4 AI source batch: all battle ships with fleet-only target lookup, preserve embark/disembark plans; recreate loaded cargo boat at compatible owned port when needed; reserve catapult crew slots and prioritize closed hostile gates.
- [ ] 0.6.6.6: native strategic squad, naval transport and siege/entry state machine; multiple armies, difficulty and original behavior; performance of the new paths unmeasured.
- [x] 0.6.6.6 source batch: optional generated Teuton tents with source count bounds, provisional deterministic placement and four original map restriction switches; seed whole wildlife groups using size-specific source ranges; split local wolf packs larger than four, avoid nearby towers/tents, preliminary crow following. Add per-AI Easy/Normal/Hard profiles from `AI/AI.INI` with combined dispatch cadence, candidate count/attention limits, mage ratios and Hard healing item use; remove arbitrary 40-unit recruitment cap. Eight NUnit cases prepared, not executed here.
- [ ] 0.6.6.6 remaining: native influence-based placement and other restrictions, cave pairing, captured tent army player control, full neutral combat, fish/bird flight, full pack dynamics, independent AI schedulers, rating caps, strategic recruitment/transport and defense personality; current runtime and stress results required. See `docs/ck/CK-0.6.6.6_GAMEPLAY_CHECKPOINT.md`.
- [x] 0.6.6.7: regenerate the original command ledger from data.pak; resolve party-only transport (CMD-006, CMD-009) as deferred Adventure scope. Separate scoped implementation and manual observations, keep observed differences pending and protect the recorded scope decision from evidence imports.
- [ ] 0.6.6.7: implement the two missing global rituals when their native effects are known; execute current C# tests, stress and paired scenarios before declaring Classic gameplay complete. See `docs/ck/CK-0.6.6.7_GAMEPLAY_AUDIT.md`.
- [ ] 0.6.7 visual implementation may proceed in parallel with unresolved gameplay verification; no Classic or HD release sign-off until the in-scope gaps close.

Ledger: 150 inventory entries; 148 required core cases (146 partial, 2 missing), 2 deferred Adventure cases, 0 unresolved classifications. All 148 core manual acceptance cases remain open. 0.6.6.7 offline Python regression: 112/112 passed (three new audit tests); no C# runtime execution. See `docs/ck/CK-0.6.6.4_GAMEPLAY_CHECKPOINT.md` and preceding checkpoints. Offline Python regression: 109/109 passed across 12 suites; eight new NUnit cases authored for 0.6.6.6; managed and Unity execution not available in the authoring environment.

## 0.6.5.1–0.6.5.4 — Combined Classic Acceptance continuation (0.6.5.1 candidate)

- [x] 0.6.5.1 Gameplay: guard invalid/eliminated recruitment requests; add three shared recruitment regression cases; implement manual-backed partial Wind of Wisdom, Golden Rain and Death Wish, eight new regression cases and revised ledger (141 partial, 2 missing, 6 unresolved, 1 scenario).
- [ ] 0.6.5.1 Gameplay: Starvation preview native amount/timing, Teuton Uprising, exact ritual targeting/timing, unresolved commands, actual paired gameplay; no 1:1 claim.
- [x] 0.6.5.2 Visual: add version/resolution/camera-checked paired capture geometry tool, evidence hashes and Stonehenge HUD with four available partial rituals.
- [ ] 0.6.5.2 Visual: actual original/candidate paired captures, animation/terrain/HUD/art tuning; no style changes claimed.
- [x] 0.6.5.3 Runtime: correct two-player managed and Unity render fixtures to explicitly enable infrastructure (previous null options disabled it), retain 4/8 faction limitation, add observable snapshot repeat, device CPU/GPU sample reporting and regression fixture.
- [ ] 0.6.5.3 Runtime: run fresh managed/Unity tests, full benchmark, long soak, complete player and independent profiler; observable hash is not full deterministic-state proof.
- [x] 0.6.5.4 Release: isolate final build output, retain run-linked manifest/log, validate imported manual evidence, stage clean source extraction without changing existing project.
- [ ] 0.6.5.4 Release: clean Unity import/startup/player, original assets/license audit and explicit scope decisions. Acceptance remains OPEN.

- [x] Run all 12 offline Python suites: 107/107 passed. Eleven new shared NUnit cases authored, not executed.

See `docs/ck/CK-13_14_ACCEPTANCE_CONTINUATION.md`. Historical 0.6.4.2 quick performance is not current infrastructure-enabled evidence. C# and Unity were not executed here.

## 0.6.5 Final Classic Acceptance

- [x] Re-run original `data.pak` command ledger audit (150 entries and reference hashes match the checked-in ledger).
- [x] Add full automated candidate runner, both Unity test platforms, launcher tests, Windows build, source ZIP and manifest review.
- [x] Generate 150 command evidence cases plus manual gates and explicit scope decisions.
- [x] Execute all 11 offline Python suites: 100/100 tests passed (10 new review tests).
- [x] User-reported Release build of 0.6.4.3 Aoc.Launcher succeeded; 0.6.4.2 quick performance evidence retained as historical.
- [ ] Execute 0.6.5 standard suite, actual full Unity 20k gameplay/rendering, long stability, clean packaging/startup.
- [ ] Paired original scenarios and evidence; five missing rituals, six unresolved commands, native economy/score and visual layout remain open.
- [ ] Agree Adventure/campaign, map editor, save/load and network scope before full-game parity claim.

See `docs/ck/CK-13_14_FINAL_CLASSIC_ACCEPTANCE.md`. 4/8 player benchmarks disable infrastructure; source candidate does not prove complete-game performance or 1:1 fidelity.

## 0.6.4.3 performance finalization

- User-reported 0.6.4.2 quick suite: six jobs passed; fixed 20,000 minimum population 20,000, P99 27.21 ms, 1/300 over budget. Gameplay P99 22.82 ms; profiling P99 23.99 ms. Managed tests passed; detailed new JSON not supplied.
- Added opt-in `--stress`: fixed 20k with four/eight factions; converging battle orders, repeated movement orders, and recruitment requests. Source implemented, not compiled or benchmarked here. Battle intensity and recruitment success still need measurement.
- Added bounded first 32 tick-spike records with GC deltas and periodic managed memory samples; net population changes are not a death-cause breakdown.
- Extended existing Unity rendering fixture with observed FPS and Unity/managed memory counters. GPU time, long soak, and actual render acceptance remain open.
- Run `python tools/run-classic-acceptance.py --quick --profile --stress` first; then standard suite and optional five-minute soak. 0.6.5 remains open until actual performance and classic fidelity acceptance.

## Current release sequence — Celtic Kings Fidelity

- 0.4.x: local asset decoding, calibration and renderer integration.
- 0.5.x: CK-13.7 hero squads started in 0.5.0; CK-13.8 progression implemented in 0.5.1; 0.5.1.1 contextual hero selection/attach and nonblocking movement; 0.5.1.2 road-neutral routing and uniform land speed; 0.5.1.3 coordinated marches, direct steering and click feedback; 0.5.2 advanced orders, queueing, follow/reform and training approach; 0.5.3 combines CK-13.10 inventory, CK-13.11 explicit capture/loyalty, two-player CK-13.12 diplomacy, CK-13.13 baseline AI and CK-13.9 Explore. Continue larger implementation batches; defer full runtime tests to final audit at user request.
- 0.6.x: CK-13.14 gameplay fidelity, missing implementation, visual acceptance, performance and stability, including 20k active units.
- 0.7.x: BLOCKED until every in-scope original Classic gameplay, visual and original-mode acceptance gate is verified; no HD development before full original fidelity.

| Stage | Status | Gate |
| --- | --- | --- |
| CK-12.1 | HMMSYS reader implemented and exercised | Six packs, 5,330 records; LZIS/LZSS and patch precedence open |
| CK-12.2 | Partial decoder implemented and exercised | 40 VQ; 1,449/1,591 MMP structurally validated; 1,216 swordsman and 19 other frames decoded; other layouts, color/alpha and visual calibration open |
| CK-12.3 | Local CLI importer implemented and tested | PNG/BMP + JSON; 17 synthetic tests passed; Unity runtime integration open |
| CK-12.4 | Calibration tooling and local camera profile integrated in source | Synthetic fit tested; original screenshots, reference metres, runtime projection and anchors open |
| CK-12.5 | Local terrain loader, shader, masks and comparison scene implemented in source | Three real season exports verified; Unity/shader compilation, visual blend/tiling/scale and animated water open |
| CK-12.6 | Local architecture exporter, settlement atlas and comparison gallery implemented in source | Two actual seasonal exports; Unity, original scale/order, complete settlement layouts, animated gates and independent wall entities open |
| CK-12.7 | Local class-aware body clip exporter, instanced renderer and comparison gallery implemented in source | 18 visual classes, 72 clips, 8,708 frames exported; 5 XML row discrepancies, precise scale/playback, complete special actions and Unity/runtime validation open |
| CK-12.8 | Local shadow exporter/renderer, indexed team mask, alpha and common origin depth implemented in source | 69/72 unit shadow clips, 24 architecture samples, 60 marked unit body atlases; exact alpha/ramp, terrain relief, multi-layer occlusion and Unity validation open |
| CK-12.9 | Local HUD exporter, faction skins, portraits, command states and fog-filtered minimap implemented in source | 233 real textures verified; 62 Python tests; exact original layout, complete contextual panels, XP icon/layout and Unity/runtime acceptance open |
| CK-12.10 | Fidelity Lab, measured profile preview, local foliage and comparison tools; user reports 0.4.6 works well | 77 Python tests, 36 real foliage cards verified; paired original screenshot measurements and final visual sign-off remain open |
| CK-12.11 | Blocked until full Classic acceptance | No HD work authorized before full original fidelity |
| CK-12.12 | Bounded CPU atlas preparation, R8 shadow storage, hot-path improvements and full-roster benchmark implemented in source | 82 Python tests; 143 actual atlas PNGs verified offline; Unity compile, GPU validation, profiling and measured 20k target open |

CK-13.7 resumed at the user's direction in 0.5.0. Supply/transport
implementation remains unchanged; previous visual and measured performance gates remain open. Original assets must remain local and are
not distributed. See `docs/ck/CK-12_01_03_ASSET_IMPORT.md` and
`docs/ck/ASSET_DECODE_VALIDATION.json`.

## Performance diagnostics 0.6.4.2

Prior 0.6.4.1 user run: 405 managed tests passed; all five P99 tick-budget gates passed, but natural population declined. At 20k initial units P99 was 13.73 ms and final active population 19,508. These are historical results, not validation of the new code.

| Gate | Status |
| --- | --- |
| PERF-01/02 Separate gameplay and fixed boundary population | Implemented in source; runtime pending |
| PERF-03 Population diagnostics | Raw minimum, replacements and failures reported; individual loss causes open |
| PERF-04/05 Phase timing and isolated warmup | Implemented in source; runtime pending |
| PERF-06 Tick spikes | Count reported; root-cause attribution open |
| PERF-07 Multi-faction stress | Open |
| PERF-08/09 Configurable soak, quick and console reports | Implemented in source |
| PERF-10 Nullable launcher warning | Source correction; compile pending |
| PERF-11 Unity rendering | Open |
| PERF-12 Final acceptance gates | Revised; acceptance open |

Fixed mode replenishes active units at tick boundaries, not within a tick; raw minimum is reported separately. Replacement and accounting costs are included. Natural gameplay does not require survivors to equal initial population. Both modes require full execution and P99 within 50 ms; fixed mode additionally requires population at every measured boundary. Maximum tick spikes remain visible and require investigation. No claim of 20k sustained runtime until new results are available.

## Performance & Stability continuation (0.6.4.1 — source candidate)

- [x] Skip faction-presence chains that cannot add new faction bits and food-carrier cells without friendly factions.
- [x] Record benchmark wall duration and simulated duration separately.
- [x] Add local acceptance runner with separate logs, exit codes and explicit blocked status; final Classic acceptance stays open.
- [ ] Execute managed and Unity tests, sustained combat/logistics workload, multi-faction and player profiling; paired original acceptance remains open.

## Performance & Stability checkpoint (0.6.4 — source candidate)

- [x] Add conservative per-cell faction masks to skip irrelevant chains during enemy acquisition; preserve exact distance and stable-ID selection.
- [x] Add managed generated-world Classic diagnostic with active population floor, timing percentiles, GC, allocation and explicit gate exit code.
- [x] Author spatial mask regression (not executed); rerun existing offline Python suite: 90/90 passed.
- [ ] Compile Unity and .NET, execute regression and measure 5k/10k/20k/30k/50k workloads; no measured throughput claim.
- [ ] Run long soak, multi-faction workload, player rendering, repeated restart and memory cleanup. Save/load and network support are not validated.
- [ ] 0.6.5 Final Classic Acceptance: all runtime and paired-original gates remain open; see `docs/ck/CK-13_14_PERFORMANCE_ACCEPTANCE.md`.

## Visual & Interface Fidelity checkpoint (0.6.3)

- [x] Export and integrate original civilian variants and matched shadows; deterministic visual variant, shared simulation class retained.
- [x] Export original Stonehenge body/shadow, ShipL/ShipS reflections, accepted-order feedback and siege projectile art; render with existing depth/streaming pipeline and independent memory budgets.
- [x] Correct original outpost/fortress center mapping using unchanged existing atlas IDs.
- [x] Integrate four tactical command icons, 23 inventory icons, additional portraits and selected context controls. Preserve optional local import and fallback.
- [x] Verify 160 real local textures (21 body atlases, 28 shadow atlases, 111 HUD images); all 90 existing Python tests passed. Six NUnit parameter cases added, not run.
- [ ] FA-V01 paired original captures and camera/scale calibration, FA-V02 full city/fortification layouts and selection geometry, FA-V03 unsupported Heal/Teach and ritual effect formats, Crow death shadow, service shadows, reflection/occlusion runtime, FA-V04 full original HUD/cursor/contexts. No visual parity claim.
- [ ] Carry earlier missing five global rituals, exact combat/formation/scoring/repair rules and diplomacy/AI gaps into acceptance. Next: 0.6.4 Performance & Stability (20k actual active units, profiling, soak and runtime compilation).

See `docs/ck/CK-13_14_VISUAL_INTERFACE_FIDELITY.md` and `docs/ck/CK-13_14_VISUAL_SOURCE_EVIDENCE.json`.

## Economy & Strategic Fidelity checkpoint (0.6.2)

- [x] Add source-backed outpost exchange and interest, transport, garrison, capture and basic AI integration.
- [x] Add paid Roman Scout Area, independent center health and timed settlement repair; native radius and repair effects remain provisional.
- [x] Add Bloodlust partial effect and metadata for all six global rituals.
- [x] Update command ledger: 138 partial, five missing, six unresolved, one scenario.
- [ ] Implement remaining five global rituals, original outpost watch/guard and city layouts, native repair/destruction, diplomatic negotiations, inventory story effects and native score formula.
- [ ] Runtime compilation, original gameplay comparison, performance and final acceptance. Next: 0.6.3 Visual & Interface Fidelity.

See `docs/ck/CK-13_14_ECONOMY_STRATEGIC_FIDELITY.md`.

## Combat & Unit Fidelity checkpoint (0.6.1)

- [x] Verify 24 attack/Heal/Teach animation records from original data and assets packs; schedule direct combat with class-specific 20 Hz action and period ticks, and use class period for training. Ship attack fallback, projectile timing and native modifiers remain provisional.
- [x] Implement Learn for both mage classes, teacher eligibility, capped personal XP, retargeting and cancellation; targeted healing now uses the original Heal animation timing. Native target selection and presentation remain open.
- [x] Implement both Call peasants commands (five population, zero gold, 25 s), service queue, civilian arrival/population transfer and capture exclusion. Generic civilian class/placement, neutral/zero-capacity holders and original art remain open.
- [x] Reclassify three command declarations from missing to partial: 132 partial, 11 missing, six unresolved, one scenario. Add eight NUnit test cases; runtime not executed.
- [ ] FA-C01–C07: compile and run full regression; exact damage, XP thresholds/hero share, specialities, formation bonuses, limited melee Stand Ground pursuit/return, mage stationary healing, movement/ritual/ship/structure/catapult parity and paired original tests. No parity acceptance yet.
- [ ] Next major source batch: 0.6.2 Economy & Strategic Fidelity; carry unresolved FA-C items into final acceptance and prioritize verified mechanics over guesses.

See `docs/ck/CK-13_14_COMBAT_UNIT_FIDELITY.md`, `docs/ck/CK-13_14_COMBAT_TIMING.json` and the updated command ledger. The following 0.6.0 checkpoint is historical.

## Gameplay Fidelity Audit checkpoint (0.6.0)

- [x] Inventory all 150 original command declarations with pinned source hash and explicit manual classification: 129 partial, 14 missing, six unresolved, one adventure-specific. No verified 1:1 command claims. Inventory covers 286 class XML and 277 SUBAI records by count only; full behavior audit is still open.
- [x] Correct direct non-engaging Move and hero march stance, stale transport/order cancellation, stuck automatic tribute dispatches, concealed capture and ceasefire movement, invalid queries and score/time rating APIs in source. Add Battle tactics (2000 gold, 25 s, local Fights, global unlock; doubles direct kill XP, not training).
- [x] Record missing Stonehenge rituals, outposts, peasants, mage learning, Scout Area and primary settlement repairs; separate unconfirmed native formula and scenario scope gaps.
- [x] Run all 90 offline Python tests and source verifiers for items/progression; generate command ledger. Nine NUnit cases authored, not executed.
- [ ] 0.6.1 Combat & Unit Fidelity: compile, resolve P0 findings, original combat/formations/orders and remaining unit mechanics.
- [ ] 0.6.2 Economy & Strategic Fidelity: Stonehenge, outposts, local economy/services, capture, items, negotiation, exact scoring and AI.
- [ ] 0.6.3 Visual & Interface Fidelity: source integration expanded; reference captures, complete layouts, missing effects, HUD and depth calibration remain open.
- [ ] 0.6.4 Performance & Stability: measured full-world 20,000-active-unit gameplay, multi-player load and long-running stability.
- [ ] 0.6.5 Final Classic Acceptance: complete regression, compare original gameplay, explicit residual/scope review including Adventure, editor, saving and network multiplayer. No complete/parity claim before acceptance.

See `docs/ck/CK-13_14_FIDELITY_AUDIT.md` for finding IDs and acceptance evidence, and `docs/ck/CK-13_14_COMMAND_AUDIT.json` for the reproducible command ledger. Earlier checkpoint sections are historical.

## Classic logistics & fidelity preparation checkpoint (0.5.10)

- [x] CK-13.6/13.11: independent shipyard settlement identity, separate ownership/loyalty/stock, no population or production, 10,000 gold/food capacity, water endpoint, port construction and cargo use local stock. Generated port placement, automatic repair, capture details and native starting ownership remain unverified.
- [x] CK-13.6: persistent physical tribute routes, 3-second dispatch check, gold before food, minimum stock >100, large loaded carrier. Boats between reachable ports on the same water region; land mule otherwise. One active carrier per source, complete automatic unloading consumes carrier, partial cargo retained. Native dispatch concurrency, manual carrier deletion, ownership and settlement classes require comparison. Town hall dispatch is an extension for port funding.
- [x] CK-13.3: source-backed separate stock limits (town hall 100,000, village 5,000, port 10,000). Existing production rates and population rules remain provisional.
- [x] CK-13.12: directional per-ally vision/support/tactical-control permissions; same-team scenario defaults retained, grant revalidation and cancellation of delegated orders. Bilateral negotiation, allied victory and complete shared economy/inventory/naval control open.
- [x] CK-13.13: AI can fund independent ports by land delivery and operate existing cargo boats using port stocks. Native routing/strategy and complete siege/naval AI open.
- [ ] CK-12.6/12.8/12.9: original full city layouts, supplemental shadows, reflections, effect sprites and complete HUD. Observed ritual MMP layout needs additional decoder work; no new art exported in 0.5.10.
- [ ] CK-13.10/13.11/13.12: remaining quest items, native tavern services, wolf hunting, bilateral negotiation, exact formation bonus semantics and native rating functions. No substitute parity claim.
- [ ] CK-13.14: compile and run all deferred tests; audit original gameplay including ports and directional policies; implement residual gaps; capture paired reference results; benchmark 20,000 active units. Six NUnit cases added, not run; all 90 offline Python tests passed, package verification separate. Do not mark the game complete before these gates.

## Classic gameplay & asset integration checkpoint (0.5.9)

- [x] CK-12.6/12.7: optional local supplemental pack with 35 IDs, 52 atlases and 2,982 frames/cards; original Wolf, Deer, Eagle, Crow, GGhost, ShipL, ShipS, Catapult, six service building types per nation and AS/W season, and three ruin seasons. All export crops checked against source decoding/composition; Unity visual/runtime acceptance open. Existing packs remain compatible; original files are never distributed.
- [x] CK-12.2: bounded compact kind-1 palette decoding; two new synthetic regression cases; targeted Python importer/architecture/unit tests 36/36 passed.
- [x] CK-13.11/13.8: deterministic neutral roaming, deer threat escape, wolf pack following and bird movement; native predation, complex idle/flight/landing transitions and exact AI remain open.
- [x] CK-13.6: original small/large food/gold creation commands for loaded ShipS and mules (250/1000; minimum stock 100). Source implementation revalidates ownership/stock at the tick and debits only after spawn. Native fee, partial-load semantics, automatic selection and departure vector remain open.
- [ ] CK-12.6/12.8/12.9: original city/fortress layout, ship reflections, additional native shadows, original ritual effect cards and complete contextual HUD; catapult idle sampling/fire timing and supplemental scales require calibration. Native sailing/fire/death transitions and wildlife graphics are not accepted yet.
- [ ] CK-13.10/13.11/13.12/13.13: quest-item effects, remaining settlement services, independent shipyards, negotiations and wider shared control, full siege/naval/wildlife AI. Formation bonus arithmetic and native score functions remain unverified; no invented parity claim.
- [ ] CK-13.14: perform full compile, gameplay regression, original comparison, 20k benchmark and remaining source-backed implementation. Two new NUnit cases authored, not run; targeted offline art checks only. The next batch should prioritize unfinished systems and audit gates rather than declare completion.

## Final expansion checkpoint (0.5.8)

- [x] CK-13.12 Opt-in Shared Control for same-team direct allies: selection, ground tactical movement, explicit unit attacks, queued tactical commands, execution-time permissions and revocation. No shared economy, structures, inventory, naval control, capture or diplomacy negotiations.
- [x] CK-13.8/13.11 Beast Control research, health-funded channel, neutral records, Wolf/Deer/Eagle/Crow, same-class nearby pack control or eagle fallback, release and death bookkeeping. Native neutral movement, neutral attacks, aerial altitude/turning, exact pack selection and original graphics remain open.
- [x] CK-13.9 Catapult explicit ground/unit/building targets, stop, bounded deterministic scatter, delayed splash and temporary impact visualization. Native projectile flight, falloff, targeting rules and animations remain open.
- [x] CK-13.13 Bounded AI siege construction and scenario cargo routing; protect active delegated tactical plans from ordinary army planning. Native AI and complete naval logistics remain open.
- [ ] Remaining large implementation gates: independent shipyards, additional town services, quest item effects, diplomatic negotiations and broader shared control, full city/fortress layouts, original wildlife/ship/catapult/ritual art, neutral wildlife behavior, formation bonus arithmetic and native score functions. Do not mark the game complete merely because base systems exist.
- [ ] CK-13.14: compile and execute all tests, compare each mechanic against original, calibrate visuals, benchmark 20,000 active units. No runtime or 1:1 acceptance in this batch.

## Gameplay completion checkpoint (0.5.7)

- [x] CK-13.12/13.14 Score Limit, Time Limit Military Rating, Time Limit Score in menu and simulation, with original selectable limits and 300-second sudden death. Native rating functions and precise script parity remain open; current score is a provisional cost/stock model.
- [x] CK-13.12 Optional allied vision, direct current alliances and retained exploration after revocation. Shared Control and diplomacy negotiations remain open.
- [x] CK-13.8/13.11 Ghoul Summoning, Invisibility and Cloud of Plague research and channelled health-funded effects; provisional cadence, radius/target interpretation and visual effects. Beast Control needs neutral animal/eagle ownership and flight; open.
- [x] CK-13.6 Optional ShipS cargo units at coastal starting shipyards, water routing between owned reachable ports, shared gold/food capacity. Native boat acquisition, independent ports and exact transport semantics remain open.
- [x] CK-13.9 Catapult crew reinforcement. Native projectile spread, splash, aiming, siege AI and full fortress layouts remain open.
- [x] CK-13.13 Basic AI warship building/attacks, healer recruitment/healing, researched ritual use and reinforcement. No claim of parity.
- [ ] Remaining gameplay: Beast Control, Shared Control, independent shipyards, original item/quest effects, outstanding tavern services, native formation bonuses, more siege/naval AI, exact scoring and elimination semantics. Source evidence preserves ambiguities rather than guessing bonuses.
- [ ] CK-13.14 full audit: compile, execute all regression cases, compare original gameplay, calibrate visual assets and benchmark 20,000 active units. Full runtime testing deferred at user request; source implementation is not acceptance.

## Structures, Siege & Naval gate (0.5.6)

- [x] CK-13.11 independent service identity/health, visible hostile structure attack, paid repair, service pause/resume, sample wall/gate obstacles, automatic/manual gates, tower attack and fog contribution.
- [x] CK-13.9/13.11 stationary crew-built catapult, 1–10 crew, construction and empty decay, bounded siege range, disband and automatic/explicit targeting. Exact projectile, splash, aiming, stop and crew rules open.
- [x] CK-13.6/13.11 water-only navigation, generated coastal shipyard proxy, timed ShipL recruitment, 60-place boarding/unloading, preserved unit identity/stats and sinking cleanup. Full ShipS cargo transport and independent shipyard economy/capture open.
- [x] Integrate contextual HUD labels, existing wall/gate/tower cards and provisional ship hull. Retain prior land collision/road rules; original independent service/ship/catapult graphics, full perimeter and city layout remain open.
- [x] Author three NUnit regression cases and record original file hashes. No tests or C# compilation executed in this environment.
- [ ] 0.5.7 combined remaining gameplay: independent shipyards and cargo boats, full siege/fortification semantics, four religious abilities, tavern services, native score/time modes, formation bonuses, diplomacy/shared control, AI for naval/siege and remaining inventory effects. Native engine semantics must be confirmed, not assumed.
- [ ] CK-13.14 complete Unity/.NET compilation, reference comparison, gameplay/stability regression, 20,000 active-unit benchmark and visual verification. No 1:1 claim yet.

See `docs/ck/CK-13_STRUCTURES_SIEGE_NAVAL.md` and `docs/ck/CK-13_STRUCTURES_SIEGE_NAVAL_SOURCE_EVIDENCE.json`.

## Compilation hotfix (0.5.5.1, historical)

- [x] Correct CS0136 in `PrototypeView.IssueOrder` (Explore fallback).
- [x] Scope UAL0010/UAL0013 exemptions to the immutable-in-use item and research reference catalogs, consistent with `ClassicUnitCatalog` and `WorldLayout`. Keep the simulation assembly engine-free and leave the analyzer enabled elsewhere.
- [ ] Confirm Unity compilation and absence of the five reported diagnostics in the actual editor. No runtime tests executed here.
- [x] Continue 0.5.6 structures, siege and naval gameplay in source; all existing parity and performance gates remain open.

## Classic Infrastructure gate (0.5.5)

- [x] Author 36 source-backed research definitions with local/player scopes, prerequisites, independent service work slots, original costs and durations.
- [x] Author timed recruitment for 17 classes, local payment/population, equipment unlocks, gear, training levels, elite limits and queued release to garrison when safe.
- [x] Author local loans, food tax and map exploration research; loan accrual and food-rate conversion remain provisional.
- [x] Author Mass Heal on researched druid death, priest sacrifice and targeted Wrath of Jupiter; exact target/range/timing parity open.
- [x] Author initial teams, optional shared food, town services HUD and supporting AI hooks. Shared control and allied fog remain open.
- [x] Author five regression cases; no runtime execution claimed.
- [ ] Physical individual buildings, gates, towers, wall damage/repair, naval vessels and embarked transport, remaining four religious abilities, tavern feast/services, native score/time modes, Battle tactics, inventory quest effects, complete AI and diplomacy, exact formation bonus semantics.
- [ ] Full Unity/.NET compilation, runtime tests, reference comparison, 20,000 active-unit benchmark and final CK-13.14 acceptance.

See `docs/ck/CK-13_INFRASTRUCTURE_GAMEPLAY.md` and `docs/ck/CK-13_INFRASTRUCTURE_SOURCE_EVIDENCE.json`.

## Complete Classic Gameplay gate (0.5.4, historical)

- [x] Author offline 2–8-player data migration: nations, home sites, local economy, player-indexed population, fog, territory, hostility masks, strategic groups, fixed palette, menu, AI per opponent.
- [x] Author elimination rule with 180-second grace period and immediate defeat without military after losing the last town hall proxy.
- [x] Author town hall entry/exit-all and capture ejection, single-occupant ruin visits, reward level/rest progression, targeted healer order and three local town actions.
- [x] Author four focused NUnit cases. Runtime execution deferred, not passed.
- [ ] Verify multi-player start fairness and connectivity, eight-player performance, UI/atlas colors and all new behaviors in Unity/.NET.
- [ ] Finish original individual structures, gates, towers, repairs, full city services, research and sacrifice rituals; remaining tavern commands; naval gameplay; score/time victory modes, team semantics, AI parity, original ruin visuals and reward RNG, inventory quest effects, diplomacy negotiation/ally visibility, formation bonuses and all remaining CK-13.9 gaps.
- [ ] Complete CK-13.14 comparison, stability/performance audit including 20,000 active units. No claim of 1:1 or complete functionality yet.

See `docs/ck/CK-13_10_13_COMPLETE_GAMEPLAY.md` and `docs/ck/CK-13_10_13_COMPLETE_GAMEPLAY_SOURCE_EVIDENCE.json`.

## Combined gameplay expansion gate (0.5.3, historical)

- [x] CK-13.10 compare all 23 item records and numeric metadata with original ITEMS.XML; inspect ten active scripts and retain hashes. Implement four-slot inventory, stable item IDs, ground pickup, transfer approach, use/drop, reversible stat effects, consumption and death drop.
- [x] CK-13.10 implement core effects of all ten active scripts, including delayed Finger of Death, food/healing budgets and targeted health transfers; deterministic target selection; local text HUD and provisional neutral-site item placement.
- [ ] CK-13.10 original holder/ruin/trade/reward/starting bonus mechanisms, non-hero inventories, quest gems, feedback/art and exact stat/RNG/ownership semantics. Runtime verification deferred.
- [x] CK-13.11 explicit capture order, 2 s loyalty intervals, 1 per capturer up to 10, restoration, owner/territory transfer, HUD loyalty, allied explicit capture and ordinary contextual capture.
- [ ] CK-13.11 original individual buildings, garrison/ejection, repairs, capture/defender thresholds, multiplayer neutral capture, alternative victory conditions. Runtime verification deferred.
- [x] CK-13.12 bilateral Enemy/Neutral/Ally for two current players; integrate target/committed hit cancellation, AI, capture and items; F5 panel and Ctrl+F5 restart.
- [ ] CK-13.12 full 2–8-player architecture: migrate factions, starts, configurable nations/colors/teams/difficulty, direction-specific relations, ally sight/supply rules, victory and UI. Multiplayer later; no claim of eight-player support yet.
- [x] CK-13.13 baseline local recruitment, hero/squad management, visible defense, known-site capture, scout and mule food logistics. Cap single planning roster at 128; no hidden enemy target selection.
- [ ] CK-13.13 original AI parity, multiple armies, strategic difficulty, tactics, logistics balancing, rituals/items and profiling; rebaseline stress workload.
- [x] CK-13.9 bounded Explore command for units without a hero army; retain other open parity gates, including original bonuses and broader queues.
- [x] Author six NUnit cases; adapt supply integration fixture; verify reference catalog, package integrity and version patch. No full test suite executed for 0.5.3 (user requested final audit).
- [ ] CK-13.14 full original comparison, Unity/.NET compilation and execution, 20k/50k benchmarks, visual acceptance and discrepancy resolution. Do not mark 1:1 or runtime stable before these gates pass.
- [ ] Next combined batch: eight-player migration and original settlement infrastructure, victory setup, religious units/rituals, item holders and outstanding core mechanics; then final audit, rather than small cosmetic hotfixes.

See `docs/ck/CK-13_10_13_GAMEPLAY_EXPANSION.md` and `docs/ck/CK-13_10_13_SOURCE_EVIDENCE.json`.

## CK-13.9 advanced orders gate (0.5.2)

- [x] Reopen original Rage of War manual pp. 27–28, 31 and FORMATIONS.XML from data.pak; distinguish observed commands from uncertain implementation details.
- [x] Author simulation-owned Move, Attack Move, Patrol, Stand Ground and explicit target attack plans; validate ownership, visibility, walkability and stable IDs at tick boundaries.
- [x] Add finite ground/attack queues (32 pending steps per unchanged selection), persistent patrol/stand-ground terminal orders and cancellation by newer individual commands.
- [x] Separate ordinary ground move from sight-based attack/patrol acquisition and in-range-only stand-ground combat. Restore planned destination after pursuit; reform eligible full hero rosters after explicit attack.
- [x] Track attached soldiers for idle assembly and approach during active hero movement; re-enable following on full hero orders and respect independent overrides. Formation selection can reapply active ground order when safe.
- [x] Add automatic training rendezvous, preserving nonlethal practice, experience cap and cancellation.
- [x] Expose tactical command buttons, Ctrl+PPM, Shift+PPM and current order/queue information in HUD. No graphic pack update required.
- [x] Author 14 NUnit cases and run 88 existing Python tooling tests. Verify release patch and project archive.
- [ ] Execute C# tests, compile Unity and exercise all commands against original game. Measure sight acquisition and group-plan cost at 20k active units.
- [ ] CK-13.9 parity remaining: full Explore behavior (core authored in 0.5.3), exact formation bonus semantics (XML/description discrepancy), original rotation/spacing, precise follow geometry and attach radius, mixed/multi-hero orders, all-command Shift semantics including partial selections, synchronized groups >128, training target selection/animations, original command icons. Keep separate from the next milestone; do not claim 1:1 until verified.
- [ ] Historical next milestone CK-13.10 was implemented in source in combined 0.5.3; see gate above.

See `docs/ck/CK-13_09_ADVANCED_ORDERS.md`.

## CK-13.9 formation march and precise orders gate (0.5.1.3)

- [x] Add an authoritative temporary march roster independent of permanent hero membership; coordinate hero squads and ordinary selections up to 128 living units in local open space.
- [x] Assemble relative slots before moving; translate the entire aligned group by the leader's step, preserve final destinations, allow ordinary safe movement in bottlenecks and reassembly when local space permits.
- [x] Preserve independent orders, death/retirement, terrain safety, unit pass-through and uniform land movement. Large selections beyond the coordination limit retain ordinary formation destinations.
- [x] Prefer exact direct routes in classic non-benchmark unweighted navigation; cache by start/goal cell, exact destination and topology revision, preserve field budgets and short-step safety. Exact individual clicks and click-anchored group lattice when clearance permits.
- [x] Add noninteractive world-anchored expanding green/red ground-click pulse (650 ms) and tighten contextual tactical right-click hit radius. Green means queued, not route completion.
- [x] Author six NUnit regression cases for moving formation offsets, individual cancellation, exact steering, corner/revision and obstacle fallback. Execute 88 existing Python tool tests.
- [ ] Execute C# tests, compile Unity and confirm movement and visual feedback in gameplay. Measure 20k load; coordinated march benchmark not yet implemented.
- [ ] Historical remaining CK-13.9 scope: see the 0.5.2 advanced orders gate above for updated implementation status and open items.

See `docs/ck/CK-13_09_FORMATION_MARCH.md`.

## CK-13.9 uniform land movement gate (0.5.1.2)

- [x] Remove main/local road speed multipliers and generated highland slowdown; all generated walkable land uses the reference 100% movement speed.
- [x] Remove road-dependent travel costs from generated navigation and the old road benchmark. Keep the road mask, transport graph, terrain and obstacle behavior intact; generic custom weighted profiles remain isolated from generated gameplay.
- [x] Require uniform speed in world validation (validator version 2); author five new shared NUnit cases and extend the seven existing map-family cases.
- [ ] Execute Unity/.NET regressions and confirm route choice in normal gameplay. Unweighted grid/hierarchical routing still may turn around obstacles; exact straight-line steering foundation added in 0.5.1.3; runtime verification and broader CK-13.9 work remain open.

## CK-13.7 / CK-13.9 controls hotfix gate (0.5.1.1)

- [x] User-requested direct soldier selection + right-click on friendly commander; queue attachment through the existing authoritative roster checks.
- [x] Selecting a commander includes the current living roster in the actual selection; maintain deduplicated IDs, control-group recall, contextual HUD and coordinated movement.
- [x] Remove unit-vs-unit blocking from classic movement, retaining navigation topology, static and dynamic obstacles, combat and distinct formation destinations. Explicit legacy benchmarks may still enable their old avoidance resolver.
- [x] Author eight NUnit cases for contextual orders, selection, transfers, pass-through and terrain restrictions; extend full-roster regression. Existing Python tool suite: 88/88 executed.
- [ ] Execute Unity/.NET tests and manual tactical click/selection, dense allied and enemy traffic, terrain and 20k measurements. Do not treat authored tests as executed.
- [ ] Full CK-13.9 parity: updated in the 0.5.2 advanced orders gate; runtime acceptance and remaining mechanisms still open.

See `docs/ck/CK-13_09_CONTROLS_HOTFIX.md`.

## CK-13.8 delivery gate (0.5.1)

| Work item | Implementation / evidence | Acceptance |
| --- | --- | --- |
| CK-13.8.1 | Reopened original Manual pp.12–13,21–24, VXCONST.INI, Hero class, training scripts; 15 integer constants, 25% hero property, 20 class records checked | Resolve source discrepancies D01–D04 by controlled original-game experiments |
| CK-13.8.2 | Cumulative XP and personal levels, +5/+20 maximum HP per attained level above one, bounded XP and stable-ID kill attribution after simultaneous hits | Verify XP scaling/indexing, spawn levels, health policy and maximum level in original game |
| CK-13.8.3 | Reversible 25% commander XP for effective combat level; 1/10 earned XP to living hero with remainder, no permanent borrowed XP or health | Validate sharing formulas, training cap and detach/death behavior in Unity |
| CK-13.8.4 | Manual's 20-level damage band and typed defense; nine observed flags (including existing Freedom) implemented; deterministic nonrecursive retaliation and overkill-capped healing | Check rounding, threshold conflict, spread/trample formula, first-hit reset behavior, original action timing |
| CK-13.8.5 | Basic nearby paired friendly training, queue/ownership checks, level-four cap, 10% floor, Shift+T / Ctrl+Shift+T; no travel or dedicated practice animation | Full original Train command, automatic partner choice/approach, animations and higher research unlocks remain open |
| CK-13.8.6 | HUD personal/effective levels, exact cumulative XP, speciality names, training status, localized labels; all art packs compatible | Test narrow resolutions and 20k selection performance |
| CK-13.8.7 | 88 Python tool/reference cases executed; 37 new shared NUnit cases authored and earlier combat test expectations updated | Execute .NET and Unity EditMode/PlayMode; confirm real battles, training, hero XP and 20k profiling |

- [x] Deliver versioned 0.5.1 source, updated roadmap, changed files and exact patch.
- [ ] Original combat/XP experiments and all runtime acceptance, including source discrepancies, remain open. No original assets are distributed.
- [ ] CK-13.9 status updated in 0.5.2 gate above; 0.5.3 item/capture/diplomacy/AI source foundations authored; rituals and other remaining mechanics remain scheduled.

See `docs/ck/CK-13_08_PROGRESSION.md` and `docs/ck/CK-13_08_VALIDATION.json`.

## CK-13.7 delivery gate (0.5.0)

| Work item | Implementation / evidence | Acceptance |
| --- | --- | --- |
| CK-13.7.1 | Source `CLASSES/HERO.SC.XML` max_army=50 and formation_radius=45; `FORMATIONS.XML` four formations, default Horse Wings | Exact attachment semantics and geometry remain uncalibrated |
| CK-13.7.2 | Match-owned stable-ID membership, one hero per soldier, capacity per hero, atomic transfer, detach/disband, Freedom and transport exclusions | Shared NUnit cases authored; execute C# suite |
| CK-13.7.3 | Tick-ordered group move/attack and member/hero casualty cleanup | Verify real combat and dense-slot changes in Unity/ECS |
| CK-13.7.4 | Four role-aware provisional layouts; bounded clearance fallback, common base march-speed cap | Test bottlenecks, uniform land speed (0.5.1.2), persistent cohesion and original spacing |
| CK-13.7.5 | Contextual hero HUD, count, formation, select army, mixed selection deduplication, optional original icon strips | Test local UI and strategic view; old packs compatible |
| CK-13.7.6 | 83 Python regression tests executed; 266 HUD PNG hashes checked; 27 shared NUnit cases authored | Unity/.NET execution unavailable; 20k gameplay/graphics profiling remains open |

- [x] Deliver versioned source and documented provisional choices; original assets remain local.
- [ ] Runtime compile and execute shared NUnit, Unity EditMode/PlayMode, original comparison and 20k gameplay measurements.
- [ ] Persistent escort/follow/reform, attach range/travel, advanced orders, formation bonuses and AI squads; CK-13.8/13.9/13.13 own further work.
- [x] CK-13.8 progression and specialities foundations delivered in 0.5.1; formula parity and runtime verification remain open.

See `docs/ck/CK-13_07_HERO_SQUADS.md` and `docs/ck/CK-13_07_VALIDATION.json`.

## CK-12.12 delivery gate (0.4.7)

| Work item | Implementation / evidence | Acceptance |
| --- | --- | --- |
| CK-12.12.1 | Audit local unit/shadow caches, first-use synchronous decode and per-unit draw path | Profile original/optimized workloads on the same GPU |
| CK-12.12.2 | Lossless linear R8 unit/architecture shadows, RGBA fallback, nominal byte accounting | 71 original shadow atlases checked offline; verify actual R8 sampling and alpha in Unity |
| CK-12.12.3 | Two bounded single-flight CPU queues; SHA-256, canonical RGBA PNG decompression, exact alpha 254 and bottom-up rows; main-thread publication | 72 body + 71 shadow source atlases checked; execute Unity tests for decoder/queue and device upload |
| CK-12.12.4 | Cache animation row by millisecond and frame camera basis; avoid per-unit shadow path allocation and duplicate selection membership; check chunk visibility before fog | No simulation/state or depth changes; CPU/GC profiler measurement open |
| CK-12.12.5 | Retain fixed 256-card batches, clip/shadow budgets, independent fallback, release owned resources at match end | Test repeated scene transitions, late worker completion and missing/damaged packs; no eviction of active clips |
| CK-12.12.6 | Real mixed 18-class generated-world 5k/10k/20k/50k benchmark, warmup and 300 sampled frames, A/B optimized loading/R8 switch, TXT+CSV and Fidelity Lab counters | Run both local-art variants, record actual alive count, visible sprites, frame/CPU timing and GPU capture |
| CK-12.12.7 | 82 Python tests passed, including 5 new offline verifier tests; 11 Unity EditMode cases authored | Unity and shader compile/run pending; no claim that the C# decoder or 20k performance has been exercised here |
| CK-12.12.8 | No lossy GPU compression of body alpha markers; retain proven instancing, movement Jobs and Burst | Profile BCn/texture-array options, spatial presentation indexing, GPU/indirect rendering, Jobs/Burst presentation and bounded cache eviction if residency or CPU measurements justify them |

- [x] Deliver full 0.4.7 source, changed files, versioned patch and local performance instructions.
- [ ] Execute Unity EditMode/PlayMode and confirm classic shadows, team colors, first-use loading, normal and strategic views; retain depth and frontend typography fixes.
- [ ] Run real player/editor benchmarks with 20,000 simultaneously living/active units, actual classic packs, movement/combat, fog, pan/zoom and memory/GC/GPU profiler captures. No measured FPS or GPU VRAM result yet.
- [ ] Evaluate measured bottlenecks before any additional renderer rewrite. Full 20k gameplay and final fidelity gates remain in 0.6.x/CK-14.
- [x] User approved proceeding to 0.5.0 CK-13.7. No 0.4.7 benchmark measurements were supplied; preserve all open performance/visual acceptance items.

See `docs/ck/CK-12_12_RENDERING_PERFORMANCE.md` and `docs/ck/CK-12_12_VALIDATION.json`.

## CK-12.10 delivery gate (0.4.6)

User confirmed the previous building/unit clipping and frontend menu text symptoms are resolved in 0.4.5.2. Preserve both fixes; full local regression and new runtime checks remain open.

| Substage | Implementation / evidence | Acceptance |
| --- | --- | --- |
| CK-12.10.1 | Signed basis fit, live tactical preview, explicit optional camera profile | Original measured world distance, screenshots and Unity controls open |
| CK-12.10.2 | Manual matching object bounds and bounded shared local unit/architecture scale | Original proportions, zoom, labels and overlap open |
| CK-12.10.3 | Existing terrain gallery linked; RGB ROI difference tool | Actual CK color/orientation/blend/tiling and animated water open |
| CK-12.10.4 | Native static foliage atlas, 12 cards per season × 3, source pixels/anchors validated; loader/shader integrated in source | Unity compile/play, plant scaling, original animation/shadows and grass open |
| CK-12.10.5 | Existing directional animation gallery linked and common screenshot/measurement workflow | Actual original timing, anchors and five unresolved XML row differences open |
| CK-12.10.6 | Existing palette/shadow shader preserved; availability counters and pixel diff | Original ramp, exact alpha, incomplete shadow clips open |
| CK-12.10.7 | Preserve common depth band and hotfix; fixed-tick fixture | Unity overlap, terrain slopes, equal-depth ties and custom 3D meshes open |
| CK-12.10.8 | Existing HUD/typography preserved; normalized panel fractions | Actual original layout, full contextual panels and hit-test regression open |
| CK-12.10.9 | Classic Fidelity Lab, actual-match fixture, freeze/resume, preview/restore, PNG/JSON overlay/measurement and capture diagnostics implemented | Unity editor compile, Play Mode, Windows player capture and local UI verification open |
| CK-12.10.10 | Acceptance worksheet authored, 77 Python tests and 36/36 original foliage crops verified | Paired actual CK/AoC screenshots, local regression and final visual sign-off open |

- [x] Deliver source and tooling, local-only foliage import, versioned documentation and regression cases.
- [ ] Run ten new Unity EditMode cases and all previous tests; test shaders, capture, fixture and preview in actual Unity.
- [ ] Complete `docs/ck/CK-12_10_ACCEPTANCE_TEMPLATE.md` from actual screenshots. Do not mark CK-12.10 fully accepted on the strength of the tooling or Python tests.
- [x] User reported 0.4.6 works well and approved proceeding to CK-12.12. This confirms local operation, not measured 1:1 visual parity. No 20k capacity claim.

See `docs/ck/CK-12_10_VISUAL_FIDELITY.md` and `docs/ck/CK-12_10_VALIDATION.json`.

## 0.4.5.2 — Frontend text visibility hotfix (CK-12.9 follow-up)

- User confirmed buildings and units are now rendered correctly in 0.4.5.1, but reported a frontend menu with visible controls/background and no text.
- [x] Inspect the actual 0.4.5.1 frontend and prior hotfix diff: no explicit font or text generator; no frontend code changed in the depth hotfix.
- [x] Explicitly bind the built-in runtime font and Standard generator to the frontend root and text controls at screen rebuild. No changes to battle HUD, simulation or depth shaders.
- [x] Author Play Mode regression for font resolution and positive glyph metrics during navigation.
- User reports that all previously observed problems are resolved in 0.4.5.2, including frontend text.
- [ ] Formal Unity regression, Editor and Windows player coverage for menu/settings/pause/return remain open.
- Next planned feature release remains 0.4.6 / CK-12.10. Full visual acceptance and 20k benchmark remain open.

See `docs/ck/CK-12_09_MENU_TEXT_HOTFIX.md`.

## 0.4.5.1 — Tactical architecture clipping hotfix (CK-12.8 follow-up)

- User observed a horizontally cut fortress in live play while the architecture gallery displayed the complete texture; the observed symptom matches ground/overlay intersection of the fixed-anchor card introduced in CK-12.8.
- [x] Add conservative shared camera depth band for tactical settlement/unit/foliage bodies; leave UVs, actual anchors, shadows, fog visibility rules, and simulation intact.
- [x] Restore anchor-based remembered shading for known sites and trees; preserve original depth for shadow draws and strategic presentation.
- [x] Author eight Unity EditMode regression cases (including an analytically reproduced below-anchor crop), and correct the obsolete physical-bottom test expectation. Execute 62 existing Python tests and four new independent numeric depth-model tests (66 passed).
- User reports that buildings and units now render correctly in live play. This confirms the reported clipping symptom is resolved on the user’s setup.
- [ ] Complete formal Unity/shader testing, near/far zoom, front/behind walk, tree overlap, selection rings, remembered/hidden objects and both pack modes.
- [ ] Validate mixed authored 3D meshes, steep terrain/relief, exact layer ordering and equal-depth ties during CK-12.10; profile at 20,000 active units in CK-12.12.
- No local pack re-export required. Next planned release remains 0.4.6 / CK-12.10.

See `docs/ck/CK-12_08_DEPTH_HOTFIX.md`.

## CK-12.9 delivery gate (0.4.5)

- [x] Decode and export original faction HUD backgrounds, portrait/frame samples, 65 command strips with 3 states and six stat icons; verify 233 PNGs against original BMPs and hashes.
- [x] Integrate local HUD into retained UI Toolkit presentation with independent fallback, class-aware icons, live recruitment status, owned stock and health indicator.
- [x] Add fog-filtered read-only minimap, bounded layout scaling, ultrawide presets and local comparison scene.
- [x] Execute 62 Python tests (7 new); independently check nine layout resolutions; author 10 Unity EditMode cases.
- [ ] Compile Unity and .NET launcher, run tests and visually verify both skins, missing/corrupt packs, selection, fog and input routing at supported resolutions.
- [ ] Match original layout/font metrics, verify color keys, exact icon/hero/site mappings and state semantics; add complete contextual panels, roster cards, inventory, authoritative XP and additional abilities when their simulation supports them.
- [ ] Compare original minimap projection and controls; profile full visible HUD/minimap with 20,000 active units in CK-12.12.
- Next: CK-12.10 visual comparison and acceptance; preserve all outstanding CK-12.4–12.9 gates.

See `docs/ck/CK-12_09_HUD.md` and `docs/ck/CK-12_09_VALIDATION.json`.

## CK-12.8 delivery gate (0.4.4)

- [x] Match original layer-2 shadow frames to body frame indices from class/entity XML; export 69/72 clips, 8,084 frames, and report three unsupported death clips.
- [x] Export two 12-entry static architecture silhouette atlases (AS/W); union overlapping source shadow layers without doubling opacity.
- [x] Preserve observed reserved indices in explicit player-color images when the 64-entry marker table and duplicated palette agree; tag with alpha 254 and keep ordinary RGB and non-team alpha unchanged. Re-exported 72 body clips and two architecture atlases.
- [x] Implement independently bounded shadow caches, ground-plane projection, blended shadow rendering, separate selection rings and faction tint on death snapshots; use consistent local body anchor depth. Add silhouettes to existing galleries.
- [x] Run 55 Python tests, check PNG hashes, alpha values, dimensions and non-overlap; author three Unity EditMode cases.
- [ ] Compile Unity/C#/shader, exercise absent/corrupt packs and galleries; compare projection, color ramps, alpha and ownership changes with original screenshots.
- [ ] Resolve three missing death shadows; exact original palette transform and shadow opacity remain provisional. Validate ground relief, vegetation overlap and multi-layer occlusion (walls, towers, gates remain gallery-only), tie behavior and body pixels below the anchor.
- [ ] Profile additional draw calls, cache residency and first-use loading with 20,000 active units in CK-12.12.
- Next: CK-12.9 original-style interface; CK-12.10 acceptance retains these open visual gates.

See `docs/ck/CK-12_08_SHADOWS_PALETTE_DEPTH.md` and `docs/ck/CK-12_08_VALIDATION.json`.

## CK-12.7 delivery gate (0.4.3)

- [x] Resolve original class-to-entity mappings from the actual data pack, and body image/offset/timing from entity XML.
- [x] Export 18 visual class variants with 72 directional idle/walk/attack-or-defence/death atlases; independently validate 8,708 frames and PNG/hash/manifest bounds.
- [x] Verify original direction order visually for swordsman and horseman samples; implement 8/12-direction selection, time sampling, shared projected anchors and per-atlas instancing.
- [x] Integrate the existing local graphics preference, lazy bounded clip cache, independent fallback, visible retirement death snapshots and an isolated selectable animation gallery.
- [x] Execute 48 Python regression tests; author Unity EditMode cases.
- [ ] Compile Unity/C# and run EditMode/PlayMode; smoke-test absent/corrupt local packs, all class/pose transitions, fog, deaths and repeated match teardown.
- [ ] Confirm precise original direction/row timing across all classes, remaining five XML discrepancies, special actions, character-specific heroes, transport/neutral art, exact camera/world scale and authoritative presentation death events.
- [ ] Profile synchronous first-use loading, GPU texture residency and instanced draw cost at 20,000 active units; no benchmark result claimed.
- CK-12.8 foundations delivered in 0.4.4; exact original shadows, palette/team colors, alpha and inter-object depth order remain visual acceptance gates in CK-12.10.

See `docs/ck/CK-12_07_UNITS_ANIMATIONS.md` and `docs/ck/CK-12_07_VALIDATION.json`.

## CK-12.6 delivery gate (0.4.2)

- [x] Support 32-bit row offsets in external RLE2; decode 216 real wide frames (44 in six unsupported header records remain).
- [x] Read selected original entity XML, static crop/offset, z and sort offsets; retain per-layer provenance.
- [x] Export two local architecture atlases (AS/W), 12 body samples each, from the actual original archive; never distribute generated art.
- [x] Integrate six visual site mappings, stable founding styles, common provisional pixel scale and projected XML anchor with existing instanced renderer and fallback.
- [x] Add isolated 12-object editor gallery for city, fortress, village, wall, tower and gate samples.
- [x] Execute 39 Python regression tests, author Unity EditMode cases.
- [ ] Compile Unity and shader; verify normal and missing/corrupt local packs, ownership HUD, fog, camera and terrain depth interaction.
- [ ] Measure original unit-to-building scale; validate exact layer order, variations and complete settlement compositions.
- [ ] Integrate independent wall/tower/gate objects when matching simulation/topology exists; current samples are gallery only. Gate state animation and original shadow/team-color/occlusion semantics remain open (CK-12.7/12.8).
- CK-12.7 source integration subsequently delivered in 0.4.3; keep all outstanding visual/runtime gates tracked.

See `docs/ck/CK-12_06_ARCHITECTURE.md` and `docs/ck/CK-12_06_VALIDATION.json`.

## CK-12.4/12.5 delivery gate (0.4.1)

- [x] Integrate the prior preparation supplement from the uploaded 0.4.0 source.
- [x] Export flat runtime manifests, 64-field mask atlases and static water frames; verify all three seasons using the actual original archive and importer.
- [x] Add match-scoped local terrain loader, texture/hash validation, shared shader and continuous world corner lattice; retain existing independent art as fallback.
- [x] Add separately selectable local camera calibration and terrain pack, with local-only storage and next-match application.
- [x] Add 70-cell comparison scene generator and F8 art-mode report; preserve map generation and gameplay geometry.
- [x] Execute 17 importer and 14 preparation/calibration Python tests; author Unity EditMode regression cases.
- [ ] Compile Unity 6000.7 and the new shader; execute Unity tests and compare local/packaged mode with equal map seed.
- [ ] Measure actual original CK tactical projection and world-unit anchors; calibrate pitch/yaw/zoom, texture density, sprite scale and asset color/orientation.
- [ ] Validate original mask blend polarity, family choice, shoreline and animated water playback. No near-1:1 visual acceptance claim yet.
- [ ] Resolve previously reported Entities Graphics first-open error and profile 20k active units in the dedicated later gate.
- Next implementation stage: CK-12.6 architecture/buildings, after local integration smoke test; keep outstanding visual measurements tracked.

See `docs/ck/CK-12_04_05_RUNTIME_TERRAIN.md` and `docs/ck/CK-12_04_05_RUNTIME_VALIDATION.json`.

## CK-13.5/13.6 delivery gate (0.3.7)

- [x] Add individual food, fixed meal/hunger pulses, bounded healing, local settlement and mule resupply.
- [x] Add common mule recruitment, shared cargo capacity, physical movement and one-shot load/unload with ownership/life checks.
- [x] Integrate roster page 3, contextual transport commands and HUD food/cargo display.
- [x] Separate mule spatial chains; preserve existing legacy and isolated combat benchmark workloads.
- [x] Author 17 shared NUnit cases.
- [ ] Execute .NET and Unity tests; verify first-open Entities Graphics exception locally (reported after 0.3.6.2; no fix claimed in this release).
- [ ] Calibrate original consumption/healing/health threshold, actual mule HP/price/capacity, initial provisions and transfer radii.
- [ ] Implement naval transports, repeat routes, cargo capture/loot, AI supply and 20k active-unit logistics profiling.
- [x] Resume CK-13.7 in 0.5.0 after visual integration; CK-13.8 experience and specialities foundations delivered in 0.5.1.

## Local compilation gate (0.3.6.2)

- [x] Add built-in screen capture module to the package manifest to resolve reported CS0103.
- [x] Declare explicit static lifecycle policy for `PreferenceRuntime` (manual reset) and `LocalText` (read-only lookup).
- [x] Review remaining Prototype static fields; annotate fixed tables and profiler markers individually.
- [x] Replace stale capture report version with `Application.version`.
- [ ] Verify Unity package resolution, compilation and analyzer output.
- [ ] Verify settings across repeated Play Mode transitions with and without domain reload, and confirm F8 writes PNG and JSON.
- [ ] Run existing .NET, EditMode and PlayMode tests. CK-13.5/13.6 subsequently delivered in 0.3.7; local verification remains open.

## Local compilation gate (0.3.6.1)

- [x] Correct both reported CS0051 signatures by making classic renderer `Render` methods internal; terrain renderer stays internal.
- [x] Scope UAL0010/UAL0013 exceptions to immutable/reference-only data in `ClassicUnitCatalog` and `WorldLayout`; preserve engine-free simulation and document the reason.
- [ ] Verify Unity 6000.7 compilation and absence of the six reported diagnostics in the local Console.
- [ ] Run .NET, EditMode and PlayMode regression tests. CK-13.5/13.6 subsequently delivered in 0.3.7; no gameplay progress claimed by this hotfix.

## Current priority: Celtic Kings fidelity (CK)

ART-05 and RTS-03 onward are paused; the old RTS/ART tables below record historical prototype work, not the current implementation order. The only reference is `CK_RageOfWar.rar`; no Imperivm variants. The goal is near-1:1 gameplay, proportions, camera, textures, and interface identity with independent Unity technology and original/licensed distributable assets. Retain the 20k active-unit goal. No source asset redistribution.

| Stage | Status | Gate |
| --- | --- | --- |
| CK-01 | Baseline delivered — deeper decoding open | Source inventory, six pack indexes, manual, sampled XML; HPFS/LZIS/LZSS/RLE/MMP/VQ/CHM decoding and runtime measurement pending |
| CK-02 | Reference baseline delivered — runtime rules open | Local economy, nations, hero squads, map settings, unit CSV; nine explicit discrepancy checks |
| CK-03 | Source audit delivered | Gap matrix and priority order; runtime equivalence open |
| CK-04 | Calibration foundation delivered — measurement open | Configurable fixed projection, closer provisional profile; original-game capture measurements and map scale still open |
| CK-05 | Prototype implemented — validation open | Batched depth-tested cutout unit sprites and ground shadows; tactical foliage and default settlement cards added in CK-08/09; runtime overlap/occlusion and profiling open |
| CK-06 | Prototype implemented — validation open | Original 640-frame two-style sampled atlas, eight headings, foot anchors and tick-based poses; full sprite animations/death events and art approval open |
| CK-07 | First independent pack implemented — validation open | Eight diffuse textures, three grass variations, earth/rock/sand/road/snow; exact original style and terrain layer parity pending |
| CK-08 | First independent pack implemented — validation open | 15 foliage cards, five species/kinds, ground shadows, fog/culling preservation; strategic canopy and legacy override retained; final art and occlusion pending |
| CK-09 | First independent pack implemented — validation open | Six village/fort/city cards; fixed founding style and current/remembered banner ownership; baked cluster depth, functional buildings and reference art still open |
| CK-10 | Partial presentation foundation — validation open | Five existing archetypes × two visual nations, 640 sampled frames; complete class roster, full directional animations, accurate scale and nation selection pending |
| CK-11 | Partial classic HUD implemented — validation open | Top selection and bottom command bars, original icons, known-site inspection, 9 control groups; local economy and supply/cargo display added; hero inventory, diplomacy, true command queues and full classic key parity pending |
| CK-12 | Local decoder and capture tooling implemented — integration/acceptance open | F8 capture + JSON projection and HUD metrics; original-game captures, exact scale, art parity, occlusion and visual approval pending |
| CK-13 | In progress | Typed catalog, combat, local inventory, population recruitment, food/hunger, physical cargo and hero squad foundations; building prerequisites, loyalty, XP, AI and runtime parity open |
| CK-14 | Planned | Performance, regression, 20k gameplay gate, 30k/50k stress |

See `docs/ck/CK-01_SOURCE_ANALYSIS.md`, `CK-02_MECHANICS.md` and `CK-03_GAP_AUDIT.md`. Source measurements and current-code audit are not runtime validation. The reported corrupted IMGUI text is addressed in source by a retained HUD in 0.3.1; visual confirmation remains open. See `docs/ck/CK-04_06_PRESENTATION.md` `docs/ck/CK-07_08_ENVIRONMENT.md` and `docs/ck/CK-09_10_SETTLEMENTS_UNITS.md`.

## CK-13 — Gameplay fidelity implementation

| Stage | Status | Gate |
| --- | --- | --- |
| CK-13.1 | Catalog and land roster implemented — runtime validation open | 25 reference records; 17 distinct recruitable classes, nine per nation including common Hero; fixed nation assignment; common Wagon enabled in CK-13.6, naval/neutral execution deferred |
| CK-13.2 | Provisional combat foundation implemented — runtime parity open | Raw HP, damage bands and typed defense; deterministic windup, simultaneous hits, stable-ID targeting; exact damage/level formula, class-specific timing, minimum range and specialities remain open |
| CK-13.3 | Local economy foundation implemented — validation open | Local gold/food, population-scaled two-second production, fractional remainder, ownership transfer retains inventory; exact production modifiers pending; transport foundation added in CK-13.6 |
| CK-13.4 | Population/recruitment foundation implemented — validation open | Home presets 50/100/150, 2500 gold, twenty-second growth, minimum 10, local gold and one civilian per recruit, bounded connected placement; building/equipment unlocks and exact growth formula open |
| CK-13.5 | Supply foundation implemented — validation open | Individual max_food, ten-second meals, five-second hunger, provisional floor/healing, local food and mule resupply; exact rules and calibration open |
| CK-13.6 | Physical transport foundation implemented — validation open | Common mule, shared gold/food cargo, arrival-based one-shot commands, stable IDs, local ownership checks, UI; actual mule stats, route automation, ships and cargo capture open |
| CK-13.7 | Core hero squads implemented in source — runtime validation open | 50 per hero, unique memberships, transfers, detach/death cleanup, four provisional formation layouts, move/attack, contextual HUD; persistent follow, original behavior and AI open |
| CK-13.8 | Source foundations implemented in 0.5.1 | Personal and borrowed XP, damage interpolation, specialities, paired training and HUD; original formula calibration and runtime acceptance open |
| CK-13.9 | Advanced orders implemented in source in 0.5.2; parity open | Move, Attack Move, Patrol, Stand Ground, target attacks, finite queues, basic follow/reform, training rendezvous; Explore, bonuses, original geometry, complete queue semantics and runtime verification remain open |
| CK-13.10 | Core authored in 0.5.3; parity open | Four slots, 23 catalog records, ten active scripts; 0.5.4 ruin holder authored; quest/non-hero scope pending |
| CK-13.11 | Core authored in 0.5.3; parity open | Explicit orders, loyalty, restoration, ownership; 0.5.4 garrison/ejection authored; individual buildings pending |
| CK-13.12 | Expanded in 0.5.4; runtime open | 0.5.4 offline 2–8-player migration authored; validation, full relations and network play pending |
| CK-13.13 | Baseline expanded in 0.5.3; parity open | Recruitment, hero army, scouting, defense, capture and food cargo; per-opponent planning in 0.5.4 |
| CK-13.14 | Started in 0.6.0; 0.6.1 combat timing, learning and civilian recruitment implemented in source | FA-C/E/V/P/A acceptance gates open; compile, paired reference tests and measured 20k pending |

The frontend selects classic rules; direct development fixtures and benchmarks retain legacy balance by default. 46 new shared cases authored across CK-13.1–13.6, not executed. See `docs/ck/CK-13_05_06_SUPPLY_TRANSPORT.md`. See also `docs/ck/CK-13_03_04_ECONOMY.md`. Exact world-unit calibration, original damage formula and ability effects are not inferred from other games. See `docs/ck/CK-13_01_02_UNITS_COMBAT.md`.

## Unity compilation gate (0.2.18)

- User-reported Unity compilation blocker: CS0012/CS0246 at `EntityArmyRenderer.cs:49` for `AABB` in `Unity.Mathematics.Extensions`.
- Add the explicit assembly reference in `Aoc.Prototype.asmdef`; no changes to culling bounds, rendering behavior or pinned packages.
- Reimport, confirm zero compiler errors, run Unity tests and rebuild the Windows player. This hotfix is not a confirmed Unity compilation pass. ART-05 remains deferred during local verification.

## Launcher verification gate (0.2.17)

- User-reported launcher run: 14/15 passed; `ValidManifestVerifies` returned zero checked files. The optional progress callback previously contained the count increment, which C# skips when the callback is null.
- Fixed count independently of progress; hash validation and error semantics are unchanged. Added coverage for both progress modes and missing files; strengthened changed-content assertions. Expected launcher discovery: 17 cases; corrected suite execution not yet confirmed.
- Run `dotnet test Launcher/AgeOfConquest.Launcher.sln -c Release` before publishing. ART-05 and RTS-03.1 remain deferred during local verification.

## Local verification gate (0.2.13)

- 0.2.12 user-reported .NET run: simulation and test assemblies compiled; 185 passed, 3 failed of 188. All failures expected casualties from a crossing-armies throughput workload.
- 0.2.13 changes only combat test setup and strengthens per-tick population checks; production simulation and benchmark behavior are unchanged. Independent model: 100 versus 76 survivors at tick 180 for crossing versus meeting orders. This is not a C# test result.
- Next: rerun all 188 shared tests, compile/test/publish the player launcher, import and compile Unity, run EditMode/PlayMode and build/play Windows. User reported using the Windows build menu and seeing the greybox; full test rerun and runtime verification are not confirmed. RTS-03.1 remains deferred while the parallel ART track begins.

| Stage | Status | Scope / next gate |
| --- | --- | --- |
| RTS-00 | Implemented | GDD and architecture; provisional title, refine design |
| RTS-01 | In progress — verification gate | Authoritative unit storage and movement in ECS, optional Entities Graphics, dynamic grid, local avoidance, formation placement and stress suite authored; remaining system-phase migration and runtime verification open |
| RTS-01.1 | Implemented — verification pending | Offline Avalonia/.NET 10 player launcher, local installation, SHA-256 manifest, settings, process/logs and win-x64 publish script; Windows execution pending |
| RTS-01.2 | Implemented — verification pending | UI Toolkit boot/main menu, real offline scenario entry, asynchronous scene lifecycle, pause/resume, restart/return/exit confirmation, Rider and Windows player integration |
| RTS-01.3 | Implemented — verification pending | Local graphics/display, audio master/mute, camera/input presets, EN/PL frontend/HUD and persistent local profiles; Windows/UI checks open |
| RTS-02 | Foundations implemented — verification pending | All 14 source milestones authored; exact-seed map validation, Unity runtime, visual review and 20k full gameplay gate remain open |
| RTS-02.1 | Implemented — verification pending | Fixed high-angle orthographic rig, smooth cursor zoom, screen-relative pan, focus shortcuts, stable selection and camera regression tests |
| RTS-02.2 | Implemented — verification pending | Full-map fit, Space round trip, batched faction/cell markers, settlement markers, selection and orders |
| RTS-02.3 | Implemented — verification pending | Dynamic world, dense-slot retirement, hierarchical portal routing, bounded route scheduling, scalable formations, pooled terrain and chunk culling; runtime profiling and generated-content streaming remain |
| RTS-02.4 | Implemented — verification pending | Versioned deterministic land height field, slopes/connectivity, pooled chunk meshes, elevation-aware render/picking, seed and size setup; runtime tests and tuning pending |
| RTS-02.5 | Implemented — verification pending | Seven seeded families, land/water topology, reachable prototype starts, family selector and pooled water material |
| RTS-02.6 | Implemented — verification pending | Seeded inland lakes/outlets, sea depths, shoreline lattice, independent draft navigation, shore/crossing candidates and pooled water surfaces; actual naval gameplay/art remain deferred |
| RTS-02.7 | Implemented — verification pending | Deterministic forest density, five plant kinds, isolated tree obstacles, instanced chunk rendering and strategic canopy aggregation |
| RTS-02.8 | Implemented — verification pending | Versioned variable settlement layout, three kinds, configurable target, reachable clear sites, capture/income and UI integration; full fairness/naval distribution pending |
| RTS-02.9 | Implemented — verification pending | Deterministic settlement catchments, capture/dispute synchronization, incremental area statistics, tactical/strategic territory overlay and EN/PL HUD |
| RTS-02.10 | Implemented — verification pending | Deterministic main/local roads, settlement transport graph, historical weighted routing (superseded by uniform land movement in 0.5.1.2), shore/crossing candidates and chunk materials |
| RTS-02.11 | Implemented — verification pending | Faction-private exploration, remembered settlement intel, visibility-gated attacks, fog texture and tactical/strategic filtering |
| RTS-02.12 | Implemented — verification pending | Fixed seasonal palettes, deterministic weather and optional day/night clock, shared animated materials, bounded precipitation and local effects controls |
| RTS-02.13 | Implemented foundation — verification pending | World rendering optimization |
| RTS-02.14 | Implemented foundation — verification pending | Composed-world validator, fairness metrics, bounded retries, JSON audit and restart integration |
| RTS-03 | Prototype — next implementation | Five archetypes, integer movement, snapshot movement phase, spatial grid and benchmark suite; optional authoritative ECS storage/movement, avoidance and Entities Graphics authored; full system migration and profiling remain |
| RTS-04 | Prototype | Basic combat and simultaneous damage; formations, armor, morale, abilities remain |
| RTS-05 | Prototype | Forts/villages/capture; population, upgrades, ownership systems remain |
| RTS-06 | Prototype | Gold/food income and recruitment; logistics and supply remain |
| RTS-07 | Core hero squads authored — runtime verification open | CK-13.7 independent per-hero squads and contextual orders; talents, items, XP and persistent cohesion remain |
| RTS-08 | Prototype | Basic opponent; economic, tactical and strategic AI remain |
| RTS-09 | Planned | Distinct civilizations and technology trees |
| RTS-10 | Prototype | Temporary HUD; final UI Toolkit screens, minimap, accessibility |
| RTS-11 | Planned | Save, load, replay and state hashes |
| RTS-12 | Deferred beyond initial alpha | Multiplayer implementation deferred; preserve command/state/save/replay architectural seams in earlier stages |
| RTS-13 | Planned | Map editor and modding |
| RTS-14 | Planned | 20,000 active-unit gameplay gate, 30k/50k stress, CPU/GPU/RAM profiling and long-session stability |
| RTS-15 | Planned | Verified playable single-player skirmish alpha |
| RTS-16 | Planned after alpha | Adventure mode and campaigns |
| RTS-17 | Planned after alpha | Historical battle scenarios |
| RTS-18 | Planned after alpha | Expanded diplomacy |

## Historical prototype direction (superseded by CK fidelity)
- Original spiritual successor to Celtic Kings: Rage of War, not a generic modern RTS; original code/assets and legally distinct content.
- Preserve settlement-centered economy, heroes, logistics, fixed high-angle orthographic camera and a full-map strategic view. Classic-inspired map layouts; modern performance, graphics and selective mechanics improvements.
- Windows x64, fully offline single-player first. Multiplayer implementation deferred; no accounts/lobbies/network dependencies in alpha. Preserve deterministic command boundaries and stable identities.
- 20,000 simultaneously active units is the gameplay target, not 5,000 or idle-only rendering. Stress tiers 30,000 and 50,000. Target 60 FPS on documented reference hardware, P95 tick <=25 ms at 20 Hz; no measured guarantee yet.

## RTS-01 foundation checklist
- [x] Shared deterministic integer movement kernel and snapshot phase.
- [x] Spatial index for combat and capture with full-scan reference mode.
- [x] Optional Burst/Jobs backend with persistent buffers.
- [x] Benchmark scenarios and CSV output for 100/500/1000/2000/5000 units.
- [x] Author movement, backend, spatial-index equivalence and lifecycle tests.
- [x] Add versioned Rider solution, launch profiles and Unity Rider integration package.
- [x] Share managed simulation and tests with an engine-independent .NET SDK workspace.
- [ ] Verify Rider project import, NuGet restore, .NET build and launch profiles on Windows.
- [ ] Resolve Unity packages and compile in editor.
- [ ] Execute all EditMode tests and Play Mode smoke tests.
- [ ] Commit generated Unity project settings and package lock.
- [ ] Execute benchmark suite and capture actual profiling results.
- [x] Specify Unity 6.7 package candidates for Entities, Entities Graphics and URP; resolve during local import.
- [x] Author an isolated optional ECS movement slice with stable indices and persistent native buffers.
- [x] Author editor-generated URP baseline and retained prototype material.
- [x] Integrate deterministic static-grid navigation and visible demonstration obstacles.
- [x] Add seven managed and three Unity-specific regression cases; extend benchmark to ECS.
- [ ] Verify all package candidates and generated URP assets in Unity 6.7.
- [x] Author exclusive managed/ECS unit stores with stable IDs and an ECS movement job querying authoritative entities in their own world.
- [ ] Move remaining combat/capture/economy/AI phases to ECS systems where benchmark evidence justifies migration; keep deterministic parity and single authority.
- [x] Author optional Entities Graphics presentation using shared mesh/material arrays, prefab instances and screen-size LOD; preserve GameObject reference renderer.
- [ ] Verify runtime rendering, LOD, culling, instancing, reset and Windows player; profile actual CPU/GPU timings.
- [x] Add temporary grid obstacles and cached-field invalidation, bounded local separation, clear formation destinations and navigation stress benchmarks.
- [x] Author nine additional EditMode cases and two PlayMode smoke tests, plus a Windows verification script.
- [ ] Verify congestion, bottlenecks, initial overlap and formation travel clearance; advanced crowd/pathfinding belongs to RTS-02/03.

## RTS-01 additional scalability gate (open)
- [x] Remove 100 living/faction and fixed lifetime-slot rejection; geometrically grow simulation, spatial and avoidance buffers.
- [x] Retire dead slots without invalidating stable IDs; reuse dense slots, destroy retired ECS entities, keep buffers at peak concurrent count.
- [ ] Verify multi-hour churn and retained memory on the real runtime.
- [x] Author isolated 10k/20k/30k/50k workloads on scaled worlds, with distinct initial positions on open and demo terrain; retain smaller reference workloads.
- [ ] Execute and profile large workloads, including dense combat and mixed destinations; shared-goal navigation workloads are not a full match.
- [ ] Profile dense combat, pathfinding, ECS access, rendering, AI and memory churn; do not make a new hard gameplay cap of 5,000.
- [ ] Establish reference hardware and record real 20k CPU/GPU results; detailed performance acceptance continues in RTS-14.

## RTS-01 exit criteria
Run `scripts/verify-rts01.ps1` in a closed Unity project with .NET 10 SDK and Unity 6000.7.0f1 installed. All expected cases must pass (188 managed, 224 EditMode, 25 PlayMode expected after RTS-02.14, including shared cases counted in both managed and Unity suites). Capture actual CSV and player CPU/GPU profile; review remaining phase migration against measurements, commit the generated scene, settings and package lock, and record the selected default backends. Do not mark the milestone verified before these gates pass. See `docs/RTS-01_COMPLETION.md`.


## RTS-01.1 — player launcher checklist
- [x] Separate Avalonia 12.2.1 / .NET 10 MVVM launcher and Rider solution.
- [x] Offline dark antique-inspired UI, local version/changelog, path selection and discovery.
- [x] Structural Windows x64 player checks, versioned build manifest generation and SHA-256 checks of listed files.
- [x] Local display overrides, persisted preferences, direct process launch, duplicate launch protection and logs/exit state.
- [x] Self-contained win-x64 publish script, 15 authored NUnit cases, setup and troubleshooting notes.
- [ ] Restore/build/run tests on Windows; verify actual XAML, DPI, folder selection, generated manifest and real game launch.
- [ ] Publish and test on a clean Windows x64 machine without Unity or SDK. No compiled release in this source package.
- [ ] Signed updates/repair, mod distribution and release channels deferred until distribution is needed; no online infrastructure now.

## RTS-01.2 — game bootstrap and main menu checklist
- [x] Generate separate frontend entry scene, UI Toolkit panel and explicit theme; preserve existing prototype and custom scenes.
- [x] Boot/loading screens, classic-inspired dark antique UI with original vector illustration, screen-size scaling and scrolling.
- [x] Main menu, controls and credits, one real strategic scenario (Borderlands); hide multiplayer, disable unsupported actions.
- [x] Load/unload match scene asynchronously; show operation progress, guard duplicate transitions and recover to menu on initialization failure.
- [x] Escape pause/resume stops authoritative tick/input processing; no global time-scale change and no resume-click leakage.
- [x] Confirm restart, return to menu and exit; F5 in the frontend flow also confirms. Preserve the direct prototype workflow.
- [x] Rider `play-menu` profile and Windows player starts at frontend, with existing launcher manifest/version contract.
- [x] Three authored PlayMode regression tests and scene preparation integrated into verification script.
- [ ] Import Unity, compile, execute the frontend PlayMode cases and manually verify UI clicking, keyboard navigation, resolution/DPI and pause/return.
- [ ] Build and run real Windows x64 player from the standalone launcher; verify generated scenes and settings/package lock; capture logs and commit generated assets.
- [x] Settings/local player profiles and localization authored in RTS-01.3; campaign, saves, procedural maps, final art and HUD remain later stages.

## RTS-01.3 — game settings and local profiles checklist
- [x] Dedicated settings form from main/pause menus; save/apply, cancel/Escape and reset draft, without resuming paused gameplay.
- [x] Real Unity resolution presets, windowed/borderless/exclusive fullscreen, existing quality levels, VSync and 30/60/120/144/unlimited FPS cap; startup launcher display override precedence.
- [x] Master volume and mute, keyboard pan presets, camera/scroll sensitivity, edge scrolling and inverted zoom; no simulation rule changes.
- [x] EN/PL frontend/menu/loading/confirmation and prototype HUD catalog; preserve raw technical diagnostics and player-entered names.
- [x] Offline local profiles with stable IDs, separate preferences, create/select/rename/delete (confirmation and last-profile protection), active profile shown in main menu.
- [x] Versioned bounded JSON document, atomic same-directory replacement, backup recovery, invalid/newer data protection and default first-run identity.
- [x] Author 12 PlayMode cases and isolate existing frontend tests from actual user settings; verification script expects at least 17 PlayMode cases.
- [ ] Execute Unity compilation/tests and manually verify Polish glyphs, field layout, keyboard focus, quality presets and audio master with actual audio sources.
- [ ] Verify actual Windows player resolution/mode transitions, launcher precedence and recovery; verify profile persistence across processes.
- [ ] Advanced URP graphics/quality controls, separate music/effects mixers and arbitrary key bindings deferred until content and input systems exist; save games remain RTS-11. No multiplayer UI.

## RTS-02 — expanded world roadmap
- [x] RTS-02.1 Classic isometric-style orthographic camera: fixed 60° pitch / 45° yaw, eased pan/zoom, cursor anchor, edge scrolling, bounds, focus shortcuts and selection freeze (source authored).
- [ ] RTS-02.1 Verify Unity build, nine new EditMode cases, actual input and visual feel at 16:9, 4:3 and ultrawide; tune camera angle and ranges using gameplay feedback.
- [x] RTS-02.2 Full-map fit, saved tactical pose, Space toggle, grouped army/settlement markers, selection/orders and unchanged simulation (source authored).
- [x] RTS-02.2 Eight EditMode cases including synthetic 20k/50k aggregation, two PlayMode round-trip cases and updated verification thresholds.
- [ ] RTS-02.2 Execute Unity tests and verify marker visibility, selection/orders, aspect changes, transition costs and real rendering profile; 20k/50k full-match scalability still open.
- [x] RTS-02.3 Immutable world dimensions, 1x/2x/4x/8x presets, exact 32-unit chunk bounds, incremental living population per faction and chunk, and tiled prototype terrain.
- [x] RTS-02.3 Instance-specific navigation, spatial indexing and avoidance; occupied-cell rebuild, 16 MiB distance-field cache payload budget, geometrically growing unit buffers.
- [x] RTS-02.3 World-aware camera, settlements, orders, obstacle geometry and adaptive strategic markers; retain default scene dimensions and existing controls.
- [x] RTS-02.3 Expanded benchmark tiers and 13 authored regression cases (12 shared, one Unity-only).
- [ ] RTS-02.3 Execute tests and inspect large-world scene in both renderers, including reset, boundaries and strategic overview; verify 20k/50k timings and memory.
- [x] RTS-02.3 Separate stable IDs from dense iteration slots; retire casualties and repair ID lookup, ECS job indices and presentation slots.
- [x] RTS-02.3 Deterministic sector-region portal graph, bounded coarse/local distance-field caches, distributed portal lanes, per-tick field budgets and fair retry rotation with retained waypoints.
- [x] RTS-02.3 Efficient formation lattice without pairwise reservation scans; add mixed-goal 20k/50k workloads and navigation counters; sparse local-avoidance grid clearing.
- [x] RTS-02.3 Pooled flat terrain tiles and conservative chunk visibility in both tactical renderers; full-map strategic mode remains independent of simulation.
- [x] RTS-02.3 Author seven additional regression cases, including ECS slot remapping, 100k lifetime store churn, 10k formation orders, hierarchical closure and view pooling.
- [ ] RTS-02.3 Verify actual runtime compilation, route progress under congestion, fair deferrals, culling correctness and multi-hour memory behavior. Full generated terrain/vegetation streaming and chunk-batched rendering belong to RTS-02.4/02.7/02.13; advanced formation steering belongs to RTS-03. Scenario map-size selection authored in RTS-02.4.
- [x] RTS-02.4 Versioned integer height lattice with three fixed-point noise octaves, land-only terrain, signed seed, exact triangular sampling and bounded elevation.
- [x] RTS-02.4 Terrain-derived slope/surface classifications, immutable static navigation mask, central connected-component filtering and flat settlement/spawn corridors for the existing prototype layout.
- [x] RTS-02.4 Pooled chunk meshes sharing a global lattice and seam normals; three shared material batches, elevation-aware GameObject/Entities Graphics transforms and conservative strategic fit; ray/triangle ground picking without colliders.
- [x] RTS-02.4 EN/PL skirmish seed and four size choices; preserve options on restart and keep the flat reference/benchmark mode.
- [x] RTS-02.4 Nine shared, four Unity-only and one PlayMode case authored; strengthen chunk smoke test and update verification thresholds.
- [ ] RTS-02.4 Execute runtime tests, inspect terrain and seams, tune slopes and visuals, profile largest terrain generation and mesh pool; no actual Unity timings or image validation yet. Elevation does not affect combat/range/movement speed in this milestone; water and naturally placed settlements are later stages.
- [x] RTS-02.5 Seven classic-inspired families with stable enum IDs, seed-dependent integer topology and stronger mountain relief; preserve the continental generator.
- [x] RTS-02.5 Immutable water-blocking masks, separate locally walkable islands, four shared terrain materials and a flat sea-level mesh placeholder.
- [x] RTS-02.5 Deterministic connected prototype settlement placement in water families, 14 m clear pads, 12 m separation and local starting/recruitment positions; no artificial land bridges.
- [x] RTS-02.5 EN/PL map-family dropdown and Inspector option; restart preserves seed, size and family. Author 19 shared tests, extend restart PlayMode test and update verification gates.
- [ ] RTS-02.5 Run tests and inspect all families in both tactical renderers and the full-map view; verify actual route connectivity, fairness and performance. Single-component starts, shallow land relief and placeholder water are temporary; naval traversal, natural settlements, rivers, lakes and art remain future work.
- [x] RTS-02.6 Version-3 lake/outlet generation for inland families, sea classifications and deterministic logical depth/region labels; preserve connected prototype settlement corridors.
- [x] RTS-02.6 Independent draft-filtered water navigation, dry shore sites and short river-crossing candidates. No naval units or bridge construction yet.
- [x] RTS-02.6 Shared shoreline vertices, submerged lattice, distinct pooled water surfaces and shallow/deep materials; visible-surface ray picking in both camera modes.
- [x] RTS-02.6 Author 14 shared and one Unity-only regression case, extend pooling/restart cases, update verification gates; independently check 308 hydrology configurations.
- [ ] RTS-02.6 Execute compilation/tests and interactive water/shore/picking review, profile generation and navigation. Animated water, smoothed shorelines and naval gameplay remain later work.
- [x] RTS-02.7 Versioned deterministic vegetation with clustered integer noise, terrain/riparian species selection, four density presets and per-chunk immutable data.
- [x] RTS-02.7 Isolated tree obstacles preserve four-connected land components, settlement clearances, inland cross corridors and shore access; shrubs and grass remain walkable.
- [x] RTS-02.7 Shared low-poly meshes, GPU-instanced chunk batches, frustum culling, tactical detail tiers and 8 m strategic canopy aggregation.
- [x] RTS-02.7 EN/PL density selector, restart preservation, 10 shared regression cases and one PlayMode case; update verification gates.
- [ ] RTS-02.7 Compile/test on Unity and .NET, inspect all families, validate rendering on URP and built-in pipeline and profile dense vegetation with 20k active units. Production assets, wind, season palettes, harvesting and advanced streaming remain deferred.
- [x] RTS-02.8 Versioned settlement layer, four density presets and optional 5–96 target; retain existing five sites and add neutral cities, forts and villages.
- [x] RTS-02.8 Connected dry 14 m site pads, gentle relief, 18 m spacing for new sites, seeded placement scoring with water proximity and a mild home-balance preference; report capacity shortfalls without forced bridges or terrain edits.
- [x] RTS-02.8 Stable site IDs, match capture/income integration, home-only victory preserved, pre-rasterized vegetation exclusion, distinct tactical placeholders and strategic marker sizes; localized menu and actual/target count in HUD.
- [x] RTS-02.8 Twelve shared test cases authored, existing PlayMode restart extended, verification thresholds updated; independent numerical placement model checked 140 dense configurations.
- [ ] RTS-02.8 Compile and execute tests; inspect actual settlements and navigation with forests, validate production and performance, tune count/spacing, start fairness and road accessibility. Existing five start sites retained; multi-island distribution requires naval transport. Full city layouts, resources, fortifications and population belong to later systems.
- [x] RTS-02.9 Versioned multi-source land-distance catchments; stable region IDs, water/rock exclusions, unseeded islands and deterministic tie-breaks.
- [x] RTS-02.9 Authoritative owner and contested state synchronized with settlement capture; constant-time region area transfer, no movement restrictions or per-unit territory scan.
- [x] RTS-02.9 Lazy terrain-aligned per-region overlay, material-only control updates, separate T toggles and localized land-control HUD. Administrative boundaries remain visible even between same-owner regions.
- [x] RTS-02.9 Author 11 shared cases and extend both strategic PlayMode paths; update verification gates; independently cross-check 102 flat/synthetic partitions and 16 border masks.
- [ ] RTS-02.9 Compile/run shared and Unity tests, verify URP/built-in shader, inspect large-map border readability, profile lazy mesh construction and draw costs, validate future fog visibility and multi-faction extensions.
- [x] RTS-02.10 Versioned road layer over the immutable terrain/vegetation mask, connected settlement backbone with main and local routes, deterministic slope-aware search and existing-road reuse.
- [x] RTS-02.10 Historical road speed prototype (main 130%, local 115%, grass 100%, highland 90%) superseded by 0.5.1.2: uniform 100% generated land speed, unweighted routing. Off-road movement remains legal.
- [x] RTS-02.10 Stable transport link IDs and paths, route queries, current territory exposure, dry shore approaches and candidate river crossings; no actual bridges, vessels or caravan entities.
- [x] RTS-02.10 Road materials in pooled terrain meshes, no per-cell objects, suppress nonblocking decorative plants on roads, restart preservation and localized HUD link count; 15 shared cases authored, existing restart PlayMode test extended; managed synthetic weighted-road benchmark command; independent weighted-field model matched 120 randomized oracle cases.
- [ ] RTS-02.10 Compile/run tests and inspect paths and road appearance in both views; measure world generation, route budgets and 20k active-unit travel. Exact global travel-time optimization on large maps, smoother/variable-width road art, transport gameplay and dynamic bridges remain future work.
- [x] RTS-02.11 Deterministic two-faction cell visibility with three states, integer circle spans, reusable buffers and 5 Hz updates; co-located sources collapse to maximum radius, unchanged coverage skips texture uploads.
- [x] RTS-02.11 Hidden units omitted from GameObject, Entities Graphics and strategic groups; explicit hidden-target attacks rejected and pursuit stops tracking hidden positions. Settlement intel is remembered; unseen territory control and global ownership statistics are withheld from the player HUD. Baseline AI uses known settlement intel.
- [x] RTS-02.11 Localized skirmish toggle (default on), retained on restart, fog aligned to terrain and water, exploration-filtered vegetation, exploration/visibility HUD. Direct developer and benchmark modes preserve full information unless a direct non-benchmark scene enables fog.
- [x] RTS-02.11 Ten shared cases and one PlayMode case authored; existing restart test extended; independent row-span oracle validation documented.
- [ ] RTS-02.11 Compile and execute Unity/.NET tests, validate URP/built-in shader and both renderers, profile 20k/50k sight updates and full gameplay, implement height/obstacle LOS, advanced scouting AI and persistence/replays in later phases.
- [x] RTS-02.12 Four fixed season presets and five weather modes, independently versioned tick-based environment model with optional eight-minute day and seeded two-minute automatic weather periods; retained scenario options on restart.
- [x] RTS-02.12 Seasonal terrain/vegetation palette, shared GPU wind/water animation, bounded rain/snow mesh, readable lighting, strategic suppression, local reduced-effects and brighter-lighting preferences, localized menu and HUD.
- [x] RTS-02.12 Eleven shared and one PlayMode case authored; extended restart/profile coverage; independent clock and weather arithmetic validation documented; fixed stale terrain submesh assertion and discovery gate.
- [ ] RTS-02.12 Compile/run Unity/.NET tests, validate shaders/instancing, fog interaction and all season/weather presentations, profile effects at 20k units; full environmental art, season transitions, physical snow/ice and authoritative gameplay modifiers remain later work.
- [x] RTS-02.13 Author shared frustum snapshots, budgeted terrain and shared fog/territory mesh streaming, bounded inactive terrain cache, exact planar geometry coalescing, texture-based territory overlay, strategic vegetation batching, ECS transform deduplication, F7/Profiler diagnostics and generated-world stress fixture (0.2.11).
- [ ] RTS-02.13 Verify Unity import, shaders, overlay privacy, frame-time and memory during pan/zoom/pause/restart and repeated tactical/strategic switches; measure 20k/50k generated-world workloads in player builds. Vegetation source matrices and logical world remain resident. General distance-dependent terrain decimation and GPU indirect rendering remain profiling-driven follow-ups (RTS-14), not completed work.
- [x] RTS-02.14 Validate final terrain/navigation mask, road costs and connectivity, water classifications and water components, plant placement, settlement identities/clear pads, start army placements, off-road access and initial territory accounting.
- [x] RTS-02.14 Report home-component area, start distance, closer neutral settlement counts, nearest neutral/shore/forest-edge distances, quality status and versioned deterministic geography fingerprint. Warnings are not hard failures and do not guarantee balanced gameplay.
- [x] RTS-02.14 Deterministic bounded retry (four gameplay attempts, up to eight for diagnostic CLI); keep requested/effective seed and report failures, accept original playable seed, retain restart configuration. Invalid arguments and unexpected faults are not swallowed.
- [x] RTS-02.14 Add `validate-map` and exact-seed `validate-maps` JSON reporting, Rider profiles, 23 shared regression cases and expanded frontend restart assertions. Fix inaccessible navigation cell count referenced by full-world stress; align managed/EditMode discovery thresholds. Independent BFS oracle (160 synthetic grids) and seed arithmetic (1,029 sequences) checked.
- [x] RTS-02.14 Source audit of world foundation and documented outstanding architecture/runtime gates in `docs/RTS-02_AUDIT.md`.
- [ ] RTS-02.14 Compile and execute actual C# tests, run strict 7×4×32 exact-seed sweep in both Dense and None forests, investigate any rejected maps and tune quality warnings with gameplay. Verify retry/error UI and effective seed reproducibility in Unity.
- [ ] RTS-02 global runtime exit: execute all .NET/Unity tests, inspect every family and both camera modes, verify shaders/terrain seams/fog privacy/culling, profile full-world 20k/50k scenarios. No measured performance or visual guarantee yet.

## RTS-14 — expanded performance gates
- [ ] RTS-14.1 20k active-unit gameplay with movement, combat, AI and logistics, including strategic overview.
- [ ] RTS-14.2 30k/50k stress and dense-cell worst cases.
- [ ] RTS-14.3 CPU/GPU/RAM profiles, P95/P99 ticks, frame pacing, GC and allocation budgets.
- [ ] RTS-14.4 Multi-hour simulation and save/load stability.
- [ ] RTS-14.5 Memory leak, entity lifetime and resource cleanup validation.

Next implementation: RTS-03 Units & Formations. All RTS-02.1–02.14 source foundations are authored, not runtime-verified. The next verification priority is the exact-seed map sweep and full Unity test suite. See `docs/RTS-02.14_VALIDATION.md` and `docs/RTS-02_AUDIT.md`. RTS-01 through RTS-01.3 and RTS-02.1/02.2 verification gates remain open in parallel. The 20k active-unit gameplay target is still unverified. See `docs/RTS-02.13_RENDERING.md`, `docs/RTS-02.12_ENVIRONMENT.md`, `docs/RTS-02.11_FOG.md`, `docs/RTS-02.10_ROADS.md`, `docs/RTS-02.9_TERRITORIES.md`, `docs/RTS-02.8_SETTLEMENTS.md`, `docs/RTS-02.7_VEGETATION.md`, `docs/RTS-02.6_HYDROLOGY.md` and the earlier milestone documents for current limits and acceptance gates.


## ART — parallel art and visual design track

| Stage | Scope | Status |
| --- | --- | --- |
| ART-01 | Art direction and visual identity | Direction authored; visual approval pending |
| ART-02 | Asset catalog and pipeline | Foundation implemented; Unity validation pending |
| ART-03 | Terrain textures and materials | First material pack implemented; Unity visual approval pending |
| ART-04 | Vegetation and natural environment | First foliage pack implemented; runtime/polish pending |
| ART-05 | Water, rivers and shores | Next visual milestone |
| ART-06 | City and fortress architecture | Planned |
| ART-07 | Village architecture | Planned |
| ART-08 | Unit models | Planned |
| ART-09 | Unit animation | Planned |
| ART-10 | Hero models and equipment | Planned |
| ART-11 | Combat effects | Planned |
| ART-12 | Lighting and post-processing | Planned |
| ART-13 | HUD and interface | Planned |
| ART-14 | Main menu and launcher | Planned |
| ART-15 | Sound and music | Planned |
| ART-16 | Asset optimization and profiling | Planned |

- [x] ART-01 historical stylized-realism direction, readability, palettes, provisional asset budgets and acceptance criteria (`docs/ART-01_DIRECTION.md`).
- [x] ART-02 optional ScriptableObject catalog, editor creation/validation, shared unit mesh/LOD policy for both backends, settlement and vegetation mesh overrides, material templates, continuous terrain UVs/tangents and provenance ledger.
- [x] ART-02 eight EditMode cases authored; no shared simulation change.
- [ ] ART-01/02 Unity compile, imported sample asset test, visual approval, ECS rendering and profiling; unit/building/vegetation production art still pending.
- [x] ART-03 original 4 × 512px albedo/surface texture pairs, periodic texture authoring, shared layered URP terrain, season palettes, road and shoreline blending, preserved custom material override, F7 path diagnostics and unsaved preview.
- [x] ART-03 12 Unity EditMode cases authored (244 total expected; 188 shared, 25 PlayMode, 15 launcher unchanged). No simulation code changes.
- [ ] ART-03 import/shader compilation, both camera modes, chunk seams, all seasons, texture memory and GPU profiling; visual polish/approval not yet verified.
- [x] ART-04 original species-specific procedural foliage meshes, tapered trunk, curved grass, two linear detail textures, low-detail crowns/strategic patches, UVs and vertex tint, custom catalog override compatibility, F7 triangle counters and dense woodland preview.
- [x] ART-04 14 Unity EditMode cases authored (258 total expected; 188 shared, 25 PlayMode, 15 launcher unchanged). Simulation sources unchanged.
- [ ] ART-04 run Unity tests and compare seasonal appearance, foliage wind, fog and LOD transitions; profile GPU at high density; additional natural decorations, textured leaf cards and vegetation shadows/polish remain open.
- [ ] ART-05 improve water, rivers and shores. Continue parallel ART track; RTS-03.1 remains deferred until the local verification gate is addressed.

CK-11/12: see `docs/ck/CK-11_12_HUD_VISUAL_VALIDATION.md`. Do not mark visual parity complete until the original and prototype are measured and compared in-game.

0.6.7.7 audit remains open: source implementation only; see `docs/ck/CK-0.6.7.7_VISUAL_AUDIT.md`. Adventure deferred, Remastered HD blocked. No user local art or Library distributed.

Verification for 0.6.7.7: 127/127 Python tests passed across 14 suites; nine C# NUnit cases authored, not run. C# and Unity runtime/visual comparison are unverified.

- Historical continuation after 0.6.7.13: proceed to **0.6.7.14 — Terrain, Water, Vegetation & Environment**. H01–H06 remain partial; full context layout, native minimap, cursor/font and UI runtime acceptance remain open. See `docs/ck/CK-0.6.7.13_HUD_CHECKPOINT.md`. 0 accepted / 28 partial / 8 other open. 194 Python tests passed; 13 NUnit cases authored and unexecuted. Remastered HD blocked.

- Historical continuation after 0.6.7.14: proceed to **0.6.7.15 — Camera Calibration & Complete Local Art Pipeline**. T01–T04 remain partial. 0 accepted / 29 partial / 7 other open; 198 Python tests passed, two new NUnit cases authored and unexecuted. See `docs/ck/CK-0.6.7.14_ENVIRONMENT_CHECKPOINT.md`. Remastered HD blocked.
- Historical continuation after 0.6.7.15: proceed to **0.6.7.16 — Complete Visual Acceptance**. C01–C03 remain partial. 0 accepted / 30 partial / 6 other open (A06 deferred; V01–V05 open). 213 Python tests passed across 24 suites; seven new NUnit cases authored and unexecuted. Seven real packs / 1,057 files verified, 18 additional pack paths not regenerated through the manager. See `docs/ck/CK-0.6.7.15_CAMERA_PIPELINE_CHECKPOINT.md`. Remastered HD blocked.

## Historical continuation — 0.6.7.16 acceptance candidate

- 0 accepted / 30 partially implemented / 4 acceptance tasks advanced through tooling or source checks / 2 other open (A06 deferred; V05 open). All 36 acceptance gates remain open.
- Owner-reported 25/25 current source-checked local packs on 0.6.7.15; 7/7 available packs independently reverified unchanged in this environment. No exporter dependencies changed.
- 226/226 Python tests in 25 suites, including 13 new evidence-review tests. Standard final runner attempted: 17/17 jobs blocked (dotnet unavailable/not executable); no new paired images or render samples. Source-only archive and patch checks are separate from Unity execution.
- Next: run V01 on the owner Windows/Unity installation; use the 45-case evidence matrix for V02/V04 and 5k/10k/20k renderer reports for V03. Resolve observed discrepancies before V05. Do not start Remastered HD. Adventure remains deferred; independent gameplay gaps remain in 0.6.6 and later Classic gates.
- See `docs/ck/CK-0.6.7.16_VISUAL_ACCEPTANCE_CHECKPOINT.md` and `tools/review-classic-visual.py`.

## 0.6.7.16 Hotfix 1 — owner runtime regression follow-up (2026-12-13)

- Owner baseline: managed solution compiled; 530/532 tests passed, with two failures. `HelpSacrificeSharesOneRitualAndRevealsOnCancellation(True)` failed because the direct order handler wrote back a pre-cancellation `UnitState` value, restoring `RitualHidden` after `CancelRitual` revealed the helper. Reload the authoritative slot after cancellation for move, transport and attack, preserving all cancellation changes. Keep the existing reveal assertion and assert that the original caster still channels. `BoardingAllowsNonHostileVesselsButDoesNotGrantShipControl` used four arguments for the five-parameter private `Spawn`; supply the explicit field-spawn sentinel `holderSite = -1`. Do not change production naval rules or weaken either test.
- Owner `--final`: fresh Windows build and player launcher tests passed. Managed tests failed; Unity EditMode and PlayMode each returned exit 2 (runner wrapper log only; detailed XML/log evidence needed if still failing). All 13 benchmark jobs reported passed, including optional profiling; fixed workloads maintained 5k/10k/20k and four/eight-player fixed 20k populations at sampled tick boundaries. Fixed 20k P99 17.38 ms; four-player 15.72 ms; eight-player 17.70 ms. Natural 20k gameplay minimum 19,510, P99 17.06 ms; repeat matched observable state; battle minimum 19,835, P99 25.71 ms; orders minimum 19,853, P99 17.01 ms; economy minimum 20,000, P99 13.26 ms. These are pre-hotfix CPU simulation measurements, not GPU rendering or long-soak acceptance. Natural attrition is permitted by the current workload policy; do not reinterpret it as fixed population success. Preserve occasional over-budget ticks.
- V01/V04: partial owner runtime evidence, regressions addressed in source; rerun both failing NUnit cases then full managed and Unity tests. V03: positive simulation evidence, full-render benchmarks still open. V02/V05: paired screenshots/recordings and final acceptance remain open. No changes to local-art exporters, performance criteria or VERSION. No local C# compiler/Unity available; hotfix runtime verification pending. Remastered HD blocked.

## Historical continuation — 0.6.7.16.7

- C03 offline implementation and verification is complete, not runtime acceptance. 0/36 visually accepted; 29 partial, 1 complete offline, 4 verification advanced, 2 other open (A06 deferred; V05 open).
- Continue C01/C02 paired original calibration and V04 real loader lifecycle testing. Continue unresolved native scenario/AI, static ownership, holder GUI and effects in parallel where source-backed. No Remastered HD or Adventure.
- Evidence: `docs/ck/CK-0.6.7.16.7_LOCAL_ART_PIPELINE.md` and `CK-0.6.7.16.7_LOCAL_ART_EVIDENCE.json`.

## Historical continuation — 0.6.7.16.8

- C03 offline complete (previous release), C01/C02 source and controls improved, H01/H02/H04/H06 advanced; 0/36 runtime acceptance, 29 partial, 1 complete offline, 4 verification advanced, 2 other open (A06 deferred; V05 open).
- Run paired calibration, Unity tests, loader lifecycle and HUD pointer tests on the owner installation. Continue source-backed HUD and gameplay work without claiming parity. HD blocked; Adventure deferred.
- Evidence: `docs/ck/CK-0.6.7.16.8_CAMERA_HUD_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.8_CAMERA_HUD_EVIDENCE.json`.

## Historical continuation — 0.6.7.16.9

- H01–H06 advance: audit both nine-slot empty menus, all 150 command declarations and 286 class contexts (26 value-row declarations, 17 classes with 70 default-command blocks / 122 command entries). Preserve declared order and source attributes without inventing class-inheritance or dispatch semantics. Shared command availability for render and pointer dispatch; source inventory geometry, separate commander and roster health, four combat values from the authoritative equipped attack/defense band, owned recruitment queues, debt, loyalty and holder summaries; visible Teuton camp markers. Five new source stat textures (397/397 decoded and hashed; 392 previous images byte-identical), clean Fidelity export verified (75 body / 61 shadow atlases). Source MinimapEmptyColor is documented, not assigned an unproven runtime role. 263/263 Python tests across 28 suites; ten new NUnit cases authored, not run. C03 historical full offline verification retained; changed HUD/Fidelity exports reverified. All 36 runtime acceptance gates remain open.
- Status: 0/36 runtime acceptance; 29 partial, 1 complete offline (runtime open), 4 verification advanced, 2 other open (A06 deferred; V05 open).
- Continue concentrated H01–H06 closure with actual source-backed context order and native runtime evidence, then terrain/environment. Preserve HD block and deferred Adventure.
- Evidence: `docs/ck/CK-0.6.7.16.9_NATIVE_HUD_CHECKPOINT.md` and `CK-0.6.7.16.9_NATIVE_HUD_EVIDENCE.json`.

## Historical continuation — 0.6.7.16.10

- H01/H02/H05/H06 advance: implement original nine-slot empty-menu order and 51×51 reference geometry with 20px gaps for both factions. Diplomacy, frontend menu and overview use existing actions; six unsupported menu actions remain disabled, and the overview is a project adaptation of the Minimap button. Direct hero formation page preserves source line/block/horse-wings declaration order, with ranged wings retained as an explicit project adaptation. Cancel local targeting through the source cancel icon or Escape without clearing authoritative queued orders; guard pointer release against page/context changes. Stonehenge no longer advertises home recruitment. Preserve ordered source command attributes and 243 child rules for all 150 declarations. 445 HUD textures decoded and hashed, all 397 previous textures byte-identical; independent Fidelity verifier passed (75 body / 61 shadow atlases, 111 HUD textures). 264/264 Python tests in 28 suites; 14 new NUnit cases authored, not run. C03 historical offline completion retained, changed HUD/Fidelity exports reverified. All 36 runtime acceptance gates remain open.
- Status: 0/36 runtime acceptance; 29 partial, 1 complete offline (runtime open), 4 verification advanced, 2 other open (A06 deferred; V05 open).
- Next: source-backed contextual command/holder work and terrain/environment; no HD or Adventure implementation. Rerun Unity tests and compare native UI on the owner installation.
- Evidence: `docs/ck/CK-0.6.7.16.10_NATIVE_COMMAND_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.10_NATIVE_COMMAND_EVIDENCE.json`.


## Historical continuation — 0.6.7.16.11

- T01–T04 advance: audit all 56 original masks (224/224 corner polarity checks; rectangular edges disagree), add an opt-in F12 continuous-edge normalized blend, off by default. Correct Roman-road shore classification; 22 maps / 1,724,950 interior patches audited, 26 additional shallow-land patches (33,376 total), no pathfinding or collision changes. Expand the local decoration motion atlas to 31 frames per season, including seven oak-stump rows at 200 ms (1400 ms cycle); accept old 24-row schema and freeze reduced/remembered motion. All 93 motion crops verified against source; 72 prior crops identical, 18 static/shadow/fish files byte-identical. 195 bodies, 125 shadows and zero unsupported selected variants per season. Capture actual weather, daylight, wind and preview flags separately from configured mode; source Fogs/Watersteps declarations audited, no unsupported native weather or fog equation inferred. 269/269 Python tests in 29 suites; 13 additional NUnit cases authored, not run. C03 historical offline completion retained, changed native-decor exports reverified. All 36 runtime acceptance gates remain open.
- Status: 0/36 runtime acceptance; 29 partial, 1 complete offline (runtime open), 4 verification advanced, 2 other open (A06 deferred; V05 open).
- Next: source-backed multi-layer wreck animations, tree/crop timing, water cadence, native fog and paired runtime comparison; preserve Adventure deferral and HD block.
- Evidence: `docs/ck/CK-0.6.7.16.11_NATIVE_ENVIRONMENT_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.11_NATIVE_ENVIRONMENT_EVIDENCE.json`.

## Historical continuation — 0.6.7.16.12

- T03 advance: separate native wreck hull/sail, reflection and shadow animation layers for all three variants (five frames, 200 ms each, 1000 ms cycle). Schema 12 optional atlas, 45 crops per season; 135/135 crops and anchors checked, all 24 previous atlas/descriptor files byte-identical. Additional 16 MiB atlas loaded only on authored wreck maps; static fallback for old packs, frozen remembered/reduced motion, hidden unexplored. F8 records actual pack and visible wreck count. 15 wrecks across four of 22 source scenarios. T01/T02/T04 evidence: 43 seasonal tree/crop timing mismatches; source Mist/Fogs share clouds art; Watersteps duration confirmed but trigger unresolved. No speculative water, terrain or fog change. 270/270 Python tests in 29 suites; 15 additional NUnit cases authored, not run. C03 historical offline completion retained, no runtime acceptance gate closed.
- Status: 0/36 runtime acceptance; 29 partial, 1 complete offline (runtime open), 4 verification advanced, 2 other open (A06 deferred; V05 open).
- Next: tree/crop timing, water cadence, fog and source-backed rendering; preserve HD block and Adventure deferral.
- Evidence: `docs/ck/CK-0.6.7.16.12_NATIVE_ENVIRONMENT_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.12_NATIVE_ENVIRONMENT_EVIDENCE.json`.

## Historical continuation — 0.6.7.16.13

- T04/E advance: render one visible Mist cloud per active ritual using Fog1 once (1500 ms) then Fog2 looping (1500 ms); simulation-tick timing, reduced-effects suppression, local-art fallback and F8 mistSprites. Original cloud blend is not established; gameplay damage/toll and fog-of-war are unchanged. T03 source audit: 43 seasonal aliases resolve to 28 unique entities; each has six stored RLE rows but eleven declared ping-pong rows, 13 positive durations totaling 3460 ms versus 6200 ms declared. 168/168 composed raw rows and origins independently checked, 28 local-only diagnostic atlases; no vegetation runtime cadence inferred. T02: 32 Watersteps source crops (4 rows × 8 directions, 800 ms) and 30 Fog crops independently matched to existing Fidelity assets; comparison gallery now previews full Mist sequence and expires Watersteps after one shot. No script reference establishes the Watersteps engine trigger; no water navigation, shader cadence, terrain seam or fog-of-war changes. 276/276 Python tests in 30 suites; ten new NUnit cases authored, not run. C03 historical offline completion retained; all 36 runtime acceptance gates remain open.
- Status: 0/36 runtime acceptance; 29 partial, 1 complete offline (runtime open), 4 verification advanced, 2 other open (A06 deferred; V05 open).
- Next: actual native tree/crop and water timing, remaining source-backed effects and paired runtime comparison. Preserve HD block and Adventure deferral.
- Evidence: `docs/ck/CK-0.6.7.16.13_NATIVE_ANIMATION_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.13_NATIVE_ANIMATION_EVIDENCE.json`.

## Current continuation — 0.6.7.16.14

U02/U03/U04/U05 and E03–E06 advance: source-backed Wrath of Jupiter Lightning3 at committed targets (including lethal hits); matched Catapult idle/build/fire body and shadow clips; destruction event captured once, with owner, position and heading, in a four-second bounded presentation history. Ctrl+F12 opt-in combat preview adds catapult destruction, impact fire/smoke and building-health feedback (75% smoke, 50% fire); default off, reduced-effects/fog guarded. Physical destruction grid 10x8 per layer contradicts declared 7x1; 550 ms preview is provisional. Normal/clouds draw modes known, exact blend equations unresolved. 272/272 effect and 414/414 catapult body/shadow source crops and origins matched; prior 384 files unchanged except manifest (247 textures unchanged). Full Fidelity pack independently verified: 79 body atlases/7998 frames, 65 shadow atlases/9100 frames, 111 HUD textures. 280/280 Python tests in 30 suites; 32 new NUnit cases authored, not executed. No Unity/.NET/shader or runtime acceptance result. U01/U06/E01/E02 unchanged; U02/U03/U04/U05/E03–E06 remain partial; no acceptance closure. Original launch/flight timing, native ambient triggers, turn grids and destruction cadence remain open.

Next: run owner Unity/managed acceptance and resolve remaining source-backed class, death-shadow, projectile and environment gaps. HD remains blocked; Adventure deferred.


## Current continuation — 0.6.7.16.17

A01/A02/A04/A05 advance: explicit computer-only fortress preview admits one additional metadata candidate, Battle for Stonehenge (five selectable slots, source owner 8, 577 explicitly owned object records). Sparse source relation rows retain source identities; the five humans are grouped against the computer only with explicit team, layout and computer switches. The raw Gaul declaration conflicts with the Roman fortress and source scenario description; computer preview uses the fortress nation for recruitment, not proven native semantics. Eight strict candidates remain; 14 with all opt-ins, eight blocked. Immutable four-neighbour static component labels reuse the navigation queue, at most four additional bytes per cell; capture and AI sweep destinations reject disconnected approaches, multi-selection accepts reachable members, and opt-in garrison entries choose a connected declared point and reroute when blocked. Independent source audit: 22 maps, 2479 land regions, 735 economic anchors, nine with multiple approach regions, eight without any approach, 628 connected to at least one free declared local start (36/113 start points blocked). This is static geometry, not a dynamic route or gameplay result. 295/295 Python tests across 32 suites; five new NUnit cases authored, not run. No Unity/.NET/shader compilation, native engine AI interpretation, live route proof or 20k benchmark. No art regeneration required.

- Status: 0/36 runtime acceptance; 29 partial, 1 complete offline (runtime open), 4 verification advanced, 2 other open (A06 deferred; V05 open).
- Next: prioritize remaining authored owner/AI rules and runtime verification, then consolidated visual/interface closure. Adventure deferred; HD blocked.
- Evidence: `docs/ck/CK-0.6.7.16.17_NATIVE_SCENARIO_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.17_NATIVE_SCENARIO_EVIDENCE.json`.


## Continuation — 0.6.7.16.18

Core Classic priority: H02/U01 and E01/E04/A05 advance. Restore 13 individual source portraits (65x76) and 23 class display names, including ten aliases with shared art but distinct names; preserve generated hero names and older national portraits as fallback. Keltill and Larax use explicit 500-unit sight instead of the generic 600, consistently in authored fog, tactical search and hero combat reposition. Native world distances now share the 64-source-units-per-meter conversion for catapult scatter/splash, approach, melee guard and ritual radii; generated-world distances remain unchanged. Mist uses the declared 1500 ms loop cadence and a provisional 3000 ms first pulse after the one-shot intro; exact PlayAnim blocking and native damage selection remain unknown. Hide preserves a distant squad member while its own commander remains concealed in the same ritual and in range. 13/13 new HUD PNGs independently matched to source; all 111 existing Fidelity HUD PNGs are byte-identical. 300/300 Python tests in 33 suites; 36 additional NUnit cases authored, not executed. No Unity/.NET/shader compilation or runtime acceptance. Map admission unchanged: 8 strict, 6 experimental, 8 blocked. No Adventure or HD work.

- Status: 0/36 runtime acceptance; 29 partial, 1 complete offline (runtime open), 4 verification advanced, 2 other open (A06 deferred; V05 open). No acceptance gate closed.
- Next: prioritize missing native combat/command elements, runtime catapult turn/attack synchronization, vegetation, water, fog and UI, with paired visual evidence. Scenario compatibility remains secondary but tracked. Adventure deferred; HD blocked.
- Evidence: `docs/ck/CK-0.6.7.16.18_CLASSIC_MECHANICS_CHECKPOINT.md` and `CK-0.6.7.16.18_CLASSIC_MECHANICS_EVIDENCE.json`.


## Current continuation — 0.6.7.16.19

Core Classic priority: A04/A05, U02/U04 and E01/E03 advance. Catapults now turn before the first shot of an order/automatic target, play the existing 504 ms body/shadow rotation in either direction, and commit the stone at the 300 ms action marker in the 2234 ms attack clip; shot action processing runs per tick. Explicit commands aim the first turn toward the selected point, while automatic fire uses the scattered point as in the source script. Shortest 45-degree world turn steps, ceil-to-tick timing, a full-clip minimum fire interval, cancellation of unlaunched stones and projected-column fallback are explicit implementation policies. Already launched stones retain their fixed impact. Building assaults now stop at effective range, use each class's attack period/action marker, face the structure, and do not simultaneously attack a unit; authored approach cells must be statically connected, with retry of dynamically blocked approaches. Native catapult crew orders reject disconnected approaches and require arrival in a reachable entry cell. 16/16 aligned rotation endpoints uniquely match the expected idle columns (similarity ranking, not pixel equality); 24 baseline class and 13 hero timing records, 3 catapult scripts and 3 clip timings checked. 304/304 Python tests in 34 suites; 23 additional NUnit cases authored, not executed. No Unity/.NET/shader compilation, live comparison or 20k benchmark. No art regeneration required; map admission unchanged (8 strict, 6 experimental, 8 blocked). Adventure deferred and Remastered HD blocked.

- Status: 0/36 runtime acceptance; 29 partial, 1 complete offline (runtime open), 4 verification advanced, 2 other open (A06 deferred; V05 open). No acceptance gate closed.
- Next: prioritize core recruitment, economy, squad and inventory mechanics plus unit/building visuals, water, vegetation and HUD. Compare actual gameplay in Unity and CK; do not make admission of all authored scenarios a prerequisite for implementing core Classic. Adventure deferred; HD blocked.
- Evidence: `docs/ck/CK-0.6.7.16.19_NATIVE_COMBAT_CHECKPOINT.md` and `CK-0.6.7.16.19_NATIVE_COMBAT_EVIDENCE.json`.


## Previous continuation — 0.6.7.16.22

Core Classic priority: H02/H04/H06 advance. Restore source settlement value0–3 rows (population, gold, food, loyalty), source Wagon value2/value3 cargo rows, and actual selected local inventories rather than unrelated home stocks. Render bounded read-only holder portraits and the selected service's queue head with count and remaining time; do not reveal foreign or remembered inventories. Owner-validated occupant accessor preserves simulation identity. Use source main portrait, holder and right-edge frames plus the health icon, retaining older-frame fallbacks; crop native 1600px strips at the reference pixel scale, stretching only beyond their source width. M opens a fixed right-hand minimap derived from the 273x292 source dialog and 256x256 client, with close button, camera dragging, input interception and shared fog-filtered map texture; embedded view remains available. Authored maps use a 256px maximum texture (generated maps 96px), a seasonal palette from decoded terrain VQ mean colors, and skip redundant refreshes while the tick/fog revision is unchanged (4Hz cap). Source minimap.pak has an unresolved LZSS container; palette and fixed positioning are explicit adaptations, not a decoded native minimap. Source audit verified nine class records, two infobar layouts, 48 seasonal terrain records (45 runtime colors; invalid terrain neutral), and seven new HUD textures; 445 previous textures byte-identical (452 total, within runtime limits). 316/316 Python tests in 37 suites; 16 additional NUnit cases authored and one existing garrison case strengthened, not executed. No Unity/.NET/shader compilation, visual capture or 20k benchmark. No vegetation, water animation, world fog blend or building sprite changes. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred and Remastered HD blocked.

- Status: 0/36 runtime acceptance; 29 partial, 1 complete offline (runtime open), 4 verification advanced, 2 other open (A06 deferred; V05 open).
- Next: source-backed visual environment, water/vegetation/fog, building and unit sprite fidelity, UI interactions and paired runtime acceptance; retain core Classic priority over admission of every scenario. Adventure deferred; HD blocked.
- Evidence: `docs/ck/CK-0.6.7.16.22_NATIVE_INTERFACE_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.22_NATIVE_INTERFACE_EVIDENCE.json`.


## Previous continuation — 0.6.7.16.23

Core Classic priority: T02/T03/T04 and E05 advance. Export 43 seasonal vegetation aliases (258 source crops; 108 spring, 114 autumn, 36 winter) with verified source origins and independent static shadows. Shift+F12 toggles a presentation-only preview using the 3460 ms sum of XML durations, six physical rows and a provisional padded ping-pong order; the conflicting 6200 ms declaration remains unresolved. Atlas loads on first activation (16 MiB spring/autumn, 4 MiB winter), then retains it until match disposal; old packs use static art. Remembered and reduced-motion objects use row zero, unexplored objects are not submitted. Shift+F12 also enables the source Watersteps clip (4x8, 800 ms) at visible shallow-water cells within 250 mm of observed moving land units; 400 ms staggered probe interval, fixed 512-event capacity, no navigation changes. Shift+F11 toggles conservative fog edge shading: manual bilinear alpha never below the authoritative point sample, neighbor chunk coverage and no change to simulation visibility. Existing F11/F12 and Ctrl+F12 behavior retained. 258 vegetation crops and 32 Watersteps frames checked against source evidence; all 30 earlier atlas and descriptor files byte-identical. No building layer changes, native water wave algorithm, new ship reflections, or exact CK fog blend claimed. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked. 319/319 Python tests passed in 37 suites; 15 additional NUnit test cases authored, not executed. Source verification: 258/258 seasonal vegetation crops (including 43 row-zero/static matches), 32/32 Watersteps crops, and 30/30 previous atlas/descriptor files identical to a clean 0.6.7.16.22 export. Unity/.NET/shader compilation and live captures unavailable.

- Status: 0/36 runtime acceptance; 29 partial, 1 complete offline (runtime open), 4 verification advanced, 2 other open (A06 deferred; V05 open). No acceptance gate closed.
- Next: core visual feedback, architecture/unit layering, remaining HUD interaction and paired runtime acceptance; avoid further scenario expansion as a core Classic prerequisite. Adventure deferred; HD blocked.
- Evidence: `docs/ck/CK-0.6.7.16.23_NATIVE_WORLD_GRAPHICS_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.23_NATIVE_WORLD_GRAPHICS_EVIDENCE.json`.


## Previous continuation — 0.6.7.16.24

Core Classic priority: A04/A05, U05/U06, E05, H02/H05/H06 advance. Export independent central-building body/floor layers for the Gallic and Roman town halls and outposts: 11 layers per AS/W season, 22/22 decoded crops, origins and source sort metadata independently checked against the original. Six previous architecture PNG/JSON/provenance files are byte-identical. Ctrl+F9 loads the optional schema-15 atlas (16 MiB for either season) on demand, retaining old composite art, original union shadows, founding style, fog memory and default off. Draw the source z=500 floor before shadows and z=1000 body layers at their separate sort origins; depth/queue policy is experimental, not a decoded native compositor. Batch limits now cover shadow-only submissions and no longer truncate the main settlement pass. Ship reflections use source alpha and no second shadow; explicit alpha materials keep faint pixels while opaque cutouts retain their threshold. Source Feedback has seven 100 ms frames, a 700 ms one-shot, no remapping, and z=1000. Use the existing clip as a non-depth-writing overlay; accepted movement, tactical attack and approach get local feedback, with HUD fallback for rejected, hidden, strategic or unavailable art. Owned holder cards now release a single stable unit ID, preserve the existing release-all operation, show health and paginate overflow (left/right on page card), using current ownership/visibility and deterministic placement preflight. Page navigation and release gestures are project adaptations; original UIHolder geometry is verified, engine dispatch is not. F8 records center layer mode, sprites and memory. 320/320 Python tests passed in 37 suites; 10 new NUnit cases authored, not executed. Unity/.NET/shader compilation, paired runtime comparison and 20k benchmark remain unavailable. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked. No acceptance gate closed.

- Status: 0/36 runtime acceptance; 29 partial, 1 complete offline (runtime open), 4 verification advanced, 2 other open (A06 deferred; V05 open).
- Next: consolidate core visual comparison and prioritize remaining runtime acceptance, graphical regression and interface controls. Scenario expansion remains secondary. Adventure deferred; HD blocked.
- Evidence: `docs/ck/CK-0.6.7.16.24_NATIVE_ARCHITECTURE_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.24_NATIVE_ARCHITECTURE_EVIDENCE.json`.

## Historical continuation — 0.6.7.16.25

Core Classic consolidation: H02/H05/H06, U05, T01–T04, E03/E05 and V02 preparation advance. Generated Classic matches use the 12 exact VXCONST.INI default RGB player colors in declared order; authored slot colors, custom RGB555 records, neutral and non-Classic fallbacks are retained. Mesh, sprite, settlement, strategic and territory/minimap paths share the match-aware palette. Audit all 30 concrete managed unit classes against inherited source selection_radius; on authored maps, project those values into screen pixels for single click, contextual unit orders and teacher targeting, retaining visibility, nearest-hit and hero tie behavior. Clamp to 6/10–96px as a project usability proxy, not a decoded original picker. Read every paid service recruitment job in FIFO order through an owner-validated allocation-free accessor. Original-skin service and village cards paginate the actual queue, distinguish active head from waiting positions and consume pointer presses without issuing cancellation or world orders. Persist a default-off Experimental CK world graphics option per local profile for the next authored match; initialize candidate lighting, shore, terrain seams, conservative fog edges, central building layers and (unless reduced effects) combat/vegetation/watersteps previews. Individual debug toggles and unmodified benchmark defaults remain available; raw light-map diagnostics are not enabled. Source audit: 162 building entity definitions, one declared timeline (single-frame village well), 14 multirow entity definitions, both six-role cursor XML files, 13 source palette records (12 player slots implemented), and 30 selection radius records. Multirow variations and IDC resource bindings do not prove native animation or cursor dispatch. No additional art or animation invented; no pack regeneration required. 326/326 Python tests in 38 suites; 26 additional NUnit cases authored, not executed. Unity/.NET/shader compilation, paired runtime comparison and 20k benchmark remain unavailable. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked. No acceptance gate closed.

- Status: 0/36 runtime acceptance; 29 partial, 1 complete offline (runtime open), 4 verification advanced, 2 other open (A06 deferred; V05 open).
- Next: run a consolidated Classic acceptance pass; prioritize concrete visual/mechanics defects, retain original map colors and core gameplay, and do not expand scenario admission as a core prerequisite. Adventure deferred; HD blocked.
- Evidence: `docs/ck/CK-0.6.7.16.25_CORE_CONSOLIDATION_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.25_CORE_CONSOLIDATION_EVIDENCE.json`.


## Historical continuation — 0.6.7.16.26

Classic final audit and first native audio integration: re-run the pinned 150-command ledger against original CK (146 partial core commands, two missing core rituals, two deferred Adventure commands). Export 211 exact PCM16 sample payloads, 44 weighted groups and 67 inherited class bindings for command, die and attack roles, with six unresolved source references (one incorrect XML path and five empty Larax paths). The optional managed audio pack has a strict independent verifier; all 211 decoded source payloads, sample geometries and hashes match. A match-owned audio consumer lazily loads content-addressed samples, validates SHA-256, bounds the cache to 64 clips/32 MiB of sample data and uses one voice and one effect source. Accepted local movement/attack/approach orders receive a single acknowledgement; committed unit attacks, building attack actions, catapult launches and observed unit deaths produce tactical viewport sounds. Attack events are optional and bounded to 512, drained once, never change the authoritative state, and are omitted for hidden actors; audio skips stress/benchmark/batch sessions. Missing/corrupt audio remains silent; existing master volume and mute apply. Ambient/music, selection/UI sounds, neutral combat, full native mixing/dispatch and actual audio playback are open. Starvation and Teuton Uprising remain disabled: the wait script uses 2000 ms starvation pulses and VXCONST duration 300 s, while the manual describes 5 s/120 s; the decrement is not disclosed. TeutonDisasterCount=20 is explicit, but native ownership, spawn locations and targeting remain unresolved. 333/333 Python tests in 39 suites; seven additional NUnit cases authored, not executed. Unity/.NET/shader compilation, playback, paired visual/gameplay acceptance and 20k benchmark remain unavailable. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked; no acceptance gate closed.

- Status: 0/36 runtime acceptance; 29 partial, 1 complete offline (runtime open), 4 verification advanced, 2 other open (A06 deferred; V05 open). The optional audio pack is outside the historical 25-pack visual C03 audit and was verified separately.
- Next: use current-version runtime results to close combat, HUD and world fidelity regressions, complete source-backed audio routing and remaining gameplay behaviors; do not broaden scenario admission into a prerequisite. Adventure deferred; HD blocked.
- Evidence: `docs/ck/CK-0.6.7.16.26_FINAL_AUDIT_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.26_FINAL_AUDIT_EVIDENCE.json`.

## Historical continuation — 0.6.7.16.27

Starvation is now an executable, explicitly provisional Stonehenge ritual: three mages, source-script two-second pulses and 300-second deadline, with a provisional flat 20-food drain from all settlement stocks and living mule cargo (not personal food, gold or ship cargo). The native decrement is not disclosed; the manual instead gives five-second pulses over 120 seconds. The 150-command ledger now has 147 partial core commands, one missing core command (Teuton Uprising), and two deferred Adventure commands. The audio pack adds 30 decoded samples (241 total, 63 groups, 67 inherited class bindings), including the exact PCM WAV ambience and source Microsoft ADPCM click decoded against FFmpeg, and ten byte-identical Ogg Vorbis music tracks. All 211 prior PCM payloads are unchanged. Playback candidates include seasonal land/sea ambience, bounded UI feedback, committed gate/item/catapult-rotation sounds and one locally verified streamed music track at a time; forest/plain primary WAV lists are identical, and source ambient weights sum to 70/80 so unassigned probability is treated as silence. Camera-center water classification, retry cadence, mixing and music order are implementation choices, not decoded native dispatch. The optional pack retains six unresolved source references, exports Fire for future use, and does not include absent secondary ambient Ogg files. No original media is redistributed. 336/336 Python tests in 39 suites; nine additional NUnit cases authored, not executed (one obsolete missing-ritual test case removed). Unity/.NET/shader compilation, playback, paired runtime acceptance and 20k benchmark remain unavailable. Map admission unchanged; Adventure deferred, HD blocked; no acceptance gate closed.

- Core: 147 partial, one missing, two Adventure deferred. Visual acceptance: 0/36 runtime gates closed; 29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open. Audio remains outside the historical 25-pack visual audit.
- Next: complete Teuton Uprising with evidence, verify and tune Starvation, compare actual audio/gameplay/visual runtime and address concrete differences. Do not start Adventure or HD.
- Evidence: `docs/ck/CK-0.6.7.16.27_MISSING_MECHANICS_AUDIO_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.27_MISSING_MECHANICS_AUDIO_EVIDENCE.json`.

## Previous continuation — 0.6.7.16.28

Teuton Uprising is an executable, explicitly provisional Stonehenge ritual. Original source confirms ten mages, 300 seconds, a no-tents prerequisite, cancellation when all contributors are gone, and a single native TeutonDisaster call at the deadline before the surviving mages are sacrificed. The manual describes a horde from every tent; the source constant TeutonDisasterCount=20 does not reveal its scope. This candidate creates up to 20 living independent neutral raiders per tent (including captured tents), tops up rather than stacks repeated waves, and preserves normal patrol capacity and player population. Raids choose the nearest statically reachable player-owned settlement, use bounded navigation and free camp exits without changing collision bits, fight nearby defenders, weaken outposts and reduce uncontested settlement loyalty to neutral ownership. Sites with a simultaneous player capture or player field presence cannot be seized by raiders. Exact ownership, count distribution, combat, dynamic routing, targeting and native takeover semantics remain unverified. HUD and existing Teuton sprites use shared admission and neutral tint; no art regeneration required. The pinned 150-command ledger now records 148 partial core commands, zero missing and two deferred Adventure commands. 336/336 Python tests across 39 suites passed; six NUnit cases authored (one old missing-ritual case removed), not executed. Unity/.NET, paired runtime acceptance, audio playback and 20k benchmark remain unavailable; Starvation remains provisional, map admission unchanged, Adventure deferred and HD blocked. No acceptance gate closed.

- Core: 148 partial, zero missing, two Adventure deferred; 0/148 paired command observations accepted.
- Visual: 0/36 runtime gates closed; 29 partial, C03 complete offline, V01–V04 verification advanced, A06 deferred, V05 open. Map admission: 8 strict, 6 experimental, 8 blocked.
- Next: 0.6.7.16.29 — consolidate current-version runtime results, compare native Uprising and Starvation, fix confirmed neutral combat/visual/audio regressions; continue V01–V05 evidence. Do not start Adventure or HD.
- Evidence: `docs/ck/CK-0.6.7.16.28_TEUTON_UPRISING_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.28_TEUTON_UPRISING_EVIDENCE.json`.

## Previous continuation — 0.6.7.16.29

Ordinary Teuton patrols share the existing free-exit and bounded navigation logic with disaster troops, departing and returning through a walkable point without clearing source collision bits. Sheltered troops return to the same roster. Independent attacks and player retaliation respect current land collision; stationary authored guards select a directly reachable target, and raiders prefer a directly reachable in-range enemy. Neutral projectiles are emitted only when both shooter and target are visible to the local observer. The existing bounded audio queue carries attack/death roles for Teuton patrols and raiders, authored guards (exact source class), and hunting wolves; player retaliation also records its committed attack. Optional local bindings, fog, viewport and existing playback limits remain in force. The acceptance reviewer rejects incomplete/inconsistent NUnit totals, failed cases and suite failures, and shares the runner's minimum counts. 337/337 Python tests across 39 suites passed in-process; four NUnit cases authored, not executed. Unity/.NET compilation, actual movement/combat/audio, paired runtime evidence and 20k full-render benchmarks remain unavailable. The collision/line-of-fire rule is a conservative candidate, not decoded native ranged behavior. Starvation and Teuton Uprising constants/semantics remain provisional; 148 partial core commands, zero missing, two Adventure deferred. No art pack changes, map admission unchanged, no acceptance gate closed; Adventure deferred and HD blocked.

- Core: 148 partial, zero missing, two Adventure deferred; 0/148 paired command observations accepted.
- Visual: 0/36 runtime gates closed; 29 partial, C03 complete offline, V01–V04 verification advanced, A06 deferred, V05 open. Map admission: 8 strict, 6 experimental, 8 blocked.
- Next: 0.6.7.16.30 — current-version runtime results, paired Uprising/Starvation and neutral combat checks, visual acceptance and V04 lifecycle regressions; no HD or Adventure.
- Evidence: `docs/ck/CK-0.6.7.16.29_RUNTIME_CONSOLIDATION_CHECKPOINT.md`.


## Previous continuation — 0.6.7.16.30

V04 lifecycle source corrections: standalone restarts stop old audio, retire the old simulation, preserve fog-edge and world-effect previews, rebuild the match-bound renderers and minimap, restore the original initial camera focus and suppress the initiating pointer frame. A failed rebuild disables the prototype with a diagnostic instead of continuing on a disposed match. Disabling the view stops audio/music, clears transient pointer and camera input and resets the tick accumulator; Update rechecks readiness and pause after input dispatch. The audio pack owns only a listener it creates, detaches completed PCM references before LRU admission, and supports idempotent disposal and an isolated loader root. Mist presentation now requires at least one living field contributor at its center; no authoritative ritual cost, timing, damage, or native semantics changed. 337/337 Python tests passed across 39 suites; three NUnit cases authored (one EditMode, two PlayMode), not executed. Unity/.NET compilation, actual audio/graphics, frontend scene unload/reload and paired original runtime comparison remain unverified. No changes to original art, native map admission or gameplay constants. 148 partial core commands, zero missing, two Adventure deferred; no acceptance gate closed. Adventure deferred; Remastered HD blocked.

- Core: 148 partial, zero missing, two Adventure deferred; 0/148 paired command observations accepted.
- Visual: 0/36 runtime gates closed; 29 partial, C03 complete offline, V01–V04 verification advanced, A06 deferred, V05 open. Map admission: 8 strict, 6 experimental, 8 blocked.
- Next: 0.6.7.16.31 — address V04 startup/scene lifetime and concrete runtime defects; validate V01 with owner results; record native paired ritual, neutral combat, visual and audio observations for V02, and collect 5k/10k/20k renderer reports for V03. No HD or Adventure.
- Evidence: `docs/ck/CK-0.6.7.16.30_GAMEPLAY_VISUAL_LIFECYCLE_CHECKPOINT.md`.


## Previous continuation — 0.6.7.16.31

V04 lifecycle source corrections: full prototype startup and standalone restart now share terminal cleanup on failure. Generated presentation objects live under an owned root, allowing component-only removal without touching unrelated children; terminal cleanup detaches each disposable before release and continues after subsystem disposal exceptions. Generated terrain meshes are tracked independently of GameObject destruction order, including failed builds and cache eviction; borrowed meshes are not destroyed. HUD and fog constructors release their allocated resources on initialization failure. The frontend rejects missing, duplicate or inactive prototypes, captures configuration/activation errors, disables invalid candidates and unloads the failed owned scene while retaining diagnostics. 337/337 Python tests passed across 39 suites; one new PlayMode test and one expanded frontend PlayMode test authored, not executed. No Unity/.NET compilation, actual scene lifecycle, shader or paired runtime acceptance and 20k benchmark available. No original media, gameplay constants or map admission changes; 148 partial core commands, zero missing, two Adventure deferred. No acceptance gate closed; Adventure deferred and Remastered HD blocked.

- Core: 148 partial, zero missing, two Adventure deferred; 0/148 paired command observations accepted.
- Visual: 0/36 runtime gates closed; 29 partial, C03 complete offline, V01–V04 verification advanced, A06 deferred, V05 open. Map admission: 8 strict, 6 experimental, 8 blocked.
- Next: 0.6.7.16.32 — prioritize verified owner runtime results, V01–V05 evidence and concrete Classic fidelity defects; avoid speculative native mechanics, do not start Adventure or HD.
- Evidence: `docs/ck/CK-0.6.7.16.31_LIFECYCLE_RUNTIME_CHECKPOINT.md`.


## Previous continuation — 0.6.7.16.32

V01–V04 source/evidence hardening: the runner and final reviewer now cross-check individual NUnit case identities and result totals rather than trusting aggregate counts alone. Visual review rejects byte-identical copied screenshot or motion pairs; independent capture is still a manual responsibility. The full-render reviewer flags missing CPU/GPU timing samples, missing local sprite submissions in sampled frames, and impossible local/total sprite counts; these are conservative evidence-quality checks, not native performance thresholds. ClassicSpriteArmyRenderer, ChunkVegetationRenderer and StrategicArmyRenderer clean up acquired resources after constructor failure and guard repeated disposal; sprite cleanup uses finally to release remaining resources if a cache throws. One PlayMode regression for strategic renderer ownership/repeated disposal authored, not run. 340/340 offline Python tests across 39 suites passed. No Unity/.NET compilation, actual renderer failure injection, current paired runtime evidence or 20k full-render benchmark available. No authoritative gameplay, original art, map admission or gameplay constants changed. 148 partial core commands, zero missing, two Adventure deferred; no gate closed, HD blocked.

- Core: 148 partial, zero missing, two Adventure deferred; 0/148 paired command observations accepted.
- Visual: 0/36 runtime gates closed; 29 partial, C03 complete offline, V01–V04 verification advanced, A06 deferred, V05 open. Map admission: 8 strict, 6 experimental, 8 blocked.
- Next: collect current-version V01 results, V02 independent paired observations, V03 renderer reports, V04 repeated scene/memory results, then resolve demonstrated defects and decide V05; do not claim readiness for 0.6.8 from offline tests alone. No HD or Adventure.
- Evidence: `docs/ck/CK-0.6.7.16.32_ACCEPTANCE_CLOSEOUT_CHECKPOINT.md`.


## Historical continuation — 0.6.7.16.33

Owner-reported Windows baseline 0.6.7.16.32.3: tests-only run 20261214-211655-094259600 passed managed, player launcher, EditMode 1291 passed / 0 failed / 2 expected skips, and PlayMode 36 passed / 0 failed; owner subsequently confirmed the full --final run passed. Full raw logs and benchmark timings were not supplied. V01 is passed for that baseline; rerun required for this new candidate. U03/E06/V03: a field-death event already visible at retirement could be lost if sight expired before the renderer copied it, because the old current-visibility filter discarded the event while the renderer advanced its tick cursor. The renderer now consumes a separate observed-only history and retains obscured observations without loading art until sight returns. Never-observed deaths and concealed enemy deaths are still excluded; the current-sight query and render-time fog checks remain unchanged. Expired loaded clips are rejected before corpse admission; bounded renderer admission losses and independent Teuton history overflow are now counted. F8 combines simulation history, neutral history and renderer admission loss counters; the schema-2 rendering benchmark records corpse sprites and dropped casualty events per frame. The reviewer requires the new counters and reports nonzero loss; older schema-1 benchmark reports cannot certify this candidate. Direct prototype setup and checked-in PlayerSettings now use the canonical repository version for benchmark provenance. 346/346 Python tests across 39 suites passed; two new NUnit regression cases authored but not executed here. No C# compiler or Unity available in delivery environment. No original media, gameplay damage, native mechanics, source passability or map admission changes. V02, V03 full-render, V04 complete lifecycle/memory and V05 remain open; 148 partial core command implementations, zero missing, two Adventure deferred. No HD work.

- Core: 148 partial, zero missing, two Adventure deferred; paired command observations remain open.
- Visual: 0/36 formal gates certified for the new candidate; V01 passed on the preceding owner baseline. U03/E06/V03 improved. Map admission unchanged (8 strict, 6 experimental, 8 blocked).
- Next: rerun V01; use paired motion/screenshot evidence for U03/E06/V02, schema-2 5k/10k/20k renderer reports for V03, and real scene/memory observations for V04. Do not start Adventure or Remastered HD.
- Evidence: `docs/ck/CK-0.6.7.16.33_CASUALTY_PRESENTATION_CHECKPOINT.md`.

## Historical continuation — 0.6.7.16.34

U01/U02/U04/U06/E03/E04: non-legacy unit attack playback now derives phase from the authoritative windup/recovery countdown rather than the first rendered frame; structure attacks retain their explicit start and legacy units their existing observation policy. Runtime and comparison gallery share the repeat policy for active heal/teach, ritual and taunt clips; unsupported transitions and one-shot effects are not looped. When a requested native movement/attack clip is unavailable, the renderer attempts the same identity's idle (and a base-hero idle if necessary) with a stable idle phase before generic fallback. Secondary reflection timelines must also share source pixel scale; matched frames still use the same body/shadow index. Visible mage actions pre-request their effect atlas and built visible catapults pre-request stone, shadow and explosion atlases, within existing budgets; this is best-effort streaming, not a guarantee of first-frame availability. Construction frame selection uses bounded long arithmetic and handles invalid maximum health. No simulation timing, damage, pathfinding, media or map admission changes. 346/346 Python tests across 39 suites passed; 32 new parameterized NUnit cases plus an extended reflection compatibility assertion authored, not executed. Unity/.NET unavailable. V01 was passed on owner-reported 0.6.7.16.32.3; neither 0.6.7.16.33 nor this candidate has a new owner test report. All 36 formal current-candidate gates remain open; C03 complete offline, A06 deferred, 148 partial core command implementations, 0 missing and 2 Adventure deferred. Native flight/launch, missing shadows, bird transitions, reflection occlusion, ambient triggers and exact blend remain unresolved; HD remains blocked.

- U01: native idle fallback advanced; no additional class mapping claimed.
- U02: attack phase and repeat policy advanced; five source timeline discrepancies and bird transitions still require original playback.
- U04/U06: earlier siege shadow preparation and scale compatibility advanced; missing shadow resources, depth ties and water occlusion remain open.
- E03/E04: best-effort prefetch advanced; effect blends, exact action attachment and source duration discrepancies remain open.
- E01/E02/E05: no native projectile model or ambient emission rule changes without source evidence.
- Next: refresh V01 for this candidate; prioritize H01–H06 contextual HUD/input and T01–T04 visible terrain/environment gaps, paired motion capture and schema-2 full-render benchmarks. Do not start Adventure or Remastered HD.
- Evidence: `docs/ck/CK-0.6.7.16.34_UNITS_EFFECTS_CHECKPOINT.md`.

## Current continuation — 0.6.7.16.35

H01/H02/H05/H06: focus loss and regain cancel world/minimap gestures, armed commands and stale tooltips; short selections ending over opaque HUD or outside the viewport no longer pick through it, and deliberate clamped marquee selection retains the existing eight-pixel threshold. H03: read food and real class capacities from the owned commander and currently controllable attached roster, not the current selection; no supply rules changed. H04: add fog-filtered visible living deployed Teuton troop markers (neutral tint for uprising troops) independently of camp visibility; settlement markers take precedence over moving troops at the same pixel. T02: scale the bounded presentation clock before wrapping water animation frames, preserving provisional 5 FPS; independent float32 check of 72,000 simulation samples found 7,195 delayed boundaries in the old formula and zero mismatches in the new one. T04/V04: defer ambient setting capture until the match scene is active, avoid changing the active menu during additive setup, refresh ambient light on activation and make precipitation resource disposal idempotent and constructor-failure-safe. No source media, LocalClassicArt, map admission, damage, pathfinding or simulation cadence changes. 346/346 Python tests across 39 suites passed; 23 additional EditMode cases (including one managed-compatible roster case) and one PlayMode test authored, not run; Unity/.NET unavailable. V01 remains passed only on owner-reported 0.6.7.16.32.3; no new candidate logs supplied. All 36 formal current-candidate gates remain open; 29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open. 148 partially implemented core commands, zero missing, two Adventure deferred. Exact native minimap troop marker behavior, hero-food averaging semantics, water cadence, terrain transitions, vegetation timing and weather/lighting behavior remain unverified. HD remains blocked.

- H01/H02/H05/H06: focus, pointer and selection-release fixes advanced; full native layout/input verification remains open.
- H03: live roster food/capacity advanced; exact original averaging and remaining HUD icon states open.
- H04: Teuton troop visibility and marker ordering advanced; native projection/palette and marker semantics open.
- T02: numerical cadence fixed; native 5 FPS assumption and shore behavior remain open.
- T04/V04: ambient scene ownership and precipitation lifecycle advanced; native fog/light/weather and runtime profiling open.
- T01/T03: no speculative blend, cadence or vegetation placement changes without source evidence.
- Next: refresh V01 and prioritize A01–A05 map/architecture and paired H/T fidelity observations, schema-2 V03 benchmark and V04 lifecycle/memory evidence. Adventure and HD remain deferred.
- Evidence: `docs/ck/CK-0.6.7.16.35_HUD_ENVIRONMENT_CHECKPOINT.md`.
