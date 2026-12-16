# 0.5.1.1 — Direct hero controls and nonblocking movement

User-requested changes to 0.5.1, ahead of the remaining CK-13.9 work. The
exclusive fidelity reference remains Celtic Kings: Rage of War. The exact
original attachment range, approach and continuous following are not established
by this hotfix; attachment retains the existing tick-ordered immediate membership
mechanism.

## Controls

1. Select one or more friendly soldiers with left click or drag.
2. Right-click a friendly hero in tactical view. Eligible soldiers attach on the
   next simulation tick (50 members per hero). A soldier may transfer from one
   commander to another; a full target never loses the soldier's old membership.
   Clicking a hero whose roster already contains all selected soldiers is a no-op,
   not a move. Freedom, transports, enemy units and heroes are not recruitable
   members. If no eligible soldiers were selected, normal move/attack handling
   remains active. Existing cargo targeting has priority.
3. Left-click the hero: the actual selection contains the hero and all current
   living members. Box and control-group recall also expand selected commanders.
   Ordinary individual soldiers remain individually selectable. Existing
   contextual buttons still work; Detach with the full selection removes all
   selected members. To move the army, right-click walkable ground; to attack,
   right-click an enemy. Selection of multiple independent groups retains the
   existing mixed-selection behavior.
4. In strategic view, a single-hero marker can receive contextual attach, but a
   multi-unit bucket is not a unique hero target. Use tactical view for precise
   attachment. For overlapping enemy and hero picks, closer enemy wins; equal
   distance favors the hero if eligible soldiers are selected. When friendly
   units have identical projected pick centers, a hero wins the selection tie.

The HUD uses a hero portrait and its health bar for an exclusive hero/army
selection; the text still reports group totals and squad membership. Attach
is shown inactive when no new eligible soldier is selected or the roster is full.

## Movement

`Match` no longer creates `LocalAvoidance` for classic rules even if a legacy
scene passed `localAvoidance: true`. That resolver previously compared nearby
positions against a 700-mm personal separation radius and rejected steps or
tried lateral movement. Classic units are now point agents with no inter-unit
movement collision, regardless of faction. The prototype scene default also
turns off avoidance; explicit nonclassic comparisons can still enable it.

Navigation continues to use the terrain/dynamic obstacle mask. The publish
phase validates classic movement with `NavigationGrid.CanTraverse`, so removing
unit separation does not remove blocked-cell or corner-crossing checks.
Combat range, attack windup, food, navigation, distinct formation destinations,
recruitment placement and renderer depth are unchanged. Units can overlap exactly;
this is intentional. Combat can still stop units and disconnected routes can
still prevent movement. No claims are made about maintaining formation cohesion
or preventing visual sprite overlap.

## Verification

- 88 existing Python tests executed, all passed. These test asset/reference
  tooling, not the new C# behavior.
- Eight new NUnit cases authored in `HeroSquadTests` and the existing full-roster
  case extended: direct attach/deduplication, wrong target, selection expansion,
  transfer, occupied position with/without navigation, opposing friendly movement,
  and an impassable terrain barrier. Run `dotnet test Developer/Aoc.Tests/Aoc.Tests.csproj -c Release`
  and Unity EditMode/PlayMode on the target machine. Unity/.NET unavailable here.
- Manual acceptance: recruit two heroes, attach a group with right-click, click
  the hero and inspect all selection rings, move/attack, transfer one soldier,
  then cross two armies in a narrow corridor and verify units pass through each
  other but not impassable terrain. Check detach and cargo commands and profile
  large formations. The 20k target remains unverified.

No local art re-export or renderer change. Remaining CK-13.9 work stays open.
