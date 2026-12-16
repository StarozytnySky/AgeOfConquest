# 0.4.5.2 — Frontend text visibility hotfix

## Evidence and scope

The user confirmed that buildings and units render correctly after 0.4.5.1,
then supplied a screenshot of the main menu with backgrounds, buttons and
backdrop visible but all text absent. The 0.4.5.1 patch did not modify the
frontend code or panel settings. The current frontend depends on the default
Unity theme for its font and text generator; its USS specifies visible text
colors and sizes, and ShellView constructs nonempty labels/buttons.
The screenshot is consistent with a font/text generation failure, but does
not establish the exact root cause. Unity 6.7 uses Advanced Text Generator by
default and documents a supported Standard generator override:
https://docs.unity.com/en-us/engine/6000.7/manual/uitoolkits/uielements/uie-work-with-text/use-legacy-text-core

## Implementation

`ShellView` selects the engine-provided `LegacyRuntime.ttf` with
`FontDefinition.FromFont` and `TextGeneratorType.Standard` on the frontend
root and existing nested text elements on each screen rebuild. No font files
are bundled. If the built-in font cannot be loaded, log a warning and keep
the theme font while using Standard text generation. This does not change
battle HUD, shaders, gameplay, saved preferences, scene assets, or imported
classic art. Standard text generation is a targeted compatibility choice for
the current Latin-language menu, not a global Unity project setting.
Original CK typography, broader language shaping and exact font metrics
remain future visual acceptance work. Dynamically created popup text should
also be checked in Unity.

## Local verification

1. Stop Play Mode, apply the 0.4.5.1 -> 0.4.5.2 patch or overlay the changed
   files. Keep `LocalClassicArt` and user settings intact.
2. Let Unity recompile, then use Age of Conquest > Open Main Menu and Play.
3. Verify title, labels, active/disabled buttons, Settings dropdowns, Controls,
   Profiles, pause/confirmation screens and returning from a match.
4. Check the same in a fresh Windows build. Run Play Mode
   `FrontendSmokeTests.MenuTypographySurvivesNavigation` after Prepare Game Scenes.
5. If text is still absent, fully restart the editor. Capture the first red
   Console errors and any TextCore, font, shader or UI Toolkit messages. In
   the UI Toolkit Debugger inspect a label's resolved font, generator and
   color. Do not delete the local artwork or user data.

## Verification status

All 66 existing Python tests passed, including four numeric sprite depth
regressions. A new Play Mode test checks resolved label/button typography and
positive glyph measurement across navigation; it has not been executed.
No Unity editor, .NET SDK or GPU rendering validation is available here.
The patch is a proposed targeted fix, not a verified recovery of visible text.
