# CK-13.8 — Experience, levels and specialities (0.5.1)

## Evidence and scope

Exclusive source: supplied **Celtic Kings: Rage of War**, not Imperivm. The
original `data.pak` (1,177,217 bytes, CRC32 B85B84D7) and `Manual.pdf`
(951,373 bytes, CRC32 4E4A54F6) were checked against the RAR directory.
The original executable was not run. Manual physical pages 12–13 and 21–24
explain progression, damage, specials and commanders. `VXCONST.INI`,
`CLASSES/HERO.SC.XML`, the original class definitions and `SUBAI/UNIT_TRAIN.VS`
were reopened. The new reference checker verifies 15 integer constants, one
leadership property and 20 military class entries directly against `data.pak`:

```powershell
py -3 tools/verify-ck-progression.py --source "D:\Games\CK_RageOfWar"
```

No original assets or raw scripts are included. Numeric source-derived data and
implementation decisions are documented separately below. No graphics re-export
is required. Legacy/nonclassic combat and the renderer are unchanged.

## Personal and commander XP

- Source: `ExpA=100`, `ExpB=180`, `ExpT=10`, `LevelExpDivider=8`. The file
  describes a cumulative curve and a target-level reward. The manual describes
  gain from kills and friendly training.
- Implementation: start at level 1 with zero XP, cap at level 100 (safety guard,
  not an observed cap). `XP(n) = (n-1)*180 + 100*k*(k+1)/2`, with
  `k=max(0,n-10)`. Level thresholds: 1=0, 2=180, 4=540, 10=1620,
  11=1900, 12=2280, 100=427320. One credited kill grants `floor(inherent
  target level/8)+1` XP. The actual original internal XP scaling/indexing and
  initial level by class are not yet proven; progression at these values can be
  slow and is deliberately not accelerated by an invented multiplier.
- Source: +5 maximum health per soldier level, +20 per hero level. Above the
  starting level we add these values to class base HP. Level-up preserves the
  absolute amount of missing health, not an instant full heal. Food healing and
  starvation use the new maximum. Transports/legacy units do not earn XP.
- Source: `heroarmyexpgain=25`, `ExpFromArmyDivider=10` are separate values.
  Provisional interpretation: attached soldiers borrow 25% of the commander's
  personal XP for combat level only; the hero gains 1/10 of the actual XP earned
  by each member, retaining fractional tenths between awards. No XP duplication
  on attach/detach/transfer, no borrowed max HP, no bonus from a dead commander.
- XP lives in `UnitState` and is shared by managed and ECS storage. It is not a
  frontend-only counter. The effective level is derived at combat/HUD use,
  and all XP is match-local (persistent match saves remain unimplemented).

## Damage

Manual p.12 describes reaching maximum attack when the attacker's level lead
is at least the relevant typed defense, and minimum 20 levels below that point.
The new deterministic reconstruction is:

```
t = clamp(20 + attackerEffectiveLevel - defenderEffectiveLevel - typedDefense, 0, 20)
baseDamage = minAttack + floor((maxAttack - minAttack) * t / 20)
```

Example: Gaul Swordsman (6–16 slash) vs Gaul Spearman (6 slash defense) gives 13
at equal levels, 16 at a six-level lead, and 6 at a fourteen-level disadvantage.
The manual's second numerical example has an off-by-one ambiguity; floor
rounding and exact endpoints need original runtime tests. The old random
flat-defense model is replaced only for classic matches. Fixed tick timing,
windup, target visibility and existing range conversion remain unchanged;
class-specific timings and minimum ranges remain open.

## Specialities

| Source flag | Classes | Implemented rule / provisional choice |
| --- | --- | --- |
| Defensive stand | GSpearman, RHastatus | First valid direct attack from each distinct opponent blocked. Keep up to 64 target identities per attacker (FIFO eviction); retirement clears that attacker's history. Reset/eviction semantics not observed. |
| Spread damage | GArcher, RArcher | Provisional health-dependent interpolation of base damage: 20% at near-zero HP, 100% at full HP, floor and minimum 1. `SpreadPerc=20` is observed, exact formula is not. |
| Attack skill | GAxeman, RPrinciple | +1 per consecutive valid strike on same target; different target resets chain; blocked strikes count, misses do not. |
| Death blow | GWFighter | Valid direct hit kills below 40% of personal max HP. Data=40, manual=50; data takes precedence pending original experiments. Defensive stand can block it. |
| Charge | GHorseman, RScout | 6x interpolated attack after at least 200 ticks (10 seconds at 20 Hz) without a valid strike; initial charge ready; a blocked hit consumes it. |
| Spike damage | RPraetorian | 100% actual received melee damage reflected once; data=100, manual page 23 says 50. No recursive reflection. |
| Trample damage | RLiberatus | 50% actual received melee damage returned to each direct attacker. No area splash is claimed; original selection/radius unknown. |
| Vampire blow | GVikingLord | Restore 50% of actual direct damage, excluding overkill and targets with spike/trample; surviving attacker only, capped at personal maximum HP. |
| Freedom | GVikingLord, RLiberatus | Exclude from hero attachment via typed flags (retains CK-13.7 behavior). |

`RGladiator` explicitly has an empty speciality in the archive despite the
manual's defensive-stand description. Liberatus has Freedom/Trample in XML,
not the manual's Splash. These conflicts remain in CK-02 D01–D04. This version
favors the supplied archive rather than inventing additional buffs. Religious
rituals, item-granted specialities, splash area selection and advanced abilities
are deferred to their respective gameplay stages.

## Simultaneous hits, credit and performance

All direct hits are accumulated first. Retaliation is evaluated from the direct
hit snapshot without recursively triggering other counters. When multiple
hits exceed a target's HP, healing/counters receive proportionally attributed
actual direct damage (floor rounding). The damage phase retires both sides
simultaneously. One kill credit goes to the largest bounded contributing hit,
then the lowest stable ID; if that attacker also dies, no XP is granted.
This is a deterministic implementation policy, not a measured original rule.
Temporary arrays are allocated only on a tick with actual direct damage,
reused, and grown with unit capacity; persistent defense history is bounded.
Only touched victims and direct attackers receive reward processing. The
training list contains stable IDs, so idle armies do not require a separate
full training scan. Six new integer fields add 24 raw bytes per unit (about
468.75 KiB for 20,000), excluding history, scratch buffers and ECS overhead.
No measured 20k speedup or acceptance is claimed.

## Basic friendly training and controls

1. Start a classic match; select two or more nearby owned military combatants.
2. Press **Shift+T** to queue pair training. Selecting a lone hero also includes
   his attached soldiers. Stable IDs are paired consecutively, duplicate/foreign
   IDs filtered, and pairs must be within 2500 world millimeters at execution.
3. Each practice exchange uses ordinary cooldown and inherent levels, without
   lethal specials, charge, reflection or vampire healing. Both can earn the
   target-level XP reward on a landed practice hit. The training cap is level 4
   (`MaxTrain1Level=4`); neither participant is injured below 10% max HP. A
   partner change, death, hostile attack/damage, range failure or level/health
   cap stops the affected pair. Normal movement and attack cancel training;
   Ctrl+Shift+T explicitly cancels selected trainees. T alone still toggles
   territory visualization. No automatic approach, training UI button, dedicated
   animation or advanced barracks research is implemented yet.
4. Check a selected unit's personal level, borrowed level bonus, cumulative XP
   vs next threshold, speciality and current training status. Multi-selection
   displays average personal and effective levels. The original HUD textures
   and all previously exported `LocalClassicArt` directories remain valid.

## Acceptance and tests

Run `dotnet test Developer/Aoc.Tests/Aoc.Tests.csproj -c Release` and Unity
EditMode/PlayMode tests. New `ClassicProgressionTests.cs` includes 37 NUnit
cases (authored, not executed here) including real Match fixtures, simultaneous
kills, defensive stand, reflection, vampire overkill and training. Updated
classic-combat tests cover the deterministic damage model and grid/full-scan
agreement including XP state. 88 Python tests passed, including five tests
of the new reference checker. Those tests are tool regressions, not execution
of the C# progression code. The actual original numeric source check passed.
Unity and .NET SDK are unavailable in this environment. Verify normal game,
hero recruitment/transfer, combat, training, UI and 20k stress on Windows.
No original runtime parity or benchmark acceptance is claimed.

Next: CK-13.9 — persistent formations, escort, patrol, stand ground,
attack-move, advanced commands and verified formation bonuses. Continue
CK-13.10–13.14 and keep prior visual/performance gates open.
