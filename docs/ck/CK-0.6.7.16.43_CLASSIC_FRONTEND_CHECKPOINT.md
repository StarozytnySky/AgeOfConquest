# 0.6.7.16.43 — Classic frontend consolidation

Base: 0.6.7.16.42. Scope: H01/H02/H05/H06 and frontend usability. Visual references: user screenshots of the original Celtic Kings player setup, game settings, options and profile selection. Existing original AoC cinematic landscape, title, button textures and soundtrack are reused; no new graphic/audio files or LocalClassicArt changes.

## Implementation
H01/H02/H05/H06 — Shared illustrated Classic frontend for the offline screens, with responsive framed sections, ornamental action buttons and the existing menu soundtrack. Random-map setup groups world settings and participant rows; native-map setup shows declared source slots, map overview and a single start action, with technical layers in a collapsed foldout. Settings group graphics, sound, input and language, preserving draft/save/cancel behavior. Profiles show real recorded statistics for the highlighted identity and retain explicit active-profile mutations. Controls and credits are categorized; pause, confirmation and in-match settings retain the battlefield overlay. Added three 4:3 resolution presets (1024x768, 1280x960, 1600x1200). No new gameplay, save-game, multiplayer, Adventure or scenario admission semantics.

The player roster of authored maps is informational: original slot declarations do not imply an admitted playable scenario, actual engine team assignment or arbitrary editable slots. Random-map controls use the existing validated options. No unsupported bonus, exploration, starting gold, game speed or AI controls were invented for authored maps. The profile preview does not switch the active identity; rename/delete remain explicit active-profile operations. Settings changes remain draft-only until save. The current menu soundtrack is unchanged and no separate audio channels were invented. The application uses existing English/Polish localization; technical map diagnostics remain mostly English.

## Verification
- Python tools: 349 tests in 39 modules passed during implementation; final run recorded below.
- New PlayMode test ClassicSubmenusUseSharedTheme, plus an added paused settings assertion in PauseSettingsDoNotResumeOrReplaceMatch. Not executed here.
- Unity/.NET unavailable in this environment. No claim of actual UI rendering or successful C# build.
- Manual: open each submenu, verify keyboard navigation, scroll and selection, test 4:3, 16:9 and ultrawide. Test settings save/cancel/reset, profile creation/switch/rename/delete, map selection and single Start, music continuity, loading and pause, and return to menu. Original scenario admission and V02–V05 remain open.

Final Python run: **349/349 passed**, 39 modules, exit code 0.
