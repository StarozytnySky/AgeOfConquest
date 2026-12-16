# CK-13.9 — Advanced formations and orders (0.5.2)

## Reference and scope

Exclusive source: original Celtic Kings: Rage of War, supplied `CK_RageOfWar.rar`.
The original `Manual.pdf` and `data.pak` were extracted locally in this release.
Manual physical pages 27–28 describe Move, Attack (target or location), Patrol,
Stand ground, Train, formation selection, Leave army and Explore. Page 31
specifies Shift command queueing and Ctrl+right-click alternative actions.
`FORMATIONS.XML` was reopened with the existing HMMSYS reader. Only observed
reference values and original descriptions inform the implementation; no original
assets or manual are included in this delivery.

| Source | SHA-256 |
| --- | --- |
| Manual.pdf | `32e79b76e0797f30ffef907ca1535426a8e74b0fca395445b649de4c3abf8576` |
| data.pak | `763580361887d7a330cf3f332e406303734412d85e23fca22365452246f3a7d4` |
| FORMATIONS.XML entry | `b6cde608e6aadc78ebdc175cde26b29654ce39ad42a3d2ee53c4a45ba2c2d76f` |

## Implemented command behaviour

- `Match.TacticalOrders` owns stable-ID tactical plans. `Move` ignores enemies
  during its ground movement, then permits ordinary idle combat at arrival.
  `AttackMove` acquires visible enemies in weapon range immediately when ready,
  or within its class sight radius on one of five distributed ticks (250 ms
  at 20 Hz). `Patrol` uses the same acquisition while repeating the journey
  between its starting anchor and the requested destination. A combatant
  pursues only a living visible hostile within its own sight radius, and
  restores the saved movement goal after losing that target. `StandGround`
  travels to the specified formation slot then stays there, allowing attacks
  within weapon range but no pursuit. Explicit attack orders use the chosen
  visible target rather than silently switching to an unrelated target.
- Ground plans use current terrain and existing hero or ordinary formation
  placement. Previous road-neutral direct navigation and nonblocking soldier
  movement are preserved. Incomplete placement rejects the entire new step.
  Ordinary groups of more than 128 still receive individual formation slots,
  not synchronized march translation. The hero roster is used only when the
  complete current army is selected; mixed or multi-hero selection uses
  ordinary group geometry. Support units do not acquire attacks; on explicit
  full-hero attack they receive the existing staging order.
- `Shift` appends ground or target commands to an unchanged active selection,
  at most 32 pending steps. The first step remains active; new non-Shift orders
  replace only the identities they address. The plan advances after combat and
  retirement. Invalid later steps are skipped rather than applied blindly.
  Persistent patrol and stand-ground are terminal steps. Appending to them,
  after an already queued terminal step, or to a partially overlapping group
  is rejected at the simulation boundary; this is intentionally a bounded
  implementation, not yet universal original Shift semantics. The immediate
  green input pulse indicates an enqueued request, not final execution.
  An unreachable but walkable destination can keep a plan waiting; cancellation
  remains available through a new order. No path-completion timeout is added.
- After pursuit ends, a multi-unit attack-move/patrol plan can rebuild its
  formation for the current leg. After an explicit attack finishes, a complete
  living hero roster reforms around its commander before pending finite steps.
  Formation change requests can recalculate an active ground plan when safe,
  including persistent stand-ground. Dead identities are removed from plans;
  independent orders override a soldier without changing membership.

## Follow and training

- `Match.HeroFollow` tracks attached soldiers separately from authoritative
  membership. A successful attach cancels the soldier's previous order and
  requests assembly near the hero. An idle commander retains his location;
  followers receive distinct slots. Newly attached soldiers can approach a
  marching hero while the existing coordinated army retains its orders.
  Individual orders suspend follow until a complete hero order re-enables it.
  Membership remains immediate at the user's request; attachment is not delayed
  until arrival. Dirty squads are examined every five simulation ticks. The
  4,500 mm approach threshold, spacing, compass orientation and temporary
  follow geometry remain provisional. This is not a continuous formation
  controller for every mixed selection or narrow passage.
- Training retains stable-ID pairing of eligible selected soldiers, experience
  cap and nonlethal health floor. Distant partners approach the midpoint (or
  one partner's walkable location if the midpoint is blocked) and stop within
  the existing provisional 2,500 mm range. New orders, damage, real combat,
  partner retirement and the existing health/level limits cancel practice.
  Exact partner preference, terrain-connected rendezvous search, animation and
  original training presentation remain open. No automatic movement through
  blocked terrain is introduced.

## Original formation bonus evidence — not applied as guessed multipliers

| Formation | Observed XML values |
| --- | --- |
| Line | Width 6, Height 1, BonusAttack 6, BonusDefensePierce 50, BonusRange 20, front offset Y 50 |
| Block | BonusDefence 100, front/wing offsets 0 |
| Horse Wings (default) | Width 3, Height 1, BonusAttack 4, BonusDefenceSlash 50, front offset Y 30, wing offset X 50 |
| Ranged Wings | Width 3, Height 1, BonusAttack 4, BonusDefenceSlash 5, front offset Y 50, wing offset X 50 |

Line's accompanying description reports a 50% attack bonus while standing;
Block describes a 100% defense bonus. The exact conversion of `BonusAttack`,
`BonusRange`, defense values and conditions is not established by these fields
alone. No speculative attack, defense or range multipliers were added in 0.5.2.
The existing class-aware formation layout is retained. Exact rotation, formation
bonuses, Explore, universal queueing, multi-hero control and original visuals
remain open in CK-13.9 even when work moves to CK-13.10.

## Controls

- Select soldiers: first four buttons are Move, Attack, Patrol, Stand ground.
- Select hero: use Orders (last lower button) to toggle from Attach/Detach/
  Formation/Select army to the tactical command page. Toggle back via Roster.
- Choose a command button and right-click the destination; Attack can target a
  visible enemy or a ground position. The pending command is shown in the HUD.
- Plain right-click ground: Move; Ctrl+right-click ground: Attack Move;
  right-click visible enemy: explicit attack. Shift+right-click queues a
  supported step for the same selection. Plain right-click on a friendly hero
  still attaches selected soldiers. Clicking a hero still selects its army.
- Shift+T begins training; Ctrl+Shift+T stops it; other ordinary orders cancel
  participating soldiers' training. Select a settlement or clear selection
  for the ordinary recruitment panel. Original command icons are not yet mapped
  for the four new buttons; the text labels remain usable with older packs.

## Validation and acceptance

Fourteen new NUnit cases are linked in Unity EditMode and Developer/Aoc.Tests.
They cover ordered waypoints, explicit attack queueing, cancellation, patrol
round trips, Move/Attack Move/Patrol/Stand Ground policies, in-range standing
attacks, partial override, reform after target death, follow and training
approach, and rejection of invalid input. The existing 88 Python tool tests
were actually executed and passed. Python tests do not compile or exercise the
new C# implementation. Unity, .NET SDK, original executable comparisons and
the 20,000-active-unit benchmark are unavailable in the build environment;
all remain required for release acceptance. No claim of full CK parity or
measured runtime performance is made. The next feature milestone is CK-13.10
hero inventory; unresolved parity gates remain recorded in ROADMAP.md.
