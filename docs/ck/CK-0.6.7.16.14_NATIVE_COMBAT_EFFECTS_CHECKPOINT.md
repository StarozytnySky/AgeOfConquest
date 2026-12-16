# CK 0.6.7.16.14 — Native Combat Effects & Environmental Feedback

Reference: original Celtic Kings: Rage of War, local source archives only. Base: 0.6.7.16.13.

## Implementation and evidence

U02/U03/U04/U05 and E03–E06 advance: source-backed Wrath of Jupiter Lightning3 at committed targets (including lethal hits); matched Catapult idle/build/fire body and shadow clips; destruction event captured once, with owner, position and heading, in a four-second bounded presentation history. Ctrl+F12 opt-in combat preview adds catapult destruction, impact fire/smoke and building-health feedback (75% smoke, 50% fire); default off, reduced-effects/fog guarded. Physical destruction grid 10x8 per layer contradicts declared 7x1; 550 ms preview is provisional. Normal/clouds draw modes known, exact blend equations unresolved. 272/272 effect and 414/414 catapult body/shadow source crops and origins matched; prior 384 files unchanged except manifest (247 textures unchanged). Full Fidelity pack independently verified: 79 body atlases/7998 frames, 65 shadow atlases/9100 frames, 111 HUD textures. 280/280 Python tests in 30 suites; 32 new NUnit cases authored, not executed. No Unity/.NET/shader or runtime acceptance result. U01/U06/E01/E02 unchanged; U02/U03/U04/U05/E03–E06 remain partial; no acceptance closure. Original launch/flight timing, native ambient triggers, turn grids and destruction cadence remain open.

## Source vs approximation
- `PRIEST_ONDIE.VS` explicitly creates Lightning3 feedback on the Wrath target. Presentation is recorded before damage; the spell's mechanics are unchanged.
- Catapult idle/build/fire: 8/7/112 body crops and corresponding shadow crops. Destruction: 80 body + 80 shadow crops, physical 10x8 grid, conflicting XML 7x1. Preview 55 ms per row (550 ms total), not native timing.
- Optional Ctrl+F12 preview: structure smoke at <=75% and fire at <=50%, impact fire/smoke, destruction playback. Thresholds, parallel effect scheduling and cloud blending are provisional, not verified CK rules. No simulation damage or projectile-flight change.
- Source draw modes normal/clouds are distinguished; exact equation, color remap, depth and opacity remain open. Turning animation grids are inventoried only.
- Timing mismatches: SiegeExplosion 1400/1600 ms, SiegeFire 3300/3200, SiegeSmoke 1600/1800, DeathMagic2 1200/1800 (declared/sum).
- Older local packs retain fallback paths. Re-export Fidelity to enable the new art; original art is generated locally and not bundled.

## Verification

Python 280/280, 30 suites. Mocked acceptance-runner logs are test fixtures, not real Unity runs. 32 additional NUnit cases authored, not executed. No C# compilation, shader compilation, Unity capture or .NET runtime available. Full source-pixel/anchor audit and independent local pack verifier succeeded. Offline completion statuses unchanged; runtime acceptance 0/36.

## Update

`py -3 tools/manage-ck-local-art.py update --source "$ck" --pack fidelity`

Ctrl+F12 toggles the experimental visuals. F8 records diagnostic state. Default remains non-experimental.

## Open work

U01/U06/E01/E02 unchanged; U02/U03/U04/U05/E03–E06 advanced but still open. No original playback timing, native damage triggers, exact blend or dense battle acceptance established. Adventure deferred, Remastered HD blocked.
