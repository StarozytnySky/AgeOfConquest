# 0.6.7.16.43.2 — Contextual Classic Building HUD

Base: 0.6.7.16.43.1. Scope: H01–H04, H06, A04/A05 selection. Original Celtic Kings only.

## Implementation
- Empty Classic top bar has no selection text, resource counters, portrait or compact minimap; expanded minimap remains available.
- Selected buildings have compact portrait/name/health and settlement population, gold, food and loyalty, with centered contextual commands. No always-open side research/garrison panels in Classic building context.
- Townhall: transport, conditional garrison exit/repair. Tavern: population, economic actions and peasants. Barracks: military training and barracks progression. Temple/Druid house, blacksmith and arena: their own recruits/research. Gates: open/close; non-native permanent controls only in diagnostics. Village, outpost, shipyard and catapult retain their own actions. Availability uses existing simulation checks. No change to research/recruitment costs or mechanics.
- Native rendered building cards are picked by their submitted billboard geometry and depth, excluding shadows/floor/open gate panel; selected bodies are highlighted. Legacy label fallback remains for unavailable artwork.
- Optional local-only building HUD icons exported from original data.pak COMMANDS.XML and assets.pak; 273 51x51 command-state textures verified against generated manifest SHA-256. Existing LocalClassicArt is not regenerated or bundled.

## Verification
- 349 existing Python tests in 39 suites passed during implementation.
- Eleven new NUnit cases for contextual layout, rendered body geometry and recruitment service ownership prepared, not executed.
- Unity/.NET not installed in execution environment. No claim of compilation or visual/runtime acceptance.

## Limitations
Body picking uses rendered quad rectangles, not per-pixel alpha; transparent edges and overlapping sprites need playtesting. Original command ordering and all game-specific availability rules are not fully verified. Existing provisional temporary gate timing and simulation behavior are unchanged. Extra original icons require local extraction; fallback remains when icons unavailable. Non-native legacy HUD remains available for non-Classic configurations.

## Playtest
1. Open a Roman or Gaul settlement. Deselect: verify blank top strip and centered nine global commands.
2. Click roof, wall, gate and service buildings away from labels; verify selected object and highlight.
3. Check townhall, barracks, temple/druid house, blacksmith, arena and tavern: only contextual commands; disabled commands cannot execute; check tooltips and Shift cargo amount.
4. Switch between buildings, units and empty selection; inspect expanded minimap and check enemy buildings.
5. Check native and generated maps, 4:3 and widescreen. Run automated tests before formal acceptance.
