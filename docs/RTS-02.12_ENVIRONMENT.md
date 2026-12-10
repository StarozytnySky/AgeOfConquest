# RTS-02.12 — Seasons & environment (0.2.10)

## Scenario and local settings

The skirmish menu exposes Spring, Summer, Autumn and Winter, fixed Clear, Overcast, Rain or Snow, or automatic Seasonal weather, plus an optional day/night cycle. Defaults are Summer, Clear and a fixed noon. The same seed, season and weather mode are retained when restarting. Direct scenes expose the same options on `PrototypeView`; stress scenarios intentionally remain fixed Summer/Clear with environment animation disabled. Season is fixed for the duration of a match; the four presets do not cycle automatically. Manual weather is intentionally independent of season (e.g. snow can be selected in summer).

The local profile adds `reduceEnvironmentEffects` and `brightEnvironment`. Both default to false, including when loading a previous schema-1 profile. Reduced effects stop water/foliage animation and hide precipitation. Brighter lighting raises the local daylight floor without affecting the environment clock or gameplay. Changes take effect while paused and persist with the existing profile system. The strategic camera suppresses precipitation and water/foliage animation regardless of local settings.

## Deterministic calendar

`WorldEnvironment` (version 1) is immutable and owned by `Match`. It is independent of terrain, renderer and wall-clock time; `AtTick` returns the season, weather, minute of day, daylight and wind strength. One optional day is 9,600 ticks / 8 simulation minutes (20 Hz), starting at 12:00. Daylight is 350–1000 permille with integer dawn/dusk ramps. Fixed time remains at noon. Automatic weather is selected from a stable integer hash of seed, season and the 2,400-tick period index. The clear/overcast/precipitation weights by season are Spring 50/20/30, Summer 70/20/10, Autumn 40/20/40 and Winter 35/20/45. Automatic winter precipitation is snow; other seasons use rain. Weather changes are discrete at period boundaries. Pause and a concluded match freeze the simulation clock. Restart resets it. Future save/replay code can reconstruct state from version, seed, options and tick; match persistence does not yet exist.

## Rendering

- Ground materials use a seasonal palette. Winter is a snowy tint, with visible roads and water; no snow depth or accumulation simulation. Plant crown, trunk, shrub, grass and aggregated forest colors are season/species-specific. Geometry, tree occupancy, terrain/water heights, fog and navigation remain unchanged.
- `AocEnvironmentSurface` is a resource shader with instancing variants for shared vegetation meshes, bounded foliage bending in world space and color-only ripples for shallow/deep water. Trunks and strategic woodland stay static. The water surface never moves vertically, preserving existing picking. Unsupported shader devices fall back to cloned original static materials; verify both render pipelines and GPU instancing in Unity. The custom shader uses simplified directional-style shading rather than full URP Lit shadows/PBR.
- `EnvironmentPresentation` controls the directional light, ambient color and camera background. It retains a nonzero light floor for tactical legibility. Light direction is static; this is not astronomical sun movement or dynamic shadow simulation. The bright setting affects presentation only.
- Rain/snow are a single camera-local transparent mesh with up to 128 quads (512 vertices, 768 indices), reused arrays, no per-particle GameObjects/colliders. Effects freeze with simulation tick, are absent in the strategic view and on null/unsupported graphics, and are explicitly disposable. Their positions use a seeded local visual RNG, not authoritative state. The shader is a lightweight prototype overlay, not volumetric weather. Geometry is refreshed only on phase/aspect/weather changes, with a one-hour bounded phase (a possible visual discontinuity at wrap).
- HUD reports season, actual weather and game-clock time, with localized EN/PL settings. Safe strategic fit accounts for the taller HUD.

## Performance and compatibility

No per-unit or per-cell seasonal tick updates. Seasonal palettes are assigned at construction; two water and seven vegetation material uniforms update only on relevant presentation changes. The weather mesh is bounded independent of world size. No dependency or Unity version change. Existing profile schema stays at 1, new booleans are backward-compatible. Existing direct flat benchmark behavior is preserved apart from the shared presentation setup/HUD. The 20k full-match target and 30k/50k stress gates remain unverified. Gameplay modifiers (weather visibility/range, wind, ice, seasonal economy, terrain movement, accumulation) are intentionally absent; future authoritative systems must opt into `EnvironmentState` explicitly.

## Verification

Authored 11 shared cases and one PlayMode case; extended scenario restart and persisted profile tests. Corrected stale PlayMode terrain submesh count (7, not 5 after RTS-02.10), and synchronized the CLI EditMode minimum with the PowerShell gate. Expected minima: 163 managed, 194 Unity EditMode, 24 Unity PlayMode, 15 player-launcher cases.

An independent integer model checked every tick of one full day (9,600 ticks), 1,000 randomized period-equivalence samples and 1,024 seeded seasonal period samples across two extreme 32-bit seeds. This checks the arithmetic, not actual C# execution. No Unity or .NET SDK was available in the implementation environment. Required verification:

```powershell
dotnet test Developer/AgeOfConquest.Dev.sln -c Release --filter FullyQualifiedName~WorldEnvironmentTests
./scripts/verify-rts01.ps1
```

In Unity, run the seven map families in all seasons, fixed and automatic weather; inspect snow tint, roads, water ripple continuity, foliage/LOD, instancing, visibility, camera fit and lighting in both views. Switch effects off/on while paused, restart and return to menu; ensure resources are released. Validate URP/built-in shader compilation and GPU draw behavior, capture CPU/GPU timings with reduced effects and standard effects at 20k active units. Do not treat source implementation or independent numeric checks as proof of performance or visual correctness.
