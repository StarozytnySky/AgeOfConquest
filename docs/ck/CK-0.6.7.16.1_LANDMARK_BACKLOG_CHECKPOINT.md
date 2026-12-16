# 0.6.7.16.1 — Classic Landmark & Interaction Backlog

Base: 0.6.7.16 Hotfix 2. Scope: original Celtic Kings: Rage of War only. Acceptance open.

## Implementation

- Stable per-site Stonehenge positions, visual variants and bindings, selection, visibility, and ritual eligibility; source sight 900 units becomes 14,063 mm on native maps. Existing generated map scale and single active global effect retained. Dead source landmarks excluded.
- Native caves use source radius 200 units (3,125 mm), the source exit vector scale, and inverse source Y. The existing deterministic sector sampling and formation candidate are not the original engine RNG or GetExitPoint. Blocked center may resolve to a local free cell; the static source pass grid is unchanged; a subsequently blocked approach cancels the group command.
- Ruins use source radius 250 units (3,906 mm) for bounded access and safe release; keep the existing ten-second visit, 10% health cap, reward progression and cooldown. A held hero waits if the exit is blocked. Exact RNG/exit geometry remains unknown.
- Source body and shadow compositions for Stonehenge2 (24 body layers) and Ruins1/Oracul (nine body layers). Append runtime slots without renumbering existing sprites. These are flattened static composites; depth/occlusion and exact screen appearance require verification.
- Native HUD minimap reads source terrain at pixel centers with inverted Y, fog filtering and black cave/ruin markers. Display palette is provisional; source BMP color matching and camera footprint remain open.

## Evidence

22 original maps: 20 Stonehenge1 + 14 Stonehenge2, 123 Ruins1 and 110 reciprocal cave endpoints. Eight maps retain their existing preview admission, with 20 Stonehenge, 36 ruins and 48 cave endpoints; seven previously allowed at most one Stonehenge each. This is a source inventory and implementation result, not a count of successfully launched maps. The largest Stonehenge map is The Teuton Sun (eight). Source hashes and per-map counts are in the companion evidence JSON.

Both missing ritual scripts call the original engine GlobalSpellStart (2 and 6). No reliable magnitude or native effect rules were recovered; Starvation and Teuton Uprising remain disabled. Simultaneous global rituals are not inferred.

## Verification

230 Python tests in 25 suites passed. Actual local fidelity export verified: 44 body IDs, 64 body atlases / 6,504 frames, 51 shadow atlases / 7,613 frames, 111 HUD textures; no unmatched shadow clips. Five NUnit cases added (independent Stonehenge; two cave and two ruin cases). No .NET or Unity execution was available. Previous owner 530/532 managed, 13 simulation benchmarks and Windows build are historical, not post-fix acceptance. No new visual capture or rendering benchmark. All 36 visual acceptance criteria remain open.

## Local update

Close Unity. Apply the patch from Hotfix 2, then update only fidelity using the manager:

```powershell
py -3 tools/manage-ck-local-art.py update --source "$ck" --pack fidelity
py -3 tools/manage-ck-local-art.py verify --source "$ck" --include-experimental
py -3 tools/run-classic-acceptance.py --tests-only
```

Test The Teuton Sun and Mountain Battlegrounds for independent Stonehenge selection, caves and ruins; compare original minimap and graphical variants. No new maps are enabled. Random Map overhaul and Adventure remain deferred; Remastered HD blocked.
