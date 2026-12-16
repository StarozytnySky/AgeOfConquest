# 0.6.7.16.12 — Native Environment & Animation Continuation

Candidate based on 0.6.7.16.11. Exclusive source: Celtic Kings: Rage of War. No Remastered, Adventure, or simulation changes.

## T03 — Authored wreck animation

All three native wreck definitions declare five positive 200 ms frames and a 1000 ms idle cycle. Export a separate schema-12 wreck atlas with 45 entries per season (15 hull/sail, 15 reflection, 15 shadow). For Boat_wreck and Ship_wreck2 all three layers animate. Ship_wreck retains a static hull and shadow while animating the sail and reflection. Body/sail are composed in source z/index order; reflection remains independent, with source opacity 50% for Boat_wreck and Ship_wreck and 100% for Ship_wreck2. Shadow crops retain the source silhouettes and anchors.

Runtime uses a shared simulation-tick clock, independent instanced passes, the existing ground-shadow projection, and a source-alpha reflection pass without depth writes. The exact native reflection blend and depth behavior are not established. Reduced motion and remembered objects freeze at frame zero; unexplored objects are hidden. The atlas is loaded only on authored maps containing wrecks; absent or invalid schema-12 data retains static fallback. F8 reports pack use and visible wreck count. No game graphics are distributed.

## Source verification

Clean exports in spring, autumn and winter: 195 static bodies / 125 shadows / 80 fish rows / 31 motion rows / 45 wreck layer crops each. All 135 wreck crops and anchors match decoded and composed source layers; all 24 pre-existing static/shadow/fish/motion atlas PNG and JSON files are byte-identical to 0.6.7.16.11. New atlas is 2048×2048 RGBA32 (16 MiB per loaded season). Source map audit: 15 wrecks across four of 22 maps (4 boat, 5 ship, 6 ship2). Source-backed comparison candidates: Riverside (small), Shattered lands (normal), The Teuton Sun (huge), The cross shaped islands (normal); map admission rules are unchanged.

## T01 / T02 / T04 — remaining evidence

Tree/crop declarations differ in timing: 43 seasonal records (18 spring, 19 autumn, 6 winter), 11 sprite rows with 13 frame durations summing to 3460 ms, versus declared 6200 ms. Do not invent pingpong mapping, wind or native movement. Fogs (CVXDecor) and Mist (CVXSacrifice) share the same two 15-row 1500 ms animations, using source clouds draw mode. This is not proof of native fog-of-war behavior. Watersteps (CVXFeedback) declares 4 rows, 8 directions, 800 ms; exact event triggering and blend remain open. No speculative water cadence, fog equation, or terrain seam changes.

## Verification

270/270 Python tests across 29 suites, including source-independent wreck fixture. Fifteen additional NUnit cases authored (nine ID cases, descriptor case, five clock cases), not run; Unity, .NET and shader compilation unavailable. No GPU or paired live visual evidence; all 36 runtime acceptance gates remain open. C03 historical offline completion retained, revised local-decor exports checked.

Update the affected packs from your own CK installation:

```powershell
py -3 tools/manage-ck-local-art.py update --source "$ck" --pack native-decor-spring --pack native-decor-autumn --pack native-decor-winter
py -3 tools/run-classic-acceptance.py --tests-only
```

Use an admitted authored wreck map and F8 to compare hull, shadow and reflection at several points in the cycle. Test reduced effects and remembered/unexplored fog, legacy local pack fallback, and check atlas memory. Next priority: source timing and rendering proof for trees/crops, water and fog; do not close T03 or T04 until runtime comparison.
