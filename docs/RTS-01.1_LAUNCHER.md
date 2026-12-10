# RTS-01.1 — standalone player launcher (0.1.5)

## Implementation

`Launcher/AgeOfConquest.Launcher.sln` is a separate Rider solution. The prior `Developer/AgeOfConquest.Dev.sln` remains a headless simulation/Unity toolchain solution. No Unity references or editor installation are required by the launcher itself. All launcher code is in English; the first player-facing UI is Polish. Internationalization of launcher and game is planned for RTS-01.3.

| Project | Responsibility |
| --- | --- |
| Aoc.PlayerLauncher.App | Avalonia 12.2.1 / .NET 10, dark antique palette, MVVM, native folder picker, embedded release notes |
| Aoc.PlayerLauncher.Core | Installation discovery, PE x64 check, manifest schema, SHA-256 integrity, local JSON preferences, typed player process and logs |
| Aoc.PlayerLauncher.Tests | Engine-independent NUnit cases with temporary synthetic files; never execute the fake binaries |

## Run with Rider (Windows x64)

1. Install .NET 10 SDK and restore NuGet packages on the development machine.
2. Open `Launcher/AgeOfConquest.Launcher.sln` in Rider and select `Player Launcher` (or create a .NET Project configuration for `Aoc.PlayerLauncher.App`). Run it. The launcher can start before the game exists and will indicate a missing installation.
3. To build the game, close any already-open Unity project before using the separate `Developer/AgeOfConquest.Dev.sln` → `Build Windows player` profile, or use Unity's Age of Conquest → Build Windows Game menu. Unity 6000.7.0f1 and Windows Build Support are needed on the development machine.
4. Return to the player launcher and click Wykryj, or select `Builds/Windows` manually. Click Sprawdź pliki (SHA-256), then GRAJ. Starting with a rebuilt 0.1.6 executable, the player opens the frontend/menu. A previously built 0.1.5 executable still opens the prototype directly. See `RTS-01.2_FRONTEND.md`.

Commands from repository root:

```powershell
dotnet build Launcher/AgeOfConquest.Launcher.sln -c Release
dotnet test Launcher/AgeOfConquest.Launcher.sln -c Release
dotnet run --project Launcher/Aoc.PlayerLauncher.App
dotnet run --project Developer/Aoc.Launcher -- build
./scripts/publish-launcher.ps1
```

The publish script produces a self-contained win-x64 folder at `Builds/Launcher/win-x64`; keep all published files together. No .NET runtime installation is needed for that publication. `-FrameworkDependent` instead requires a compatible installed .NET runtime. Build the game separately. To distribute locally, place the launcher files in one directory and game files in a `Game` subdirectory of it, or select the game folder manually. Use a clean staging directory for release packaging; don't distribute Unity's debug/backup folders. Do not mix launcher files into the game directory. Neither ZIP supplied with this source release is a compiled executable distribution.

## Offline contracts

The launcher searches its directory and ancestors for `AgeOfConquest.exe`, `Game/` or `Builds/Windows/`. An explicitly selected directory takes precedence on subsequent runs. It checks the required Unity files and PE32+ AMD64 header. Legacy installations can launch, but lack SHA-256 verification; their game version is unknown.

The editor build reads `VERSION`, sets `PlayerSettings.bundleVersion` and product name, and writes `aoc-build.json` only after a successful Windows x64 build. Schema 1 fields: `schemaVersion`, `version`, `platform` (`win-x64`), `files` (relative slash-separated `path`, byte `size`, SHA-256 hex `sha256`). The manifest excludes itself and known Unity debug-only output folders. Verification checks all **listed** files, not unrelated additions. It is an optional corruption check, not a signature, malware scan or authenticity guarantee. It doesn't automatically repair or download files. Build into a clean output for a release; old files left by incremental builds may otherwise be included. Do not use files from untrusted sources. The launcher checks basic layout again before each start, but does not hash every file automatically.

The settings file and logs are located under `%LOCALAPPDATA%/AgeOfConquest/Launcher`. Preferences are written via a temporary file and atomic replacement where supported. Display arguments are limited to predefined resolutions and window/fullscreen options; default mode sends no overrides. Each run gets a unique Unity log and the launcher records the exit code. Closing the launcher does not terminate the game. A per-session mutex prevents multiple launcher windows; game process detection is best effort, not a game-wide lock. The launcher remains open during gameplay, disables duplicate launch in that session and shows process state.

No network calls, telemetry, account, server, updater downloads or multiplayer UI are implemented. The versioned manifest and separate core permit a future signed release catalog/updater without changing the game simulation. Future updates must use signed manifests, trusted transport, staging, rollback and explicit offline behavior. User profiles and complete graphics/audio/input settings belong to RTS-01.3.

## Acceptance checklist (not yet executed)

- Restore and build the launcher on Windows, run its 17 NUnit cases (as of 0.2.17); open the XAML in Rider and test at normal and high DPI.
- Start with no game, select an invalid directory, then build and discover a real Unity x64 player.
- Verify original build; alter a disposable copy of a listed file and confirm the mismatch; restore it. Legacy player should show no manifest rather than a false pass.
- Restart the launcher and check remembered folder/settings, default and explicit resolution/window flags, paths with spaces, log access, nonzero exit handling and duplicate launch protection.
- Publish self-contained Windows x64 and start it on a machine without Unity or the .NET SDK; launch the packaged game.
- Keep RTS-01 Unity verification separate; no new simulation features or performance measurements are claimed in this release.

References: https://www.nuget.org/packages/Avalonia.Desktop/12.2.1 and https://www.nuget.org/packages/Avalonia.Themes.Fluent/12.2.1 ; https://docs.avaloniaui.net/docs/services/storage/storage-provider
