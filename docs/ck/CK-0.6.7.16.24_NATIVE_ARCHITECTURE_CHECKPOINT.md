# CK 0.6.7.16.24 — Native Architecture, Unit Rendering & Visual Feedback

Base: 0.6.7.16.23. Original Celtic Kings: Rage of War only. No campaign or HD work.

## Implementation and source evidence

Core Classic priority: A04/A05, U05/U06, E05, H02/H05/H06 advance. Export independent central-building body/floor layers for the Gallic and Roman town halls and outposts: 11 layers per AS/W season, 22/22 decoded crops, origins and source sort metadata independently checked against the original. Six previous architecture PNG/JSON/provenance files are byte-identical. Ctrl+F9 loads the optional schema-15 atlas (16 MiB for either season) on demand, retaining old composite art, original union shadows, founding style, fog memory and default off. Draw the source z=500 floor before shadows and z=1000 body layers at their separate sort origins; depth/queue policy is experimental, not a decoded native compositor. Batch limits now cover shadow-only submissions and no longer truncate the main settlement pass. Ship reflections use source alpha and no second shadow; explicit alpha materials keep faint pixels while opaque cutouts retain their threshold. Source Feedback has seven 100 ms frames, a 700 ms one-shot, no remapping, and z=1000. Use the existing clip as a non-depth-writing overlay; accepted movement, tactical attack and approach get local feedback, with HUD fallback for rejected, hidden, strategic or unavailable art. Owned holder cards now release a single stable unit ID, preserve the existing release-all operation, show health and paginate overflow (left/right on page card), using current ownership/visibility and deterministic placement preflight. Page navigation and release gestures are project adaptations; original UIHolder geometry is verified, engine dispatch is not. F8 records center layer mode, sprites and memory. 320/320 Python tests passed in 37 suites; 10 new NUnit cases authored, not executed. Unity/.NET/shader compilation, paired runtime comparison and 20k benchmark remain unavailable. Map admission unchanged (8 strict, 6 experimental, 8 blocked); Adventure deferred, HD blocked. No acceptance gate closed.

## Verification and limitations

- 22/22 center-layer crops (11 AS and 11 W) match directly decoded source RGBA and layer metadata. Both 2048x2048 atlases cost 16 MiB in RGBA32; only the selected season is loaded on Ctrl+F9 and retained until match disposal.
- All six previous architecture files are byte-identical to clean baseline exports from 0.6.7.16.23. No original graphics, game archives or font files are included in distributed project artifacts.
- Original feedback definition: 7 x 100 ms, 700 ms total, z=1000, no color remapping; the existing atlas is reused. Original attack-specific feedback dispatch was not established.
- Original UIHolder declarations: both factions use (504,2)-(1010,78), 70x78 icons, 0–6px gaps, 59px health strip. The current 70x76 cards, page navigation and click-to-release are deliberate wide-screen/presentation adaptations.
- Source z=500 versus z=1000 is retained, but queue ordering, depth band, overlap, alpha blending, ship/water occlusion and exact native selection/holder engine dispatch remain unverified. No new roof motion or economic-object animation is claimed.
- Python tools: 320/320, 37 suites. Test-only runner's mocked managed and Unity fixture messages are not actual builds. 10 NUnit cases authored, not run; C# and shaders have not been compiled here. No actual 20,000-unit benchmark.
- No final acceptance gate closed; no map admission or collision change.

## Owner verification

1. Apply the patch from 0.6.7.16.23.
2. `py -3 tools/manage-ck-local-art.py update --source "$ck" --pack architecture-as --pack architecture-w`
3. `py -3 tools/run-classic-acceptance.py --tests-only`
4. Compare a visible Gallic and Roman city and outpost in AS and winter, Ctrl+F9 off/on, with infantry walking in front of and behind them. F8 reports `centerLayerPreview`, `centerLayerSprites`, `centerLayerBytes`.
5. Select an owned holder, fill beyond one page, release a single card, use left/right mouse clicks on the page card and check release-all. Verify health, inventory, ownership and population conservation, including blocked exits.
6. Compare moving and attacking feedback and ship reflections under fog in both render modes.

Commit: `feat(classic): restore central building layers and interactive garrison cards`
