# 0.6.7.16.42 — Cinematic Main Menu

Base: 0.6.7.16.41. Scope: H01/H05/H06 frontend presentation and 0.6.10 menu audio. No simulation rules, map admission, rendering benchmarks, or local original art modified.

## Implementation

- `Assets/Game/Frontend/Resources/AocMenu/` contains an original AI-generated landscape (1672 × 941, 16:9), original procedural gold title and Celtic-inspired ornament textures, mist/glow overlays and an original synthesized 48-second stereo instrumental Ogg Vorbis loop. Artwork is distinct from the original Celtic Kings art and the approved illustrative mockup is not used as a flattened interactive screen.
- `CinematicMenuBackdrop`: viewport-cover layout, retained layers, slow pan, drifting mist, flickering glow and motes; scheduler pauses when detached and skips animation when the app is unfocused. Reduced-motion mode retains the artwork without an animation scheduler.
- `ShellView` and `GameShell.uss`: full-screen main menu, profile statistics, separate ornamental real buttons, hover/focus/disabled states, localized English and Polish controls, a narrow stacked layout and vertical scrolling. Single player opens the existing strategic menu. Original map Start flow, settings, controls, profiles, credits, and confirmation behavior are preserved.
- `GameShell`: frontend audio source and listener are inactive before additive match loading. The menu music loops and fades in, survives submenu navigation, and stops before gameplay. Profile-specific music mute, volume (1–100%, separate mute), master volume/mute and reduced motion are respected.
- `LocalProfiles`: schema-one profiles remain readable, with independent actual local match counters and simulation ticks. The profile records wins, defeats, draws, explicit abandonments and time. A started match is recorded once at a terminal result or after successful return/restart, or on orderly quit. Failed initialization is excluded; abrupt termination or failed profile writes can lose an outstanding result. Win rate excludes abandoned matches.
- Multiplayer, Adventure, saved games, and scenario editor are visible but disabled. Rank, favorite nation/unit, resource counters, and historic results are not fabricated.

## Verification

- 39 existing Python suites: **349 passed, zero failed**; exit code 0.
- Media inspection: all 7 raster textures decoded; the Ogg stream is Vorbis, 44.1 kHz, stereo, 48.000 seconds.
- Added three NUnit cases: cinematic menu resources/audio lifecycle, preference/statistics persistence and legacy profile defaults; updated navigation and localized button expectations.
- Unity/.NET are unavailable here. No claim of successful C# compilation, Unity resource import, audio playback or pixel-identical rendering. Test the actual player layout at 4:3, FHD, QHD, ultrawide and 4K.
- Version bumped in VERSION and Unity project settings. LocalClassicArt is not part of this update.

## Manual playtest

1. Apply the patch or copy changed files over 0.6.7.16.41. Keep the existing Assets/LocalClassicArt directory.
2. Open Unity, choose Age of Conquest > Open Main Menu, then enter Play Mode.
3. Check title, art, layered motion, actual button navigation, keyboard focus, profile panel, localization and resize/scroll behavior.
4. Toggle Menu music; check independent volume and master mute, and disable/re-enable the background animation in Settings.
5. Open Single player, select an original map, start, pause and return. Verify no menu music overlaps the battle, only one menu audio source exists on return, and the recorded profile reflects the match once.
6. Close Unity and run `py -3 tools/run-classic-acceptance.py --tests-only`.

## Acceptance boundary

H01/H05/H06 remain partial pending real runtime testing. V01 for this candidate is open. V02/V03/V04/V05 are unchanged. The roadmap still requires full Classic fidelity before Remastered HD. Adventure remains deferred.
