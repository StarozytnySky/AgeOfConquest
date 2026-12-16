# 0.6.7.14 — Terrain, Water, Vegetation & Environment (candidate)

Base: 0.6.7.13. Reference: original Celtic Kings: Rage of War only. No original pixels or game binaries are shipped.

## Source and implementation evidence

- T01: terrain comparison now covers 96 patches: 64 mask-family/corner cases, eight existing layer pairs, 16 uniform source IDs, eight new shoreline cases. The lab loads all 16 source IDs. All 56 source transition masks and 15 unique layer textures per season decoded; across 22 maps, 1,736,704 terrain samples and 1,736,704 transition samples examined. Every stored transition sample is zero. No nonzero mask-family interpretation or blend equation is invented. 14 terrain IDs occur in maps; 10 (waves) and 15 (invalid) do not occur directly.
- T02: original XML declares shallow layer 12 `transition_terrain=10`, `animate_transition=1`, both water layers have ten frames; deep layer 13 declares `passable_water=1`. The authored shader can optionally composite a wave band only at a mixed shallow/land boundary, accounting for deep coverage. F10 toggles it, default off. Source cadence, phase and blend equation remain unmeasured; the preview uses the existing 5 FPS water and four-second wave cycle and a maximum 35% band. No navigation or geometry change. Source audit: 33,350 interior shallow/land patches, 35,275 shallow/deep, 486 deep/land (categories overlap, 249 all three).
- T03: optional separate fish atlas contains 80 source frames (10 rows × 8 directions; 72 ms per row; 720 ms loop; source layer 50% opacity). Static authored fish use recorded initial direction and simulation clock; reduced motion freezes row zero. Fish remain at their source anchors, current-fog-only, with their own chunk lists and bounded instanced batches. No fish AI, movement, population or fishing mechanics are added. Old/missing/invalid fish atlas retains prior static rendering. All 218 fish records have nonzero explicit directions. All 240 seasonal fish crops checked against decoded original pixels and offsets. Three fish atlases are identical; one 2048×512 RGBA32 atlas adds 4 MiB per loaded season. All previous architecture/shadow descriptors and PNGs are byte-identical (12/12 files); 193 static bodies, 123 shadows and zero unsupported selected variants per season.
- T03 vegetation audit: 26 spring, 27 autumn, 14 winter explicit multi-row animation declarations; 18/19/6 respectively have timing mismatches and pingpong remapping (e.g. tree XML declares 6200 ms but the frame durations sum to 3460 ms, 13 declarations versus 11 stored rows). Native wind mapping is not guessed; static vegetation and existing source shadows remain unchanged.
- T04: F11 toggles a raw interpolated light-grid grayscale diagnostic (0–21 normalization; mutually exclusive with F9's candidate light equation). F8 records the mode, F10 and animated fish count. Source light histogram: 6,946,816 samples; 3,962,310 have value 16. No native lighting equation, sprite illumination, fog/terrain occlusion or original environmental emissions are accepted as complete.

## Verification

198 Python tests passed across 23 suites (four new); new and old seasonal decoration exports succeeded, 240/240 fish crops and 12/12 previous static files checked. Two new NUnit cases authored (fish timeline and descriptor), existing comparison test extended. Unity, C# compilation, HLSL compilation, actual rendering and performance acceptance could not be run in this environment. No claim of visual parity. Source audit report: `CK-0.6.7.14_ENVIRONMENT_EVIDENCE.json`.

## Local update

Apply the 0.6.7.13 → 0.6.7.14 patch. Existing packs remain usable. To activate fish animation, regenerate only the three local native-decor packs (do not overwrite existing packs; move or back them up first).

```powershell
$ck = "D:\\Steam\\steamapps\\common\\CK_RageOfWar"
foreach ($season in @("spring","autumn","winter")) {
    $pack = "LocalClassicArt/native-decor-$season"
    if (Test-Path $pack) {
        Move-Item $pack "$pack-0.6.7.13"
    }
    py -3 tools/prepare-ck-native-decor.py --source "$ck" --output "$pack" --season $season
}
py -3 tools/inspect-ck-native-environment.py --source "$ck" --output "native-environment-review.json"
```

The optional audit refuses to overwrite an existing report. Use F10 for the shoreline preview, F9 for candidate lighting, F11 for raw light, F8 for PNG/JSON capture. In Unity, open **Age of Conquest → Classic Terrain Comparison** for all 96 patches. Compare with the original at the same season, camera, scale and resolution.

## Remaining work

All T01–T04 remain partial. Native texture phase, mask polarity/family/ordering, exact water cadence and blend, vegetation animation timing, native fish movement and sprite/environment lighting remain open. No changes to Random Map generation, authoritative balance or Remastered HD. Next independent implementation: 0.6.7.15 Camera Calibration & Complete Local Art Pipeline; final acceptance remains 0.6.7.16.
