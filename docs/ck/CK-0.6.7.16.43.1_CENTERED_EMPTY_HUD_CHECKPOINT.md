# 0.6.7.16.43.1 — Centered Classic Empty HUD

Base: 0.6.7.16.43. Scope: H01/H02/H06, native empty-selection command geometry only.

The supplied candidate screenshot (1049×590) shows the nine icons anchored at the left. The original comparison (1599×1199) shows a centered group. The previous code used `index * 71 * Scale` without an anchor offset. The corrected group width is `(8 * 71 + 51) * Scale` and its left edge is `(Width - groupWidth) / 2`. The last icon ends symmetrically; no trailing gap is included. Rendering, hover, tooltip placement and pointer hit testing reuse the existing shared layout. The existing contextual command geometry, icon assets, command availability, full-width bottom background and HUD pointer blocking are unchanged.

Verification:
- 349/349 Python tests passed across 39 suites.
- Independent float32 geometry check passed for nine resolution/skin cases, including the two screenshot dimensions.
- Existing NUnit test extended to assert group centering, left/right margins, button edges, gaps, original spacing and unchanged contextual slot geometry; two extra cases added. Unity/.NET not present here, so these assertions have not been executed in Unity.

Manual acceptance: open a match, clear selection, verify the center icon aligns with the viewport midpoint, hover/click the enabled diplomacy/menu/map buttons, verify gaps and margins do not dispatch or issue world orders, then select a unit and a settlement and confirm contextual buttons retain their prior layout. Repeat after changing aspect ratio and clearing selection. No LocalClassicArt changes, no new gameplay functionality, no completed visual acceptance claim.
