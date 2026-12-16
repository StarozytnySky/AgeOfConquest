# 0.6.7.16.13 — Native Vegetation, Water & Atmospheric Effects

Candidate based on 0.6.7.16.12. Exclusive reference: original Celtic Kings: Rage of War. No Remastered or Adventure work.

## T04 / effects — Mist

Original `MIST_IDLE.VS` plays animation 1 once and then animation 2 within the life loop. The source `Mist` class resolves to `Fogs.ent.xml`. Both clouds clips have fifteen 100 ms rows. Runtime reads the visible center and elapsed simulation tick of each active Cloud of Plague ritual, then selects the intro or looping atlas slot; multiple contributors do not multiply effects. No events, save state, pathfinding or damage/toll scheduling changed. Hidden centers and strategic view are excluded; reduced environment effects suppress cloud rendering. Existing local atlas loader and budget are reused, missing clips are safely skipped. F8 records actual `mistSprites`. The existing additive preview is provisional; source `clouds` blend, depth and scale need paired comparison.

## T03 — vegetation storage

43 seasonal aliases (18 spring, 19 autumn, 6 winter) resolve to 28 unique entity declarations. All use `pingpong`, declare 11 rows but store 6 RLE rows; the candidate forward/reverse storage sequence is 0,1,2,3,4,5,4,3,2,1,0. All 13 XML frame durations are positive and total 3460 ms, while `duration=6200`; their relationship to the 11 logical rows is unresolved. The new inspector decodes all 168 stored composite crops, preserves trunk/body layer order and anchors, verifies row zero against the existing static composition, and can write 28 local diagnostic atlases with per-row hashes. No atlas images are distributed and no speculative runtime wind/timing is enabled. Static vegetation/shadows remain unchanged.

## T02 — Watersteps

The original class is `CVXFeedback`; four 200 ms rows, eight directions, 800 ms one-shot. No matching script reference was found in the source VS files; engine trigger, placement and blend remain unproven. The existing Watersteps gallery entry now expires after 800 ms instead of holding the final row; Restart replays. A new Mist sequence entry previews intro then loop. Gallery uses raw atlas samples, not native cloud compositing. All 62 effect crops (30 Fog, 32 Watersteps) and anchors independently matched the existing Fidelity export. No changes to water traversal, waves, terrain seam or native fog-of-war.

## Verification and owner actions

- 276/276 Python tests in 30 suites; 6 new source-independent audit tests.
- 168/168 vegetation rows independently matched their diagnostic atlas crops; all 28 row-zero composites matched the static body. 62/62 effect crops matched the existing Fidelity atlases.
- 10 new NUnit cases authored (7 phase, 1 timeline, 2 shared-ritual/visibility), not executed. Unity, .NET and shaders unavailable. No GPU/paired runtime evidence, all 36 runtime acceptance gates remain open.
- No local pack regeneration required if your existing Fidelity pack contains Fog1, Fog2 and WaterSteps. Otherwise update Fidelity from your own source installation.

```powershell
py -3 tools/manage-ck-local-art.py update --source "$ck" --pack fidelity
py -3 tools/inspect-ck-native-animation.py --source "$ck" --output .local-animation-audit --atlases
py -3 tools/run-classic-acceptance.py --tests-only
```

Use the Unity unit comparison lab: select Mist sequence and Water steps, replay, pause; in a live Classic match compare an active Mist ritual at several moments, cancellation, fog and reduced effects. The new inspector output is diagnostic only; keep it outside version control and use a new directory each time.

Next: acquire actual CK runtime timing for tree/crop remapping and water feedback; prioritize remaining E/T visual effects and source-backed map/holder behavior rather than claiming native parity.
