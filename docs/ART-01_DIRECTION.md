# ART-01 — Art direction and visual identity

Status: direction and acceptance criteria authored in 0.2.14; production art is not yet created or approved. Visual quality must be assessed in the actual game, not in concept renders alone.

## North star

A historical, readable, richly textured 3D RTS with the strategic feel of Celtic Kings: Rage of War. Use original assets and a distinct visual identity, never extract or recreate protected assets from the reference game. Retain the fixed high-angle orthographic camera (60° pitch, 45° yaw baseline), wide strategic overview, heroes, settlements and the scale of whole-map campaigns. Avoid photorealistic detail that disappears at gameplay distance and cartoon proportions that obscure historical identity.

Art language: grounded stylized realism, Late Iron Age / Roman-era Mediterranean and temperate European references, weathered stone, timber, earth, leather, bronze, iron, linen and wool. Historical consultation is still required for individual cultures and dates. No fantasy armor by default.

| Surface / subject | Direction | Starting sRGB swatch |
| --- | --- | --- |
| Grass | Muted olive, broad coherent patches | #778B50 |
| Dry soil / roads | Warm earthy ochre | #A48A61 |
| Rock | Weathered warm grey | #827F73 |
| Water | Desaturated teal-blue, lighter shores | #447D8B |
| Timber | Brown, visible broad grain | #68503B |
| Stone masonry | Warm pale grey | #B1A38A |
| Roof thatch | Straw / earth, broad silhouette | #AD925F |
| Roman-inspired roofs | Muted terracotta | #A85D42 |
| Player / enemy / neutral | Distinct readable accents, not whole-body recoloring | #2E99F2 / #D93D2E / #B09C6B |
| Selection | Clear outline or ground indicator; currently full tint | #5CF263 |

Swatches are guidance, not a mandated shader palette. Seasons may shift environmental hues; team indicators, fog and selection must remain distinguishable without relying exclusively on red/green. Test in both Polish and English.

## Art priorities

1. Terrain, roads, water and trees: coherent textures at normal zoom, no visible seams, readable walkable routes and shorelines.
2. Settlements: villages as organic clusters; forts with strong perimeter and gate silhouettes; cities with differentiated civic cores, walls and roofs. Keep gameplay footprints, ownership indicators and navigability consistent. Visual walls are not simulation walls until RTS-05.
3. Units: recognizable weapons, silhouette, mounted vs foot troops; heroes visually distinct without overpowering nearby troops. LOD preserves allegiance and type. Full team-tinted bodies are temporary; use masked cloth/shield accents later.
4. UI: restrained stone/bronze/wood influences, modern legibility, no decorative clutter. Polish/English text, scalable typography, high contrast, keyboard affordances.
5. Audio: restrained environment and combat feedback, original/licensed music and effects.

## Performance planning (provisional budgets, not measured)

| Asset | Near triangle target | Far triangle target |
| --- | ---: | ---: |
| Foot soldier | 800–1500 | 80–250 |
| Mounted troop | 1500–2500 | 150–400 |
| Hero | 1500–3000 | 150–400 |
| Tree canopy | 100–400 | 12–60 |
| Settlement assembled model | 1500–6000 | 150–800 |

Prefer shared 1024/2048 texture atlases, mipmaps, GPU instancing, simple URP lighting and reusable materials. Avoid unique material instances per unit. Skinned animation and team masks require their own design and profiling (ART-08–09). At extreme zoom retain aggregated markers. Budgets may decrease after real GPU profiling; 20,000 active units in actual gameplay remains the target, with 30k/50k stress. No FPS guarantee.

## Acceptance

- Normal tactical zoom: identify unit classes, faction, settlement type and paths within seconds; terrain remains subordinate to units.
- Strategic zoom: borders, settlements, army markers, fog and water remain distinguishable; no excessive detail or particle noise.
- Seasons, daylight, rain and fog retain readability; no visual asset reveals hidden entities.
- Camera switching, pause/restart and selection still work; no change to simulation fingerprint or navigation.
- Capture representative screenshots in all seven map families, four seasons, and zoom extremes; compare against original art direction and validate on target hardware.
- Only use original or properly licensed assets; record provenance before inclusion. No third-party assets are bundled in ART-01/02.

Next visual milestone: ART-03 terrain materials and first polished in-engine representative scene, then ART-04/05 vegetation/water.
