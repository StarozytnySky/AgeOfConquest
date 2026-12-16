# CK-13.9 — Formation march and precise ground orders (0.5.1.3)

Base: 0.5.1.2. This targeted gameplay hotfix implements three user-reported issues, not all of CK-13.9. No classic asset re-export is needed. The previous road-neutral and nonblocking movement rules remain unchanged.

## Controls

- Left-click a soldier to select it; left-click a hero to select its living roster. Right-click a friendly hero to attach or transfer selected eligible soldiers as before.
- Right-click walkable ground to move the selection. A single classic unit keeps the exact projected terrain coordinate instead of a snapped formation lattice slot. For a group, the lattice is anchored to the click when clearance permits; a hero formation still uses its existing role-aware geometry.
- A green ring expands and fades around the clicked destination over 650 ms. Red indicates an immediately rejected ground order (e.g. water). No feedback is shown for empty selection, HUD clicks or non-movement orders. The pulse follows the world point when the camera moves, uses two retained noninteractive UI elements, and does not need a texture or a font. Green acknowledges enqueue, not eventual path success; a later formation placement failure or disconnected destination may still prevent movement.
- Tactical right-click target picking uses a tighter zoom-scaled radius (6–18 screen pixels) so nearby ground does not as readily turn into a hero attach or attack. Existing selection and strategic group picking are unchanged.

## Authoritative formation movement

`Match.FormationMarch.cs` stores temporary stable-ID march groups separately from `HeroSquadRoster`. A hero squad is registered when a coordinated move is applied; an ordinary classic selection with 2–128 assigned slots is registered at the same tick boundary after its individual destination orders. The leader is the hero or the first stable ID in an ordinary selection. Individual final destinations and the existing shared march-speed cap remain authoritative.

On open ground, the group assembles locally around the leader using offsets derived from final formation slots. The leader waits during assembly, then all aligned members use exactly the leader's predicted displacement. This happens in the existing movement snapshot before the managed/Burst/ECS kernel runs. Formation membership does not block movement or reserve collision cells. Explicit independent moves, training, attacks, detach/transfer and death invalidate participation through existing speed/cancellation state and stable-ID ownership checks. A new move can supersede an earlier temporary group without corrupting newer orders.

When a local slot or short translation is unsafe, a member is too far to assemble locally, or a participant is winding up an attack, ordinary terrain-aware movement takes precedence. The march can reassemble once the area is safe again. Local assembly is bounded to 24 world units and 16 navigation-cell crossings. Strict cohesion is not promised through tight passages, nor is there automatic pursuit of an idle hero yet. Explicit hero attack orders do not restore a prior march after combat. Existing four formation layouts use cardinal heading and provisional spacing; original exact orientation and geometry remain to be calibrated. Selections above 128 retain individual destination assignment without synchronized displacement; this is a conservative unprofiled limit, not a population limit. Mixed selections with multiple heroes still use the ordinary group lattice. The 20,000-unit benchmark has not measured this new coordination path.

## Direct navigation

Classic non-benchmark moves on unweighted land now attempt a bounded exact line-of-sight traversal of the navigation grid using integer boundary cross-products. A valid segment returns the original destination instead of stepping through intermediate cell centers. Route hints cache the direct/ordinary result per start/goal cell, exact destination and topology revision; the direct scan checks at most 256 axis crossings. If blocked or too long, existing distance-field/hierarchical routing and field budgets remain in force. Short-step safety prevents corner cuts, including when integer rounding makes a cached direct segment unsafe. Dynamic obstacles invalidate hints as before. Weighted test profiles and the legacy benchmark retain the previous route policy. The integer Manhattan movement kernel and base class speeds are deliberately unchanged.

## Verification

- Executed all ten existing Python tool suites: 88 tests passed. These test asset/reference tools, not the C# gameplay implementation.
- Authored six NUnit cases in existing shared test fixtures: hero and ordinary formation offsets during actual displacement, newer individual order override, exact single selection and diagonal steering, blocked corner/dynamic revision, and safe obstacle fallback.
- Unity and .NET SDK are unavailable in the authoring environment. C# compilation, execution of NUnit tests, HUD visuals, in-game acceptance and measured 20k performance remain open.

Manual acceptance: select a hero with several soldiers; move them along a long clear diagonal; verify they assemble and preserve offsets while marching. Repeat with ordinary soldiers, then cross a narrow pass and verify no terrain penetration and recovery where space allows. Issue an individual move mid-march, check direct movement to an off-grid coordinate, test a blocked ground click, pan the camera during the pulse, and confirm PPM attach and automatic hero selection still work. Do not treat this partial hotfix as completion of CK-13.9.
