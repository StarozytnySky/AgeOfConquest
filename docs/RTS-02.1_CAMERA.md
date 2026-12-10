# RTS-02.1 — Classic Isometric Camera (0.1.8)

Status: source implemented; Unity compilation, tests and visual acceptance pending. The intended style is a classic high-angle orthographic RTS camera inspired by Celtic Kings, not a reconstruction of its exact projection. No original game assets are used.

## Implementation

- `ClassicCameraRig`: fixed 60° pitch, 45° yaw, orthographic half-height 10–44 world units (default 28). The fixed angle is a tunable initial choice; no mandatory free rotation. The current 96 × 64 map is passed as bounds rather than embedded in the rig. Camera focus is bounded, not the whole footprint: edges can show background outside the current flat prototype map.
- Screen-relative pan (WASD/arrows, optional proportional 2.5% screen-edge zone), with profile sensitivity and normalized diagonal input. Zoom scales exponentially by scroll steps; the cursor ground anchor is preserved during easing when bounds permit and no other motion interferes. Normalized Input System scroll is supported; Windows native deltas are converted to steps when platform-specific range is configured.
- Focus and zoom ease using the same exponential response, independent of render frame rate for a stationary target. A 100 ms delta cap prevents jumps after hitches. Existing profile pan/zoom speeds, inverted wheel and key presets remain effective. No changes to the profile schema.
- Home/Space centers on the home fortress, F focuses living selected units; stress scenario starts at the map center. Space remains a temporary home shortcut until the strategic overview is added. Normal match starts centered on the home fortress.
- Freeze camera motion during selection drag, pause and focus loss; apply projection before picking and ground-ray orders. HUD input is blocked using its actual bounds; the rest of the top screen can be used. Drag selection membership uses the existing reusable hash set rather than repeated linear list searches.
- Camera state is presentation-only and does not change match ticks, AI, ECS ownership or simulation rules. Existing orthographic screen-size LOD remains in use; no dedicated strategic renderer or 20k claim.

## Test and acceptance

1. Run `dotnet run --project Developer/Aoc.Launcher -- unity-tests` with the correct Unity editor installed; or run `scripts/test-unity.ps1` with `-UnityEditor`. Expect at least 51 passing EditMode cases, including all nine `ClassicCameraRigTests`.
2. Run PlayMode tests via the verification script (17 cases expected). The two existing prototype smoke tests now verify the orthographic orientation for GameObject and Entities Graphics paths.
3. Launch `play-menu`, enter Borderlands and compare the camera feel with the intended classic high-angle view. Check 4:3, 16:9 and ultrawide; adjust pitch, yaw or half-height constants only after visual review. Ensure settlements and units are legible, with no clipping of normal geometry. At map edges, background outside the ground rectangle is expected in this release.
4. Test slow/fast pans, normalized diagonals, edge scrolling on/off, both keyboard presets, zoom/inversion, cursor anchoring near the center and clamping near map edges. Verify Windows scroll wheel and touchpad behavior. Test Home/Space, F on a group and F with no selection.
5. Drag-select while pressing pan/zoom keys: the camera must not drift. Verify orders after zoom, no commands from the HUD, no stuck drag on lost focus, no movement while paused, no unexpected motion after resume, and proper initial focus after restart.
6. Compare both render paths, close/far zoom and LOD changes; profile on actual Windows hardware. Rebuild the Windows player before using the standalone launcher.

## Deferred

RTS-02.2 owns the full-map fit/strategic camera toggle, cheap unit/army representations and selection/orders from the strategic map. RTS-02.3 owns dynamic world size and chunks. Terrain elevation, map families, fog, territory overlays, detailed animation and 20k/50k scalability require separate work. The current prototype's simulation limits remain unchanged.

Input reference: https://docs.unity.cn/Packages/com.unity.inputsystem@1.19/api/UnityEngine.InputSystem.InputSettings.html
