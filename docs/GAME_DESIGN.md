# Game design document — v0.2.14

> **Superseded design baseline:** CK-01–03 establish original Celtic Kings: Rage of War as the exclusive reference. Existing mechanics below are prototype history; use `ck/CK-02_MECHANICS.md` and `ck/CK-03_GAP_AUDIT.md` for current requirements. No Imperivm reference.


## Vision
An original Windows x64 spiritual successor to Celtic Kings: Rage of War. Preserve the recognizable settlement-centered RTS/RPG loop, classic camera and map readability, while modernizing rendering, performance and mechanics selectively. Single-player is the initial focus. The working title is Age of Conquest. All names, models, scenarios and code must be original or appropriately licensed.

## Core loop
Scout → secure villages → grow income → recruit and organize troops → contest supply routes → assault the opposing fortress. Resource and military decisions should be understandable without repetitive micromanagement.

## Classic identity and modernization
- Fixed high-angle orthographic tactical view with a full-map strategic view (Space), smooth zoom, screen-edge pan and stable orientation. Free rotation is not the default; commands remain available from the strategic view. Camera changes never affect simulation outcomes.
- Classic-inspired procedural map families: Coastal, Island, Small Islands, Large Islands, Mountainous, Continent and Mediterranean. Original layouts, seeds, terrain, settlements, roads and waters; validate reachability and fair starts. Seven topology families are authored in RTS-02.5; their complete visual identity, naval logistics and fairness remain design targets.
- Preserve existing towns/forts and villages as economic and territorial anchors; upgrade their internal facilities rather than forcing a base-building loop. Physical supply caravans, population, recruiting, heroes leading armies, morale, sieges and asymmetric factions are central.
- Full 3D assets with classic visual proportions and readable faction colors; prefer legibility over cinematic camera angles or gratuitous effects. Strategic overview uses cheap unit/army representations and independent simulation.
- Support at least 20,000 simultaneously active units across long matches (movement, combat, AI, logistics, population and orders). Test 5k/10k/20k and stress 30k/50k. Never present those targets as achieved before profiling; avoid an arbitrary 5k gameplay cap.
- First player journey: offline launcher → bootstrap → main menu → strategic skirmish against AI → map configuration → tactical/strategic views. Adventure/campaign, historical battles and advanced diplomacy follow a verified playable skirmish alpha.
- No multiplayer mode or networking infrastructure in the initial alpha. Preserve stable identities, tick-stamped commands, single authoritative simulation, save/replay and state hash contracts as foundations for possible future networking.

## First vertical slice (current prototype, not target limits)
- Four world-size presets (96 × 64 through 768 × 512) and seven map families; two home forts, three baseline neutral villages and optional additional neutral cities, forts and villages.
- Two placeholder factions, initially symmetrical (blue/red); civilization differentiation comes later.
- Five archetypes: infantry, spearman, archer, cavalry and hero. Hero begins in the army; cannot be purchased in this build.
- Gold and food income once per second; recruit at owned home fortress.
- Select and issue move or attack orders; simple spacing of destinations.
- Uncontested capture takes 100 ticks (5 s). Contested or abandoned capture resets. Capturing an enemy home fortress ends the match; simultaneous capture is a draw.
- A simple AI recruits and dispatches units toward villages and then the opposing fort.
- Original primitive geometry; no reused Imperivm assets.

## Target systems
Hero talents and items; cohesive squads and morale; settlement population, upgrades and production; logistics and supply; fog of war; terrain-aware pathfinding; civilization identities; tactical and strategic AI; save/replay; editor and modding. Multiplayer is deferred beyond the initial alpha.

## Design rules
- AI plays by the same economic rules as the player in standard difficulties.
- Avoid permanent snowball bonuses that make recovery impossible.
- Automation reduces repetitive orders, not tactical agency.
- Prefer readable terrain, units, and combat feedback over expensive visual effects.
- Start with a playable vertical slice, then expand only after measuring it.

## Non-goals for 0.1
Campaigns, historical simulation, networking, complete hero equipment, building construction, complex supply routes, final art, matchmaking, commercial packaging.

## Initial frontend (RTS-01.2)
The player opens the main menu after the standalone launcher. Strategic Game currently offers the Borderlands prototype (two factions, configurable settlement density/count, capture the enemy fortress). Adventure, save loading and scenario editor are shown as disabled until implemented; local settings and profiles are available. There is no multiplayer menu. The menu uses original antique-inspired artwork and readable controls. The dedicated strategic view, map families and 20,000 active-unit target remain design requirements.

## Local profiles and accessibility baseline (RTS-01.3)
The initial offline game supports local named profiles, English/Polish language, display/quality and frame pacing choices, master volume, camera sensitivity and input presets. Profiles are not accounts or save games. Preserve fixed classic camera geometry and future full-map view in RTS-02; preference changes are presentation-only. Target 20,000 active units remains unchanged.

## Classic tactical camera (RTS-02.1)
The authored rig uses a fixed high-angle 60° pitch and 45° yaw, with orthographic projection and cursor-anchored easing. These are starting artistic values, not measurements of Celtic Kings; tune after visual comparison in Unity. Camera controls operate in screen directions and stay separate from the simulation. Home centers on the fortress, F centers on selected living units; Space toggles the full-map strategic view and restores the previous tactical pose. The overview uses temporary cell/faction groups, rather than actual army objects, with selection and orders routed through the existing command queue. No mandatory rotation or low cinematic camera.

## Terrain foundation (RTS-02.4)
The first generated land map uses deterministic hills and lowlands, passable grass/highlands and blocked rock. Fixed, reserved settlement corridors support the existing Borderlands layout; they are not final road generation. World size and seed are selectable before an offline match. The seven classic-inspired families, coastlines/water, natural placement, forest cover and climate remain design goals. Keep the high-angle tactical camera and full-map overview readable.

## Classic map families (RTS-02.5)
Coastal has a single irregular coastline, Island one principal island, Small Islands four landmasses with a playable main island, Large Islands two large islands, Mediterranean two shores and a central island, Continent rolling land and Mountainous stronger ridges. These are original, seeded interpretations rather than exact copies. The five water families share a deterministic land/water mask and the current prototype starts on one connected component. This is a temporary land-only victory rule until naval transport and natural settlement placement are implemented. Keep the 20,000 active-unit target and the fixed tactical/strategic camera contract unchanged.

## Hydrology (RTS-02.6)
Continents and mountainous worlds now have an inland lake and river outlet; sea families retain their classic-inspired masks. Water is a strategic barrier for ground forces. A logical depth map, water regions and dry-bank placement candidates prepare eventual ports, bridge crossings and naval transport. Actual naval gameplay, natural multi-island settlement distribution, richer water art and broad fairness validation are future work. Maintain the classic camera and 20,000 active-unit gameplay target.

## Forests and landscape
Forests should retain the classic readable natural-map character. RTS-02.7 authors seeded clustered oak, pine and willow plus non-blocking shrubs and grass. Forest density is a skirmish option; it cannot cut off settlements or coast access in the current prototype. Trees are currently permanent isolated navigation-cell obstacles; forestry, cover bonuses, seasonal foliage and richer environmental art remain design targets. Strategic canopy patches are presentation-only.

## Settlement distribution (RTS-02.8)
The initial offline skirmish now supports a configurable requested total of 5–96 settlements. Extra sites occupy connected dry, gentle land with clear footprints and seeded spacing; the existing five sites remain compatible. Cities, forts and villages have different prototype sizes and income; cities favor nearby water when feasible. Ownership and capture are still prototype rules, with victory tied to the enemy home fort. Ports, true resource production, population, complete city layouts and multi-island distribution remain later systems. Capacity and fairness must be validated rather than assuming every count can fit.

## Territory and ownership (RTS-02.9)
Settlements are territorial anchors. Each reachable dry cell belongs to the nearest settlement by four-neighbor distance; regions retain stable identity while political ownership follows capture. Neutral regions and unclaimed isolated land are distinct; an active hostile capture or opposing presence marks a region disputed without prematurely transferring it. Ownership does not prevent army movement. Strategic overlay defaults on, tactical overlay off; both can be toggled with T. Future economy, roads, diplomacy and fog-of-war should consume territory snapshots rather than redefine them.

## Roads and optional traversal (RTS-02.10)
Roads are a visual and potential economic feature, never a mandatory movement graph. Ordinary troops retain access to all walkable terrain and enemy or neutral territory. Since 0.5.1.2, main/local roads, open land and walkable highlands all use 100% base speed; movement routing is road-neutral. Forest obstacles still represent individual blocking cells; additional forest traversal penalties and unit-specific terrain preferences are future balancing work. Transportation routes can query current territorial exposure; no trade permissions or supply simulations are imposed yet. Actual caravans, bridges, ships and ports remain future gameplay.

## Fog of war (RTS-02.11)
The strategic camera is not an omniscience toggle. Each faction has separate unexplored, remembered and visible cells. Owned settlements, heroes and troops provide sight; last-seen settlement owners are retained without live hidden capture information. Fog is a skirmish rule, enabled by default, not a local visual cheat. Hidden units cannot be explicitly targeted and existing pursuit retains its last observed destination. Blind movement and off-road exploration remain legal. This foundation uses quantized radius sight, not height/obstacle occlusion. No online anti-cheat or save/replay persistence is claimed.

### World presentation performance
The tactical camera and whole-world strategic view share chunk visibility. Presentation streams within per-frame work limits and does not change simulation state. Exact planar coalescing preserves navigation and picking geometry. Territory colors and fog are player-private overlays; neither restricts movement. The performance target remains 20,000 active units in real long matches, not a count of rendered markers.


### Map acceptance (RTS-02.14)
Generated worlds must permit all current home armies and settlement sites to share reachable land and preserve off-road movement. A playable asymmetric map or a capacity shortfall remains valid, with explicit warnings. Generation retries only hard failures, using a bounded deterministic seed sequence. Map fairness is a measurable design input, not a promise of equal outcomes. The economy, naval transport and later unit design will extend these checks.


## Art foundation

See `ART-01_DIRECTION.md` for the visual direction and `ART-02_ASSET_PIPELINE.md` for the Unity catalog, asset contracts and validation workflow. Production art is deferred to ART-03 onward.
