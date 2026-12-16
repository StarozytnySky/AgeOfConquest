# Classic HUD & Environment Consolidation — 0.6.7.16.35

Base: 0.6.7.16.34. Exclusive reference: original Celtic Kings: Rage of War.

## Implementation and decisions

H01/H02/H05/H06: focus loss and regain cancel world/minimap gestures, armed commands and stale tooltips; short selections ending over opaque HUD or outside the viewport no longer pick through it, and deliberate clamped marquee selection retains the existing eight-pixel threshold. H03: read food and real class capacities from the owned commander and currently controllable attached roster, not the current selection; no supply rules changed. H04: add fog-filtered visible living deployed Teuton troop markers (neutral tint for uprising troops) independently of camp visibility; settlement markers take precedence over moving troops at the same pixel. T02: scale the bounded presentation clock before wrapping water animation frames, preserving provisional 5 FPS; independent float32 check of 72,000 simulation samples found 7,195 delayed boundaries in the old formula and zero mismatches in the new one. T04/V04: defer ambient setting capture until the match scene is active, avoid changing the active menu during additive setup, refresh ambient light on activation and make precipitation resource disposal idempotent and constructor-failure-safe. No source media, LocalClassicArt, map admission, damage, pathfinding or simulation cadence changes. 346/346 Python tests across 39 suites passed; 23 additional EditMode cases (including one managed-compatible roster case) and one PlayMode test authored, not run; Unity/.NET unavailable. V01 remains passed only on owner-reported 0.6.7.16.32.3; no new candidate logs supplied. All 36 formal current-candidate gates remain open; 29 partial, C03 complete offline, four verification advanced, A06 deferred, V05 open. 148 partially implemented core commands, zero missing, two Adventure deferred. Exact native minimap troop marker behavior, hero-food averaging semantics, water cadence, terrain transitions, vegetation timing and weather/lighting behavior remain unverified. HD remains blocked.

### Changes and regression coverage

- `ClassicBattleLayout` / `PrototypeView`: shared 8px click threshold, raw and clamped endpoint checks, focus callback resets pointer state and suppresses input through the next frame. Six release cases and two focus cases.
- `Match.HeroSquads` / `PrototypeView`: authoritative owned roster food and capacity; commander included, controlled attached members only, no unrelated units. One managed/Unity regression covers attachment, foreign ownership and detachment. Exact original commander inclusion is not established; retain the earlier presentation policy.
- `ClassicHudMinimap`: visible Teuton troop position is checked independently of camp visibility; skip dead or undeployed troops and remembered/unexplored fog. Reuse tactical neutral tint for uprising. Seven cases. Native marker appearance remains a candidate.
- `LocalClassicTerrainPack`: multiply phase by 5 before modulo 10; preserve invalid phase guards and avoid float overflow. Six boundary/invalid cases and one full-clock test. Independent NumPy float32 comparison over 72,000 ticks (20 Hz, one hour): old 7,195 mismatches, new 0. This validates arithmetic, not original animation speed.
- `EnvironmentPresentation`: active-scene-only ambient capture and application; handle additive setup and scene changes, move precipitation to the owning scene before parenting, idempotent release and constructor cleanup. One PlayMode scene-switch regression. Restoration is performed only while the owning scene is active; an inactive match scene is expected to be unloaded by the frontend.

## Verification

- Python 346/346 across 39 suites (single-process unittest harness; `tools/test-*.py`).
- Independent float32 water-clock check: 72,000/72,000 correct.
- New C# cases authored, not compiled or executed: 23 EditMode, one PlayMode; one EditMode case also managed-compatible.
- Windows owner baseline: 0.6.7.16.32.3 passed managed/player launcher, EditMode 1291 with two expected skips, PlayMode 36, owner-reported full --final. Raw final reports not supplied. Current candidate V01 rerun required.
- LocalClassicArt not included in base archive; no regeneration required for this change.

## Next

Refresh `py -3 tools/run-classic-acceptance.py --tests-only`, then `--final`. Prioritize H01–H06 paired HUD evidence and T01/T03 native terrain/vegetation comparisons, plus A01–A05 map/architecture gaps. Record V02–V04 evidence and retain the HD/Adventure deferrals. No new native source timing or rendering compositor claims without paired evidence.
