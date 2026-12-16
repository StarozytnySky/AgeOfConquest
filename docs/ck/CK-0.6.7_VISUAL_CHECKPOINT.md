# 0.6.7 — Classic camera and HUD visual checkpoint

Reference: original Celtic Kings: Rage of War only. No original asset bytes are included in this release.

## Source evidence

| Original data.pak entry | SHA-256 |
| --- | --- |
| `INTERFACE\INFOBAR\INFOBAR_GAUL.INI` | `0183d4844828bf7e388bb33a9891955e753f081743ce9369b79e1967db15e906` |
| `INTERFACE\INFOBAR\INFOBAR_ROME.INI` | `b72b775cf88d5b18309018fe0b91ccd5523175beadabb11d4d43b778466e3b12` |
| `INTERFACE\CMDBAR\CMDBAR.INI` | `edbe84d13134f1088aebf6b527d56bf38f3f38e30d0514ff3df6eeb6118c566e` |
| `INTERFACE\CMDBAR\CMDBARROME.INI` | `1888a8331c5586467567e8f2f77d407e7a4078f89199b6cbfa701bf19ff0f1b2` |
| `INTERFACE\CMDBAR\EMPTY_GAUL.INI` | `e2f02509f74fad927809bae86996f5fe7492efce40d3694a51eab96e94d11044` |

The upper bar background rectangle is 1600×80; both command bar dialog rectangles are 1024×53 (the source art rectangle is 1024×80). The Gallic thumbnail begins at (18,2) and the Roman thumbnail at (20,2); both are 70×76. Their frames begin at x=0 and x=2, respectively, and are 104×80. The name area begins at x=114. These are reference coordinates, not proof of actual engine rendering at every resolution.

## Changes

- Local original skin uses 80/53 reference bar heights, distinct frame and thumbnail rectangles and nation-specific horizontal offsets. The frame height is clipped to 78 from y=2, to prevent overlap outside the 80px bar. Existing responsive scaling remains; the existing exported frame and background are reused, not replaced with the exact native nine-slice implementation.
- Shared geometry is used by HUD, command hit testing, strategic fitting and comparison scene. The current 11 command slots and smaller icon-plus-text presentation are retained, not claimed as native command layout.
- Minimap texture is fitted inside the existing panel without changing simulation or fog filtering. Panel position and contents are not native-verified.
- F8 capture schema 3 explicitly records one Unity-world-unit ground axes and four nominal HUD rectangles in top-left pixel coordinates. Compare horizontal and vertical spans normalized to viewport height and known equal-axis distance. Legacy comparisons retain angles, ratios and bar fractions; absolute scale is omitted if either side lacks an explicit span. Do not assign arbitrary world-distance units to original observations.
- Added three offline Python geometry tests and seven Unity EditMode cases covering portrait geometry, minimap aspect, and calibrated camera ray/zoom. Offline suites: 115/115 passed individually; combined invocation interrupted by environment time limit. C# and Unity were not available.

## Reproduce

Use the existing local original HUD pack. At 1024×768 and widescreen resolutions capture each nation using F8. For paired geometry, manually annotate original captures with `groundAxisWorldDistance` only if a common world scale is independently established, and optional `portraitFrame`, `portraitImage`, `infoRect`, `minimapRect` dictionaries of x/y/width/height in top-left pixels. Compare with `python tools/compare-ck-capture.py reference.json capture.json`. No automatic pass threshold.

## Open

Original runtime camera pitch/zoom and world scale, exact frame/background slicing, native contextual command placement, health bar and minimap behavior, terrain, settlements, unit sprites, animation, shadow and effect fidelity. Existing angle is provisional and unchanged. Two missing core rituals and other gameplay gaps remain open, Adventure is optional and deferred. Remastered HD is blocked. No simulation changes, no runtime visual parity claim.
