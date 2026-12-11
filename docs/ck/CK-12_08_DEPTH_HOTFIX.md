# 0.4.5.1 — Tactical sprite clipping hotfix

## Evidence and cause

The user supplied a screenshot of a horizontally truncated Gaul fortress during
play and confirmed that the same architecture textures are complete in the
Classic Architecture Comparison gallery. That gallery draws texture rectangles
in GUI space without terrain depth. In the 0.4.5 tactical renderer, a cropped
camera-facing sprite has constant depth at its XML origin. Parts of its quad
can extend below the ground and fail depth testing; ground fog may also blend
across the same card. The screenshot and source support this diagnosis, but
Unity frame capture is still necessary to confirm it end to end.

## Implementation

`ClassicSpriteDepth` bounds the nearest visible ground by both the world
AABB (terrain maximum plus a margin) and the lowest orthographic viewport ray.
A positive shared scale maps near..far clip depths monotonically into the
interval from the near plane to just in front of the nearest possible ground.
`AocClassicSprite` and `AocClassicFoliage` remap clip-space Z only, using the
platform near-clip constant. X/Y, UVs, world anchors and selection positions do
not change. All tactical body batches use the same scale; no per-unit sorting,
new texture or additional draw pass is required. Ground shadow passes retain
normal depth. No changes to the simulation or asset importers.

The ground fog overlay cannot intersect remapped cards. To avoid rendering
remembered sites and trees at full brightness, known remembered settlements
use an explicit per-instance shade flag, and foliage samples the existing fog
mask at its anchor. Hidden-unit and known-settlement submission rules are
unchanged. The shader uses the same approximate fog color and opacity as the
existing overlay. Exact original fog, relief and sprite layering remain open.

This is a classic 2.5D tactical presentation policy, not a general 3D depth
solution. Authored 3D geometry is not remapped; 2.5D sprites may appear in front
of such geometry. Strategic markers, shadow placement, equal-depth ties and
multi-layer building occlusion are not redesigned. Unsupported/perspective
camera projections retain normal depth. The current tactical camera has a
bounded world, orthographic projection and downward pitch.

## Verify in Unity

1. Apply the 0.4.5 -> 0.4.5.1 patch, or overlay the changed files. Keep the
   existing LocalClassicArt directory. No original textures need re-export.
2. Open the project in Unity. Confirm there are no C# or shader errors.
3. Run EditMode tests, especially ClassicSpriteDepthTests and
   ClassicArchitectureTests. Open Classic Architecture Comparison and confirm
   the exported images still display correctly.
4. Open the main menu, enable original graphics, load the same map/seed and
   inspect the fortress. Compare zoom levels 10, 18 and 32. The bottom of the
   card must remain visible. Try other settlements and both factions.
5. Walk units in front of and behind a fortress and trees. Verify their order,
   shadows, selection rings, hidden enemy filtering and remembered fog shading.
6. Repeat with original graphics off, and switch between strategic/tactical
   modes. Record F8 screenshots and any shader/console errors.

The new Unity tests were authored but cannot be executed in this environment.
All 62 existing Python importer tests and four independent numeric depth-model
tests passed. They do not prove GPU rendering or Unity compilation. Run the
numeric suite with `py -3 tools/test-ck-sprite-depth.py`.
