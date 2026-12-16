# CK-13.7 — Hero squads (0.5.0)

## Reference and scope

Exclusive reference: original Celtic Kings: Rage of War. The local HMMSYS reader
was used against the previously CRC-checked `data.pak` extracted from the supplied
CK archive. `CLASSES\HERO.SC.XML` declares `max_army=50`, `formation_radius=45`,
`heroarmyexpgain=25`, and separate move/attack/formation methods. `FORMATIONS.XML`
declares Line, Block, Horse Wings (default) and Ranged Wings, with distinct roles
for horses, ranged units and mages. `CK-02_MECHANICS.md` documents the Freedom
speciality and the manual's per-hero 50-unit command limit. The exact original
spacing, attach radius/travel, steering, bonus formulas and experience transfer
have not been reverse-engineered or runtime-calibrated. No original data or
textures are included in this project delivery.

## Implemented source

- Match-owned `HeroSquadRoster` indexes each soldier by stable ID and each hero
  by a sorted roster. Heroes can command up to 50 soldiers independently;
  capacity excludes the hero. An attached unit can be explicitly transferred
  to another owned living hero, but a full destination leaves old membership
  intact. Invalid, foreign, dead, duplicate and unsupported candidates do not
  join. Heroes, mules, Viking Lord and Liberatus cannot be followers (the last
  two carry Freedom). A mage can join as support.
- Attach, detach, disband, formation, group move and group attack are queued at
  the existing deterministic 20 Hz simulation boundary. Ownership and capacity
  are checked again there. Death/slot-swap retirement removes membership;
  death of a hero releases surviving members and their march-speed caps.
- Four integer formation layouts: Line (front), Block (rings around hero,
  support allocated inner positions), Horse Wings (cavalry flanks), Ranged Wings
  (archer flanks). Front/support rows are distinct; direction is cardinal and
  spacing 1,400 mm is provisional. For a blocked ideal slot, search at most
  625 nearby lattice points, preserving spacing and navigation clearance.
  If a complete move formation cannot be placed, keep previous orders. This is
  placement, not a guarantee of connected or congestion-free paths.
- The hero and members receive independent walkable goals through existing
  movement/navigation. A group march is capped by the slowest member's base
  speed; individual move/attack or detachment releases that unit's cap. Combat
  interruptions, roads, terrain and obstacle detours can break cohesion.
  Group attack fans out ordinary target orders to combatants; noncombatants
  get a one-shot staging order behind the currently visible target if a suitable
  position exists. They do not gain an attack. No hidden target tracking added.
- Selection and HUD: with exactly one owned selected hero, the first four
  buttons are Attach, Detach, Formation, Select army. Select an owned settlement
  or clear selection to return to recruitment. Selecting only a hero gives group
  move/attack; explicit mixed selections expand hero memberships once and use
  existing generic group placement/attack without duplicate orders. Ctrl+1–9
  still records a selection bookmark, not authoritative membership. No changes
  to classic renderer, shaders or dependency versions.
- Added optional original icon strips from SPECIALS/ATTACH, SPECIALS/LEAVE ARMY
  and four STATES/* FORM entries. Both skins supported except Roman ATTACH is
  absent from the source directory; the fallback remains text. Existing packs
  continue to load. Re-exporting the HUD is optional. No PNGs shipped.

## How to exercise

1. Start a normal Strategic game with classic rules. Select the home hero and
   Shift-click several friendly soldiers (or drag over the hero and nearby army).
2. Click Attach; the upper panel shows the actual `Squad: N/50` and formation.
   Select just the hero, right-click walkable ground, and observe the group move.
3. Click Formation to cycle Horse Wings -> Line -> Block -> Ranged Wings; the
   new formation applies to the next group move. Select army highlights all
   current members. Right-click a visible enemy to command the group attack.
4. To detach a subset, select the hero and those soldiers; click Detach.
   With just the hero selected, Detach disbands the entire army.
5. Recruit another Hero from an owned settlement (existing roster page 3),
   attach another group and transfer a soldier by selecting him with the new
   hero. Verify no duplicates or foreign/Freedom/mule membership. Kill a hero
   and verify his surviving soldiers can be independently commanded.
6. Select a settlement to verify recruitment and select only mules to verify
   cargo operations; test normal, strategic view, fog and old local graphics.

Optional refreshed original HUD (rename the old output folder first):

```powershell
py -3 tools/prepare-ck-hud.py --source "D:\Games\CK_RageOfWar" --output "LocalClassicArt/hud"
```

The 0.4.7 local art, terrain, architecture, units, shadows and foliage remain
compatible. No re-export needed for gameplay. New HUD export produced 266
textures (33 additional states) and validated every PNG SHA-256; 1,164,576
pixels and 73,253-byte manifest stay inside loader limits. All 83 Python tests
passed, including a new icon-directory test. 27 new shared NUnit cases authored
for capacity, ownership, transfer, detachment, retirement, roles, formation
placement, group orders, actual world fixture and legacy isolation. Execute:

```powershell
dotnet test Developer/Aoc.Tests/Aoc.Tests.csproj -c Release
```

Also run the full Unity EditMode/PlayMode suite. Unity/.NET SDK not available in
this environment; the C# tests, compiler, runtime, performance and visual behavior
were not executed here. The Python suite is an asset/tool regression check, not
proof of gameplay correctness. Preserve all earlier open CK-12 acceptance gates.

## Remaining gameplay gates

Attachment is instant logical membership without teleportation or automatic
march-to-hero; joining distance, persistent follow/reform, group capture/patrol,
stand-ground behavior, formation combat bonuses, hero XP and experience transfer,
training, talents, specialities, inventory, AI squads and exact reference behavior
remain open. Formation changes affect the next group movement, not an immediate
interrupt. Mixed commander selections use the generic formation solver rather
than separately preserving each hero's formation. The current opponent AI and
benchmark workloads are intentionally unchanged. No claim of 20k squad gameplay
performance: the existing 20k active-unit requirement and measured GPU/CPU gates
remain open. Next CK-13.8 (experience and specialities), followed by CK-13.9
(advanced formations and orders). Keep the original data-driven values separate
from provisional interpretations.
