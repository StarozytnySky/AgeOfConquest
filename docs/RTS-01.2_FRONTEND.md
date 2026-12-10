# RTS-01.2 — game bootstrap and main menu (0.1.6)

## Scope and status

Source implemented; Unity compilation, package import, runtime interaction and Windows build not executed in the authoring environment. This is the application flow foundation, not a finished game menu or an implementation of the classic camera or 20k-unit scalability. No changes to the existing simulation rules or unit capacity.

## Start the game

1. Install the existing Unity version and .NET 10 SDK. Open `Developer/AgeOfConquest.Dev.sln` in Rider.
2. Choose `Play game menu (Unity)`, or run `dotnet run --project Developer/Aoc.Launcher -- play-menu` from the repository root. The `play` command and `Play prototype (Unity)` remain direct developer shortcuts. In Unity, use Age of Conquest > Open Main Menu then Play if automatic Play Mode cannot start.
3. Choose Strategic game > Start battle. The only available scenario is Borderlands (existing prototype: two factions, five settlements, capture the enemy fortress). Adventure, Load game, Settings and Scenario editor are disabled; multiplayer is intentionally absent.
4. Esc pauses/resumes. Resume retains the same match; F5 from a menu-launched match or Restart battle opens a confirmation. Return to main menu unloads the match after confirmation. Exit also confirms. There is no saved progress yet.
5. Build the Windows x64 player again using `dotnet run --project Developer/Aoc.Launcher -- build` or Age of Conquest > Build Windows Game. Existing 0.1.5 executables do not change automatically. Open the separate player launcher and click Play after discovering the new build and optionally verifying its manifest.

## Scene and panel setup

`FrontendSetup.PrepareGameScenes` generates missing `Frontend.unity`, `Prototype.unity`, URP and frontend PanelSettings assets using Unity's serializer. Source files retain GUIDs; Unity generates the scene/asset YAML, metadata, project settings and package lock when imported. Existing frontend scenes are validated rather than overwritten; existing prototype scenes are preserved. The frontend is index zero; prototype second. Unrelated build-settings entries are retained, though the Windows development build explicitly includes only these two scenes. Commit the generated files after successful local import. Back up a customized scene before regenerating it.

| File | Responsibility |
| --- | --- |
| `GameShell.cs` | Explicit screen state, scene ownership, additive async operations, pause and confirmations |
| `ShellView.cs` | Runtime UI Toolkit visual tree; reusable style classes and controls; no simulation state writes |
| `FortressBackdrop.cs` | Original procedural vector illustration for the menu, not an external image |
| `UI/GameShell.uss` | Antique palette, flexible wrapping, scrolling, focus and disabled styling |
| `UI/AocTheme.tss` | Explicit built-in runtime theme import |
| `FrontendSetup.cs` | Editor scene creation/validation, registration and Rider entry point |
| `PrototypeView.cs` | Readiness, explicit pause, input suppression around transitions, developer F5 behavior |

## Lifecycle

```
Boot -> MainMenu -> Skirmish -> Loading -> Playing
                                            | Esc
                                            v
                                          Paused
                                      /     |      \
                                  Resume  Restart  Return
                                            |        |
                                         Confirm -> Unload
                                            |        |
                                         Reload    MainMenu
```

Only one match can be owned by the frontend. The frontend scene stays loaded. The loading screen reports Unity's actual asynchronous scene progress, then checks prototype readiness; it does not pretend to measure initialization of future assets. `GameShell` subscribes to scene activation before loading and pauses the prototype until ready; it guards repeated transition requests. It hides the runtime panel and disables the menu camera while playing. On return/restart, it activates its own scene and unloads the match; `PrototypeView.OnDestroy` disposes its simulation and optional entity renderer. A failed initialization returns to menu if the invalid scene can be unloaded. No `DontDestroyOnLoad` singleton or global time-scale change is used. Gameplay orders and authoritative ticks stop while paused, including transient drag state; simulation resumes without a catch-up burst or forwarding UI clicks. Other future game systems must explicitly join the pause contract.

The menu is English in this revision, consistent with the prototype. Polish localization, comprehensive settings and local profiles are planned for RTS-01.3; the existing launcher remains Polish. The menu art is deliberately lightweight and original. No cinematic scene, music, animated transitions or finished HUD are included. The current tactical camera is unchanged; RTS-02.1/02.2 cover the Celtic Kings-style camera and strategic overview.

## Acceptance (pending actual execution)

Close the editor before running the verification script:

```powershell
./scripts/verify-rts01.ps1 -UnityEditor "C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Unity.exe" -SkipBenchmarks -SkipBuild
```

Expected totals: 35 managed game cases, 42 EditMode, 5 PlayMode (three new frontend cases), 15 launcher tests in the separate solution. `Prepare Game Scenes` must run before PlayMode tests; the verification script does so. The tests exercise the real scene transitions and UI button presence/enable state via the controller, not physical mouse/keyboard event injection or GPU performance. Use the Test Runner from a non-running project. If setup is missing, use Age of Conquest > Prepare Game Scenes.

Manual checks:
- From an empty import, create both scenes, open main menu, confirm no battlefield starts before selecting Start battle. Verify version 0.1.6.
- Test real pointer clicks, Tab/Enter, Escape and F5, keyboard focus, disabled controls and scroll behavior at 1280x720, 1920x1080 and 4K. Verify menu camera is disabled during gameplay and no invisible UI intercepts input.
- Pause while dragging or issuing a command; verify ticks stop, no order escapes the UI and resume retains match state. Cancel/confirm return, restart and exit. Repeat five start/return cycles and inspect scene counts, native memory and logs.
- Build the Windows player; verify frontend is the first scene, launch from the standalone player launcher, inspect manifest/version and actual launch logs. Run outside Rider/Unity.
- Verify both existing direct prototype and experimental renderer tests still pass. No default backend was changed here.

References for the implementation: Unity 6.7 runtime panel settings and theme documentation (https://docs.unity.com/en-us/engine/6000.7/manual/uitoolkits/uielements/uie-support-for-runtime-ui/uie-render-runtime-ui/uie-runtime-panel-settings and https://docs.unity.com/en-us/engine/6000.7/manual/uitoolkits/uielements/uie-uss/uie-tss), SceneManager.LoadSceneAsync (https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/scenemanagement/scenemanager/loadsceneasync).
