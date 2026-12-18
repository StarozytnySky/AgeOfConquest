# Age of Conquest — 0.6.7.16.61.28 (roadless skirmish correction)

Apply over .61.27. Planned skirmishes no longer generate or paint inter-settlement roads. Port approaches remain reachable without road construction; irregular woodland replaces the regular blocker lattice. Native/authored maps and legacy prototype fixtures retain their own paths. Retain your local art installation. Managed/Unity and visual acceptance remain open.

# Age of Conquest — 0.6.7.16.61.27 (CFR-A independent generator rework candidate)

Apply over .61.26. Generated skirmish terrain, hydrology, site allocation, civic layouts, regional road selection and vegetation now use independent planning layers. Existing native/authored maps and legacy prototype fixtures retain their compatibility paths. Retain your local art installation. See [CFR-A rework](docs/CFR-A-REWORK.md). Managed and Unity acceptance are open.

# Age of Conquest — 0.6.7.16.61.26 (Unity 6000.7 compatibility hotfix)

Apply over .61.25. Audio listener discovery and the numeric footprint assertion are fixed. Generated settlement bodies are separate from walkable main entrances; center, village wings and differentiated service envelopes now share geometry with road reservations, runtime collision and fallback picking. See [CFR-03 closure report](docs/CFR-03-CLOSURE.md). Managed and Unity acceptance remain open. Preserve your existing LocalClassicArt and regenerate Unity caches.

# Age of Conquest — 0.6.7.16.61.20 (modular random skirmish and extended roster candidate)

Apply over .61.19. Procedural skirmishes reserve complete civic pads, build four-gate modular fortifications, place independent economic and landmark sites, and route roads through gate openings. Small random worlds are enlarged from 96 × 64 to 144 × 96 simulation meters; legacy, authored and benchmark dimensions are unchanged. The Classic frontend still allows 2–8 participants; an explicit engine-only experimental option admits up to 32 on suitably sized planned worlds. Preserve existing LocalClassicArt; no source maps or assets are included. See [checkpoint](docs/ck/CK-0.6.7.16.61.20_RANDOM_MAP_OVERHAUL_CHECKPOINT.md).

# Age of Conquest — 0.6.7.16.61.19 (random skirmish map generation candidate)

Apply over .61.18. Random skirmish now uses roster-aware planned starts, guarded neutral quotas, seed-dependent terrain and home layouts, bounded road alternatives, and whole-roster balance validation. Native Scenario/Custom Maps keeps the .61.18 source-driven pipeline; the procedural compatibility path remains for legacy fixtures and benchmarks. See [checkpoint](docs/ck/CK-0.6.7.16.61.19_RANDOM_MAP_GENERATION_CHECKPOINT.md).

# Age of Conquest — 0.6.7.16.61.18 (local Scenario compatibility candidate)

Apply the matching patch over .61.17 (reverts the unwanted recipe maps) or directly over .61.16. Preserve the existing `LocalClassicArt` folder. Choose **Single player / Skirmish / Custom maps**, then an installed scenario and local slot. The default compatibility fallback is available under Advanced scenario policies; details are under Developer diagnostics. No new maps are provided. Source integrity checks remain active; native script parity and the all-map runtime gate remain open.

See [checkpoint](docs/ck/CK-0.6.7.16.61.18_LOCAL_SCENARIO_COMPATIBILITY_CHECKPOINT.md).

# Age of Conquest — 0.6.7.16.61.16 (Classic gameplay repair candidate)

Apply over 0.6.7.16.61.15; preserve `LocalClassicArt`. Addresses the 17 reported gameplay/interaction defects in the existing Classic scope. See [checkpoint](docs/ck/CK-0.6.7.16.61.16_GAMEPLAY_REPAIRS_CHECKPOINT.md) for candidate rules, validation and playtest criteria. Runtime acceptance remains open.

## Previous candidate — 0.6.7.16.61.14

# Age of Conquest — 0.6.7.16.61.14 (Classic audit combat, Outpost and Teuton camps candidate)

Apply over 0.6.7.16.61.13; preserve `LocalClassicArt`. Adds implicit armed-target hero defense, physical melee checks, candidate WatchEye sight, safer captured outpost occupant handling, and player-commanded sheltered Teuton release. No new art export required. See [checkpoint](docs/ck/CK-0.6.7.16.61.14_AUDIT_COMBAT_OUTPOST_TEUTONS_CHECKPOINT.md). Runtime acceptance remains open.

## Previous candidate — 0.6.7.16.61.13

# Age of Conquest — 0.6.7.16.61.13 (Classic audit combat, formations and caves candidate)

Apply over 0.6.7.16.61.12; preserve `LocalClassicArt`. Adds conservative standing formation damage bonuses, candidate nation-specific borrowed XP, local forward-overshoot handling, and independent/army cave travel. No new art export required. See [checkpoint](docs/ck/CK-0.6.7.16.61.13_AUDIT_COMBAT_FORMATIONS_CAVES_CHECKPOINT.md). Runtime acceptance remains open.

## Previous candidate — 0.6.7.16.61.12

# Age of Conquest — 0.6.7.16.61.12 (Classic audit remediation candidate)

Apply over 0.6.7.16.61.11; preserve `LocalClassicArt`. Fixes ruin picking and army preservation, neutral HUD diagnostic labels, ranged-wings command access and automatic outpost dispatch. Refresh `hud` with the local art manager for the new ruin portrait. See [checkpoint](docs/ck/CK-0.6.7.16.61.12_AUDIT_HUD_RUINS_TRIBUTE_CHECKPOINT.md). Unity/.NET and final acceptance remain open.

## Previous candidate — 0.6.7.16.61.11

# Age of Conquest — 0.6.7.16.61.11 (Gallic recruitment exits, HUD and gate candidate)

Apply over 0.6.7.16.61.10; preserve `LocalClassicArt`. Corrects the authored Gallic producer doorway projection, handles duplicate optional HUD entries without replacing the base, and lifts Gallic gate panels without hiding them. Refresh `hud`, `fidelity`, and `native-access-candidates.json` with the local art manager. See [checkpoint](docs/ck/CK-0.6.7.16.61.11_GALLIC_EXITS_HUD_GATE_CHECKPOINT.md). Unity/.NET and final acceptance remain open.

## Previous candidate — 0.6.7.16.61.10

# Age of Conquest — 0.6.7.16.61.10 (Classic strategic map, capture and formation candidate)

Apply over 0.6.7.16.61.9; preserve `LocalClassicArt`. Strategic short-click navigation preserves unit selection and immediately returns to the tactical view, cave connections and hunger indicators are shown on the overview, and native settlement art is rendered there. Neutral economic sites have an expanded authored proximity capture check, hostile capture has accepted-order feedback, and idle heroes and AI have revised threat response and formation pacing. No new art export is required if the preceding fidelity pack is current. LocalArtFix remains integrated. With Unity closed rerun `py -3 tools/run-classic-acceptance.py --tests-only` and then `--final`. See [checkpoint](docs/ck/CK-0.6.7.16.61.10_STRATEGIC_CAPTURE_FORMATION_CHECKPOINT.md). Runtime, native visual parity and benchmark acceptance remain open.

## Previous candidate — 0.6.7.16.61.9

# Age of Conquest — 0.6.7.16.61.9 (Classic capture, selection and hero HUD candidate)

Apply over 0.6.7.16.61.8 with LocalArtFix; preserve `LocalClassicArt`. Unclaimed village/outpost capture, live drag selection and grouped hero HUD, sprite-card picking, target feedback, direct hero commands, wheel hero cycling / Shift+wheel zoom and 0.5x–10x playback. Refresh the integrated `fidelity` pack for the two new native button roles: `py -3 tools/manage-ck-local-art.py update --source "$ck" --pack fidelity --force`. The earlier LocalArtFix is retained. With Unity closed rerun `py -3 tools/run-classic-acceptance.py --tests-only` and then `--final`. See [checkpoint](docs/ck/CK-0.6.7.16.61.9_CAPTURE_SELECTION_HERO_HUD_CHECKPOINT.md). Native runtime and visual parity remain open.

## Previous candidate — 0.6.7.16.61.8

# Age of Conquest — 0.6.7.16.61.8 (Classic combat, capture, gates and garrison hotfix)

Committed strike reach, explicit artillery targeting including construction, outpost capture perimeter, friendly automatic cargo gates and recurring supply threshold, layered gate motion, playback speed, arena exit fallback and garrison selection/exit. Apply over 0.6.7.16.61.7; preserve LocalClassicArt. See [checkpoint](docs/ck/CK-0.6.7.16.61.8_COMBAT_CAPTURE_GATE_GARRISON_CHECKPOINT.md). With Unity closed rerun `py -3 tools/run-classic-acceptance.py --tests-only` and then `--final`. Native parity and runtime acceptance remain open.

## Previous candidate — 0.6.7.16.61.7

# Age of Conquest — 0.6.7.16.61.7 (Classic strategic HUD, supply and recruitment hotfix)

Backquote health bars, compressed recruitment queue, provisional physical barracks exits, Classic flat strategic overview with Space/LMB navigation and supply arrows, village/outpost/camp panels. Apply over 0.6.7.16.61.6; preserve LocalClassicArt. Optionally refresh the local HUD export for new source portraits and Stop Tribute artwork. With Unity closed rerun `py -3 tools/run-classic-acceptance.py --tests-only`, then verify the [checkpoint](docs/ck/CK-0.6.7.16.61.7_STRATEGIC_HUD_SUPPLY_HOTFIX.md) in-game. 356/356 Python tooling tests passed; six NUnit cases authored, not executed. Final acceptance remains open.

## Previous candidate — 0.6.7.16.61.6

Alpha-aware building selection, separate recruitment and queue-card cancellation, and same-holder hero assignment. Apply over 0.6.7.16.61.5; preserve `LocalClassicArt`. With Unity closed rerun `py -3 tools/run-classic-acceptance.py --tests-only`, then verify the [Townhall checkpoint](docs/ck/CK-0.6.7.16.61.6_TOWNHALL_RECRUITMENT_HOTFIX.md) in-game. 356/356 Python tooling tests passed; four NUnit cases authored, not executed. Final acceptance and benchmark rerun remain open.

## Previous candidate — 0.6.7.16.61.5

Same-class garrison stacks, separate hero cards with member counts, expanded hero roster, select then RMB-to-exit, and accepted Townhall entry feedback. Preserve original media and `LocalClassicArt`. Apply over 0.6.7.16.61.4. With Unity closed rerun `py -3 tools/run-classic-acceptance.py --tests-only`, then `--final`; verify the [Townhall checkpoint](docs/ck/CK-0.6.7.16.61.5_TOWNHALL_HOLDER_HOTFIX.md). 356/356 Python tooling tests passed; no new C#/Unity execution. Final acceptance remains open.

## Previous candidate — 0.6.7.16.61.4

Use the same precise allocation counter at baseline, intermediate samples and final total. Clarify fixed versus observed population without changing requirements. Owner 0.6.7.16.61.3 tests and Windows build passed; all 13 workloads reported P99 within 50 ms, but benchmark evidence was rejected. 356/356 Python tooling tests passed. Apply over 0.6.7.16.61.3; preserve `LocalClassicArt`. With Unity closed rerun `py -3 tools/run-classic-acceptance.py --final` (optional `--quick` first). See the [checkpoint](docs/ck/CK-0.6.7.16.61.4_ACCEPTANCE_ALLOCATION_HOTFIX.md). No final acceptance or 0.7.0 release yet.

## Previous candidate — 0.6.7.16.61.3

# Age of Conquest — 0.6.7.16.61.3 (acceptance smoke test restoration)

Restore the complete PlayMode smoke suite while keeping the additive-scene lighting correction. Apply over 0.6.7.16.61.2; preserve `LocalClassicArt`. With Unity closed run `py -3 tools/run-classic-acceptance.py --tests-only`. See the [checkpoint](docs/ck/CK-0.6.7.16.61.3_ACCEPTANCE_SMOKE_RESTORE.md). Unity rerun required.

## Previous candidate — 0.6.7.16.61.2

# Age of Conquest — 0.6.7.16.61.2 (acceptance runtime regression hotfix)

Corrects the nine reported Unity test failures at source/fixture level, without weakening acceptance criteria. Half-open HUD command bounds are the only production behavior change. Apply over 0.6.7.16.61.1, preserve `LocalClassicArt`, close Unity, then run `py -3 tools/run-classic-acceptance.py --tests-only`. See the [checkpoint](docs/ck/CK-0.6.7.16.61.2_ACCEPTANCE_RUNTIME_HOTFIX.md). Actual managed/Unity rerun required; no final acceptance claimed.

## Previous candidate — 0.6.7.16.61.1

# Age of Conquest — 0.6.7.16.61.1 (acceptance compile hotfix)

Corrects the reported test compilation errors in shared Unity/.NET tests without changing production gameplay or relaxing assertions. Apply over 0.6.7.16.61, preserve `LocalClassicArt`, close Unity, then run `py -3 tools/run-classic-acceptance.py --tests-only`. Run `--final` only after all required tests pass. See the [checkpoint](docs/ck/CK-0.6.7.16.61.1_ACCEPTANCE_COMPILE_HOTFIX.md). No runtime acceptance is claimed.

## Previous candidate — 0.6.7.16.61

# Age of Conquest — 0.6.7.16.61 (final performance and stability candidate)

Owner-only fog optimization, merged benchmark population scans and strict versioned acceptance evidence. 354 tooling tests passed; the actual final run was blocked by unavailable .NET execution. No measured runtime acceptance or 0.7.0 release.

Apply over 0.6.7.16.60. Preserve `LocalClassicArt`. With Unity closed run `py -3 tools/run-classic-acceptance.py --tests-only` then `--final`. See the [checkpoint](docs/ck/CK-0.6.7.16.61_FINAL_PERFORMANCE_CHECKPOINT.md) for remaining performance and paired acceptance requirements.

## Previous candidate — 0.6.7.16.60

# Age of Conquest — 0.6.7.16.60 (original maps and scenarios candidate)

Re-exported and verified all 22 original strategic map catalogs. Source dimension admission guards, atomic authored unit inventories and prefilled item-holder imports, diagnostics for missing inventory and source exploration flags. No new map admission, source media or LocalClassicArt changes.

Apply over 0.6.7.16.59. Preserve `LocalClassicArt`. With Unity closed run `py -3 tools/run-classic-acceptance.py --tests-only`, compare the cases in the [checkpoint](docs/ck/CK-0.6.7.16.60_ORIGINAL_MAPS_SCENARIOS_CHECKPOINT.md), then run `--final` before release acceptance. Tooling tests are not C# or native parity evidence.

## Previous candidate — 0.6.7.16.59

# Age of Conquest — 0.6.7.16.59 (Classic graphics, animation, effects and terrain candidate)

Presentation-only continuity guards, field-unit and projectile interpolation, matched body/shadow positions, bounded water-step emission and generated water blend/border fixes. Original source terrain and animation audited again; no source media, LocalClassicArt, passability, simulation balance or HUD changes.

Apply over 0.6.7.16.58. Preserve `LocalClassicArt`. With Unity closed run `py -3 tools/run-classic-acceptance.py --tests-only`, compare the cases in the [checkpoint](docs/ck/CK-0.6.7.16.59_CLASSIC_GRAPHICS_CHECKPOINT.md) and run `--final` before release acceptance. Tooling tests are not Unity shader compilation, C# execution or native parity evidence.

## Previous candidate — 0.6.7.16.58

# Age of Conquest — 0.6.7.16.58 (Classic HUD rework candidate)

Centered source-size selected-unit command groups with shared semantic hit geometry, compact native selection data, context-safe targeting/cancellation, localized hints and wrapped fallback buttons. No new gameplay commands, no source media or LocalClassicArt changes. Fixed Classic scope unchanged.

Apply over 0.6.7.16.57. Preserve `LocalClassicArt`. With Unity closed run `py -3 tools/run-classic-acceptance.py --tests-only`, then perform focused HUD comparison cases in the [checkpoint](docs/ck/CK-0.6.7.16.58_CLASSIC_HUD_REWORK_CHECKPOINT.md). Run `--final` before release acceptance. Tooling tests are not C# or native parity evidence.

## Previous candidate — 0.6.7.16.57

# Age of Conquest — 0.6.7.16.57 (Classic economy, settlements, production and AI candidate)

Independent AI economy cadence, village food logistics, local production selection and all-owned-stronghold defence, holder capacity pause and validated tribute dispatch. Fixed Classic scope unchanged. No source media, LocalClassicArt, terrain masks or HUD changes.

Apply over 0.6.7.16.56. Preserve `LocalClassicArt`. With Unity closed run `py -3 tools/run-classic-acceptance.py --tests-only`, then perform focused comparison cases in the [checkpoint](docs/ck/CK-0.6.7.16.57_ECONOMY_SETTLEMENTS_PRODUCTION_AI_CHECKPOINT.md). Run `--final` before release acceptance. Tooling tests are not C# or native parity evidence.

## Previous candidate — 0.6.7.16.56

# Age of Conquest — 0.6.7.16.56 (Classic combat and unit behavior candidate)

Source-backed combat lifecycle, melee assault interruption and resume, concealed guards, passive unit approaches, practice interruption, and hostile damage provenance. Fixed Classic scope unchanged. No source media, LocalClassicArt, terrain masks, economy rules or HUD changes.

Apply over 0.6.7.16.55. Preserve `LocalClassicArt`. With Unity closed run `py -3 tools/run-classic-acceptance.py --tests-only`, then perform focused comparison cases in the [checkpoint](docs/ck/CK-0.6.7.16.56_COMBAT_UNIT_BEHAVIOR_CHECKPOINT.md). Run `--final` before release acceptance. Tooling tests are not C# or native parity evidence.

## Previous candidate — 0.6.7.16.55

# Age of Conquest — 0.6.7.16.55 (combined Classic movement candidate)

Packages 0.6.7.16.52–0.6.7.16.55 grouped within the fixed remaining Classic plan. Independent full-army protection, column steering, local formation pacing, movement regressions and isolated traffic benchmarks are source candidates. Runtime and performance acceptance remain open. No original terrain masks, source media or LocalClassicArt changed.

Apply over 0.6.7.16.51. Preserve `LocalClassicArt`. With Unity closed run `py -3 tools/run-classic-acceptance.py --tests-only`; use the [checkpoint](docs/ck/CK-0.6.7.16.55_MOVEMENT_REWORK_CHECKPOINT.md) for movement playtests and benchmarks. Then run `--final`. Do not treat isolated traffic measurements as full-world acceptance.

## Previous candidate — 0.6.7.16.51

# Age of Conquest — 0.6.7.16.51 Classic movement rework VIII (candidate)

Bounded hero attack route proof and target-side staging, consistent army sight ranking, physical attachment admission, transfer cancellation restoration and cross-tick conditional gate graph reuse. Original terrain masks and local art are unchanged. Exact native PathTo, Protect/teleport, collision throughput and paired runtime acceptance remain open.

Apply over 0.6.7.16.50; preserve `LocalClassicArt`. With Unity closed run `py -3 tools/run-classic-acceptance.py --tests-only`, then perform focused playtests in [the checkpoint](docs/ck/CK-0.6.7.16.51_MOVEMENT_REWORK_CHECKPOINT.md). Unity/.NET and large-world benchmarks have not been executed in this delivery.

## Previous candidate — 0.6.7.16.50

# Age of Conquest — 0.6.7.16.50 Classic movement rework VII (candidate)

Source-inspired staged hero attack approach, ranged/engage command separation, squad-sight acquisition and armed advance filtering, arrival guard anchors, compact idle reassembly and trailing late followers. Exact native path length, attachment admission, retreat/sneak, and movement parity remain open. No art re-export.

Apply over 0.6.7.16.49; preserve `LocalClassicArt`. With Unity closed run `py -3 tools/run-classic-acceptance.py --tests-only`, then perform focused playtests in [the checkpoint](docs/ck/CK-0.6.7.16.50_MOVEMENT_REWORK_CHECKPOINT.md). Pending army admission, owned garrison membership and contextual Sneak/Engage/Retreat are candidate implementations; no Unity/.NET or large-world benchmark run in this delivery.

## Previous candidate — 0.6.7.16.48

# Age of Conquest — 0.6.7.16.48 Classic movement rework V (candidate)

Class-specific hero formation radii and physical clearance, compact destinations in constrained regions, swept soft traffic checks, commander-centered post-combat reassembly and priority for queued orders. Original water data reviewed without inventing a speed multiplier. No art re-export.

Apply over 0.6.7.16.47; preserve `LocalClassicArt`. With Unity closed run `py -3 tools/run-classic-acceptance.py --tests-only`, then perform focused playtests in [the checkpoint](docs/ck/CK-0.6.7.16.48_MOVEMENT_REWORK_CHECKPOINT.md). Native movement parity and large-world performance remain open.

## Previous candidate — 0.6.7.16.47

# Age of Conquest — 0.6.7.16.47 Classic movement rework IV (candidate)

Goal-aligned regional routing, parallel gate alternatives, stable intermediate waypoints, forward spacing in columns, bounded soft yielding and role-compatible reassembly. This continues the existing deterministic 20 Hz simulation and does not change original map masks or art.

Apply over 0.6.7.16.46; preserve `LocalClassicArt`. With Unity closed run `py -3 tools/run-classic-acceptance.py --tests-only`, then perform the focused original-versus-candidate playtests in [the checkpoint](docs/ck/CK-0.6.7.16.47_MOVEMENT_REWORK_CHECKPOINT.md). Native movement parity remains open.

## Previous candidate — 0.6.7.16.46

# Age of Conquest — 0.6.7.16.46 Classic movement rework III (candidate)

Live route-oriented hero formation rotation, compatible slot assignment, connected-region destination placement, gentle local avoidance and walking-facing stabilization. The candidate preserves the previous Euclidean movement kernel, fixed simulation clock, original map masks and automatic gate rules. No original media re-export.

Apply over 0.6.7.16.45; preserve `LocalClassicArt`. With Unity closed run `py -3 tools/run-classic-acceptance.py --tests-only`, then perform the focused original-versus-candidate scenarios in [docs/ck/CK-0.6.7.16.46_MOVEMENT_REWORK_CHECKPOINT.md](docs/ck/CK-0.6.7.16.46_MOVEMENT_REWORK_CHECKPOINT.md). Do not regard this release as accepted native movement parity.

## Previous candidate — 0.6.7.16.45

# Age of Conquest — 0.6.7.16.45 Classic movement rework II (candidate)

Direction-independent integer movement, moving hero formations, independent tactical selection orders, soft local land avoidance, and interpolated Classic land-unit sprite positions. No asset re-export. This release intentionally keeps the previous conditional gates, shallow-water masks, class speed calibration and native scenario admission.

Apply over 0.6.7.16.44; preserve `LocalClassicArt`. With Unity closed, run `py -3 tools/run-classic-acceptance.py --tests-only`, then perform the focused original-versus-candidate movement playtests in [docs/ck/CK-0.6.7.16.45_MOVEMENT_REWORK_CHECKPOINT.md](docs/ck/CK-0.6.7.16.45_MOVEMENT_REWORK_CHECKPOINT.md). This is a candidate, not an accepted reproduction of the original engine.

## Previous candidate — 0.6.7.16.44

# Age of Conquest — 0.6.7.16.44 Classic movement rework I (candidate)

Ordinary selected units now move without a hero-style assembly barrier. Land routing can plan approaches to friendly automatic gates without changing physical collision, and skips a bounded number of grid turns when the segment remains clear. Classic land masks distinguish shallow water from deep water. Hero formation, direction-dependent speed, and local collision fidelity remain open.

Apply over 0.6.7.16.43.3; preserve `LocalClassicArt`. Run `py -3 tools/run-classic-acceptance.py --tests-only` with Unity closed, then perform the movement playtests in [docs/ck/CK-0.6.7.16.44_MOVEMENT_REWORK_CHECKPOINT.md](docs/ck/CK-0.6.7.16.44_MOVEMENT_REWORK_CHECKPOINT.md). This is a candidate, not an accepted reproduction of the original engine.

## Previous candidate — 0.6.7.16.43.3

# Age of Conquest — 0.6.7.16.43.3 Classic production and cancellation (candidate)

Recruit from the selected building, see production countdown and queue size on its command icon, and click the pending icon to cancel. Shift-click retains multiple barracks recruitment. Unfinished arena work with no authored exit uses a bounded provisional free cell rather than silently waiting forever where a local free cell exists.

Apply over 0.6.7.16.43.2; preserve `LocalClassicArt`. Run `py -3 tools/run-classic-acceptance.py --tests-only` with Unity closed. See [docs/ck/CK-0.6.7.16.43.3_CLASSIC_PRODUCTION_CHECKPOINT.md](docs/ck/CK-0.6.7.16.43.3_CLASSIC_PRODUCTION_CHECKPOINT.md) for source evidence, refund policy and manual checks.

## Previous candidate — 0.6.7.16.43.2

# Age of Conquest — 0.6.7.16.43.2 Contextual Classic Building HUD (candidate)

H01/H02/H03/H04/H06 — Empty Classic top strip; contextual centered building commands and compact selected-building statistics; native rendered body picking and highlight; no service switching from the town hall. Existing simulation validation remains authoritative. Optional original command-icon extraction is local only. Runtime and fidelity acceptance remain open.

Apply over 0.6.7.16.43.1; preserve existing `LocalClassicArt`. To add the optional original building command icons, run `py -3 tools/prepare-ck-building-hud.py --source "D:\\Games\\Celtic Kings"` from the project root (use your actual original game directory). Run `py -3 tools/run-classic-acceptance.py --tests-only` with Unity closed. See [docs/ck/CK-0.6.7.16.43.2_CONTEXTUAL_BUILDING_HUD_CHECKPOINT.md](docs/ck/CK-0.6.7.16.43.2_CONTEXTUAL_BUILDING_HUD_CHECKPOINT.md).

## Previous candidate — 0.6.7.16.43.1

# Age of Conquest — 0.6.7.16.43.1 Centered Classic Empty HUD (candidate)

The nine native empty-selection commands are centered across the bottom bar, preserving their source icon dimensions, order, spacing and availability. Pointer routing uses the same centered rectangles; contextual commands, minimap and gameplay are unchanged. Apply over 0.6.7.16.43; preserve `LocalClassicArt`. See [docs/ck/CK-0.6.7.16.43.1_CENTERED_EMPTY_HUD_CHECKPOINT.md](docs/ck/CK-0.6.7.16.43.1_CENTERED_EMPTY_HUD_CHECKPOINT.md). Run `py -3 tools/run-classic-acceptance.py --tests-only` with Unity closed.

## Previous candidate — 0.6.7.16.43

# Age of Conquest — 0.6.7.16.43 Classic Frontend Consolidation (candidate)

The illustrated main menu theme extends to single-player setup, map selection, settings, controls, credits, profiles, loading and pause. Native maps retain one Start action and reviewed admission rules. Match settings remain distinct from application preferences; no gameplay rules were changed. Apply over 0.6.7.16.42; preserve `LocalClassicArt`. Open `Age of Conquest > Open Main Menu`, then Play. Run `py -3 tools/run-classic-acceptance.py --tests-only` with Unity closed. See [docs/ck/CK-0.6.7.16.43_CLASSIC_FRONTEND_CHECKPOINT.md](docs/ck/CK-0.6.7.16.43_CLASSIC_FRONTEND_CHECKPOINT.md).

## Previous candidate — 0.6.7.16.42

# Age of Conquest — 0.6.7.16.42 Cinematic Main Menu (candidate)

The Classic frontend now features an original illustrated landscape with drifting mist, subtle camera movement, flickering glow and motes, a separate title, real UI Toolkit buttons, a local profile panel and an original instrumental menu music loop. Settings support independent menu music and animation controls. Actual victories, defeats, draws, abandoned matches and simulation time are recorded from this release onward.

Apply over 0.6.7.16.41. Preserve `LocalClassicArt`. Open `Age of Conquest > Open Main Menu`, then Play. Use **Single player / Gra jednoosobowa** to reach the existing strategic game and original CK map selection. Run `py -3 tools/run-classic-acceptance.py --tests-only` with Unity closed. See [docs/ck/CK-0.6.7.16.42_CINEMATIC_MAIN_MENU_CHECKPOINT.md](docs/ck/CK-0.6.7.16.42_CINEMATIC_MAIN_MENU_CHECKPOINT.md) for the test plan.

## Previous candidate — 0.6.7.16.41

A02/A05/H01: the authored-map menu exposes a single Start action. It composes the reviewed baseline with locally available, source-validated gate, access and water/port packs in that order. A missing or rejected optional pack leaves the last validated plan intact and is reported alongside the active feature status. No unreviewed scenario is admitted; blocked scenarios retain a disabled Start with an explanation. Explicit experimental scenario policies remain opt-in in a collapsed advanced section; local player selection and fog settings are retained. The load screen no longer labels the combined match a gate-only experiment. The existing frontend PlayMode test now checks a single Start action with or without a catalog, label changes when selecting a different map, and no match on browsing. LocalClassicArt and gameplay rules are unchanged; automatic use of the access pack retains its existing stricter access semantics.

Apply over 0.6.7.16.40; preserve LocalClassicArt. Run `py -3 tools/run-classic-acceptance.py --tests-only` with Unity closed. In Strategic game > Custom Map (original CK), select a map and player, inspect Active features, then choose the single Start button. See [docs/ck/CK-0.6.7.16.41_UNIFIED_NATIVE_MAP_START_CHECKPOINT.md](docs/ck/CK-0.6.7.16.41_UNIFIED_NATIVE_MAP_START_CHECKPOINT.md).

## Previous candidate — 0.6.7.16.40

A02/A05/H01/H02: authored map selection retains the map, local slot and optional policies when returning to the menu; diagnostic layer image failures no longer veto independently admitted plans, and the slot selector remains available for validated metadata even when the current slot cannot start. Explicit fog-of-war preview option survives restart; default remains off. A01/A05/U01/T03: retain the exact authored position when walkable, otherwise reconcile an inverted-axis boundary with its own free source cell (no terrain mutation or arbitrary military relocation); apply to authored land/water units and independent guards, prefer it before the existing bounded wildlife fallback. Offline scan of all 22 verified source maps found one applicable existing wildlife correction (X marks the spot, Deer #20, owner 15); no claim of newly recovered military units. A03/A04/H01: ordinary authored garrison entry now chooses a bounded statically connected approach when the center is blocked, requires arrival in the free target cell, and can retry a blocked target; explicit access pack mode remains fail-closed. Recruitment chooses the declared exit nearest the requested formation point. Native gate panels now check independent guards and outside Teuton patrols/raiders; generated gates also protect outside camp troops. 349 existing Python cases passed before final packaging; nine NUnit cases authored (eight EditMode, one PlayMode), not executed here. No new map admission, native scripts, art packs, source pass bits, calibration, or asset export changed. No Unity/.NET available; current candidate and all formal visual gates remain open. Owner-reported V01/--final pass remains historical 0.6.7.16.32.3. See the candidate gameplay verification guide.

Apply over 0.6.7.16.39; preserve LocalClassicArt. Close Unity; run `py -3 tools/run-classic-acceptance.py --tests-only`, then `--final`. Next, run the actual gameplay test sequence in [docs/ck/CK-0.6.7.16.40_NATIVE_GAMEPLAY_PLAYTEST_CHECKPOINT.md](docs/ck/CK-0.6.7.16.40_NATIVE_GAMEPLAY_PLAYTEST_CHECKPOINT.md). Do not treat metadata-admitted previews or a successful automated run as original-game parity.

## Previous candidate — 0.6.7.16.39

A01/A02/A05/V02: re-reviewed all 36 roadmap gates using existing implementation entry points and recorded evidence; 21 mixed gaps, five measurement-first, eight verification-first, A06 deferred and V05 reconciliation (action categories, not completion percentages). Rehashed all 22 previously extracted original strategic BFHPs against both admission inventories; all matched. All 148 partial command representative paths exist; two Adventure commands deferred. The 45-case matrix now distinguishes eight strict, six experimental and eight blocked metadata candidates instead of fourteen blocked; no admission rules changed. F8 schema-4 captures include computer-only preview participant count; current authored pairs require the count and six scenario flags, record actual enabled flags and reject a count inconsistent with an admitted metadata profile. 349/349 Python tests in 39 suites passed; Unity/.NET unavailable, no C# execution. All 36 formal current-candidate gates remain open (29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open). Owner V01 and --final pass remains historical 0.6.7.16.32.3. No LocalClassicArt, native game mechanics or renderer calibration changed. HD remains blocked.

Detailed register: [docs/ck/CK-0.6.7.16.39_FINAL_VISUAL_FIDELITY_REVIEW.md](docs/ck/CK-0.6.7.16.39_FINAL_VISUAL_FIDELITY_REVIEW.md).

Apply over 0.6.7.16.38; preserve LocalClassicArt. Close Unity, run `py -3 tools/run-classic-acceptance.py --tests-only`, then `--final`. Generate a fresh comparison draft with `py -3 tools/review-classic-visual.py --output TestResults/classic-fidelity-draft.json`. Current F8 captures are required for new authored comparisons. Do not treat metadata-admitted previews or a successful automated run as original-game parity.

## Previous candidate — 0.6.7.16.38

C02/A03/A04/A05/T03: local architecture streaming now computes a conservative projected overhang from the actual body and independent shadow crop dimensions, source offsets and each atlas scale, including loaded optional preview packs. The shared chunk snapshot admits a guard band beyond the normal frustum bounds and prioritizes normally visible chunks before guard-band-only chunks; cache invalidation covers preview scale changes without changing physical bounds or build/eviction budgets. Tactical settlement viewport culling also covers independent center layers and shadow crops that exceed the composite body. Fog/ownership and resident-anchor requirements remain unchanged. Strategic mode and packaged fallback art retain the previous envelope. No source media, LocalClassicArt, terrain transition or shoreline equations, gate panel/shadow semantics, camera calibration, simulation or navigation changed. 348/348 existing Python tests across 39 suites passed; seven new EditMode cases authored (three crop radius, one guard-band priority/invalidation, three invalid radius), not executed; Unity/.NET unavailable. The extra guard-band chunks can increase terrain and sprite submission work and require V03 profiling. V01 and --final remain passed only on the owner-reported 0.6.7.16.32.3 baseline. All 36 formal current-candidate gates remain open; 29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open. 148 partial core command implementations, zero missing, two Adventure deferred. Exact native terrain masks, shoreline, shadow/gate animations and occlusion remain open. HD remains blocked.

Apply over 0.6.7.16.37. Preserve LocalClassicArt. Close Unity and run `py -3 tools/run-classic-acceptance.py --tests-only`; rerun `--final` after passing. Check native city roofs, walls, shadows and decorations at viewport/chunk edges, zoom or fidelity scale changes, and strategic view. Compare chunk counts, frame times and memory in the existing rendering benchmark.

## Previous candidate — 0.6.7.16.37

C01/C02: clip ground-command rays to the intersection of the playable X/Z footprint and existing terrain height slab before converting endpoints to lattice indices; use double precision for slab intersection and retain both neighboring triangles at lower grid boundaries. Native and generated triangulation, water height and gameplay navigation remain unchanged. An explicit wheel order at a clamped tactical zoom now clears the previous resize-density reference even if the zoom cannot move, so a later resolution change respects the latest user choice. A03/A05: tactical settlement cards and their HUD labels wait for the anchor's terrain chunk to be resident and visible, consistent with the native decoration path; native village labels share the same body lift as their sprites. T03: the static, motion, vegetation and wreck paths share the same exploration predicate, including visible-only objects. No source textures, blend equations, gate animations, native camera calibration, simulation or LocalClassicArt changed. 348/348 existing Python tests across 39 suites passed; 16 new NUnit cases authored (8 projection, 2 camera, 6 decoration), not executed; Unity/.NET unavailable. V01 and --final remain passed only on the owner-reported 0.6.7.16.32.3 baseline. All 36 formal current-candidate gates remain open; 29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open. 148 partial core command implementations, zero missing, two Adventure deferred. Exact native terrain transitions/shoreline, camera calibration, large sprite culling at chunk edges, gate animation/occlusion and runtime fidelity remain open. HD remains blocked.

Apply over 0.6.7.16.36. Preserve LocalClassicArt. Close Unity and run `py -3 tools/run-classic-acceptance.py --tests-only`; rerun `--final` after passing. Check ground commands at map edges, tactical zoom after resize, and settlement/decoration presentation while streaming.

## Previous candidate — 0.6.7.16.36

A01/A02/A03/A05: map exporter and verifier now preflight original object IDs, class names, inclusive coordinates, signed Int32 attributes, settlement identity/hierarchy and XML size, before creating a catalog that the runtime cannot parse. The original 22 strategic BFHPs from CK_RageOfWar.rar were independently extracted and re-exported to a temporary catalog: 550 payloads, 132 grids, 13,667 objects and 1,164 settlement records verified; all passed. A04/A05: source service classes now select all 12 exact architecture slots, rather than the founding civilization of the enclosing settlement; The fall of Avalon contains GDruidHouse (source object 710, settlement 1, RTownhall). The same source map has 576 mixed-style wall/gate/tower records; fallback fortification art now preserves the source class civilization (directional atlas already used exact slots). Only a bound primary village center can override a settlement's native body, not another member object. C02/T03: native decoration, village label, shadow, motion, vegetation, wreck and fish crops use their own pack scale with the existing visual scale; current exporters all declare 44 px/world-unit, so this is a consistency guard, not new camera calibration. No source media, LocalClassicArt, map admission, gameplay or static collision bits changed. 348/348 Python tests across 39 suites passed. 25 NUnit cases authored (24 architecture cases and one managed-compatible primary-center case), not executed; Unity/.NET unavailable. V01 and --final remain passed only on the owner-reported 0.6.7.16.32.3 baseline. All 36 formal current-candidate gates remain open; 29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open. 148 partial core command implementations, zero missing, two Adventure deferred. Exact gate animation/static collision ownership, terrain transitions, vegetation playback, camera calibration, map admission and runtime fidelity remain open. HD remains blocked.

Apply over 0.6.7.16.35. Preserve LocalClassicArt. Close Unity and run `py -3 tools/run-classic-acceptance.py --tests-only`; rerun `--final` after passing. Check authored service art and fallback fortification style in a source-compatible match.

## Previous candidate — 0.6.7.16.35

H01/H02/H05/H06: focus loss and regain cancel world/minimap gestures, armed commands and stale tooltips; short selections ending over opaque HUD or outside the viewport no longer pick through it, and deliberate clamped marquee selection retains the existing eight-pixel threshold. H03: read food and real class capacities from the owned commander and currently controllable attached roster, not the current selection; no supply rules changed. H04: add fog-filtered visible living deployed Teuton troop markers (neutral tint for uprising troops) independently of camp visibility; settlement markers take precedence over moving troops at the same pixel. T02: scale the bounded presentation clock before wrapping water animation frames, preserving provisional 5 FPS; independent float32 check of 72,000 simulation samples found 7,195 delayed boundaries in the old formula and zero mismatches in the new one. T04/V04: defer ambient setting capture until the match scene is active, avoid changing the active menu during additive setup, refresh ambient light on activation and make precipitation resource disposal idempotent and constructor-failure-safe. No source media, LocalClassicArt, map admission, damage, pathfinding or simulation cadence changes. 346/346 Python tests across 39 suites passed; 23 additional EditMode cases (including one managed-compatible roster case) and one PlayMode test authored, not run; Unity/.NET unavailable. V01 remains passed only on owner-reported 0.6.7.16.32.3; no new candidate logs supplied. All 36 formal current-candidate gates remain open; 29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open. 148 partially implemented core commands, zero missing, two Adventure deferred. Exact native minimap troop marker behavior, hero-food averaging semantics, water cadence, terrain transitions, vegetation timing and weather/lighting behavior remain unverified. HD remains blocked.

Apply over 0.6.7.16.34. Preserve LocalClassicArt. Close Unity and run `py -3 tools/run-classic-acceptance.py --tests-only`; rerun `--final` after passing. Compare HUD selection, Teuton markers, water animation and additive scene lighting in the live match.

## Previous candidate — 0.6.7.16.34


U01/U02/U04/U06/E03/E04: non-legacy unit attack playback now derives phase from the authoritative windup/recovery countdown rather than the first rendered frame; structure attacks retain their explicit start and legacy units their existing observation policy. Runtime and comparison gallery share the repeat policy for active heal/teach, ritual and taunt clips; unsupported transitions and one-shot effects are not looped. When a requested native movement/attack clip is unavailable, the renderer attempts the same identity's idle (and a base-hero idle if necessary) with a stable idle phase before generic fallback. Secondary reflection timelines must also share source pixel scale; matched frames still use the same body/shadow index. Visible mage actions pre-request their effect atlas and built visible catapults pre-request stone, shadow and explosion atlases, within existing budgets; this is best-effort streaming, not a guarantee of first-frame availability. Construction frame selection uses bounded long arithmetic and handles invalid maximum health. No simulation timing, damage, pathfinding, media or map admission changes. 346/346 Python tests across 39 suites passed; 32 new parameterized NUnit cases plus an extended reflection compatibility assertion authored, not executed. Unity/.NET unavailable. V01 was passed on owner-reported 0.6.7.16.32.3; neither 0.6.7.16.33 nor this candidate has a new owner test report. All 36 formal current-candidate gates remain open; C03 complete offline, A06 deferred, 148 partial core command implementations, 0 missing and 2 Adventure deferred. Native flight/launch, missing shadows, bird transitions, reflection occlusion, ambient triggers and exact blend remain unresolved; HD remains blocked.

Apply over 0.6.7.16.33. Preserve LocalClassicArt. Close Unity and run `py -3 tools/run-classic-acceptance.py --tests-only`; refresh `--final` after passing. Compare attack phases in the live match and active ritual poses in the comparison lab; benchmark streaming and large battles separately.

## Previous candidate — 0.6.7.16.33


Owner-reported Windows baseline 0.6.7.16.32.3: tests-only run 20261214-211655-094259600 passed managed, player launcher, EditMode 1291 passed / 0 failed / 2 expected skips, and PlayMode 36 passed / 0 failed; owner subsequently confirmed the full --final run passed. Full raw logs and benchmark timings were not supplied. V01 is passed for that baseline; rerun required for this new candidate. U03/E06/V03: a field-death event already visible at retirement could be lost if sight expired before the renderer copied it, because the old current-visibility filter discarded the event while the renderer advanced its tick cursor. The renderer now consumes a separate observed-only history and retains obscured observations without loading art until sight returns. Never-observed deaths and concealed enemy deaths are still excluded; the current-sight query and render-time fog checks remain unchanged. Expired loaded clips are rejected before corpse admission; bounded renderer admission losses and independent Teuton history overflow are now counted. F8 combines simulation history, neutral history and renderer admission loss counters; the schema-2 rendering benchmark records corpse sprites and dropped casualty events per frame. The reviewer requires the new counters and reports nonzero loss; older schema-1 benchmark reports cannot certify this candidate. Direct prototype setup and checked-in PlayerSettings now use the canonical repository version for benchmark provenance. 346/346 Python tests across 39 suites passed; two new NUnit regression cases authored but not executed here. No C# compiler or Unity available in delivery environment. No original media, gameplay damage, native mechanics, source passability or map admission changes. V02, V03 full-render, V04 complete lifecycle/memory and V05 remain open; 148 partial core command implementations, zero missing, two Adventure deferred. No HD work.

Apply over 0.6.7.16.32.3. Preserve LocalClassicArt. Close Unity and run `py -3 tools/run-classic-acceptance.py --tests-only`; use `--final` to refresh automatic acceptance after the candidate passes. Regenerate full-render measurements using the schema-2 benchmark; older schema-1 files are historical evidence only.


## Headless NUnit Acceptance Hotfix (0.6.7.16.32.3)

Windows acceptance run 20261214-210443-174547200 on 0.6.7.16.32.2: managed and player-launcher passed; EditMode 1291 passed, 0 failed, 2 skipped, root Skipped:Ignored; PlayMode 34 passed, 0 failed. The launcher intentionally uses -nographics in EditMode. Source identifies two conditional atlas skips (MatchesUnityPngDecoder and R8Upload); the supplied summary does not name the skipped cases, so the exact identities are still to be confirmed from fresh XML. Launcher, runner and final review now allow only these exact headless Ignored cases with matching reasons, require consistent totals and case identities, reject unexpected skips, inconclusive outcomes, and suite failures, and require both named graphics atlas counterparts to pass in PlayMode whenever headless skips occur. Two graphics-enabled PlayMode cases were added to test native PNG decoding and R8 upload/CPU readability; a missing GPU or unsupported R8 is explicitly a failure of these acceptance checks. No production rendering, art, gameplay or minimum count changes. Offline Python regression tests: 344/344 across 39 suites; actual Unity/.NET compilation and rerun are not available in the delivery environment. V01 is pending rerun; V02–V05 remain open; no HD work.

Apply over 0.6.7.16.32.2. Close Unity and run `py -3 tools/run-classic-acceptance.py --tests-only`. Preserve LocalClassicArt. The diagnostic JSON names skipped cases and missing graphics equivalents.

## Atlas Test Hotfix (0.6.7.16.32.2)

The user-reported Windows V01 rerun on 0.6.7.16.32.1 passed managed and player-launcher tests, with Unity EditMode 1290/1291 and PlayMode 34/34. The only reported failure, AtlasFramesAreDisjoint, used a bottom-origin grid although generate-classic-units.py packs from the top of a 2048x4096 atlas with 96-pixel cells (4096 mod 96 = 64). The revised test converts UV bounds to top-origin pixel coordinates, checks the exact expected row and column, unique cells, half-texel inset on all four edges and atlas bounds for all 640 frames. Runtime UV generation, original/local art and gameplay are unchanged. Independent float32 geometry checks passed for all 640 frames against the existing atlas dimensions. The pasted diagnostics JSON references the older 204411 run, not the latest 205711 run. Unity/.NET are not installed in the delivery environment, so the corrected NUnit case must be rerun on Windows. V01 remains open; V02–V05 and the HD gate are unchanged.

Apply over 0.6.7.16.32.1. Close Unity and run `py -3 tools/run-classic-acceptance.py --tests-only`. Use diagnostics from the newly printed results directory. Preserve LocalClassicArt.

## V01 Acceptance Hotfix (0.6.7.16.32.1)

V01 hotfix for the reported Windows acceptance run: managed tests 690/691 passed; player-launcher tests passed; both Unity XML reports absent. AuthoredCaptureUsesFreeApproach now uses the interior of the authored 16-unit pass cell, avoiding the inverted-Y boundary ambiguity, and explicitly asserts the static blocked cell; all original capture assertions remain. The acceptance runner includes bounded editor/launcher log excerpts in failed Unity diagnostics, including startup and compiler errors, without relaxing NUnit requirements. 342/342 offline Python tests across 39 suites passed. C# and Unity were not available locally; the actual Unity startup failure remains undiagnosed until the editor/launcher logs are supplied. No runtime gate closed, no changes to navigation or original art.

Apply over 0.6.7.16.32. Close the Unity editor for this project and run `py -3 tools/run-classic-acceptance.py --tests-only`. If XML remains absent, inspect `unity-tests.log`, `unity/EditMode.log`, `unity/PlayMode.log` and `unity-test-diagnostics.json` in the printed result directory. For a custom editor installation set `UNITY_EDITOR_PATH` to the actual Unity.exe; the project requests 6000.7.0f1. Preserve LocalClassicArt.

## Classic Acceptance & Fidelity Closeout (0.6.7.16.32)

V01–V04 source/evidence hardening: the runner and final reviewer now cross-check individual NUnit case identities and result totals rather than trusting aggregate counts alone. Visual review rejects byte-identical copied screenshot or motion pairs; independent capture is still a manual responsibility. The full-render reviewer flags missing CPU/GPU timing samples, missing local sprite submissions in sampled frames, and impossible local/total sprite counts; these are conservative evidence-quality checks, not native performance thresholds. ClassicSpriteArmyRenderer, ChunkVegetationRenderer and StrategicArmyRenderer clean up acquired resources after constructor failure and guard repeated disposal; sprite cleanup uses finally to release remaining resources if a cache throws. One PlayMode regression for strategic renderer ownership/repeated disposal authored, not run. 340/340 offline Python tests across 39 suites passed. No Unity/.NET compilation, actual renderer failure injection, current paired runtime evidence or 20k full-render benchmark available. No authoritative gameplay, original art, map admission or gameplay constants changed. 148 partial core commands, zero missing, two Adventure deferred; no gate closed, HD blocked.

Apply over 0.6.7.16.31. Preserve `LocalClassicArt`. Run `py -3 tools/run-classic-acceptance.py --tests-only` first, then collect current-version paired captures and full-render results. See the checkpoint for remaining gates.

## Classic Lifecycle & Runtime Consolidation (0.6.7.16.31)

V04 lifecycle source corrections: full prototype startup and standalone restart now share terminal cleanup on failure. Generated presentation objects live under an owned root, allowing component-only removal without touching unrelated children; terminal cleanup detaches each disposable before release and continues after subsystem disposal exceptions. Generated terrain meshes are tracked independently of GameObject destruction order, including failed builds and cache eviction; borrowed meshes are not destroyed. HUD and fog constructors release their allocated resources on initialization failure. The frontend rejects missing, duplicate or inactive prototypes, captures configuration/activation errors, disables invalid candidates and unloads the failed owned scene while retaining diagnostics. 337/337 Python tests passed across 39 suites; one new PlayMode test and one expanded frontend PlayMode test authored, not executed. No Unity/.NET compilation, actual scene lifecycle, shader or paired runtime acceptance and 20k benchmark available. No original media, gameplay constants or map admission changes; 148 partial core commands, zero missing, two Adventure deferred. No acceptance gate closed; Adventure deferred and Remastered HD blocked.

Apply over 0.6.7.16.30. Preserve `LocalClassicArt` unchanged. Run `py -3 tools/run-classic-acceptance.py --tests-only` and the checkpoint verification cases before runtime acceptance.

## Classic Gameplay & Visual Acceptance (0.6.7.16.30)

V04 lifecycle source corrections: standalone restarts stop old audio, retire the old simulation, preserve fog-edge and world-effect previews, rebuild the match-bound renderers and minimap, restore the original initial camera focus and suppress the initiating pointer frame. A failed rebuild disables the prototype with a diagnostic instead of continuing on a disposed match. Disabling the view stops audio/music, clears transient pointer and camera input and resets the tick accumulator; Update rechecks readiness and pause after input dispatch. The audio pack owns only a listener it creates, detaches completed PCM references before LRU admission, and supports idempotent disposal and an isolated loader root. Mist presentation now requires at least one living field contributor at its center; no authoritative ritual cost, timing, damage, or native semantics changed. 337/337 Python tests passed across 39 suites; three NUnit cases authored (one EditMode, two PlayMode), not executed. Unity/.NET compilation, actual audio/graphics, frontend scene unload/reload and paired original runtime comparison remain unverified. No changes to original art, native map admission or gameplay constants. 148 partial core commands, zero missing, two Adventure deferred; no acceptance gate closed. Adventure deferred; Remastered HD blocked.

Apply over 0.6.7.16.29. Preserve `LocalClassicArt` unchanged. Run `py -3 tools/run-classic-acceptance.py --tests-only` and the checkpoint verification cases before runtime acceptance.

## Classic Runtime & Fidelity Consolidation (0.6.7.16.29)

Ordinary Teuton patrols share the existing free-exit and bounded navigation logic with disaster troops, departing and returning through a walkable point without clearing source collision bits. Sheltered troops return to the same roster. Independent attacks and player retaliation respect current land collision; stationary authored guards select a directly reachable target, and raiders prefer a directly reachable in-range enemy. Neutral projectiles are emitted only when both shooter and target are visible to the local observer. The existing bounded audio queue carries attack/death roles for Teuton patrols and raiders, authored guards (exact source class), and hunting wolves; player retaliation also records its committed attack. Optional local bindings, fog, viewport and existing playback limits remain in force. The acceptance reviewer rejects incomplete/inconsistent NUnit totals, failed cases and suite failures, and shares the runner's minimum counts. 337/337 Python tests across 39 suites passed in-process; four NUnit cases authored, not executed. Unity/.NET compilation, actual movement/combat/audio, paired runtime evidence and 20k full-render benchmarks remain unavailable. The collision/line-of-fire rule is a conservative candidate, not decoded native ranged behavior. Starvation and Teuton Uprising constants/semantics remain provisional; 148 partial core commands, zero missing, two Adventure deferred. No art pack changes, map admission unchanged, no acceptance gate closed; Adventure deferred and HD blocked.

Apply over 0.6.7.16.28. Preserve `LocalClassicArt` unchanged. Run `py -3 tools/run-classic-acceptance.py --tests-only` and the paired comparison cases from the new checkpoint before accepting the changes.

## Classic Teuton Uprising (0.6.7.16.28)

Teuton Uprising is an executable, explicitly provisional Stonehenge ritual. Original source confirms ten mages, 300 seconds, a no-tents prerequisite, cancellation when all contributors are gone, and a single native TeutonDisaster call at the deadline before the surviving mages are sacrificed. The manual describes a horde from every tent; the source constant TeutonDisasterCount=20 does not reveal its scope. This candidate creates up to 20 living independent neutral raiders per tent (including captured tents), tops up rather than stacks repeated waves, and preserves normal patrol capacity and player population. Raids choose the nearest statically reachable player-owned settlement, use bounded navigation and free camp exits without changing collision bits, fight nearby defenders, weaken outposts and reduce uncontested settlement loyalty to neutral ownership. Sites with a simultaneous player capture or player field presence cannot be seized by raiders. Exact ownership, count distribution, combat, dynamic routing, targeting and native takeover semantics remain unverified. HUD and existing Teuton sprites use shared admission and neutral tint; no art regeneration required. The pinned 150-command ledger now records 148 partial core commands, zero missing and two deferred Adventure commands. 336/336 Python tests across 39 suites passed; six NUnit cases authored (one old missing-ritual case removed), not executed. Unity/.NET, paired runtime acceptance, audio playback and 20k benchmark remain unavailable; Starvation remains provisional, map admission unchanged, Adventure deferred and HD blocked. No acceptance gate closed.

Use the source-only update over 0.6.7.16.27.1. Preserve `LocalClassicArt` unchanged. Run `py -3 tools/run-classic-acceptance.py --tests-only` and compare the original ritual, settlement raids, cancellation and source audio before accepting the release.

## Unity Startup Hotfix (0.6.7.16.27.1)

Unity startup hotfix: select the new Input System only (existing package), move runtime IMGUI gallery click handling to Mouse.current, retain UI Toolkit battle input. Normalize empty optional JsonUtility HUD metadata and report the exact failing entry/field without relaxing resource budgets or hash checks. A fresh source HUD export (452 entries) passes offline dimension, SHA-256 and font checks; the user's actual manifest and Unity deserialization were not available. On X marks the spot, the 173 previously unbound records include 144 intentional static/visual-only objects, 26 owner-15 military guards, two Witch huts and one Deer. Add bounded independent guard previews with original position/class/owner and level-derived health, expand hut access to 1250 mm, and allow one-cell wildlife correction without clearing source pass bits. Predicted coverage 344 simulated, 144 static/visual-only, zero missing on this map; runtime verification remains open. Guard targeting/retaliation is provisional (stationary, no explicit attack order, no full native AI, no XP award or full attack timing). No new playable faction. New generated matches prefer fewer balance warnings among up to four deterministic candidates; exact-seed API and fidelity/stress modes retain original policy, and remaining real warnings remain visible. Seed 1729 may change; its final warning count is not verified. 336/336 Python tests (39 suites); 11 new NUnit cases authored, not run. Unity/.NET and 20k acceptance unavailable; no acceptance gate closed. This is a hotfix only; 0.6.7.16.28 remains pending.

Restart Unity after importing this update. If HUD remains unavailable, run `py -3 tools/manage-ck-local-art.py update --source "$ck" --pack hud --force` and `py -3 tools/manage-ck-local-art.py verify --source "$ck" --pack hud --deep`, then inspect the specific loader diagnostic. No full art regeneration is required.

## Classic Missing Mechanics & Audio (0.6.7.16.27)

Starvation is now an executable, explicitly provisional Stonehenge ritual: three mages, source-script two-second pulses and 300-second deadline, with a provisional flat 20-food drain from all settlement stocks and living mule cargo (not personal food, gold or ship cargo). The native decrement is not disclosed; the manual instead gives five-second pulses over 120 seconds. The 150-command ledger now has 147 partial core commands, one missing core command (Teuton Uprising), and two deferred Adventure commands. The audio pack adds 30 decoded samples (241 total, 63 groups, 67 inherited class bindings), including the exact PCM WAV ambience and source Microsoft ADPCM click decoded against FFmpeg, and ten byte-identical Ogg Vorbis music tracks. All 211 prior PCM payloads are unchanged. Playback candidates include seasonal land/sea ambience, bounded UI feedback, committed gate/item/catapult-rotation sounds and one locally verified streamed music track at a time; forest/plain primary WAV lists are identical, and source ambient weights sum to 70/80 so unassigned probability is treated as silence. Camera-center water classification, retry cadence, mixing and music order are implementation choices, not decoded native dispatch. The optional pack retains six unresolved source references, exports Fire for future use, and does not include absent secondary ambient Ogg files. No original media is redistributed. 336/336 Python tests in 39 suites; nine additional NUnit cases authored, not executed (one obsolete missing-ritual test case removed). Unity/.NET/shader compilation, playback, paired runtime acceptance and 20k benchmark remain unavailable. Map admission unchanged; Adventure deferred, HD blocked; no acceptance gate closed.

Regenerate only `audio` with `py -3 tools/manage-ck-local-art.py update --source "$ck" --pack audio`. The optional `Music` directory must be at the original installation root for soundtrack export. See `docs/ck/CK-0.6.7.16.27_MISSING_MECHANICS_AUDIO_CHECKPOINT.md`.

## Classic Final Audit & Native Audio (0.6.7.16.26)

Classic final audit and first native audio integration: re-run the pinned 150-command ledger against original CK (146 partial core commands, two missing core rituals, two deferred Adventure commands). Export 211 exact PCM16 sample payloads, 44 weighted groups and 67 inherited class bindings for command, die and attack roles, with six unresolved source references (one incorrect XML path and five empty Larax paths). The optional managed audio pack has a strict independent verifier; all 211 decoded source payloads, sample geometries and hashes match. A match-owned audio consumer lazily loads content-addressed samples, validates SHA-256, bounds the cache to 64 clips/32 MiB of sample data and uses one voice and one effect source. Accepted local movement/attack/approach orders receive a single acknowledgement; committed unit attacks, building attack actions, catapult launches and observed unit deaths produce tactical viewport sounds. Attack events are optional and bounded to 512, drained once, never change the authoritative state, and are omitted for hidden actors; audio skips stress/benchmark/batch sessions. Missing/corrupt audio remains silent; existing master volume and mute apply. Ambient/music, selection/UI sounds, neutral combat, full native mixing/dispatch and actual audio playback are open. Starvation and Teuton Uprising remain disabled: the wait script uses 2000 ms starvation pulses and VXCONST duration 300 s, while the manual describes 5 s/120 s; the decrement is not disclosed. TeutonDisasterCount=20 is explicit, but native ownership, spawn locations and targeting remain unresolved. 333/333 Python tests in 39 suites; seven additional NUnit cases authored, not executed. Unity/.NET/shader compilation, playback, paired visual/gameplay acceptance and 20k benchmark remain unavailable. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked; no acceptance gate closed.

Generate the optional local audio pack with `py -3 tools/manage-ck-local-art.py update --source "$ck" --pack audio`. Editor uses `LocalClassicArt/audio`; a built player uses its existing persistent LocalClassicArt root. No original audio is distributed. See `docs/ck/CK-0.6.7.16.26_FINAL_AUDIT_CHECKPOINT.md`.


## Classic Core Consolidation & Final Fidelity (0.6.7.16.25)

Core Classic consolidation: H02/H05/H06, U05, T01–T04, E03/E05 and V02 preparation advance. Generated Classic matches use the 12 exact VXCONST.INI default RGB player colors in declared order; authored slot colors, custom RGB555 records, neutral and non-Classic fallbacks are retained. Mesh, sprite, settlement, strategic and territory/minimap paths share the match-aware palette. Audit all 30 concrete managed unit classes against inherited source selection_radius; on authored maps, project those values into screen pixels for single click, contextual unit orders and teacher targeting, retaining visibility, nearest-hit and hero tie behavior. Clamp to 6/10–96px as a project usability proxy, not a decoded original picker. Read every paid service recruitment job in FIFO order through an owner-validated allocation-free accessor. Original-skin service and village cards paginate the actual queue, distinguish active head from waiting positions and consume pointer presses without issuing cancellation or world orders. Persist a default-off Experimental CK world graphics option per local profile for the next authored match; initialize candidate lighting, shore, terrain seams, conservative fog edges, central building layers and (unless reduced effects) combat/vegetation/watersteps previews. Individual debug toggles and unmodified benchmark defaults remain available; raw light-map diagnostics are not enabled. Source audit: 162 building entity definitions, one declared timeline (single-frame village well), 14 multirow entity definitions, both six-role cursor XML files, 13 source palette records (12 player slots implemented), and 30 selection radius records. Multirow variations and IDC resource bindings do not prove native animation or cursor dispatch. No additional art or animation invented; no pack regeneration required. 326/326 Python tests in 38 suites; 26 additional NUnit cases authored, not executed. Unity/.NET/shader compilation, paired runtime comparison and 20k benchmark remain unavailable. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked. No acceptance gate closed.

No local art regeneration required. In Settings, enable **Experimental CK world graphics (next match)** for a side-by-side candidate on authored maps; leave it off for the baseline. Compare F8 captures at the same camera pose and match tick. See `docs/ck/CK-0.6.7.16.25_CORE_CONSOLIDATION_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.25_CORE_CONSOLIDATION_EVIDENCE.json`.


## Native Architecture, Unit Rendering & Visual Feedback (0.6.7.16.24)

Core Classic priority: A04/A05, U05/U06, E05, H02/H05/H06 advance. Export independent central-building body/floor layers for the Gallic and Roman town halls and outposts: 11 layers per AS/W season, 22/22 decoded crops, origins and source sort metadata independently checked against the original. Six previous architecture PNG/JSON/provenance files are byte-identical. Ctrl+F9 loads the optional schema-15 atlas (16 MiB for either season) on demand, retaining old composite art, original union shadows, founding style, fog memory and default off. Draw the source z=500 floor before shadows and z=1000 body layers at their separate sort origins; depth/queue policy is experimental, not a decoded native compositor. Batch limits now cover shadow-only submissions and no longer truncate the main settlement pass. Ship reflections use source alpha and no second shadow; explicit alpha materials keep faint pixels while opaque cutouts retain their threshold. Source Feedback has seven 100 ms frames, a 700 ms one-shot, no remapping, and z=1000. Use the existing clip as a non-depth-writing overlay; accepted movement, tactical attack and approach get local feedback, with HUD fallback for rejected, hidden, strategic or unavailable art. Owned holder cards now release a single stable unit ID, preserve the existing release-all operation, show health and paginate overflow (left/right on page card), using current ownership/visibility and deterministic placement preflight. Page navigation and release gestures are project adaptations; original UIHolder geometry is verified, engine dispatch is not. F8 records center layer mode, sprites and memory. 320/320 Python tests passed in 37 suites; 10 new NUnit cases authored, not executed. Unity/.NET/shader compilation, paired runtime comparison and 20k benchmark remain unavailable. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked. No acceptance gate closed.

Regenerate `architecture-as` and `architecture-w` using `py -3 tools/manage-ck-local-art.py update --source "$ck" --pack architecture-as --pack architecture-w`. Ctrl+F9 toggles the new visual preview. See `docs/ck/CK-0.6.7.16.24_NATIVE_ARCHITECTURE_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.24_NATIVE_ARCHITECTURE_EVIDENCE.json`.


## Native World Graphics & Environment Completion (0.6.7.16.23)

Core Classic priority: T02/T03/T04 and E05 advance. Export 43 seasonal vegetation aliases (258 source crops; 108 spring, 114 autumn, 36 winter) with verified source origins and independent static shadows. Shift+F12 toggles a presentation-only preview using the 3460 ms sum of XML durations, six physical rows and a provisional padded ping-pong order; the conflicting 6200 ms declaration remains unresolved. Atlas loads on first activation (16 MiB spring/autumn, 4 MiB winter), then retains it until match disposal; old packs use static art. Remembered and reduced-motion objects use row zero, unexplored objects are not submitted. Shift+F12 also enables the source Watersteps clip (4x8, 800 ms) at visible shallow-water cells within 250 mm of observed moving land units; 400 ms staggered probe interval, fixed 512-event capacity, no navigation changes. Shift+F11 toggles conservative fog edge shading: manual bilinear alpha never below the authoritative point sample, neighbor chunk coverage and no change to simulation visibility. Existing F11/F12 and Ctrl+F12 behavior retained. 258 vegetation crops and 32 Watersteps frames checked against source evidence; all 30 earlier atlas and descriptor files byte-identical. No building layer changes, native water wave algorithm, new ship reflections, or exact CK fog blend claimed. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked. 319/319 Python tests passed in 37 suites; 15 additional NUnit test cases authored, not executed. Source verification: 258/258 seasonal vegetation crops (including 43 row-zero/static matches), 32/32 Watersteps crops, and 30/30 previous atlas/descriptor files identical to a clean 0.6.7.16.22 export. Unity/.NET/shader compilation and live captures unavailable.

Regenerate the three seasonal decoration packs with `py -3 tools/manage-ck-local-art.py update --source "$ck" --pack native-decor-spring --pack native-decor-autumn --pack native-decor-winter`. See `docs/ck/CK-0.6.7.16.23_NATIVE_WORLD_GRAPHICS_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.23_NATIVE_WORLD_GRAPHICS_EVIDENCE.json`.

## Native Visual & Interface Completion (0.6.7.16.22)

Core Classic priority: H02/H04/H06 advance. Restore source settlement value0–3 rows (population, gold, food, loyalty), source Wagon value2/value3 cargo rows, and actual selected local inventories rather than unrelated home stocks. Render bounded read-only holder portraits and the selected service's queue head with count and remaining time; do not reveal foreign or remembered inventories. Owner-validated occupant accessor preserves simulation identity. Use source main portrait, holder and right-edge frames plus the health icon, retaining older-frame fallbacks; crop native 1600px strips at the reference pixel scale, stretching only beyond their source width. M opens a fixed right-hand minimap derived from the 273x292 source dialog and 256x256 client, with close button, camera dragging, input interception and shared fog-filtered map texture; embedded view remains available. Authored maps use a 256px maximum texture (generated maps 96px), a seasonal palette from decoded terrain VQ mean colors, and skip redundant refreshes while the tick/fog revision is unchanged (4Hz cap). Source minimap.pak has an unresolved LZSS container; palette and fixed positioning are explicit adaptations, not a decoded native minimap. Source audit verified nine class records, two infobar layouts, 48 seasonal terrain records (45 runtime colors; invalid terrain neutral), and seven new HUD textures; 445 previous textures byte-identical (452 total, within runtime limits). 316/316 Python tests in 37 suites; 16 additional NUnit cases authored and one existing garrison case strengthened, not executed. No Unity/.NET/shader compilation, visual capture or 20k benchmark. No vegetation, water animation, world fog blend or building sprite changes. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred and Remastered HD blocked.

Regenerate `hud` only with `py -3 tools/manage-ck-local-art.py update --source "$ck" --pack hud`. See `docs/ck/CK-0.6.7.16.22_NATIVE_INTERFACE_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.22_NATIVE_INTERFACE_EVIDENCE.json`.

## Native Logistics, Settlement & Visual Completion (0.6.7.16.21)

Core Classic priority: A04/A05, H01/H02/H05 advance. The stable Wagon class now uses concrete Trader statistics (400 HP, speed 80, radius 40), retaining the base class reference row and existing Trader art. Right-click a visible non-hostile central building with a cargo-only selection to deliver its actual balances; ordinary eligible units enter a valid holder by default, after capture/attack and explicit targeting have been resolved. Contextual deliveries preserve independent gold/food capacity limits and retire a carrier only after a nonzero transfer leaves both balances empty. Authored land cargo chooses a currently free statically connected access cell, and authored land/boat deliveries require the destination navigation cell rather than a coarse radius. Tribute preflight and AI food-source selection use connected approaches; AI can deliver either or both balances. Source audit verified 20 records, four load commands (250/1000), four holder capacities, the 100-resource tribute threshold and three supply scripts. 310/310 Python tests in 36 suites; five new NUnit cases authored and one existing native fixture strengthened, not executed. Exact native loading internals, single-resource carrier representation, ally holder access, selection radius, source dispatch concurrency, dynamic gate routes and original runtime behavior remain open. No Unity/.NET/shader compilation, visual capture or 20k benchmark. No art regeneration required; map admission unchanged (8 strict, 6 experimental, 8 blocked). Adventure deferred and Remastered HD blocked.

No local art refresh needed with a current Fidelity pack. See `docs/ck/CK-0.6.7.16.21_NATIVE_LOGISTICS_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.21_NATIVE_LOGISTICS_EVIDENCE.json`.

## Native Economy, Recruitment, Squads & Inventory (0.6.7.16.20)

Core Classic priority: A05, U01/U02, H02/H03/H05 advance. Ordinary eligible units now use the same four visible inventory slots as heroes, with pickup, use, drop and owner-validated transfer; cursed/passive restrictions and connected approaches are enforced. Rye Spikes distributes to its holder, then military, then peaceful recipients in stable ID order. Shift recruitment queues five barracks recruits with per-order resource/population/queue validation and a queue-head progress display. Native village recruitment reuses four civilian art variants with deterministic selection, source group spacing and a village-center service anchor. Population arrivals are not deaths; zero-population holders reject population settlement pending their alternate source behavior. Retired units release live visual aliases while actual casualties retain their source model. Hero training expands to eligible roster members even when the commander is capped, and training sprites face their partner. Source audit: 20 recruitment commands, 18 managed classes, four visible ordinary inventory slots, four peasant variants and source constants verified. 308/308 Python tests in 35 suites; 14 additional NUnit cases authored and two existing cases strengthened, not executed. No Unity/.NET/shader compilation, live comparison or 20k benchmark. No art regeneration required; map admission unchanged (8 strict, 6 experimental, 8 blocked). Adventure deferred and Remastered HD blocked.

No local art refresh needed with a current Fidelity pack. See `docs/ck/CK-0.6.7.16.20_NATIVE_ECONOMY_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.20_NATIVE_ECONOMY_EVIDENCE.json`.

## Native Combat, Movement & Visual Completion (0.6.7.16.19)

Core Classic priority: A04/A05, U02/U04 and E01/E03 advance. Catapults now turn before the first shot of an order/automatic target, play the existing 504 ms body/shadow rotation in either direction, and commit the stone at the 300 ms action marker in the 2234 ms attack clip; shot action processing runs per tick. Explicit commands aim the first turn toward the selected point, while automatic fire uses the scattered point as in the source script. Shortest 45-degree world turn steps, ceil-to-tick timing, a full-clip minimum fire interval, cancellation of unlaunched stones and projected-column fallback are explicit implementation policies. Already launched stones retain their fixed impact. Building assaults now stop at effective range, use each class's attack period/action marker, face the structure, and do not simultaneously attack a unit; authored approach cells must be statically connected, with retry of dynamically blocked approaches. Native catapult crew orders reject disconnected approaches and require arrival in a reachable entry cell. 16/16 aligned rotation endpoints uniquely match the expected idle columns (similarity ranking, not pixel equality); 24 baseline class and 13 hero timing records, 3 catapult scripts and 3 clip timings checked. 304/304 Python tests in 34 suites; 23 additional NUnit cases authored, not executed. No Unity/.NET/shader compilation, live comparison or 20k benchmark. No art regeneration required; map admission unchanged (8 strict, 6 experimental, 8 blocked). Adventure deferred and Remastered HD blocked.

No local art refresh needed with a current Fidelity pack. See `docs/ck/CK-0.6.7.16.19_NATIVE_COMBAT_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.19_NATIVE_COMBAT_EVIDENCE.json`.

## Classic Mechanics & Native Hero Interface (0.6.7.16.18)

Core Classic priority: H02/U01 and E01/E04/A05 advance. Restore 13 individual source portraits (65x76) and 23 class display names, including ten aliases with shared art but distinct names; preserve generated hero names and older national portraits as fallback. Keltill and Larax use explicit 500-unit sight instead of the generic 600, consistently in authored fog, tactical search and hero combat reposition. Native world distances now share the 64-source-units-per-meter conversion for catapult scatter/splash, approach, melee guard and ritual radii; generated-world distances remain unchanged. Mist uses the declared 1500 ms loop cadence and a provisional 3000 ms first pulse after the one-shot intro; exact PlayAnim blocking and native damage selection remain unknown. Hide preserves a distant squad member while its own commander remains concealed in the same ritual and in range. 13/13 new HUD PNGs independently matched to source; all 111 existing Fidelity HUD PNGs are byte-identical. 300/300 Python tests in 33 suites; 36 additional NUnit cases authored, not executed. No Unity/.NET/shader compilation or runtime acceptance. Map admission unchanged: 8 strict, 6 experimental, 8 blocked. No Adventure or HD work.

Refresh only the changed local Fidelity package with `py -3 tools/manage-ck-local-art.py update --source "$ck" --pack fidelity`.
See `docs/ck/CK-0.6.7.16.18_CLASSIC_MECHANICS_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.18_CLASSIC_MECHANICS_EVIDENCE.json`.

## Native Scenario, AI & Navigation Completion (0.6.7.16.17)

A01/A02/A04/A05 advance: explicit computer-only fortress preview admits one additional metadata candidate, Battle for Stonehenge (five selectable slots, source owner 8, 577 explicitly owned object records). Sparse source relation rows retain source identities; the five humans are grouped against the computer only with explicit team, layout and computer switches. The raw Gaul declaration conflicts with the Roman fortress and source scenario description; computer preview uses the fortress nation for recruitment, not proven native semantics. Eight strict candidates remain; 14 with all opt-ins, eight blocked. Immutable four-neighbour static component labels reuse the navigation queue, at most four additional bytes per cell; capture and AI sweep destinations reject disconnected approaches, multi-selection accepts reachable members, and opt-in garrison entries choose a connected declared point and reroute when blocked. Independent source audit: 22 maps, 2479 land regions, 735 economic anchors, nine with multiple approach regions, eight without any approach, 628 connected to at least one free declared local start (36/113 start points blocked). This is static geometry, not a dynamic route or gameplay result. 295/295 Python tests across 32 suites; five new NUnit cases authored, not run. No Unity/.NET/shader compilation, native engine AI interpretation, live route proof or 20k benchmark. No art regeneration required.

See `docs/ck/CK-0.6.7.16.17_NATIVE_SCENARIO_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.17_NATIVE_SCENARIO_EVIDENCE.json`.

## Native Gameplay Completion (0.6.7.16.16)

A01–A05 advance: 735/735 authored economic sites have complete, consistent inventory and capacity metadata across all 22 maps. Natural growth uses the authored target, separate stock capacities are applied across production, transfer, tribute, services and rituals; generated defaults preserved. Custom Map reports capacity coverage and blocked centers. Source capture uses a provisional free approach within 250 source units (3906 mm), separate capture intent, blocked-target reroute and AI geometric preflight; 623 blocked centers, 615 with a local free approach, 8 without. Reciprocal caves use indexed candidates; skip unsupported native gate polling. 13 opt-in candidates unchanged (8 strict, 9 blocked); no new source owner/race/AI interpretation. 290/290 Python tests in 31 suites, 9 new NUnit cases authored, not run. No Unity/.NET compilation, route proof, native engine parity, 20k benchmark or runtime acceptance. No art regeneration required.

See `docs/ck/CK-0.6.7.16.16_NATIVE_GAMEPLAY_CHECKPOINT.md` and `docs/ck/CK-0.6.7.16.16_NATIVE_GAMEPLAY_EVIDENCE.json`.

## Native Units, Projectiles & Combat Continuation (0.6.7.16.15)

U01/U02/U03/U04/E02/E06 advance: 11 authored hero identities (including Keltill and Larax), four native poses and matched shadows; preserve authored aliases and representative fallback. 32 placed heroes on five original scenarios audited. Catapult turn left/right gallery uses 7x8 physical grid, 504 ms, shared source with reversed row order for right; runtime turn scheduling remains open. Unit casualty presentation retention raised to 15 seconds for 14234 ms source death clips, bounded at 4096 with dropped-event diagnostics; old fog-hidden known corpses are retained until expiry without rendering through fog. Ordinary arrow fallback uses available variants without replacing fire arrows. Independent supplemental hero cache caps 240 MiB body and 144 MiB shadow; map audit peak 228 MiB body and 35.5 MiB R8 shadow (142 MiB RGBA fallback), not a whole-match GPU benchmark. 7280 body and 7280 shadow crops and origins matched; 255 previous textures unchanged. Full pack verifier: 124 body atlases/15278 frames, 110 shadow atlases/16380 frames, 111 HUD textures. 285/285 Python tests in 30 suites, 40 new NUnit cases authored, not executed. No Unity/.NET/shader or runtime acceptance result. No admission changes or gameplay projectile trajectory changes; exact hero portraits, source turn scheduling, death/flight timing, blends and dense-battle performance remain open. No acceptance gate closed.

Update the local Fidelity pack. See `docs/ck/CK-0.6.7.16.15_NATIVE_UNITS_CHECKPOINT.md`.

## Native Combat Effects & Environmental Feedback (0.6.7.16.14)

U02/U03/U04/U05 and E03–E06 advance: source-backed Wrath of Jupiter Lightning3 at committed targets (including lethal hits); matched Catapult idle/build/fire body and shadow clips; destruction event captured once, with owner, position and heading, in a four-second bounded presentation history. Ctrl+F12 opt-in combat preview adds catapult destruction, impact fire/smoke and building-health feedback (75% smoke, 50% fire); default off, reduced-effects/fog guarded. Physical destruction grid 10x8 per layer contradicts declared 7x1; 550 ms preview is provisional. Normal/clouds draw modes known, exact blend equations unresolved. 272/272 effect and 414/414 catapult body/shadow source crops and origins matched; prior 384 files unchanged except manifest (247 textures unchanged). Full Fidelity pack independently verified: 79 body atlases/7998 frames, 65 shadow atlases/9100 frames, 111 HUD textures. 280/280 Python tests in 30 suites; 32 new NUnit cases authored, not executed. No Unity/.NET/shader or runtime acceptance result. U01/U06/E01/E02 unchanged; U02/U03/U04/U05/E03–E06 remain partial; no acceptance closure. Original launch/flight timing, native ambient triggers, turn grids and destruction cadence remain open.

Update the local Fidelity pack. See `docs/ck/CK-0.6.7.16.14_NATIVE_COMBAT_EFFECTS_CHECKPOINT.md`.

## Native Vegetation, Water & Atmospheric Effects (0.6.7.16.13)

T04/E advance: render one visible Mist cloud per active ritual using Fog1 once (1500 ms) then Fog2 looping (1500 ms); simulation-tick timing, reduced-effects suppression, local-art fallback and F8 mistSprites. Original cloud blend is not established; gameplay damage/toll and fog-of-war are unchanged. T03 source audit: 43 seasonal aliases resolve to 28 unique entities; each has six stored RLE rows but eleven declared ping-pong rows, 13 positive durations totaling 3460 ms versus 6200 ms declared. 168/168 composed raw rows and origins independently checked, 28 local-only diagnostic atlases; no vegetation runtime cadence inferred. T02: 32 Watersteps source crops (4 rows × 8 directions, 800 ms) and 30 Fog crops independently matched to existing Fidelity assets; comparison gallery now previews full Mist sequence and expires Watersteps after one shot. No script reference establishes the Watersteps engine trigger; no water navigation, shader cadence, terrain seam or fog-of-war changes. 276/276 Python tests in 30 suites; ten new NUnit cases authored, not run. C03 historical offline completion retained; all 36 runtime acceptance gates remain open.

See `docs/ck/CK-0.6.7.16.13_NATIVE_ANIMATION_CHECKPOINT.md`. Existing Fidelity assets are reused. Optional diagnostic vegetation atlases are generated locally with `tools/inspect-ck-native-animation.py`.

## Native Environment & Animation Continuation (0.6.7.16.12)

T03 advance: separate native wreck hull/sail, reflection and shadow animation layers for all three variants (five frames, 200 ms each, 1000 ms cycle). Schema 12 optional atlas, 45 crops per season; 135/135 crops and anchors checked, all 24 previous atlas/descriptor files byte-identical. Additional 16 MiB atlas loaded only on authored wreck maps; static fallback for old packs, frozen remembered/reduced motion, hidden unexplored. F8 records actual pack and visible wreck count. 15 wrecks across four of 22 source scenarios. T01/T02/T04 evidence: 43 seasonal tree/crop timing mismatches; source Mist/Fogs share clouds art; Watersteps duration confirmed but trigger unresolved. No speculative water, terrain or fog change. 270/270 Python tests in 29 suites; 15 additional NUnit cases authored, not run. C03 historical offline completion retained, no runtime acceptance gate closed.

See `docs/ck/CK-0.6.7.16.12_NATIVE_ENVIRONMENT_CHECKPOINT.md`. Regenerate the three `native-decor-*` packs. No other local art packs require regeneration.

## Native Terrain & Environment (0.6.7.16.11)

T01–T04 advance: audit all 56 original masks (224/224 corner polarity checks; rectangular edges disagree), add an opt-in F12 continuous-edge normalized blend, off by default. Correct Roman-road shore classification; 22 maps / 1,724,950 interior patches audited, 26 additional shallow-land patches (33,376 total), no pathfinding or collision changes. Expand the local decoration motion atlas to 31 frames per season, including seven oak-stump rows at 200 ms (1400 ms cycle); accept old 24-row schema and freeze reduced/remembered motion. All 93 motion crops verified against source; 72 prior crops identical, 18 static/shadow/fish files byte-identical. 195 bodies, 125 shadows and zero unsupported selected variants per season. Capture actual weather, daylight, wind and preview flags separately from configured mode; source Fogs/Watersteps declarations audited, no unsupported native weather or fog equation inferred. 269/269 Python tests in 29 suites; 13 additional NUnit cases authored, not run. C03 historical offline completion retained, changed native-decor exports reverified. All 36 runtime acceptance gates remain open.

See `docs/ck/CK-0.6.7.16.11_NATIVE_ENVIRONMENT_CHECKPOINT.md`. Update `native-decor-spring`, `native-decor-autumn` and `native-decor-winter` for the expanded motion atlas. F12 toggles a diagnostic candidate for continuous terrain transitions on authored maps; F8 records its status and actual environment settings. The default terrain blend remains unchanged apart from the corrected opt-in shore classification. No other local art packs require regeneration.

## Native Command Layout & Input (0.6.7.16.10)

H01/H02/H05/H06 advance: implement original nine-slot empty-menu order and 51×51 reference geometry with 20px gaps for both factions. Diplomacy, frontend menu and overview use existing actions; six unsupported menu actions remain disabled, and the overview is a project adaptation of the Minimap button. Direct hero formation page preserves source line/block/horse-wings declaration order, with ranged wings retained as an explicit project adaptation. Cancel local targeting through the source cancel icon or Escape without clearing authoritative queued orders; guard pointer release against page/context changes. Stonehenge no longer advertises home recruitment. Preserve ordered source command attributes and 243 child rules for all 150 declarations. 445 HUD textures decoded and hashed, all 397 previous textures byte-identical; independent Fidelity verifier passed (75 body / 61 shadow atlases, 111 HUD textures). 264/264 Python tests in 28 suites; 14 new NUnit cases authored, not run. C03 historical offline completion retained, changed HUD/Fidelity exports reverified. All 36 runtime acceptance gates remain open.

See `docs/ck/CK-0.6.7.16.10_NATIVE_COMMAND_CHECKPOINT.md`. Regenerate local `hud` and `fidelity` packs before testing. In local Classic HUD with no selection, select a settlement to recruit; Escape cancels targeting before opening the pause menu. F10 opens the frontend menu in that context (Ctrl+F10 retains shore preview).

## Native Context Panels & Authoritative HUD (0.6.7.16.9)

H01–H06 advance: audit both nine-slot empty menus, all 150 command declarations and 286 class contexts (26 value-row declarations, 17 classes with 70 default-command blocks / 122 command entries). Preserve declared order and source attributes without inventing class-inheritance or dispatch semantics. Shared command availability for render and pointer dispatch; source inventory geometry, separate commander and roster health, four combat values from the authoritative equipped attack/defense band, owned recruitment queues, debt, loyalty and holder summaries; visible Teuton camp markers. Five new source stat textures (397/397 decoded and hashed; 392 previous images byte-identical), clean Fidelity export verified (75 body / 61 shadow atlases). Source MinimapEmptyColor is documented, not assigned an unproven runtime role. 263/263 Python tests across 28 suites; ten new NUnit cases authored, not run. C03 historical full offline verification retained; changed HUD/Fidelity exports reverified. All 36 runtime acceptance gates remain open.

See `docs/ck/CK-0.6.7.16.9_NATIVE_HUD_CHECKPOINT.md`.

## Camera Interaction & Contextual HUD (0.6.7.16.8)

C01/C02/H01/H02/H04/H06 advance: revalidated historical Riverside source hash and three exact building anchors (all four height samples per anchor), six decoration offsets and fixed-model maximum residual 0.542 px Y / 0 px X. Multi-span original calibration rejects conflicting or mirrored annotations without overwriting existing profiles. Re-anchor wheel retargeting on the visible ground point and retain unclamped density through temporary resize limits in tactical/overview modes; new explicit wheel input replaces the resize reference. Minimap clips the actual convex ground-plane footprint and uses exact world aspect for drawing and click mapping. Contextual button press snapshots semantic context and selected IDs; release after context change is cancelled, unused roster slots and non-classic no-op page switch are hidden. Source minimap colors, exact contextual arrangement and original runtime feel remain open. 261/261 Python tests across 28 suites; 12 new NUnit cases authored, not run. C03 offline complete from the previous release, no exporter changes or regeneration required. All 36 runtime acceptance gates remain open.

See `docs/ck/CK-0.6.7.16.8_CAMERA_HUD_CHECKPOINT.md`.


## Local Art Pipeline Offline Completion (0.6.7.16.7)

C03 offline pipeline complete: all 25 packs clean-exported from the original source, 2,108 files / 152,649,463 bytes independently inventoried, all 1,000 PNGs verified and decoded, source SHA-256 checked, independent maps/fidelity verifiers passed. Add aggregate verification reports, deep decoding, exclusive verify/update lock and source-change detection. C02: preserve calibrated tactical density on viewport resize (including saved strategic return pose), cancel stale pointer capture. Two synthetic PlayMode loader lifecycle fixtures and three camera NUnit cases authored, not executed. 256/256 Python tests across 28 suites. No exporter signatures changed, no art regeneration required for already-current packs. C03 implementation and offline verification complete; runtime loading/fallback gate, C01/C02 paired calibration and all 36 visual acceptance gates remain open.

```powershell
# Set $ck to the actual original Celtic Kings installation first.
py -3 tools/manage-ck-local-art.py update --source "$ck" --include-experimental
py -3 tools/manage-ck-local-art.py verify --source "$ck" --include-experimental --deep --report TestResults/local-art-verification.json
```

See `docs/ck/CK-0.6.7.16.7_LOCAL_ART_PIPELINE.md`. The report is local integrity evidence, not proof of native visual or runtime parity.

## Native Layout & Collision Ownership (0.6.7.16.6)

A02/A04/A05 and 0.6.6 advance: retain eight strict authored preview candidates, plus three existing team candidates and two new opt-in layout candidates (North and South, The cross shaped islands). Preserve source architecture and player nation separately; allow an object-scoped owner-independent Stonehenge only under the narrow empty Computer-container rule. Nine scenarios remain blocked. Add independent opt-in parsing of bounded score/time victory rules; existing scoring is provisional and no additional victory-dependent map is admitted. Separate generated wall/gate collision claims from debug obstacles; add exact-union checked permanent/dynamic decomposition API, not activated for imported static masks. No native static bit cleared. Use authored source item distances (GiveDistance 25, BoarToothUseRadius 400) and revalidate pending interactions. Native starter armies, AI, holder GUI and static mask attribution remain open. 249/249 Python tests in 28 suites; 19 new NUnit cases unexecuted. All 36 acceptance gates remain open. See `docs/ck/CK-0.6.7.16.6_NATIVE_LAYOUT_AND_COLLISIONS.md`. No art regeneration required for this update.

## Runtime Actions & Native HUD Preview (0.6.7.16.5)

Connect arrived ritual casters and uncontested Viking capture to source clip/shadow pairs. Export 11 original AAF bitmap fonts locally and offer independent opt-in title-font and cursor previews (not exact APF/IDC bindings). The standard UI remains the default; non-ASCII labels fall back to Unicode. Close Unity and update `hud` and `fidelity` through Local Art Manager; the latter shares the HUD exporter dependency. See `docs/ck/CK-0.6.7.16.5_RUNTIME_VISUAL_BACKLOG.md`. No runtime or visual acceptance claimed.

## Native Item Presentation & Visual Backlog (0.6.7.16.4)

Source-backed inventory slot frames, paginated ground-item selection, closed leather bag presentation, ten extra unit gallery clips with shadows, optional animated wells/fountain, and two decoded standalone cursor samples. Update `hud`, `fidelity`, and all three `native-decor-*` packs through Local Art Manager while Unity is closed. Source cursor bindings, font metrics, vegetation ping-pong and native ambient emission remain open. See `docs/ck/CK-0.6.7.16.4_VISUAL_BACKLOG.md`. No new Unity acceptance.

## Native Shore, Source Scale & Collision Claims (0.6.7.16.3)

Authored natural-shore boarding/unloading, source slot colors, authored catalog speed/range calibration and conservative collision-claim audit. No local art regeneration required for this update. See `docs/ck/CK-0.6.7.16.3_NATIVE_SHORE_AND_COLLISIONS.md`. Native starter armies, exact AI/diplomacy, static destruction and eleven blocked maps remain open; no new runtime acceptance.

## Native Teams, Logistics & Item Holders (0.6.7.16.2)

Eight strict authored map previews plus three opt-in experimental team scenarios. Native cargo uses admitted land/water access; new Witch hut and Chest support. Close Unity and regenerate only the three `native-decor-*` packs, using the Local Art Manager and your current `$ck` source path. See `docs/ck/CK-0.6.7.16.2_NATIVE_BACKLOG.md` for exact commands, test scope and limitations. Original diplomacy flags, engine-created armies, AI scripts, static collision removal and final acceptance remain open.

## Repository version hotfix (0.6.7.16.1 Hotfix 2)

`VERSION` supports extended dotted numeric releases such as `0.6.7.16.1`; it is not a CLR assembly version. After applying the hotfix, allow Unity to recompile and reopen Age of Conquest / Open Main Menu. No local art regeneration is required.

## Unity regression hotfix (0.6.7.16.1 Hotfix 1)

Fixed pixel-projection fixtures and explicit expectations for deterministic, non-fatal map-quality diagnostics. No local art regeneration is required for this hotfix. Close Unity and rerun `py -3 tools/run-classic-acceptance.py --tests-only`. If failures remain, provide the complete `unity-test-diagnostics.json` from the new result directory rather than the runner's first-failure summary.

## Classic Landmark & Interaction Backlog (0.6.7.16.1)

Resume unfinished Classic gameplay and authored-world tasks. Multiple Stonehenge, native cave/ruin access, source landmark graphics and authored minimap terrain are implemented as development candidates. All visual and gameplay acceptance gates remain open. Update only the local fidelity pack after applying the patch (close Unity first):

```powershell
py -3 tools/manage-ck-local-art.py update --source "$ck" --pack fidelity
py -3 tools/manage-ck-local-art.py verify --source "$ck" --include-experimental
py -3 tools/run-classic-acceptance.py --tests-only
```

See `docs/ck/CK-0.6.7.16.1_LANDMARK_BACKLOG_CHECKPOINT.md`. The previous 0.6.7.16 diagnostics and owner measurements remain historical evidence, not acceptance for this candidate.

## Complete Visual Acceptance (0.6.7.16, open)

**Hotfix 2 — targeted regression.** Close Unity, then run `py -3 tools/run-classic-acceptance.py --tests-only` to rerun the managed tests, player launcher tests and both Unity test modes without repeating the simulation benchmarks. The result directory includes `summary.json`, managed/launcher logs and `unity-test-diagnostics.json` (when the Unity launcher runs), with full NUnit failures and stack traces. This is not a replacement for `--final`. If XML is absent, supply the relevant `unity/EditMode.log` or `unity/PlayMode.log`. No art regeneration is required.


This checkpoint fixes the Fidelity Lab authored zoom/profile mismatch, records authored map and owner identity in F8 schema-4 captures, adds hashed CSV benchmark metadata, and introduces a 45-case visual/lifecycle review (22 authored maps, 17 thematic groups, six lifecycle checks). It is not a visual parity certification. The owner supplied a 25/25 source-checked local art verification for 0.6.7.15; seven available packs were independently reverified unchanged. No art regeneration is required for this source batch.

```powershell
dotnet test Developer/AgeOfConquest.Dev.sln -c Release
py -3 tools/run-classic-acceptance.py --final
py -3 tools/review-classic-visual.py --output TestResults/visual-0.6.7.16-draft.json
```

See `docs/ck/CK-0.6.7.16_VISUAL_ACCEPTANCE_CHECKPOINT.md` for matched original/candidate observations, F8, benchmark import and lifecycle checks. 226 Python tests passed. The managed/Unity runner was blocked here; actual runtime, visual, performance and final acceptance remain open.


## Camera Calibration & Complete Local Art Pipeline (0.6.7.15, candidate)

The central local art manager covers 25 runtime packs (21 standard, four experimental). It detects missing, unmanaged, stale, invalid and modified outputs, verifies complete inventories, and stages updates with previous packs retained locally. Existing runtime loaders and camera profile files remain unchanged on disk until explicitly updated. Measured camera profiles now use the current startup viewport height and support the authored zoom range. No new paired screenshot or Unity acceptance is claimed. Next: 0.6.7.16 Complete Visual Acceptance. See `docs/ck/CK-0.6.7.15_CAMERA_PIPELINE_CHECKPOINT.md`.

```powershell
$ck = "D:\Steam\steamapps\common\CK_RageOfWar"
py -3 -m pip install -r requirements.txt
py -3 tools/manage-ck-local-art.py status --source "$ck" --include-experimental
py -3 tools/manage-ck-local-art.py update --source "$ck" --include-experimental
py -3 tools/manage-ck-local-art.py verify --source "$ck" --include-experimental
```

Use `--pack hud --pack fidelity` for targeted updates; omit `--include-experimental` for standard packs. Existing unmanaged outputs are backed up on the first explicit update, not silently trusted. Original art is not distributed.

## Terrain, Water, Vegetation & Environment (0.6.7.14, candidate)

The terrain lab now includes 96 patches covering every source layer ID and additional shoreline combinations. The authored renderer exposes an optional shallow-water transition wave band (F10) and a raw source light visualization (F11), separate from F9 candidate lighting. The optional seasonal native-decor pack adds a separate 80-frame fish animation atlas; regenerate only native-decor packs to activate it. Previous static artwork and other local packs remain compatible. Fish movement, native shoreline cadence and compositing, vegetation timing, and full lighting parity remain open. See `docs/ck/CK-0.6.7.14_ENVIRONMENT_CHECKPOINT.md`. Next implementation: 0.6.7.15 Camera Calibration & Complete Local Art Pipeline.

## Native Contextual HUD & Input (0.6.7.13, candidate)

Local HUD export now contains 375 source textures, including selected infobar artwork, health frames, structure and Teuton portraits, town action and ritual states. The retained HUD uses source selection coordinates and full-size command artwork where available, with a delayed tooltip and text fallback. The fog-filtered minimap supports camera click/drag and a conservative viewport indicator; no world order is generated. Regenerate only `LocalClassicArt/hud`; earlier packs remain compatible. Source font/cursor binding, exact context layout, original minimap projection and Unity acceptance are open. See `docs/ck/CK-0.6.7.13_HUD_CHECKPOINT.md`. Next implementation: 0.6.7.14 Terrain, Water, Vegetation & Environment.

## Native Combat & World Effects (0.6.7.12, candidate)

Optional local fidelity art now includes 22 additional original effect clips and the matching Gule ground shadow. Seven one-shot feedback types connect to existing combat, item and magic actions through a bounded presentation history. Source ranged building attacks use Fire_Arrow; ordinary variant selection and the 10/11-tick cosmetic lifetimes are not measured native flight. Type-5 RGB555 samples are decoded, but additive blending is a provisional preview. Ambient clips are inspectable in the comparison gallery; native triggers remain open. Regenerate only the local fidelity pack, then verify it using `tools/verify-ck-fidelity-art.py`. See `docs/ck/CK-0.6.7.12_EFFECT_CHECKPOINT.md`. The next independent implementation batch is 0.6.7.13 (HUD/input).

## Unit Animations, Palettes & Shadows (0.6.7.11, candidate)

Native civilian identity, the Teuton rider alias, four mage action clips, recovered compact death shadows, actual field casualty events and synchronized ship reflection timelines are authored. Original palette ramp and full runtime fidelity remain open. Regenerate local shadows and fidelity packs using the checkpoint instructions. See `docs/ck/CK-0.6.7.11_UNIT_CHECKPOINT.md`.

Independent original Windows x64 RTS/RPG, a spiritual successor to Celtic Kings: Rage of War with classic strategic perspective, original assets and a 20,000-active-unit gameplay target. Single-player first.
The name is provisional, not cleared for commercial use. No Imperivm code, art, executables or assets are included.

## Native Map Closeout & Naval Object Foundations (0.6.7.10.11, candidate)

The shared, strict local elimination metadata review now admits separately labeled development previews for all eight eligible original maps, including local source-slot selection. Normal Custom Map Start remains disabled. Optional identity-checked water/port candidates add a separate fine source water grid, exact berth endpoints and existing ship movement/building integration; cargo creation remains disabled for authored matches. Ordinary neutral item holders can import complete supported inventories, authored initial unit facing is retained for initial rendering, and an optional first-frame fish visual is visible only in current fog visibility. Original starting-army creation, non-default diplomacy, native AI, fish behavior, static destruction and berth/clearance semantics remain open. The random generator itself is unchanged; 17 source templates and their placement groups were audited. Next implementation batch: 0.6.7.11 Unit Animations, Palettes & Shadows, with map acceptance blockers retained. See `docs/ck/CK-0.6.7.10.11_MAP_CHECKPOINT.md`.

## Native Scenario Rules, Object Integration & Map Expansion (0.6.7.10.10, candidate)

The optional native building-access experiment now creates a held barracks recruit directly when no valid exit exists, based on the original BARRACK_TRAIN script. A conservative scenario review checks verified local player metadata, homes, ownership and inventory. Eight of 22 maps meet the reviewed metadata subset; Mountain Battlegrounds joins Riverside as an explicitly limited development preview. Other maps remain disabled for gameplay. The Unity Console reports unbound source classes (including static art). Original AI, starter armies, remaining object subsystems, exact diplomacy, naval routes and static collision destruction remain open. See `docs/ck/CK-0.6.7.10.10_MAP_CHECKPOINT.md`.

## Native Settlement Entrances, Object Lifecycle & Map Admission (0.6.7.10.9, candidate)

A separate Riverside building-access experiment uses local, identity-checked source type-2 point candidates for service recruitment and garrison entry/exit. Source pass bits remain immutable. Authored garrison release preflights every occupant before capture; missing free exits defer release. 1,149 buildings on 22 maps were audited; 832 have at least one candidate. Exact native point semantics and broader map admission remain open. See `docs/ck/CK-0.6.7.10.9_MAP_CHECKPOINT.md`.

## Native Gate States & Authored World Navigation (0.6.7.10.8, candidate)

A separately admitted Riverside experiment connects source-derived candidate gate panels to reference-counted fine navigation. It validates complete local candidate identity and free land, defers closure around occupied cells, retains original static pass bits, and uses the existing gate policies and layered renderer. All 423 gate records across 22 maps have geometric candidates, not proven native panel geometry. Generate the local pack with `tools/inspect-ck-native-gates.py`; the baseline preview and Random Map are unchanged. See `docs/ck/CK-0.6.7.10.8_MAP_CHECKPOINT.md`. Native entrances/exits, static destruction and runtime acceptance remain open.

## Native Fortifications, Navigation & Scenario Integration (0.6.7.10.7, candidate)

A source-measured fortification mask projection and optional local Custom Map diagnostic compare original wall, gate and tower masks against map pass bits. The navigation grid now supports atomic reference-counted multi-cell obstacle ownership without removing static terrain or other owners. Riverside validates explicit scenario declarations and initializes its camera from the original player start. Authored gate controls remain disabled until dynamic panel ownership and route transitions are verified; generated maps retain their existing behavior. See `docs/ck/CK-0.6.7.10.7_MAP_CHECKPOINT.md` for source audit, local export and limitations.

## Native Terrain, Decoration & Architecture Completion (0.6.7.10.6, candidate)

The local decoration exporter now handles observed RGB555 RLE2 direct-color frames, recovering all 33 formerly unsupported variants in each of the three seasonal catalogs. Authored terrain preserves all 16 original layer identifiers, including Ground 2. F9 toggles an experimental source-light visualization, off by default; F8 records its state. Source fortification footprints and map metadata are audited by `tools/inspect-ck-native-footprints.py`, without altering navigation. Rebuild local decoration packs to see new art; original files remain local only. See `docs/ck/CK-0.6.7.10.6_VISUAL_CHECKPOINT.md`. Unity runtime, blend calibration, dynamic gates and scenario execution remain open.

## Native Projection, Settlement Art & Decoration Grid (0.6.7.10.5, candidate)

Authored maps use a screenshot-calibrated projection, source sprite scale, height and texel density, separate from Random Map. Structure labels are contextual by default (F7 diagnostics). Optional seasonal native-decoration packs restore source placements and correct tower/village variants where supported. See `docs/ck/CK-0.6.7.10.5_VISUAL_CHECKPOINT.md` for local import commands, evidence and limitations. Unity runtime acceptance remains open.

## Authored Match & Riverside Development Preview (0.6.7.10.4, candidate)

A separate authored `Match` constructor, source-resolution land mask and terrain renderer now connect the existing native map assembly to the game. Select Riverside in Custom Map and use the explicitly experimental development preview, with the local original terrain and architecture packs installed. Normal Custom Map launch remains disabled. No random starter armies or generated sites substitute for source records; native scenario rules, gate footprints, additional object classes, scale and actual Unity runtime acceptance remain open. See `docs/ck/CK-0.6.7.10.4_MAP_CHECKPOINT.md`.

## Native World Assembly, Terrain Chunks & Topology (0.6.7.10.3, candidate)

The Custom Map browser now constructs a projected source-backed world snapshot, verifies original player/scenario metadata and exposes native settlement topology and fine/coarse land-mask diagnostics. `NativeWorldAssembly` also provides native-resolution terrain chunk input with explicit height conversion. All 32 wall/gate point definitions match the original sources; no snapped joints or generated replacements. Existing map packs remain compatible.

See [map checkpoint](docs/ck/CK-0.6.7.10.3_MAP_CHECKPOINT.md) and [assembly evidence](docs/ck/CK-0.6.7.10.3_ASSEMBLY_EVIDENCE.json). **Native gameplay start is still disabled**; the actual authored Match, gameplay renderer, dynamic navigation and source calibration remain open.

## Native DIRG Decoding & Source World Preview (0.6.7.10.2, candidate)

The existing local map catalog now supports native terrain-ID previews with original declared player starts, plus raw height, light, pass, transition and decoration views. All six DIRG layers and native object identities are loaded into an immutable source-space snapshot; this is not yet a playable world. Existing map packs do not require reimport. To inspect the verified catalog:

```powershell
py -3 tools/prepare-ck-maps.py --inspect-grids "LocalClassicArt/maps" --report "native-grid-report.json"
```

See [map checkpoint](docs/ck/CK-0.6.7.10.2_MAP_CHECKPOINT.md) and [grid evidence](docs/ck/CK-0.6.7.10.2_GRID_EVIDENCE.json). Custom Map start stays disabled until the native simulation/render/navigation path is ready. Random Map remains unchanged.

## Native Custom Map Catalog & HPFS Import (0.6.7.10.1, candidate)

The strategic-game menu separates `Random Map` (existing playable generator) from `Custom Map (original CK)` (local authored-map browser). Prepare a local catalog from the original installation:

```powershell
py -3 -m pip install -r requirements.txt
py -3 tools/prepare-ck-maps.py --source "D:\Steam\steamapps\common\CK_RageOfWar" --output "LocalClassicArt/maps"
py -3 tools/prepare-ck-maps.py --verify "LocalClassicArt/maps"
```

The importer reconstructs full native map-object and metadata XML, all 16 player records and six native grid payloads. The menu shows map metadata and a schematic native XY position preview, not the original terrain or engine projection. **Custom Map start is intentionally disabled** until the original grid semantics, object assembly and navigation are integrated. The random generator is unchanged. For exact settlement inspection and outstanding scope see [map checkpoint](docs/ck/CK-0.6.7.10.1_MAP_CHECKPOINT.md).

## Classic Settlement Sources, Gate States & Service Layers (0.6.7.10, candidate)

The native `GGate0–7` and `RWallL00–07` classes are actual `CVXGate` subclasses. With the existing layered fortification pack installed, open gates now keep their original outer layers and hide the source middle/bar layer. Motion and the open shadow remain provisional. A bounded local HPFS reference scanner recovers native settlement coordinates and links from readable original skirmish XML records; no uncalibrated map-to-world transform is applied. Optional service atlases render the five service types using independent original layers, correct the Roman tavern source, and retain fallback for older packs. See [visual checkpoint](docs/ck/CK-0.6.7.10_VISUAL_CHECKPOINT.md).

## Classic Projectile Coverage & Structure HUD (0.6.7.9, candidate)

The presentation ring now covers visible tower shots, neutral camp archers, attacks against structures and battleship fire arrows. Native `projectile_class` determines ordinary or fire-arrow artwork; both optional clips load independently. Existing damage, cooldowns and ten-tick cosmetic travel are unchanged. Military structures suppress unrelated recruitment, ports have explicit repair actions and towers show their actual repair cost. See [visual checkpoint](docs/ck/CK-0.6.7.9_VISUAL_CHECKPOINT.md).

## Classic Layered Fortifications & Timed Gate Commands (0.6.7.8, candidate)

Optional schema-4 body-layer atlases preserve 72 independently cropped and sorted wall layers per season, while older composite and silhouette packs remain compatible. The existing wall sample and closed-gate placeholder use separate body layers when available; the projected depth interpretation and native perimeter geometry remain unverified. Temporary gate overrides use the original ten-second script duration and O/C/R hotkeys, without replacing permanent policies. See [visual checkpoint](docs/ck/CK-0.6.7.8_VISUAL_CHECKPOINT.md).

## Classic Runtime Visuals & Audit (0.6.7.7, candidate)

Optional original Arrow1 art is submitted for visible committed bow attacks using bounded, presentation-only history. The 495ms source clip is used over a provisional ten-tick trace; damage still resolves at the original simulation action tick. The directional wall packs now replace the existing independent short-wall sample when matched seasonal art is available; native perimeter geometry and layer occlusion remain open. F8 records actual arrow and wall submissions. See [visual audit](docs/ck/CK-0.6.7.7_VISUAL_AUDIT.md) for export and acceptance instructions.

## Classic Fortification References & Gate Controls (0.6.7.6, candidate)

The optional `--fortifications` mode of `tools/prepare-ck-architecture.py` exports 32 original directional wall cards and 32 matched silhouettes per season into separate `LocalClassicArt/fortifications-as` or `fortifications-w` folders. The architecture comparison gallery shows these variants without changing gameplay geometry. The gate HUD exposes explicit automatic, keep-open and keep-closed policies. See [visual checkpoint](docs/ck/CK-0.6.7.6_VISUAL_CHECKPOINT.md) for export commands and outstanding source limitations.

## Classic Shoreline Transitions & Airborne Shadows (0.6.7.5, candidate)

The local renderer now uses original waves and shore-rock layers already included in the exported terrain packs. A separate world-aligned water mask blends shallow/deep water and shoreline materials without modifying the simulation or geometry. Wave blending and motion are provisional; reduced motion freezes the phase. Bird and siege-stone shadow anchors now remain at surface height. Complete older terrain packs require no re-export for these changes. See [visual checkpoint](docs/ck/CK-0.6.7.5_VISUAL_CHECKPOINT.md).

## Classic Mule, Camp Shadows & Projectile Preview (0.6.7.4, candidate)

The original `Trader` (Mule) is now wired to the Wagon class with directional idle, walk and death clips and matched shadows. Successful cargo consumption no longer produces a corpse. Seasonal architecture shadow atlases append the original camp silhouette; legacy twelve-entry shadow packs remain valid. The unit comparison gallery can inspect the four native 32-direction arrow grids through the gameplay atlas loader; live arrow trajectories remain unresolved. Re-export `fidelity` and `shadows` into fresh local directories to see the new assets. See [visual checkpoint](docs/ck/CK-0.6.7.4_VISUAL_CHECKPOINT.md).

## Classic Projectile Source Art & Neutral Death Presentation (0.6.7.3, candidate)

Export and independently verify the four native 32-direction arrow variants and their matching shadows. The arrow grids are source evidence only until native trajectory and launch timing are established; no new projectile damage is introduced. Neutral Teuton death events now retain their original location, owner, direction and source death timeline for the sprite renderer. Install image-tool dependencies with `py -3 -m pip install -r requirements.txt` (Windows) or `python -m pip install -r requirements.txt`. Export to a fresh folder if upgrading local packs. See [visual checkpoint](docs/ck/CK-0.6.7.3_VISUAL_CHECKPOINT.md).

## Classic Teuton Sprites & Wildlife Combat Presentation (0.6.7.2, candidate)

Optional local fidelity packs now include original directional Teuton archer and raider bodies and matched shadows. Visible field troops use source idle/walk/attack clips and retain label fallback until a sprite is actually submitted. Neutral wolf attacks now sample their original attack clip following the existing strike. Gallery inspection includes both Teuton classes and death clips. Re-export the fidelity pack as described in [the visual checkpoint](docs/ck/CK-0.6.7.2_VISUAL_CHECKPOINT.md). Unity execution and paired visual acceptance remain open.

## Classic Terrain, Water & Map Objects (0.6.7.1, candidate)

Local original water now supports all ten source frames per depth layer, with provisional playback cadence. Extended architecture packs include original Teuton camps and both cave entrances. Existing schema-1 local packs remain supported. Re-export the relevant local packs to use the new art; see [visual checkpoint and upgrade instructions](docs/ck/CK-0.6.7.1_VISUAL_CHECKPOINT.md). Unity and paired visual acceptance remain open.

## Complete Classic Visuals (0.6.7, candidate)

The local Classic HUD now uses source-backed bar and portrait geometry for Gaul and Rome and preserves the minimap aspect ratio. F8 capture schema 3 adds explicit ground-axis distance and HUD rectangle measurements; matching original measurements are still needed. See [visual checkpoint](docs/ck/CK-0.6.7_VISUAL_CHECKPOINT.md). No HD work or Adventure implementation is included.

## Complete Classic Gameplay (0.6.6.7, candidate)

The Classic edition must match the original Celtic Kings: Rage of War within the agreed core scope before any Remastered HD development. The owner deferred Adventure on 2026-12-12 as an optional add-on. Both party-only inn transportation commands remain in the inventory but are not core acceptance gates. Caves, strategic transport, editor, save/load, tutorial and original multiplayer remain in scope. See the [0.6.6.7 gameplay audit](docs/ck/CK-0.6.6.7_GAMEPLAY_AUDIT.md). The active sequence is 0.6.6–0.6.11; see [current roadmap](ROADMAP.md) and [gameplay checkpoint](docs/ck/CK-0.6.6.5_GAMEPLAY_CHECKPOINT.md). Typed attack, moving-unit approach, hero combat reposition, scenario-gated ritual joining and authored cave travel remain partial, not native parity. Melee stand-ground now uses a bounded pursuit radius and returns to its anchor, mages heal in place, peasants can join escort formations, and instant tavern services are separated from timed jobs. The cargo batch adds bounded small loads, return-to-origin, completed land unload retirement, ceasefire-gated outpost tribute, provisional victory warnings. The previous batch adds non-hostile ship boarding, retained catapult targets, animal behavior, AI naval/closed-gate planning, an isolated Teuton roster component, and restores the direct relation HUD. The 0.6.6.5 batch connects authored Teuton tents to an independent neutral roster, bounded pursuit, basic two-way field combat and capture; adds wolf hunting and preserves existing secondary AI hero squads. Native camp placement, player control after capture, full combat timing, rituals, difficulty and diplomacy semantics remain open. All changes remain candidates pending paired runtime evidence. The [0.6.6.6 checkpoint](docs/ck/CK-0.6.6.6_GAMEPLAY_CHECKPOINT.md) adds optional generated tents, map object restrictions, source-based wildlife groups and per-opponent AI difficulty profiles. Native map placement and full AI behavior remain open.

## Final Classic Acceptance (current candidate)

Run `python tools/run-classic-acceptance.py --final` for standard managed/stress,
launcher, Unity EditMode/PlayMode and Windows build checks. The review tool
`tools/review-classic-acceptance.py` prepares evidence for all 150 original
command declarations (148 core, 2 deferred Adventure) and checks the selected reports, source archive and
player manifest. The final runner repeats the 20k gameplay workload and uses a unique build directory. All managed faction-count fixtures now request infrastructure, including 4/8 players. New runtime measurements remain pending. Final acceptance is open; see
[current acceptance instructions](docs/ck/CK-13_14_ACCEPTANCE_CONTINUATION.md).

## Performance & Stability (0.6.4, source candidate)

Run the generated-world Classic managed benchmark from the project root:

```powershell
dotnet run --project Developer/Aoc.Launcher -c Release -- benchmark-classic 20000 1200 TestResults/classic-performance-20k.json
```

The report records actual on-field population, completed ticks, P95/P99, maximum tick time, allocations and GC. A failed gate returns a nonzero exit code. This is not a GPU/player-build or multiplayer benchmark. See [performance and final acceptance gates](docs/ck/CK-13_14_PERFORMANCE_ACCEPTANCE.md). Final Classic Acceptance (0.6.5) remains open.

## Visual & Interface Fidelity (0.6.3)

Optional additional local art: civilian variants and shadows, native Stonehenge, ship reflection clips, move feedback, siege stone and inventory/command/portrait icons. Outpost center art is mapped by actual kind. Existing local packs remain compatible.

```powershell
py -3 tools/prepare-ck-fidelity-art.py --source "D:\\Games\\CK_RageOfWar" --output "LocalClassicArt/fidelity"
py -3 tools/verify-ck-fidelity-art.py --pack "LocalClassicArt/fidelity"
```

See [visual fidelity checkpoint](docs/ck/CK-13_14_VISUAL_INTERFACE_FIDELITY.md). Full original layouts, unsupported effects, paired captures and runtime acceptance remain open.

## Economy & Strategic Fidelity (0.6.2)

Outpost exchange and interest, paid temporary Scout Area, independent settlement center health and repair, and a partial Bloodlust ritual are implemented. As of 0.6.5.1, Wind of Wisdom, Golden Rain and Death Wish have partial manual-backed effects; Starvation and Teuton Uprising retain metadata only. Select the visible Stonehenge with eligible nearby mages to access the ritual HUD. Exact native targeting and timing remain open. Select an owned settlement and press R for repair; Alt+right-click attacks a hostile center rather than capturing. No new art import. See [strategic fidelity checkpoint](docs/ck/CK-13_14_ECONOMY_STRATEGIC_FIDELITY.md).

## Combat & Unit Fidelity (0.6.1)

Class-specific attack duration/action moments now use the original entity animation records, quantized to 20 Hz. Select a druid or priest, press L and right-click a visible non-hostile unit with higher personal XP to Learn. Select an owned village or town and press C to call five peasants (5 population, no gold, 25 s); right-click an eligible non-hostile settlement with the civilians selected to join its population. Existing art packs remain compatible; civilian art, teaching/healing animation integration and several native rules remain open. See [combat fidelity checkpoint](docs/ck/CK-13_14_COMBAT_UNIT_FIDELITY.md).

## Gameplay Fidelity Audit (0.6.0)

CK-13.14 is now active. The original command ledger inventories all 150 declarations; 129 have a partial equivalent, 14 are missing, six have unresolved semantics and one is adventure-specific. This is not a completion percentage. Direct movement, order cancellation, automatic tribute, concealed capture, ceasefire and rating/visibility handling receive targeted corrections; Battle tactics is now a research with combat kill XP doubled. No new art import required. See [audit and acceptance backlog](docs/ck/CK-13_14_FIDELITY_AUDIT.md) and [command ledger](docs/ck/CK-13_14_COMMAND_AUDIT.json). Compilation, original gameplay comparison and measured 20k acceptance remain open.

## Classic Logistics & Fidelity Preparation (0.5.10)

Independent coastal ports own stock, loyalty and a water endpoint; ports have no civilian production or recruitment. Select an owned settlement and right-click another owned settlement to start automatic supply, or itself to stop dispatch. Port building and loaded cargo commands use the port's own stock. F5 diplomacy exposes directional vision, support and tactical control policies. Existing local art packs remain compatible; no new art import is required.

See `docs/ck/CK-13_FIDELITY_PREPARATION.md` for source-backed rules, provisional placement/dispatch, and the still-open parity gates.

## Classic Gameplay & Asset Integration (0.5.9)

Export the optional supplemental original art locally from the original **Celtic Kings: Rage of War** installation (not Imperivm), from the project root:

```powershell
py -3 tools/prepare-ck-extra-art.py --source "D:\Games\CK_RageOfWar" --output "LocalClassicArt/supplement"
```

Keep the previously imported packs. Enable local original CK graphics in settings and start a new match. For a built player copy the supplement into `Application.persistentDataPath/LocalClassicArt/supplement` alongside the existing packs. The exporter refuses an existing output directory. Original assets remain local and are not shipped. The new pack contains both ships, catapult, ghost, four wildlife classes, seasonal ruins and service buildings. Select a friendly settlement or shipyard for loaded food/gold mule or boat commands (1000, Shift-click 250). Native resource threshold is 100; partial-load and fee semantics remain provisional. See [integration notes and remaining gates](docs/ck/CK-13_ASSET_INTEGRATION.md).

## Classic Gameplay Final Expansion (0.5.8)

Enable Shared tactical control (team land units) in Strategic Game to select and issue land tactical orders to current allies in the same configured team. Research Beast control after Ritual chamber; select eligible druids, choose the ritual button and right-click ground. Neutral wildlife is represented by provisional labels; controlled birds can fly directly across land or water. Select a catapult and right-click ground or a hostile unit/building to target it; use Stop to cancel further shots. Launched shots persist until impact. Basic AI siege construction and scenario cargo routing are included. No art re-export. See [implementation and open gates](docs/ck/CK-13_FINAL_EXPANSION.md).

## Classic Gameplay Completion (0.5.7)

Choose Score Limit, Time Limit Military Rating or Time Limit Score in Strategic Game; score formulas are explicitly provisional. Optional shared allied vision follows current direct alliances. Optional scenario cargo boats are available at coastal starting shipyards; select a boat, choose a cargo action and target an owned coastal settlement with a reachable port. Research Ghoul Summoning, Invisibility or Cloud of Plague and select eligible religious units to use the contextual ritual buttons, then right-click ground. Select soldiers and right-click a friendly catapult to reinforce its crew. No new art import required. See [implementation and open gates](docs/ck/CK-13_GAMEPLAY_COMPLETION.md).

## Classic Structures, Siege & Naval Gameplay (0.5.6)

In Strategic Game, select an individual building label to open its service or structure controls. Right-click a visible hostile structure with selected troops to attack it. Gates have automatic/open/closed modes, walls and gates affect land navigation, and damaged services pause work. Select infantry, press **B**, and right-click dry ground to place a crew-built catapult; select its label to disband or right-click a hostile structure in range to target it. Select a coastal shipyard label to build a warship. Right-click a friendly warship with selected land troops to board via a shore rendezvous, then select the ship and right-click water to sail or nearby dry land to unload. These are source implementations, not runtime-verified features. Town service labels and ship/catapult visuals are provisional; only existing fortification cards are reused. No new art import required. See [scope and open gates](docs/ck/CK-13_STRUCTURES_SIEGE_NAVAL.md).

## Compilation hotfix (0.5.5.1)

Fix the local name collision in the Explore fallback and scope Unity's UAL0010/UAL0013 diagnostic exemptions to the fixed item and research catalogs, following the existing engine-free catalog convention. No gameplay or asset changes. Unity compilation remains to be confirmed.

## Classic Infrastructure (0.5.5)

Strategic Game now enables original scoped research and timed recruitment by default. Select an owned town hall, click **Town services**, cycle the five service categories, and choose a research command. Recruitment retains the bottom roster but pays and queues local work; completed recruits approach the garrison when safe. Arena training upgrades unlock levels 4/8/12 as applicable. Research Mass Heal or Wrath of Jupiter, select the appropriate religious unit, then use its contextual sacrifice button; Wrath requires a hostile target. Gaul taverns offer loans after Free Beer. Configure teams and optional Shared support (food only) before starting; team matches use Elimination. No art re-export. This batch models services, not individual physical building entities. See [implementation and open gates](docs/ck/CK-13_INFRASTRUCTURE_GAMEPLAY.md).

## Complete Classic Gameplay (0.5.4)

Strategic Game now offers 2–8 local participants (one human, remaining AI), independent Gaul/Rome choices, a fixed eight-color palette and an elimination option. Select a sufficiently large/dense map with at least player count + 3 settlement sites for more than two players. F5 cycles the other player in the diplomacy panel. Select troops, press G, then right-click an owned town hall to enter; select the settlement and click Exit garrison to release all. Town hall buttons offer population growth, and for Rome, food purchase and investment. Druid/priest right-click on an injured own non-hero to heal; select a hero and right-click a visible ruin label to visit. No art re-export. This is a source implementation batch, not a fully verified classic reproduction: see [scope and limitations](docs/ck/CK-13_10_13_COMPLETE_GAMEPLAY.md).

## Combined gameplay expansion (0.5.3)

Hero inventory (four slots), ground item pickup, transfer, drop and active/passive effects are available in source. Select a hero and right-click a visible item label. Left-click a slot to use, right-click to drop, Shift+left-click then right-click another friendly hero to transfer. Targeted items require a subsequent right-click on the target. Ordinary classic units no longer capture automatically: right-click a known hostile/neutral settlement, or arm Capture with C and right-click a non-owned site. Loyalty changes at two-second boundaries. E then right-click starts Explore with fog enabled; a hero with an army cannot explore. F5 opens diplomacy; Ctrl+F5 restarts. Two-player diplomacy only. AI uses local recruitment, known-site capture, scouting, defense and food transport. See [combined gameplay notes](docs/ck/CK-13_10_13_GAMEPLAY_EXPANSION.md) for all limitations and the reference evidence. Full Unity/.NET tests and original comparison deferred; no new local art export required.

## CK-13.9 advanced orders (0.5.2)

Select soldiers to show Move, Attack, Patrol and Stand ground in the first
four HUD buttons. With a hero selected, use **Orders** (last bottom button)
to switch from army management to tactical commands. Arm a command, then
right-click its destination. Default ground right-click issues Move;
Ctrl+right-click ground issues Attack Move. In the tactical view, Ctrl+right-click a visible hostile unit to attack its class, or a friendly unit to approach its observed position. An explicitly armed command retains priority. The original XML specifies Ctrl for typed attack; the approach binding is provisional. Ordinary tactical ground right-click with only a hero selected can trigger a short combat reposition when enemies are in sight, the destination is within half sight, and the hero is not standing ground; the army keeps its orders and the hero holds for seven seconds after arrival. Shift+right-click appends ground
or target commands to the same selection's finite plan. Patrol and Stand
ground are ongoing terminal orders; replace them with a normal command.
Attach with a regular right-click on a friendly hero, select the hero to
select its army. Training (Shift+T) now approaches a friendly partner before
practice. No local graphics re-export is required.

See [advanced orders notes](docs/ck/CK-13_09_ADVANCED_ORDERS.md) for precise
scope, original evidence and open parity / runtime gates.

## CK-13.9 formation march and precise orders (0.5.1.3)

Right-click a point on walkable ground to move a single unit to that exact
coordinate. For classic hero squads and ordinary selections of up to 128
units, the match assembles the current formation around its leader, then
translates the relative positions together at a shared march speed. Narrow
passages and combat use safe ordinary routes and the group can reform when
space permits. Standalone orders still override formation movement.
Classic unweighted navigation attempts direct segments before grid detours.
A green expanding pulse confirms a queued ground move; a red pulse indicates
an immediately rejected destination. These are local input feedback, not
proof of path reachability or arrival. No art re-export is required.
See [formation march notes](docs/ck/CK-13_09_FORMATION_MARCH.md).

## CK-13.9 uniform land movement (0.5.1.2)

Generated roads are now visual and transport-graph features only: main roads,
local roads, grass and walkable highlands all use 100% of the unit's normal
speed. Unit routing uses unweighted land fields rather than road travel-time
costs. Water, rock, blocking trees, map limits and dynamic obstacles still
matter; existing grid/hierarchical pathfinding may still turn around obstacles.
No asset re-export is required. See [movement hotfix](docs/ck/CK-13_09_UNIFORM_MOVEMENT.md).

## CK-13.7 / CK-13.9 controls and movement hotfix (0.5.1.1)

Select friendly soldiers and right-click a friendly hero in tactical view to
attach or transfer them. Left-clicking a hero selects the hero and all current
living members; a right-click on terrain moves that squad in its formation.
Existing Attach/Detach buttons remain available. A full roster never detaches a
soldier from its old commander. Classic movement no longer treats units as
obstacles: friendly and enemy bodies may overlap, while actual combat and
terrain restrictions still apply. Grouped strategic markers are ambiguous;
use tactical view to attach to a specific hero. No art re-export is needed.
See [hotfix notes](docs/ck/CK-13_09_CONTROLS_HOTFIX.md). Persistent cohesion,
patrol, attack-move, order queues and other CK-13.9 work remain open.

## CK-13.8 — Experience, levels and specialities (0.5.1)

Classic units now earn personal experience on credited kills; heroes gain a
fraction of their army's earned XP and soldiers borrow a reversible effective
combat level. Inherent levels increase maximum health. The HUD shows personal
level, borrowed level bonus, cumulative XP and specialities. Select nearby
friendly combatants and press Shift+T for basic nonlethal paired training (up to
level four); Ctrl+Shift+T or an ordinary move/attack cancels it. Selecting a lone
hero expands the selection to his squad for these commands. T alone still
switches the territory overlay. All existing local art remains compatible.
See [progression reference and provisional decisions](docs/ck/CK-13_08_PROGRESSION.md).
Unity/.NET execution and original combat parity are not verified here.

## CK-13.7 — Hero squads (0.5.0)

Select one owned hero plus soldiers and click Attach; the hero commands up
to 50 eligible members. Since 0.5.1.1, right-click attachment and automatic
roster selection are available as described above. Select the hero alone and right-click to command the
army. Cycle Formation for the next group move, Select army to highlight members,
or Detach (with the whole army selected, all selected members detach).
Select an owned settlement to recruit; independent units and mule cargo retain
their previous controls. Existing local graphics work without re-export. Optional
HUD re-export adds original squad/formation icons. See [hero squad notes](docs/ck/CK-13_07_HERO_SQUADS.md).
Unity/.NET runtime and the 20k performance gate remain unverified here.

## CK-12.12 — Classic rendering performance (0.4.7)

Existing local packs remain compatible; no re-export is required. Unit bodies
and silhouettes are prepared on bounded CPU workers and uploaded on the Unity
thread (up to one body and one shadow per frame). Supported GPUs use lossless
R8 shadow textures; unit RGBA and exact palette markers are retained. The HUD
and Fidelity Lab expose pending/failed atlases and nominal texture bytes.
In Unity open **Age of Conquest → Benchmarks → Classic Rendering (CK-12.12)**,
select 20,000, original packs and fog, then open the unsaved fixture and press
Play. Keep the camera and resolution fixed. Reports are written under
`Application.persistentDataPath/Benchmarks`; repeat with Async loading / R8
shadows disabled for a synchronous RGBA comparison. See
[performance notes](docs/ck/CK-12_12_RENDERING_PERFORMANCE.md). The measured
20k gameplay gate, Unity/shader compilation and final visual parity remain open.

## CK-12.10 — Classic Fidelity Lab and original foliage (0.4.6)

Open **Age of Conquest → Classic Fidelity Lab** in Unity. The lab links the four
existing galleries, creates an isolated normal-renderer reference fixture
(seed 1729, optional initial-tick freeze), supports live tactical camera and
local unit/building scale preview, original/candidate PNG overlay, manual
basis/object/HUD measurements and explicit local camera profile export.
F8 captures now include actual local-art status and renderer diagnostics.
The optional local seasonal foliage exporter adds original static tree/shrub
cards with independent fallback. Existing packs do not require re-export.
See [instructions and limitations](docs/ck/CK-12_10_VISUAL_FIDELITY.md) and
[acceptance worksheet](docs/ck/CK-12_10_ACCEPTANCE_TEMPLATE.md). Actual original
screenshot comparison and Unity/shader acceptance remain open; no visual parity
or 20k performance claim.

## Frontend text visibility hotfix (0.4.5.2)

The frontend explicitly selects Unity's built-in runtime font and Standard
text generator rather than relying on the theme's implicit typography.
See [hotfix notes](docs/ck/CK-12_09_MENU_TEXT_HOTFIX.md). No local artwork
re-export, scene regeneration or settings reset is required.

## Tactical architecture clipping hotfix (0.4.5.1)

Tactical 2.5D bodies now share an orthographic depth band in front of ground
geometry, without changing their screen coordinates or simulation anchors.
No art re-export is needed. See [hotfix notes](docs/ck/CK-12_08_DEPTH_HOTFIX.md)
for the manual Unity acceptance procedure and the remaining mixed 3D/2.5D limits.

## CK-12.9 — Local original HUD (0.4.5)

Export authorized original HUD textures with `tools/prepare-ck-hud.py` to
`LocalClassicArt/hud`. Select **Local original CK graphics and HUD (next match)**.
The retained interface uses faction skins, portraits, command-state images,
local resource stock and a fog-filtered read-only minimap. Missing local HUD
falls back independently. See [HUD instructions](docs/ck/CK-12_09_HUD.md).
The **Classic HUD Comparison** editor menu previews both skins and command
states. No original assets are bundled; runtime verification remains open.

## CK-12.8 — Local shadows and indexed player colors (0.4.4)

Export original shadow silhouettes using `tools/prepare-ck-shadows.py` into
`LocalClassicArt/shadows`. Re-export body packs with the updated unit and
architecture tools for experimental reserved-index player colors. Old body
packs remain readable. Original shadow shapes are sampled using the same body
frame index, projected onto a local ground plane, and drawn with alpha blending.
Missing or invalid shadows retain the previous presentation. The galleries
display matched silhouettes; exact alpha, player-color ramps and occlusion
on relief remain subject to visual/runtime acceptance. See
[CK-12.8 instructions](docs/ck/CK-12_08_SHADOWS_PALETTE_DEPTH.md).

## CK-12.7 — Local original unit animations (0.4.3)

Export the local directional body atlases with `tools/prepare-ck-units.py` using
your authorized `assets.pak`, `data.pak` and `rle.mmp`. Enable the existing local
graphics preference before a new match. The instanced Classic Sprites renderer
selects 8/12 directions and original timing for 18 visual class variants,
with per-clip fallback to packaged graphics. The editor gallery is available
under **Age of Conquest → Classic Unit Comparison**. See
[unit animation instructions](docs/ck/CK-12_07_UNITS_ANIMATIONS.md).
Original shadow and palette foundations were added in 0.4.4; final scale, exact visual semantics, Unity compilation and runtime validation remain open. No original graphics are bundled.

## CK-12.6 — Local original architecture (0.4.2)

Export both local architecture variants with `tools/prepare-ck-architecture.py`; the existing local original graphics option selects the matching atlas for the next match. Missing or invalid architecture falls back independently to packaged art. See [architecture instructions](docs/ck/CK-12_06_ARCHITECTURE.md). The editor gallery is available under **Age of Conquest → Classic Architecture Comparison**. Source integration only; Unity and visual acceptance remain open.

## CK-12.4/12.5 — Local original terrain and camera profiles (0.4.1)

Optional local original terrain is now wired into the shared chunk renderer in
source. Export your authorized original game assets with
`tools/prepare-ck-terrain.py` into the ignored `LocalClassicArt/` folder outside
Unity's Assets directory, enable the terrain preference and start a new match.
The independent packaged art remains the default and fallback. The editor
menu **Age of Conquest > Classic Terrain Comparison** generates a 70-cell
comparison scene. Optional measured camera profiles are independent of art
selection. See [runtime setup and validation](docs/ck/CK-12_04_05_RUNTIME_TERRAIN.md).
Unity execution and original screenshot calibration remain open.

## CK-12.1–12.3 — Local classic asset importer

The optional local CLI reads supported original HMMSYS/VQ/RLE2 assets and exports PNG/BMP with metadata. See [import instructions](docs/ck/CK-12_01_03_ASSET_IMPORT.md). Generated original art is excluded from version control and distribution; no runtime art change in this release. CK-13.7 onward is paused until visual integration.

## CK-13.5/13.6 supply and transport (0.3.7)

Classic matches now consume personal food every ten seconds and apply hunger checks every five seconds. Fed units heal; owned settlement stock and nearby mules replenish personal food. Select an owned site, open roster page 3 and recruit a Mule (provisional price 50 gold and one resident). Select only mules to use the first four cargo commands, then right-click an owned settlement to load/unload on arrival. Ordinary ground movement cancels an active cargo order. See `docs/ck/CK-13_05_06_SUPPLY_TRANSPORT.md` for reference values, provisional choices, test command and limitations. Legacy and isolated combat benchmarks retain their old workload. Local Unity and .NET verification is open; this update does not fix the separately reported Entities Graphics scene-switch exception.

## Unity compilation hotfix (0.3.6.2)

Restore the built-in `com.unity.modules.screencapture` 1.0.0 dependency so F8 can use `UnityEngine.ScreenCapture`. The capture report reads the player version rather than retaining the obsolete 0.3.4 literal; scene setup sets `PlayerSettings.bundleVersion` from `VERSION`.

Use Unity 6000.7 lifecycle attributes for the Prototype assembly. `PreferenceRuntime` retains its existing explicit `SubsystemRegistration` reset (now resets all three static fields); translation tables, palettes, key/layer lookups and profiler markers are retained deliberately. The engine-free simulation exceptions from 0.3.6.1 remain unchanged. No global analyzer suppression.

Allow Package Manager to resolve the updated manifest on reopening the project. Verify that Console has no reported errors or warnings, enter Play Mode twice (including with domain reload disabled), load preferences and press F8. Check both JSON and PNG files in `VisualCaptures`. Unity and .NET test execution remain pending.

## Unity compilation hotfix (0.3.6.1)

The reported Unity 6000.7 import errors CS0051 are addressed by restricting the two classic renderer `Render` methods to the prototype assembly, where all current call sites live. `ChunkTerrainRenderer` remains internal.

UAL0010/UAL0013 are narrowly suppressed around `ClassicUnitCatalog` and `WorldLayout`: their private lookup arrays and immutable prototype layout are persistent reference data, not mutable play-session state. The simulation remains engine-free (`noEngineReferences: true`) and the shared .NET project needs no Unity assemblies. Revisit these exceptions if mutable static state is added. No gameplay changes.

Reopen Unity, check the Console, and run the existing EditMode, PlayMode and .NET tests. Actual compilation and analyzer execution remain pending.

## CK fidelity — current development direction

The sole reference is the original Celtic Kings: Rage of War supplied in `CK_RageOfWar.rar`. CK-01–03 deliver the archive inventory, reference mechanics and source gap audit under `docs/ck/`. The project now includes the CK-04–12 presentation foundations and CK-13.1–13.6 gameplay foundations. ART-05/RTS-03 are paused. No original assets or executable are bundled. Next: CK-12.8 shadows, palette and draw order; CK-13.7/13.8 remain paused until visual integration. Local compilation verification remains open. The IMGUI text problem was addressed in source in 0.3.1; visual confirmation remains open.

## Unity compilation hotfix (0.2.18)

The local Unity import reported CS0012 and CS0246 in `EntityArmyRenderer` when constructing `Unity.Mathematics.AABB` for `RenderBounds`. `Aoc.Prototype.asmdef` now explicitly references `Unity.Mathematics.Extensions`. The existing namespace import and package versions remain unchanged. Reimport the project, check the Unity Console, then run EditMode/PlayMode tests and rebuild the Windows player. Corrected Unity compilation is not yet confirmed.

## Local verification (0.2.17)

Launcher verification: the user reported 14/15 passed, with `ValidManifestVerifies` returning zero checked files despite success. The counter now increments independently of optional progress reporting. Run `dotnet test Launcher/AgeOfConquest.Launcher.sln -c Release`; 17 cases are expected. Execution of the corrected tests is pending. No Unity or gameplay changes in this hotfix.

## Local verification (0.2.13)

The 0.2.12 local .NET run compiled the simulation and discovered all 188 tests (185 passed, 3 failed). The three casualty-dependent fixtures now use sustained combat orders instead of the crossing benchmark. Rerun `dotnet test Developer/AgeOfConquest.Dev.sln -c Release`; no C# rerun is claimed here. The launcher and Unity runtime still need local verification.

## Launcher gracza (RTS-01.1)

Otwórz `Launcher/AgeOfConquest.Launcher.sln` w Riderze i uruchom profil `Player Launcher` (.NET 10 SDK, Avalonia 12.2.1). To osobna aplikacja, nie wymaga Unity do działania. Najpierw zbuduj grę Windows za pomocą deweloperskiego profilu `Build Windows player` (poniżej), następnie w launcherze wybierz `Wykryj` lub folder `Builds/Windows`, sprawdź pliki i kliknij `GRAJ`.

```powershell
dotnet test Launcher/AgeOfConquest.Launcher.sln
./scripts/publish-launcher.ps1
```

Wynik publikacji x64: `Builds/Launcher/win-x64/`. Zachowaj wszystkie pliki. Gra uruchamia teraz ekran startowy i menu główne. Wybierz Strategic game → Start battle, aby wejść do dostępnego scenariusza Borderlands. ZIP zawiera kod źródłowy, nie skompilowany EXE. Szczegóły: `docs/RTS-01.1_LAUNCHER.md`. Aktualna roadmapa: `ROADMAP.md`.

## Ustawienia i profile (RTS-01.3)

- `Settings` / `Ustawienia` z menu głównego lub pauzy: rozdzielczość, tryb ekranu, profile jakości Unity, VSync, limit FPS, głośność główna, wyciszenie, prędkość kamery i kółka myszy, WASD/strzałki, przewijanie przy krawędzi i odwrócenie zoomu.
- Zmiany zaczynają działać po `Save and apply`. Anulowanie lub Escape odrzuca szkic. W pauzie zapis ustawień nie wznawia bitwy.
- `Profiles` / `Profile graczy`: utwórz, przełącz, zmień nazwę lub usuń lokalny profil. Każdy zachowuje własne preferencje. Brak kont online i zapisów bitwy. Limit 16 profili.
- Dane są w `Application.persistentDataPath/profiles.json` (na Windows w LocalLow), obok `profiles.json.bak`. Jawne ustawienia rozdzielczości/trybu z launchera mają pierwszeństwo przy starcie; zmiana ekranu z menu działa w zbudowanej grze, nie w edytorze.
- Szczegóły, ograniczenia i instrukcja testów: `docs/RTS-01.3_SETTINGS.md`.

## Menu główne i rozgrywka (RTS-01.2)

- W Riderze otwórz `Developer/AgeOfConquest.Dev.sln` i wybierz `Play game menu (Unity)`. Profil `Play prototype (Unity)` nadal pomija menu na potrzeby testowania silnika.
- W Unity wybierz **Age of Conquest → Open Main Menu**, a następnie Play. Polecenie przygotowuje sceny i panel UI Toolkit, nie nadpisuje istniejących scen. Po aktualizacji przebuduj grę Windows, aby launcher gracza uruchamiał menu, a nie stary EXE.
- `Strategic game` otwiera jedyny obecnie dostępny scenariusz `Borderlands`; `Start battle` ładuje go asynchronicznie. `Esc` wstrzymuje rozgrywkę, `Resume battle` ją wznawia. `F5` lub `Restart battle` w trybie z menu wymaga potwierdzenia. Powrót do menu i wyjście również wymagają potwierdzenia utraty niezapisanej rozgrywki.
- Menu i prototypowy HUD obsługują EN/PL; język wybierasz w Settings → Interface language → Polski → Save and apply. Niedostępne tryby są wyłączone. Multiplayer nie występuje w menu. Klasyczna kamera, widok strategiczny i proceduralny generator siedmiu rodzin map mają już fundamenty w RTS-02; weryfikacja wykonawcza pozostaje otwarta.

Dokumentacja i testy: `docs/RTS-01.2_FRONTEND.md`.

## Uruchomienie z JetBrains Rider (Windows)

1. Zainstaluj [Rider](https://www.jetbrains.com/rider/download/), [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) oraz [Unity Hub](https://unity.com/download).
2. W Hub zainstaluj edytor wskazany w `ProjectSettings/ProjectVersion.txt` (6000.7.0f1). Do tworzenia EXE potrzebny jest również Windows Build Support.
3. W Rider wybierz **Open** i otwórz `Developer/AgeOfConquest.Dev.sln`. Pozwól na przywrócenie pakietów NuGet. Wybierz `Play game menu (Unity)` z listy konfiguracji i kliknij Run.
4. Pierwsze uruchomienie może wymagać zalogowania/aktywacji Unity i zaakceptowania nowego Input System oraz restartu edytora. Jeżeli automatyczne Play nie nastąpi, wybierz `Age of Conquest → Open Main Menu` w Unity i kliknij Play.
5. Przy własnej ścieżce instalacji ustaw `UNITY_EDITOR_PATH` w konfiguracji Run Ridera (pełna ścieżka do `Unity.exe`, bez argumentów). Zamknij poprzednią instancję Unity tego projektu przed ponownym uruchomieniem profilu.

Profile Run znajdują się w wersjonowanym `Developer/Aoc.Launcher/Properties/launchSettings.json`:

| Profil | Działanie |
| --- | --- |
| Play game menu (Unity) | Otwórz grę od menu głównego |
| Play prototype (Unity) | Otwórz bezpośrednio scenę testową |
| Open Unity Editor | Otwórz edytor bez automatycznego Play |
| Build Windows player | Utwórz EXE w trybie batch |
| Run built Windows player | Uruchom istniejący EXE bez edytora |
| Unity EditMode tests | Uruchom pełne testy Unity, również Jobs |
| Headless simulation | Uruchom 600 ticków logiki bez Unity |
| Headless benchmark (5000 units) | Zmierz samą zarządzaną symulację bez Unity |
| Headless navigation benchmark (5000 units) | Zmierz symulację z nawigacją i unikaniem kolizji |

Jeśli konfiguracje nie pojawią się automatycznie, utwórz `.NET Project` dla `Aoc.Launcher` z argumentem `play-menu` (lub `play` dla samego prototypu).
Profil launcher uruchamia zewnętrzny proces; zatrzymanie launchera w Riderze nie musi zatrzymać Unity. Zamykaj edytor normalnie.

Alternatywnie z terminala w katalogu głównym:
```powershell
dotnet run --project Developer/Aoc.Launcher -- play-menu
dotnet run --project Developer/Aoc.Launcher -- play
dotnet test Developer/AgeOfConquest.Dev.sln
dotnet run --project Developer/Aoc.Launcher -c Release -- benchmark 5000 120
```

**Pełne wsparcie Unity w Riderze:** po pierwszym imporcie ustaw Unity → Edit → Preferences → External Tools → External Script Editor → JetBrains Rider. Następnie Open C# Project z okna Project (lub dwuklik skryptu). Otworzy się rozwiązanie generowane przez Unity, z `Aoc.Frontend`, `Aoc.Prototype`, `Aoc.Jobs` i `Aoc.Editor`. Wybierz `Attach to Unity Editor and Play` w Riderze do debugowania gry. Nie mieszaj pliku `Developer/AgeOfConquest.Dev.sln` z rozwiązaniem generowanym przez Unity.

`Developer/` nie zawiera kopii symulacji: projekty .NET kompilują te same pliki w `Assets/Game/Simulation`. Testy niezależne od silnika korzystają z tych samych źródeł testowych; testy Jobs/ECS i kamery pozostają tylko w Unity. Nie używamy Gradle ani Pythona.

Więcej: `docs/RIDER_SETUP.md`.

## Uruchomienie (Windows)

1. Zainstaluj [Unity Hub](https://unity.com/download) i Unity **6.7 LTS** (docelowo 6000.7.0f1 lub nowszy patch tej samej linii).
   Zainstaluj także moduł Windows Build Support (IL2CPP), jeśli chcesz budować z IL2CPP.
2. Wypakuj ZIP do nowego katalogu, niezależnie od Imperivm. W Hub: Projects → Add → Add project from disk; wybierz katalog z `Assets`, `Packages`, `ProjectSettings`.
3. Otwórz projekt. Poczekaj na import i pobranie pakietów. Jeżeli Unity zapyta o włączenie nowego Input System, zaakceptuj i uruchom ponownie edytor. W razie potrzeby: Edit → Project Settings → Player → Active Input Handling → Input System Package (New) lub Both.
4. W górnym menu wybierz **Age of Conquest → Open Main Menu**. Polecenie konfiguruje URP, panel UI Toolkit i tworzy brakujące sceny `Assets/Scenes/Frontend.unity` oraz `Assets/Scenes/Prototype.unity`. Istniejące sceny nie są nadpisywane.
5. Kliknij Play. To prototyp z proceduralnymi bryłami, a nie finalna oprawa graficzna.
6. Opcjonalnie: Age of Conquest → Build Windows Game. Wynik docelowy: `Builds/Windows/AgeOfConquest.exe`.

Unity generuje brakujące domyślne ustawienia projektu, `packages-lock.json` i metadane sceny przy pierwszym otwarciu. Zachowaj je w Git po pomyślnym imporcie.
Do edycji C# polecany jest JetBrains Rider lub Visual Studio; Unity Editor pozostaje niezbędny do obsługi scen, importu, testów i budowania.
Nie używamy Gradle ani Pythona w nowej grze.

## Sterowanie

| Klawisz | Działanie |
| --- | --- |
| LPM / przeciągnięcie | Zaznacz jednostki gracza |
| Shift + LPM | Rozszerz zaznaczenie |
| PPM na ziemi / wrogu | Ruch w prostej formacji / atak |
| Tab | Zaznacz wszystkie własne jednostki |
| WASD / strzałki | Przesuwanie kamery |
| Kółko myszy | Płynne przybliżanie / oddalanie względem kursora |
| Home | Wyjdź z widoku strategicznego i wycentruj kamerę na własnej twierdzy |
| Spacja | Przełącz widok taktyczny / strategiczny całej mapy |
| F | Wycentruj na zaznaczonych żywych jednostkach |
| Ctrl + 1–9 / 1–9 | Zapis / przywołanie grupy zaznaczenia |
| Esc | Pauza / wznowienie (start z menu) |
| F5 | Restart rozgrywki (z potwierdzeniem przy starcie z menu) |
| F6 | Dodaj lub usuń demonstracyjną przeszkodę dynamiczną |

Kamera jest ortograficzna, z tymczasowym domyślnym kątem 45° w dół i obrotem 45° wokół osi pionowej (CK-04). Ruch odbywa się względem ekranu, a kąt nie zmienia się podczas przybliżania. Przewijanie krawędziowe włączysz w ustawieniach profilu. Szczegóły: `docs/RTS-02.1_CAMERA.md`.

Widok strategiczny dopasowuje całą mapę do ekranu, blokuje przesuwanie/zoom i zastępuje modele jednostek grupami według komórki i frakcji. LPM zaznacza całą grupę, przeciąganie zaznacza wiele grup, Shift dodaje, PPM wydaje rozkaz ruchu lub ataku na reprezentanta wrogiej grupy. Home i F wracają do widoku taktycznego. Spacja przywraca poprzednią pozycję i zoom. Najedź na znacznik, aby zobaczyć liczebność. Zielona obwódka oznacza zaznaczenie co najmniej jednej jednostki. Symulacja działa nadal. Zobacz `docs/RTS-02.2_STRATEGIC_VIEW.md`.

Niebieska strona jest graczem, czerwona prostym AI. Przejmuj wioski, aby zwiększać dochód, a następnie przejmij wrogą twierdzę. Jednostki walczą automatycznie w zasięgu.

## Code layout

- `Assets/Game/Simulation`: engine-independent C# simulation; fixed 20 Hz ticks, integer world positions, command queue, combat, recruitment, capture and economy.
- `Assets/Game/Prototype`: temporary Unity view and Input System adapter.
- `Assets/Game/Frontend`: application flow, additive scene transitions, UI Toolkit screens and pause/confirmation controls.
- `Assets/Game/Editor`: scene generation and Windows build menu.
- `Assets/Tests/EditMode`: NUnit simulation and foundation tests.
- `Assets/Tests/PlayMode`: Unity player-loop smoke tests.
- `docs`: design, architecture, acceptance tests and decisions.
- `ROADMAP.md`, `CHANGELOG.md`: development status and history.

## Tests

Before PlayMode tests, run Age of Conquest → Prepare Game Scenes. Then Window → General → Test Runner → EditMode / PlayMode → Run All.
Optional PowerShell, with Unity closed:

```powershell
./scripts/test-unity.ps1 -UnityEditor "C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Unity.exe"
```

**Verification status:** the source archive, JSON and Git patch were checked in the authoring environment. Unity Editor, C# compiler and Windows were unavailable; the C# tests, package resolution, scene generation and build have not yet been executed. Do not treat this release as a verified playable build.

The game defaults to managed storage and movement with a spatial grid, navigation and prototype local avoidance. The Inspector offers **Use Ecs Unit Storage**, **Use Ecs Movement**, **Use Entities Graphics**, **Use Burst Movement** and **Stress Units**. ECS storage plus ECS movement uses one private authoritative World. Entities Graphics is optional and uses Unity's default rendering world, not a second game-state authority. URP assets are generated on opening the prototype or using Age of Conquest → Setup Universal Render Pipeline. Experimental options remain opt-in pending local verification. Full combat/capture/economy/AI ECS system migration is still open; the normal gameplay cap is unchanged.

See `docs/RTS-01_COMPLETION.md` for current scope, limitations and the exit gate.

## Benchmark and validation (RTS-01)

In Unity, outside Play Mode, choose **Age of Conquest → Benchmarks → Run Simulation Suite**. It writes `Logs/simulation-benchmark.csv` and an environment description. Compare four simulation configurations at 100–50,000 units with additional navigation/avoidance scenarios. For the visual comparison set `Stress Units` in the Inspector and compare Entities Graphics on/off at the same camera and resolution. A warmed frame-time summary is printed to the Console; use Unity Profiler for actual CPU/GPU measurements.

```powershell
dotnet run --project Developer/Aoc.Launcher -c Release -- benchmark-nav 5000 120
./scripts/verify-rts01.ps1 -UnityEditor "C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Unity.exe"
```

Expected test discovery: 217 managed, 339 Unity EditMode and 25 PlayMode cases. No execution pass is claimed by this release. Close Unity before running the verification script; use `-SkipBenchmarks` or `-SkipBuild` for a shorter check, not for final acceptance.

## Dynamic world and scalable navigation (0.2.1)

In the Unity Inspector, set `World Scale` on `PrototypeView` to Small, Medium, Large or Huge before Play. Default 96×64 world units remains compatible with existing scenarios. Stress Units up to 50,000 automatically selects at least the required world scale; select Entities Graphics experimentally for visual tests. Game-menu map-size selection and procedural terrain are not implemented yet.

```powershell
dotnet run --project Developer/Aoc.Launcher -c Release -- benchmark 20000 120
dotnet run --project Developer/Aoc.Launcher -c Release -- benchmark 50000 120
dotnet run --project Developer/Aoc.Launcher -c Release -- benchmark-nav 20000 120
dotnet run --project Developer/Aoc.Launcher -c Release -- benchmark-formation 20000 120
dotnet run --project Developer/Aoc.Launcher -c Release -- benchmark-formation 50000 120
```

Dense `UnitAt(index)` is now an iteration API; use `TryGetUnit(id, out state)` for permanent identities. The hierarchy uses local connected regions and portals on larger maps; deferred routing queries retry under deterministic per-tick budgets. Tactical terrain tiles are pooled and offscreen chunk unit visuals are skipped; the strategic view still represents all living units.

See `docs/RTS-02.3_WORLD.md`. These are workload definitions, not verified performance results.

## Classic map families (0.2.3)

Open Strategic Game, choose Continent, Coastal, Island, Small Islands, Large Islands, Mountainous or Mediterranean, then select a signed seed and Small/Medium/Large/Huge size. Restart retains all three. Direct prototype play exposes `Map Family`, `Terrain Seed`, `World Scale` and `Use Procedural Terrain` in the Inspector. Flat stress workloads and reference mode are unchanged. Water blocks ground units; other islands remain locally walkable but naval traversal is not yet implemented. In water families the current two forts and three villages share the largest land component to preserve a playable victory condition. In 0.2.4 water uses separate shallow/deep surfaces and a logical depth map; natural settlement distribution and fairness validation remain RTS-02.8/02.14. See `docs/RTS-02.5_MAP_TYPES.md`.

## Hydrology (0.2.4)

Continent and Mountainous now include a seeded inland lake and river outlet, while the other five families retain their sea topology. The generator records logical depths and connected water regions; land remains blocked by water. Both camera modes display distinct pooled water surfaces. The optional draft-filtered water navigation and shore/crossing candidates are foundations for later naval transport and bridges, not playable naval units. Generator version 3 changes the terrain for previously used seeds. Run `dotnet test Developer/AgeOfConquest.Dev.sln -c Release --filter FullyQualifiedName~WorldHydrologyTests` for the shared hydrology suite. See `docs/RTS-02.6_HYDROLOGY.md`.

## Forests and vegetation (0.2.5)

In Strategic Game, choose Forest density: No vegetation, Sparse, Normal forest or Dense forest. The choice is retained across restart; direct prototype play exposes Forest Density in the Inspector. Terrain generator v3 is unchanged; vegetation generator v1 uses a separate deterministic layer. Trees block isolated cells, while shrubs and grass are decorative. The original settlement clearances and land connectivity are preserved. Space switches between tactical plants and aggregated woodland patches. Flat benchmarks remain unchanged. See `docs/RTS-02.7_VEGETATION.md` for limits and acceptance tests.

## Settlements and world distribution (0.2.6)

Choose Settlement density (Classic five, Sparse, Normal or Dense) and optionally a target of 5–96 total settlements; 0 selects the automatic preset. Normal is the game-menu default. The terrain-only API defaults to Classic for regression compatibility. The generator preserves both homes and three existing villages, then adds reachable neutral cities, forts and villages; the HUD reports actual/requested count if terrain capacity reduces it. Restart preserves all options. Water remains impassable; all sites are on the home component until naval transport exists. See `docs/RTS-02.8_SETTLEMENTS.md`.

## Territory and ownership (0.2.7)

Every settlement has a stable region of four-connected eligible land assigned by nearest land-cell distance (lower site ID wins ties). Water, rock and islands without settlements stay unclaimed; temporary obstacles and trees do not move borders. Capturing a settlement transfers its region, while rival presence or an active capture attempt marks it disputed without changing current ownership. Space opens the strategic view; T toggles the territory overlay independently in either view. Blue/red/gold show owner, orange outlines mark disputed regions. The HUD shows percentages of eligible land; disputed area overlaps the ownership categories. Borders are administrative catchments, not movement barriers. See `docs/RTS-02.9_TERRITORIES.md`.

## Drogi i transport (RTS-02.10)

- Generowane mapy mają główne i lokalne drogi pomiędzy osadami; sieć zachowuje istniejące przeszkody, wodę i drzewa. Jednostki nadal mogą poruszać się poza drogami.
- Od 0.5.1.2 drogi główne, lokalne, trawa i przejezdne wyżyny mają 100% prędkości bazowej jednostki. Nawigacja nie preferuje dróg; małe mapy korzystają z nieważonych pól odległości, duże z nawigacji hierarchicznej.
- Graf transportowy pozwala odczytać połączenia i aktualną ekspozycję terytorialną. Kandydaci pod porty i mosty nie tworzą jeszcze przepraw.
- Drogi są widoczne w obu trybach kamery, a restart zachowuje konfigurację. Szczegóły: `docs/RTS-02.10_ROADS.md`.

```powershell
dotnet test Developer/AgeOfConquest.Dev.sln -c Release --filter FullyQualifiedName~WorldRoadsTests
```

Benchmark formacji: `dotnet run --project Developer/Aoc.Launcher -c Release -- benchmark-formation 20000 120`. Stara komenda `benchmark-roads` jest aliasem bez premii prędkości.

## Mgła wojny (RTS-02.11)

- W menu gry strategicznej opcja **Mgła wojny** jest domyślnie aktywna. Wyłączenie pozostawia pełny podgląd świata; restart zachowuje opcję, ale resetuje odkrycie mapy.
- Jednostki i przejęte osady odkrywają teren. Odkryty teren pozostaje w pamięci, natomiast aktualna widoczność wygasa. Nie można śledzić ukrytych jednostek ani odczytywać bieżącej własności ukrytych osad.
- Spacja nadal zmienia kamerę, T przełącza nakładkę terytoriów z zachowaniem reguł widoczności. Rozkazy ruchu poza drogami i w nieodkryte obszary pozostają dostępne. F6 jest wyłączone przy aktywnej mgle.
- Bezpośredni prototyp deweloperski zachowuje pełny podgląd, chyba że w Inspectorze włączono Use Fog Of War.
- Testy: `dotnet test Developer/AgeOfConquest.Dev.sln -c Release --filter FullyQualifiedName~WorldFogTests`. Szczegóły i ograniczenia: `docs/RTS-02.11_FOG.md`.

## Pory roku i środowisko (RTS-02.12)

- W menu gry wybierz porę roku (wiosna, lato, jesień, zima), pogodę (bezchmurnie, pochmurno, deszcz, śnieg albo automatyczna sezonowa) i opcjonalny cykl dnia i nocy. Domyślne: lato, bezchmurnie, stałe południe.
- Jeden pełny dzień trwa 8 minut symulacji; pogoda sezonowa jest wybierana co 2 minuty z seeda. Pauza zatrzymuje zegar, restart zachowuje konfigurację i resetuje czas.
- Ustawienia grafiki: ogranicz efekty środowiskowe, aby wyłączyć opady i animacje, lub włącz jaśniejsze oświetlenie. Widok strategiczny automatycznie ogranicza animacje. Pory roku nie zmieniają jeszcze nawigacji, ekonomii ani walki.
- Testy: `dotnet test Developer/AgeOfConquest.Dev.sln -c Release --filter FullyQualifiedName~WorldEnvironmentTests`. Dokumentacja: `docs/RTS-02.12_ENVIRONMENT.md`. Unity/.NET, shader i pomiary wydajności nadal wymagają weryfikacji.

## Optymalizacja renderowania świata (RTS-02.13)

- `F7` w rozgrywce pokazuje liczbę widocznych i gotowych sektorów, cache, generowane/zwalniane siatki, instancje roślinności, zgłoszenia nakładek, zapisane transformaty ECS i trójkąty terenu. Podczas przełączenia kamery teren doczytuje się stopniowo; pauza nie zatrzymuje streamingu.
- W Unity wybierz `Age of Conquest > Open Prototype`, w Inspectorze ustaw `Render Stress World`, `Stress Units` na 20000 lub 50000, `Map Family` na Continent, `Forest Density` na Dense, `Use Fog Of War` oraz opcjonalnie `Use Ecs Unit Storage`, `Use Ecs Movement`, `Use Entities Graphics`. Włącz Play. Ten wariant automatycznie wybiera Huge i zachowuje normalne systemy symulacji; liczba żywych jednostek może zmienić się w trakcie testu. Inne rodziny map mogą mieć za mało lądu dla zadanej liczby.
- Zbierz Unity Profiler Timeline, Frame Debugger, pamięć i log `AOC frame sample` w widoku taktycznym i strategicznym. Liczniki F7 nie są pomiarami rzeczywistych GPU draw calls.
- Szczegóły: `docs/RTS-02.13_RENDERING.md`. Kompilacja, testy i pomiary wydajności nadal wymagają lokalnego Unity/.NET SDK.

## Walidacja map (RTS-02.14)

Przed rozpoczęciem generowanej bitwy sprawdzane są dane świata, nawigacja, osady, pozycje startowe, drogi, hydrologia, roślinność i terytoria. Maksymalnie cztery deterministyczne próby; poprawna mapa nie jest losowana ponownie z powodu ostrzeżeń o balansie lub liczbie osad. F7 pokazuje efektywny seed, liczbę prób i identyfikator mapy. Przy zmianie seeda pojawia się informacja na HUD. Restart zachowuje konfigurację oraz efektywną mapę.

Bez Unity (wymagany .NET 10 SDK), z katalogu głównego:

```powershell
dotnet run --project Developer/Aoc.Launcher -c Release -- validate-map SmallIslands 2 -12345 4 TestResults/map-validation-single.json
dotnet run --project Developer/Aoc.Launcher -c Release -- validate-maps 3 1729 TestResults/map-validation.json Dense
dotnet test Developer/AgeOfConquest.Dev.sln -c Release --filter FullyQualifiedName~WorldMapValidationTests
```

Druga komenda sprawdza **84 oryginalne seedy/konfiguracje** (7 rodzin × 4 rozmiary × 3 seedy), bez ponawiania, przy gęstych osadach i lasach. Zwiększenie liczby seedów do 32 daje 896 konfiguracji; maksymalnie 128 na kombinację. Kod wyjścia 1 oznacza co najmniej jedną odrzuconą mapę lub błąd polecenia. Raporty JSON zawierają metryki, ostrzeżenia, błędy i fingerprint; czasy są rzeczywistymi pomiarami dopiero po lokalnym uruchomieniu. Szczegóły: `docs/RTS-02.14_VALIDATION.md`, audyt `docs/RTS-02_AUDIT.md`. Nie wykonano jeszcze pełnych testów C# ani pomiarów Unity.

## ART-01/02: kierunek artystyczny i katalog zasobów

W Unity wybierz **Age of Conquest → Art → Open World Art Catalog**, aby utworzyć lub otworzyć opcjonalny katalog modeli i materiałów. `Validate World Art Catalog` sprawdza poprawność slotów. Puste sloty zachowują obecne modele zastępcze. Katalog obsługuje bliskie/dalekie modele jednostek, osady, roślinność i trzy szablony materiałów; oba renderery jednostek stosują wspólną politykę LOD. Teren proceduralny ma ciągłe UV i tangenty dla tekstur. Modele jednostek, osad i roślinności nadal są zastępcze. Kierunek: `docs/ART-01_DIRECTION.md`; instrukcja importu: `docs/ART-02_ASSET_PIPELINE.md`. Kolejny etap wizualny: ART-04. Weryfikacja Unity pozostaje otwarta.

## ART-03: teksturowany teren

Nowe tekstury trawy, ziemi, skał i śniegu są dołączone do projektu. Przy standardowym URP i pustym `groundMaterial` w opcjonalnym katalogu artystycznym są automatycznie używane na proceduralnej mapie. Nie trzeba importować ich ręcznie. Drogi, wyżyny i brzegi przechodzą płynnie w sąsiednie materiały; sezon zimowy miesza dodatkowy materiał śniegu. Geografia i nawigacja pozostają bez zmian.

W Unity wybierz **Age of Conquest → Art → Open Terrain Preview**, następnie Play. Podgląd jest osobną niezapisaną sceną, nie nadpisuje scen gry. W Inspectorze można zmienić Season przed Play. F7 wyświetla `Terrain: layered PBR` albo `Terrain: fallback/override`. Gra z normalnego menu również korzysta z nowych tekstur. W razie używania własnego `groundMaterial` katalog zachowuje nadrzędność tego materiału.

Po udanym imporcie zbuduj ponownie **Age of Conquest → Build Windows Game**, aby odświeżyć EXE w `Builds/Windows`. Testy: Unity Test Runner → EditMode → `TerrainSurfaceArtTests`. Oryginalne zasoby, format kanałów i ograniczenia: `docs/ART-03_TERRAIN.md`. Weryfikacja shaderów i wyglądu w Unity pozostaje otwarta.

## Roślinność (ART-04)

Nowy proceduralny pakiet modeli dębu, sosny, wierzby, krzewów, trawy, pni i strategicznych skupisk lasu działa automatycznie. Tekstury detali kory i liści są oryginalnymi zasobami projektu. Zachowano sezonowe barwy, wiatr, mgłę wojny, istniejące położenie roślin i przeszkody nawigacyjne. Własne poprawne modele z `WorldArtCatalog` nadal mają pierwszeństwo.

W Unity wybierz **Age of Conquest → Art → Open Vegetation Preview**, następnie Play. Przed Play możesz zmienić sezon; Spacja przełącza widok strategiczny, F7 pokazuje liczbę zgłoszonych trójkątów roślinności. Podgląd nie nadpisuje scen gry. Po sprawdzeniu przebuduj Windows Game. Testy: EditMode → `VegetationArtTests`. Zobacz `docs/ART-04_VEGETATION.md`. Dodatkowe dekoracje, pełne materiały liści, cienie i profilowanie pozostają otwarte.

## CK-04–06: klasyczna prezentacja (0.3.1)

Domyślna kamera ma nowy, **tymczasowy** profil kalibracyjny (pitch 45°, yaw 45°, zoom 18; zakres 10–32). W `PrototypeView` w Inspectorze ustaw `Classic Pitch`, `Classic Yaw`, `Classic Zoom` przed Play. Nie jest to pomiar oryginalnego Celtic Kings. Skala map i symulacja pozostają bez zmian.

Domyślnie jednostki wykorzystują nowy instancjonowany renderer sprite'ów 2.5D (`Use Classic Sprites`), z osobną warstwą cieni. `Use Entities Graphics` ma pierwszeństwo i pozwala porównać wcześniejszy renderer 3D; oba wyłączone oznaczają wcześniejsze GameObjects. Atlas zawiera wyłącznie oryginalne zastępcze grafiki, 5 archetypów × 8 kierunków × 8 próbek animacji. Nie są to grafiki Celtic Kings ani finalne modele historyczne. F7 wyświetla liczbę sprite'ów i paczek renderowania. W budynkach i roślinności pozostają modele 3D.

HUD rozgrywki, etykiety, ramka zaznaczania, diagnostyka i komunikaty przeniesione z IMGUI do UI Toolkit (wczesne CK-11.0). Sprawdź poprawność tekstu PL/EN oraz klikanie i pauzę. Wygenerowany renderer URP jest aktualizowany do Forward+ jeśli wcześniej był Forward. Ostrzeżenie `water_access_balance` nadal jest prawidłowym ostrzeżeniem generatora.

W Unity: Age of Conquest → Setup Universal Render Pipeline, następnie Open Main Menu lub Open Prototype → Play. Po sprawdzeniu przebuduj Windows Game. Testy: EditMode → ClassicSpriteAnimationTests. Szczegóły i bramki pomiarów: `docs/ck/CK-04_06_PRESENTATION.md`. Unity i .NET nie były dostępne w środowisku autora.

## CK-07/08: klasyczny teren i roślinność 2.5D (0.3.2)

Nowe domyślne materiały lądu korzystają z ośmiu oryginalnych tekstur diffuse, bez efektu połysku PBR. F7: `Terrain: classic diffuse`; starszy PBR pozostaje awaryjną ścieżką. Drzewa, krzewy i trawy używają atlasu sprite'ów (F7: `Foliage 2.5D`). Korony i pnie są na jednej karcie, drzewa w bliskim LOD mają osobny cień. Własne poprawne taktyczne modele roślinności lub wyłączone `Use Classic Foliage` zachowują poprzedni renderer; strategiczne skupiska lasu pozostają bez zmian.

Unity → Age of Conquest → Art → Open Vegetation Preview → Play. Porównaj z Open Terrain Preview, następnie Open Main Menu. Sprawdź F7, Spację, zoom, zasłanianie jednostek, krawędzie sektorów, lato i zimę oraz mgłę wojny. Przebuduj Windows Game. Testy: EditMode → ClassicEnvironmentArtTests. Szczegóły: `docs/ck/CK-07_08_ENVIRONMENT.md`. Nie potwierdzono kompilacji Unity ani zgodności wizualnej z oryginałem; grafiki to pierwsze niezależne próbki, nie zdekodowane zasoby CK.


## CK-09/10: architektura i jednostki (0.3.3)

W zwykłej rozgrywce domyślne osady korzystają z sześciu oryginalnych kart 2.5D (wioska, twierdza, miasto w dwóch stylach), a jednostki z rozszerzonego atlasu 640 klatek. Przejściowo frakcja 0 ma wygląd galijski, frakcja 1 rzymski; neutralne osady wybierają styl deterministycznie po ID. Zdobycie osady zmienia barwę sztandaru, nie jej architekturę. To wybór prezentacji, a nie nowy model cywilizacji. Własne poprawne modele osad i materiał budynków nadal działają jako override.

W Unity wybierz Age of Conquest → Open Main Menu, rozpocznij mapę Continent, ustaw Medium i wyłącz mgłę na czas oceny graficznej. F7 pokazuje `sites 2.5D` oraz `Sprites`. Spacja przełącza mapę strategiczną; po powrocie sprawdź proporcje, etykiety, przechodzenie za osadami i zmianę właściciela. Wykonaj Build Windows Game, aby odświeżyć EXE. Testy: EditMode → ClassicSettlementArtTests i ClassicSpriteAnimationTests.

Pakiet jest niezależnie rysowanym prototypem, nie skopiowaną grafiką Celtic Kings. Pięć istniejących archetypów nie zastępuje pełnego rosteru. Animacje pozostają próbkowane, osady są kompozycjami wizualnymi bez indywidualnych funkcjonalnych budynków. Dokładna skala, pełne animacje i zgodność stylu wymagają CK-12; reguły rozgrywki, narody i komplet klas — CK-13. Zobacz `docs/ck/CK-09_10_SETTLEMENTS_UNITS.md`.

## CK-11/12: klasyczny HUD i pomiar obrazu (0.3.4)
Górny pasek pokazuje wybór i zdrowie, dolny pasek rekrutuje i steruje widokiem. Zasoby pozostają tymczasowo globalne (oznaczone jako zasoby prototypu). Ctrl+1–9 zapisuje grupę, 1–9 przywołuje; rekrutacja wyłącznie przez pasek. F8 zapisuje PNG oraz JSON w `Application.persistentDataPath/VisualCaptures` i podaje ścieżkę w logu. F7 nadal jest diagnostyką. Szczegóły pomiarów: `docs/ck/CK-11_12_HUD_VISUAL_VALIDATION.md`. Zgodność z oryginałem oraz testy Unity pozostają otwarte.

## CK-13.1–13.2: katalog jednostek i walka klasyczna (0.3.5)

Normalna gra uruchamiana z menu włącza klasyczne reguły. W bezpośrednim prototypie można zaznaczyć `Use Classic Rules` przed Play; izolowane benchmarki pozostają domyślnie referencją wcześniejszego balansu. Galowie i Rzymianie mają po osiem klas oraz wspólnego bohatera. Przycisk `Jednostki` / `Roster` przełącza trzy strony rekrutacji. Nazwy, zdrowie, przedział ataku, obrony, koszt złota i surowe prędkości odpowiadają `docs/ck/UNIT_REFERENCE.csv`. Druid i kapłan nie zadają obrażeń bezpośrednich; zaklęcia nie są jeszcze dostępne. Warianty dodatkowych klas nadal używają najbliższego istniejącego archetypu graficznego.

Walka używa deterministycznego trafienia w 13. ticku od rozpoczęcia ataku i 22-tickowego cyklu, zaokrąglonych z próbki GSwordsman. Zasięg, prędkość, wzór obrażeń i uniwersalny czas ataku są tymczasowymi założeniami, nie zweryfikowaną zgodnością z oryginałem. Osady nadal korzystają z globalnego magazynu prototypu; rekrutacja klasyczna pobiera koszt złota z instrukcji, bez wymyślonego kosztu żywności. Lokalna gospodarka i populacja są następnym etapem. Nie ma jeszcze statków, katapult, mułów, Teutonów, umiejętności specjalnych ani wyboru nacji.

```powershell
dotnet test Developer/AgeOfConquest.Dev.sln -c Release --filter FullyQualifiedName~ClassicCombatTests
dotnet test Developer/AgeOfConquest.Dev.sln -c Release
```

13 nowych testów współdzielonych, kompilacja i wykonanie pozostają otwarte. Szczegóły: `docs/ck/CK-13_01_02_UNITS_COMBAT.md`.

## CK-13.3/13.4 — Lokalna gospodarka i populacja

W menu strategicznym wybierz populację początkową twierdzy 50/100/150. W trybie klasycznym każda osada ma niezależny magazyn. Twierdze/miasta produkują złoto, wioski żywność, co 2 sekundy. Wybierz własną osadę LPM, aby sprawdzić jej złoto, żywność i populację; bez wybranej osady pasek pokazuje twierdzę macierzystą. Rekrutacja w twierdzy/mieście zużywa lokalne złoto i jednego mieszkańca, przy zachowaniu minimum 10. Symbol × przy klasie oznacza brak uprawnień lub zasobów. Wybrana obca/neutralna osada nie przekierowuje rekrutacji do domu. Przechwycone zapasy pozostają w tej samej osadzie. Transport, głód, szczegółowe budynki i wyposażenie nie są jeszcze wdrożone. Wzrost +1/20 s, 220 startowej żywności oraz neutralne zapasy/populacja są jawnymi przybliżeniami. Testy: `dotnet test Developer/AgeOfConquest.Dev.sln -c Release --filter FullyQualifiedName~ClassicEconomyTests`. Zobacz `docs/ck/CK-13_03_04_ECONOMY.md`.
