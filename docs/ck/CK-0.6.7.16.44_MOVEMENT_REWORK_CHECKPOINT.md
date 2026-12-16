# 0.6.7.16.44 — Classic movement rework I (candidate)

Base: 0.6.7.16.43.3. Exclusive reference: original Celtic Kings: Rage of War supplied in `CK_RageOfWar.rar`.

## Source audit

The original distribution contains compiled engine code, not the C++ implementation. Script calls and class attributes establish semantics, not internal algorithm identity. No native engine decompilation or original runtime capture was performed.

- `data.pak`: 876 archive entries; 360 VS scripts scanned, 89 matching movement-related calls (not all exclusively movement scripts).
- `PATHFINDERINIT.VS`: area discovery, direction and point-to-area initialization, connectivity and high-resolution connectivity, then completion.
- `SUBAI/UNIT_MOVE.VS`: `Goto(pt, 0, 2000, true, 0)` in a loop; smart move, advance, patrol, follow and enter scripts use separate behaviours.
- `SUBAI/HERO_MOVE.VS`: `FormSetupAndMoveTo(pt, 0, 0, true)`, followed by `FormKeepMoving(1500)` while `HasPath`; attached units use `FormAcceptMove` and `FormKeepMoving(1000)` (`UNIT_FORM_MOVE.VS`). `HERO_ADVANCE.VS` has a specific army-outside wait, not evidence that every ordinary selection waits before moving.
- `SUBAI/GATE_IDLE.VS`: `LookAround(350)`, enemy presence wins over friendly presence, otherwise close, `Sleep(500)`. Manual temporary open/close scripts sleep 10000.
- `FORMATIONS.XML`: Line, Block, Horse Wings (default), Ranged Wings. Width/height and role-specific offsets are explicit; native placement/steering is not.
- `CLASSES/UNIT.SC.XML`: radius 15, formation_radius 26, speed 50; `CLASSES/HERO.SC.XML`: radius 30, formation_radius 45, speed 120. Values are original reference units, not measured real-world velocities.
- `PATCH1.PAK/TERRAIN/TERRAINS.XML`: layer 12 shallow water, 13 deep water. The source has a hardcoded index comment and explicit water-pass metadata; exact native walkability is not proven by this XML alone.

### File hashes

| Source | SHA-256 |
|---|---|
| `Celtic kings.exe` | `86fc9f80e74c69ce79db33789ea3ea81174d002ee9b231dd65cb4513811fe83d` |
| `data.pak` | `763580361887d7a330cf3f332e406303734412d85e23fca22365452246f3a7d4` |
| `PATCH1.PAK` | `fc599f148c6e15cb629f6bcd59c344e6020cb120f54627f7ddc2b0ef8089e240` |
| `update.pak` | `52e7b96f9dd57a382d3e6b0a550be1707ec24aab6841adae71cd2a50e6b8da2d` |
| `data.pak/PATHFINDERINIT.VS` | `db0ba70b05b91bf1f7dafcb3aee2299d18a78d0a89f833a10cfdbecd8492049d` |
| `data.pak/SUBAI/UNIT_MOVE.VS` | `3dc1a71ffd57ff04f6ff810be87c2006dab5b6efee7fe92a75609b5827706ed8` |
| `data.pak/SUBAI/HERO_MOVE.VS` | `e1ab03241b7be14c083bd2917ec2919c8183a5adf0c4976f88cf04602754cedb` |
| `data.pak/SUBAI/UNIT_FORM_MOVE.VS` | `34265b0abee014a4e2b315cfe17d454dc54f41998405752a56a6d4e5c641f9e3` |
| `data.pak/SUBAI/GATE_IDLE.VS` | `362ed5531a2615885f0ccc3eaf7b20a665fe7de500a34d43091d0e5e34aee2f8` |
| `data.pak/FORMATIONS.XML` | `b6cde608e6aadc78ebdc175cde26b29654ce39ad42a3d2ee53c4a45ba2c2d76f` |
| `data.pak/CLASSES/UNIT.SC.XML` | `b5cf266fe56bfee3c001a0b0522ceb8a3344251fe0d8677b5dfb31cb5b109dc1` |
| `data.pak/CLASSES/HERO.SC.XML` | `b6a46d372cd63b0843a346cf1514fa5b9d6f29146b87536ccd3a726c6a91ffb2` |

### Raw pass-grid counts by map

The pass grid has one bit per 16 source units, terrain has four bits per 64 units. Each terrain sample spans a 4×4 block of pass samples. These are counts of raw bits, not an engine-level assertion of passability. Preserve pass=1; do not allow layer 13 on land.

| Map | Shallow bit 0 | Shallow bit 1 | Deep bit 0 | Deep bit 1 |
|---|---:|---:|---:|---:|
| Ascendency.bfhp | 688 | 0 | 0 | 0 |
| Battle for Stonehenge.BFHP | 10 | 22 | 0 | 0 |
| Four kingdoms.BFHP | 5 | 91 | 0 | 0 |
| I of the sea.BFHP | 62460 | 8116 | 256780 | 23652 |
| Island chaos.BFHP | 45013 | 7419 | 249320 | 15304 |
| Island troubles.BFHP | 196377 | 29799 | 1310718 | 63474 |
| Islands war.BFHP | 154096 | 23808 | 275796 | 28988 |
| Mountain Battlegrounds.BFHP | 42 | 22 | 0 | 0 |
| North and South.BFHP | 14616 | 1752 | 30395 | 1861 |
| River of Teutons.BFHP | 10 | 22 | 0 | 0 |
| Riverside.bfhp | 27301 | 8939 | 8109 | 3635 |
| Shattered lands.BFHP | 65123 | 12877 | 128162 | 14030 |
| The Teuton Sun.BFHP | 206498 | 31582 | 309833 | 34887 |
| The battle for survival.BFHP | 28973 | 3955 | 56344 | 3912 |
| The cross shaped islands.BFHP | 125919 | 33521 | 302810 | 39926 |
| The deadly triangle.BFHP | 42136 | 7656 | 225282 | 28782 |
| The fall of Avalon.BFHP | 0 | 0 | 0 | 0 |
| The mountain wall.BFHP | 5 | 11 | 0 | 0 |
| The northern coast.BFHP | 38953 | 2823 | 208908 | 14148 |
| Trial of heroes.BFHP | 10 | 22 | 0 | 0 |
| Volcano.BFHP | 0 | 0 | 0 | 0 |
| X marks the spot.BFHP | 76513 | 13727 | 256453 | 33291 |
| Total | 1084748 | 186164 | 3618910 | 305890 |

## Current implementation versus candidate

- Navigation uses reverse cardinal distance fields; large worlds use chunk-local connected components and portals. Generated cells are 2000 mm, authored cells 250 mm. Movement uses a shared integer Manhattan kernel at 20 Hz. At equal-axis diagonal movement its Euclidean displacement is approximately 70.7% of cardinal movement. This kernel has not been changed in this candidate.
- Ordinary selection previously installed a synchronized march and blocked the leader while exact slots were assembled. That policy is removed from ordinary selections. Existing formation slots, hero army coordination and explicit tactical commands remain.
- The new conditional gate graph links physical regions separated by removable gate claims only. Actual closed collision remains. Eligible ownership, gate mode, automatic activation range and admitted native gate panels are checked. When a physical path is unavailable, the route heads to a reachable side of a gate. Original order remains intact. Enemy and occupancy checks still govern actual opening. A longer physical detour can still take priority; gates sharing static/overlapping claims are not assumed passable.
- Smoothing uses up to six additional cardinal route steps and a bounded exact collision ray. Weighted paths stay unchanged. A valid intermediate waypoint can survive crossing a cell boundary. This is a candidate technique, not a reconstruction of SPF internals.
- Authored land routing keeps the raw pass bits and excludes deep water. Dry geometry/admission remains separate. Generated Classic land uses the current visual deep-water threshold (2000 mm), without altering dry road-generation or ship navigation. Exact shallow speed and depth rules of the original are unknown.
- Gate planning can allocate connected-region overlays per tick/faction when needed. Profiling required. Local collision avoidance remains disabled by existing Classic rules. Unit radii, pathfinding algorithm and actual turning/formation speed need runtime evidence.

## Regression and manual acceptance

Run with Unity closed: `py -3 tools/run-classic-acceptance.py --tests-only`.
NUnit: conditional gate claims (two scales), ordinary selection without assembly, authored shallow mask, procedural shallow mask and collision-safe smoothing. Existing hero-formation regression remains; the old ordinary-selection assembly expectation is replaced. NUnit has not been run here (no Unity/.NET).

1. Riverside: select a unit inside an allied settlement and click outside a closed automatic gate, without intermediate clicks. Repeat outside-to-inside and two gates. Confirm no enemy/manual-closed bypass and no wall crossing.
2. Repeat a straight movement, diagonal movement, around a tree/mur and across an open gate with one unit; compare original/candidate at matching game speed and camera.
3. Cross a shallow area with infantry in both original and candidate; test blocked shoreline, deep water and ships separately. Generated maps are provisional.
4. Select 2, 10 and 30 ordinary units; click target, immediately change direction, and verify independent motion without group assembly pauses. Test attached hero army separately (still open).
5. Narrow passages and two opposing columns: record congestion and overlap; 5k/10k/20k benchmark and determinism after runtime tests.
6. Only measure and implement the remaining hero formation, movement metric, collision radii, animation turns and SPF behaviour after evidence. No HD or Adventure scope.

## Script scan inventory

The following files matched movement-related function names during the lexical scan. They are evidence locations, not proof of complete semantic reverse engineering.

- `PATHFINDERINIT.VS`
- `SUBAI/BOAR_TOOTH_USE.VS`
- `SUBAI/DEER_IDLE.VS`
- `SUBAI/DEER_MOVE.VS`
- `SUBAI/DRUID_GHOST.VS`
- `SUBAI/DRUID_HEAL_GROUND.VS`
- `SUBAI/DRUID_HELP_SACRIFICE.VS`
- `SUBAI/DRUID_HIDE.VS`
- `SUBAI/DRUID_HIDE_UNIT.VS`
- `SUBAI/DRUID_IDLE.VS`
- `SUBAI/DRUID_MIST.VS`
- `SUBAI/DRUID_MOVE.VS`
- `SUBAI/FISH_IDLE.VS`
- `SUBAI/GATE_IDLE.VS`
- `SUBAI/GHOST_MOVE.VS`
- `SUBAI/HEN_IDLE.VS`
- `SUBAI/HERO_ADVANCE.VS`
- `SUBAI/HERO_AI_ATTACK_GATE.VS`
- `SUBAI/HERO_AI_KILLALL.VS`
- `SUBAI/HERO_APPROACH.VS`
- `SUBAI/HERO_ATTACK.VS`
- `SUBAI/HERO_ATTACK_UNIT_TYPE.VS`
- `SUBAI/HERO_BOARD.VS`
- `SUBAI/HERO_CAPTURE.VS`
- `SUBAI/HERO_DROPITEM.VS`
- `SUBAI/HERO_ENTER.VS`
- `SUBAI/HERO_GETITEMS.VS`
- `SUBAI/HERO_GIVEITEM.VS`
- `SUBAI/HERO_HOLD_POSITION.VS`
- `SUBAI/HERO_IDLE.VS`
- `SUBAI/HERO_MOVE.VS`
- `SUBAI/HERO_MOVEINFIGHT.VS`
- `SUBAI/HERO_PATROL.VS`
- `SUBAI/HERO_PUTITEM.VS`
- `SUBAI/HERO_RETREAT.VS`
- `SUBAI/HERO_SMARTMOVE.VS`
- `SUBAI/HERO_SNEAK.VS`
- `SUBAI/HERO_STAND_GROUND.VS`
- `SUBAI/HERO_STAY_HIDDEN.VS`
- `SUBAI/HERO_TELEPORT.VS`
- `SUBAI/HERO_TRANSPORT.VS`
- `SUBAI/MELEE_ATTACK.VS`
- `SUBAI/PEACEFUL_MOVE.VS`
- `SUBAI/PEASANT_ENTER.VS`
- `SUBAI/SETTLEMENT_BEHAVIOR_AMBIENT.VS`
- `SUBAI/SHIP_AITRANSPORT.VS`
- `SUBAI/SHIP_BOARD.VS`
- `SUBAI/SHIP_IDLE.VS`
- `SUBAI/SHIP_UNBOARD.VS`
- `SUBAI/SHIP_UNBOARD_ALL.VS`
- `SUBAI/TEUTON_ENTER_TENT.VS`
- `SUBAI/UNIT_ADVANCE.VS`
- `SUBAI/UNIT_ADVANCE_ENTER.VS`
- `SUBAI/UNIT_APPROACH.VS`
- `SUBAI/UNIT_ATTACH.VS`
- `SUBAI/UNIT_ATTACK_UNIT_TYPE.VS`
- `SUBAI/UNIT_BOARD_COMMON.VS`
- `SUBAI/UNIT_BUILD_CATAPULT.VS`
- `SUBAI/UNIT_CAPTURE.VS`
- `SUBAI/UNIT_DROPITEM.VS`
- `SUBAI/UNIT_ENTER.VS`
- `SUBAI/UNIT_EXPLORE.VS`
- `SUBAI/UNIT_FOLLOW.VS`
- `SUBAI/UNIT_FORM_MOVE.VS`
- `SUBAI/UNIT_GETITEM.VS`
- `SUBAI/UNIT_GETITEMS.VS`
- `SUBAI/UNIT_GIVEITEM.VS`
- `SUBAI/UNIT_GO_TALK.VS`
- `SUBAI/UNIT_GUARD.VS`
- `SUBAI/UNIT_MOVE.VS`
- `SUBAI/UNIT_MOVE_ENTER.VS`
- `SUBAI/UNIT_PATROL.VS`
- `SUBAI/UNIT_PROTECT.VS`
- `SUBAI/UNIT_PUTITEM.VS`
- `SUBAI/UNIT_SMARTMOVE.VS`
- `SUBAI/UNIT_STAND_POSITION.VS`
- `SUBAI/UNIT_STAY_HIDDEN.VS`
- `SUBAI/UNIT_TALK.VS`
- `SUBAI/UNIT_TELEPORT.VS`
- `SUBAI/UNIT_TRANSPORT.VS`
- `SUBAI/UNIT_WALK_AND_DIE.VS`
- `SUBAI/UNIT_WANDER.VS`
- `SUBAI/WAGON_ATTACK.VS`
- `SUBAI/WAGON_FOLLOW.VS`
- `SUBAI/WAGON_IDLE.VS`
- `SUBAI/WAGON_MOVE.VS`
- `SUBAI/WAGON_UNLOAD.VS`
- `SUBAI/WOLF_IDLE.VS`
- `SUBAI/WOLF_LEAD.VS`

## Verification

Python tooling: 349/349 tests passed across 39 modules (loaded directly with importlib because filenames contain hyphens). C# and native runtime tests pending. No LocalClassicArt changes.
