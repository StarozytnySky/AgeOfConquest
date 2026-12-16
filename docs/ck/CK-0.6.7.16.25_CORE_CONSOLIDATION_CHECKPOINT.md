# 0.6.7.16.25 — Classic Core Consolidation & Final Fidelity

Base: 0.6.7.16.24. Reference: original Celtic Kings: Rage of War only.

## Implementation and verification boundary

Core Classic consolidation: H02/H05/H06, U05, T01–T04, E03/E05 and V02 preparation advance. Generated Classic matches use the 12 exact VXCONST.INI default RGB player colors in declared order; authored slot colors, custom RGB555 records, neutral and non-Classic fallbacks are retained. Mesh, sprite, settlement, strategic and territory/minimap paths share the match-aware palette. Audit all 30 concrete managed unit classes against inherited source selection_radius; on authored maps, project those values into screen pixels for single click, contextual unit orders and teacher targeting, retaining visibility, nearest-hit and hero tie behavior. Clamp to 6/10–96px as a project usability proxy, not a decoded original picker. Read every paid service recruitment job in FIFO order through an owner-validated allocation-free accessor. Original-skin service and village cards paginate the actual queue, distinguish active head from waiting positions and consume pointer presses without issuing cancellation or world orders. Persist a default-off Experimental CK world graphics option per local profile for the next authored match; initialize candidate lighting, shore, terrain seams, conservative fog edges, central building layers and (unless reduced effects) combat/vegetation/watersteps previews. Individual debug toggles and unmodified benchmark defaults remain available; raw light-map diagnostics are not enabled. Source audit: 162 building entity definitions, one declared timeline (single-frame village well), 14 multirow entity definitions, both six-role cursor XML files, 13 source palette records (12 player slots implemented), and 30 selection radius records. Multirow variations and IDC resource bindings do not prove native animation or cursor dispatch. No additional art or animation invented; no pack regeneration required. 326/326 Python tests in 38 suites; 26 additional NUnit cases authored, not executed. Unity/.NET/shader compilation, paired runtime comparison and 20k benchmark remain unavailable. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked. No acceptance gate closed.

## Source inventory

| Record | Result |
|---|---:|
| Default player slots compared to managed palette | 12/12 |
| Other source color slot retained as evidence, not reinterpreted | 1 |
| Unit selection radius records checked (including inheritance) | 30/30 |
| Building entity XML records | 162 |
| Declared timelines | 1 (single-frame village well) |
| Building definitions with multirow images | 14 |
| Cursor declarations | 6 roles in each of 2 files |
| New Python tests | 6 |
| New NUnit cases | 26 (not executed) |

The independent source reader compares the managed palette and selection-radius table with actual source records and stores hashes, inheritance chains, and image/timeline declarations. No original sprites are included in this release.

## Consolidated runtime acceptance procedure

1. Apply this update to a clean 0.6.7.16.24 project. No local graphics pack regeneration is required if the previous packs are current.
2. Run `py -3 tools/run-classic-acceptance.py --tests-only`. Managed/Unity results are still required.
3. On an authored map, compare the default profile to Settings → Experimental CK world graphics (next match). Match camera projection, season, tick, selection, and resolution. Use F8 to capture both modes. Raw F11 light-map visualization is a diagnostic only, never a default.
4. Verify local and enemy unit picking, clustered cavalry/infantry, ships, teacher selection, fog visibility, and selection of the same unit at multiple zoom levels. Test original map colors and generated Classic defaults independently.
5. Queue mixed barracks jobs, including Shift recruitment beyond one screen. Inspect active count and time, waiting positions, left/right overflow cards, ownership changes, queue completion, and village recruitment. Job cards are read-only; only page cards change page.
6. Compare native layers, shoreline, fog and vegetation with individual toggles, including reduced effects and missing optional packs. Run 5k/10k/20k stress benchmarks and collect actual runtime metrics before accepting.

## Remaining work

- Original cursor IDC_* executable resource binding, exact picking and selection outlines, team-color remap ramp and blend.
- Alternate multirow building variants, original composition and dynamic source triggers, exact environmental animation and native fog/water equations.
- All runtime verification and final acceptance remain open. No new scenario admitted; Adventure deferred, Remastered HD blocked.

No claim of C# compilation, original executable parity, shader compilation, or 20,000-unit performance is made.
