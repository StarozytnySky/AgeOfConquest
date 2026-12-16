# Age of Conquest 0.6.7.16.37 — Classic Terrain, Camera & Architecture Fidelity

Base: 0.6.7.16.36. Reference scope: Celtic Kings: Rage of War Classic. No original media distributed or changed.

## Implemented
- C01/C02 / TerrainProjection: intersect the X/Z world footprint and Y height slab together before grid index conversion, rather than obtaining an unbounded rectangle from the height slab. Use double arithmetic for the clipping stage. Include the cell on the lower side of an exact lattice boundary, retaining the existing native and generated triangle diagonals and water surface.
- C01: an explicit wheel order at an already-clamped limit resets the saved unclamped resize-density reference. Passive viewport resizing still restores the original density when no explicit wheel order intervenes.
- A03/A05: use the same terrain residency/visibility requirement for tactical atlas settlement cards and their labels as for authored decorations; native village label anchors now include the same body lift as the native card. Strategic labels are unchanged.
- T03: use a shared exploration predicate for the static, native motion, vegetation and wreck paths. A visible-only object cannot be rendered when merely remembered, regardless of optional atlas. No new animation or movement model.

## Verification
- Existing Python tool suites: 348/348 passed (39 suites); these do not execute Unity C#.
- Added 16 EditMode cases: 8 for projection (bounded shallow ray, three rejected slabs, four corners), 2 for wheel orders at clamped resize limits, 6 for exploration states.
- Unity and .NET not available in the execution environment. New NUnit cases and compilation not run. New runtime acceptance remains open.
- Owner reported both tests-only and final passed on 0.6.7.16.32.3; no fresh owner report for subsequent candidates.

## Limitations and review
- The Y slab remains the existing ±6m presentation envelope; near-horizontal picking is still rejected by the existing threshold. The triangle intersection itself retains float arithmetic. No claim of arbitrary-distance ray precision.
- The resident-anchor policy can hide a very large sprite extending into view while its anchor chunk is not resident. Compare large settlements at viewport and chunk edges. No screenshot evidence in this environment.
- Terrain transitions, shoreline masks and water blend/phase remain provisional; no shader equations or native camera parameters changed. Gate animations, occlusion and exact native visual parity remain open.
- No changes to the LocalClassicArt directory, source media, map admission, damage or navigation. Full project archive follows the supplied source-only baseline and excludes local art and generated data.

## Next
Re-run tests, then focus on verified remaining visual gaps: native terrain edge/shoreline comparison and gate/layer presentation, with evidence from Classic Fidelity Lab. No Remastered HD or Adventure.
