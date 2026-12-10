# RTS-01.3 — Game settings and local profiles (0.1.7)

Status: source implemented; compilation, player execution and visual/manual verification pending.

## Use

Launch the frontend with `dotnet run --project Developer/Aoc.Launcher -- play-menu` or Rider's `Play game menu (Unity)`. Choose Settings or Profiles in the main menu. Settings are also accessible from Escape pause in a match. Save and apply persists the complete draft and applies it, Cancel/Escape discards it, and Reset draft to defaults changes only the draft until saved. The paused match remains paused. Profiles can only be managed outside a running match. A profile is a local identity, not an account or a saved game.

## Supported settings

| Category | Options and runtime effect |
| --- | --- |
| Display | Inherit/current, 720p, 900p, 1080p, 1440p, 2160p; inherit/current, windowed, borderless or exclusive fullscreen; calls Screen.SetResolution in the built player only. Inherit leaves current mode/dimensions rather than forcing a prior default. |
| Graphics | Select an actual Unity QualitySettings level, or initial level; VSync on/off; 30/60/120/144/unlimited target FPS. VSync can override the cap on desktop; quality levels depend on generated Unity/URP settings. |
| Audio | Master volume 0–100%, mute via AudioListener.volume. There is not yet a music/effects asset pipeline or mixer, so independent channel sliders are not exposed. |
| Camera/input | Pan and scroll speed 25–300%, WASD/arrows/both, optional screen-edge pan, inverted mouse wheel. Camera angle/strategic view are unchanged until RTS-02. |
| Language | English and Polish menu, controls, loading, confirmations, settings and temporary prototype HUD. Technical exceptions, quality preset names and user-entered names are not translated. |

Startup precedence: explicit Unity display arguments from the external launcher (`-screen-width`, `-screen-height`, `-screen-fullscreen`, `-window-mode`) win over the corresponding saved game settings at startup. The launcher defaults leave those values to Unity/the profile. Explicit display changes in Settings are saved and applied in the built player; switching profiles applies the selected profile. No display resolution changes in editor/batch mode. There is no automatic timed confirmation/rollback dialog in this revision. If a display choice is unusable, launch with an explicit safe windowed/720p setting or repair the profile document while the game is closed. Direct prototype launch intentionally ignores profiles. Rebuild the Windows player after this update.

## Local storage

`Application.persistentDataPath/profiles.json` (typically `%USERPROFILE%/AppData/LocalLow/<company>/<product>/profiles.json` on Windows). `AOC_SETTINGS_PATH` can explicitly override the path for development/test isolation. Keep the game closed before editing or copying the document; simultaneous independent game instances are not a supported multi-writer workflow.

Schema 1 stores active ID and up to 16 profiles. Names are trimmed, 1–32 characters, non-control and case-insensitively unique. Stable GUIDs are not derived from names or used as user-supplied paths. New profiles start with defaults; first run persists a default identity. All form edits use detached snapshots. Saves serialize a complete temporary document, flush it, and replace the old file in the same directory; the previous valid document is retained as `.bak`. A corrupt primary can recover from a valid backup; an unsupported schema or unrecoverable existing data is not silently overwritten. Backup is one previous revision, not a save-game or general backup system. Storage errors are displayed and leave the in-memory document unchanged if the write did not commit. The profile settings do not enter simulation state or command hashing.

## Verification

- Run `dotnet test Developer/AgeOfConquest.Dev.sln` and `dotnet test Launcher/AgeOfConquest.Launcher.sln`.
- Close Unity and run `./scripts/verify-rts01.ps1 -UnityEditor "C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Unity.exe" -SkipBenchmarks` (optionally `-SkipBuild` for test-only). Expect 35 managed, 42 EditMode, 17 PlayMode, and separately 15 launcher tests. Test cases are authored, not executed here.
- Verify language change, Polish glyphs, dropdown/slider/toggle interactions, UI focus, cancel/reset, profile creation/rename/switch/delete and persistence after quitting/reopening. Test invalid names and a read-only/corrupt settings document using an isolated path. Never test corruption against real preferences.
- Start a match, pause, open settings, save and cancel: tick count must remain unchanged, resume the same match; start another battle and confirm FPS preference stays applied.
- Build Windows x64, launch with default display options, set resolution/mode in-game, restart, then launch with explicit conflicting safe display options and confirm precedence. Verify VSync/cap, quality level, pan/scroll sensitivity and edge scrolling on real hardware. Audio master needs actual audio content for audible validation.

## Deferred

Independent music/effects channels, final audio content, arbitrary hotkey remapping, finer URP quality presets/render scaling, display rollback confirmation, save-game management and online profiles. Classic orthographic camera and full-map overview are next (RTS-02.1/02.2). The 20k gameplay target and 30k/50k stress targets remain requirements, not measured results. Multiplayer remains deferred.
