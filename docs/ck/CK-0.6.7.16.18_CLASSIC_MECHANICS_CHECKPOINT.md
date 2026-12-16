# 0.6.7.16.18 — Classic Mechanics & Native Hero Interface

Base: `0.6.7.16.17`. Scope: original CK Rage of War, core mechanics and visuals first. No campaign or HD work.

## Implemented
- 23 source hero classes have distinct declared display names; 13 distinct portrait BMPs from their explicit class `icon` attributes. Original model/alias mapping drives portrait selection; the named commander is shown for an exclusive army selection. Generated heroes remain generic by name. If the optional new textures are missing, the old national portrait is used. The existing base Rome portrait was RHERO8 while the representative body is RHero6; the new selection uses RHERO7.
- Original hero classes Keltill and Larax explicitly set sight=500 versus Hero.SC.XML 600. Authored fog uses the preserved stable ID class map only for heroes; tactical sight and combat reposition use the same reference radius. Generated heroes retain default sight.
- Catapult range already used the authored conversion; scatter and splash did not. Correct both to the same `ReferenceDistance` conversion. Scatter radius: 5000 mm generated / 3125 mm authored. Splash: 2500 mm generated / 1563 mm authored. Keep scatter distribution, launch timing, damage and friendly-fire policy unchanged.
- Apply the same world-scale conversion to UNIT_APPROACH (20), UNIT_STAND_POSITION (120), hero sight and ritual distances. Some ritual radii are provisional and this is not a claim of native area geometry.
- MIST_IDLE.VS invokes Consume(price, GetAnimTime(2), false). The source fog2 timeline is 1500 ms. Use 30 ticks at 20 Hz. First pulse at 60 ticks assumes the one-shot introduction completes before the first loop consumption; engine PlayAnim semantics remain unverified. Shared health budget, damage selection and toll values unchanged.
- HIDE_IDLE.VS keeps distant squad members hidden while their commander remains in the same concealed set. Retain them only while the living allied commander remains hidden in this ritual and within the release radius. Release in an order-independent way when the commander leaves, without changing ordinary visibility rules.

## Verification
- Exported only the changed Fidelity HUD subset from original assets and data packs. 111 prior textures identical byte-for-byte; 13 added textures independently decoded and compared to their source pixels and dimensions (65 x 76). All 23 class mappings matched, including ten aliases. Full unchanged body/shadow export not rerun in this package.
- 300/300 Python tests passed, 33 suites. Mocked acceptance messages in these tests are fixtures, not a Unity run.
- 36 new NUnit cases authored: 24 hero portrait/name/fallback cases, 10 scale/sight/timing cases, and 2 resolver integration cases. Unity, C# compilation, managed tests and runtime visual comparison not available here. 20k benchmark not run.
- Source hashes and decisions in `CK-0.6.7.16.18_CLASSIC_MECHANICS_EVIDENCE.json`.

## Remaining blockers
- Original catapult RotateTo/Attack timing, native projectile trajectory, spell damage target filtering, exact PlayAnim initial blocking behavior, terrain blending, water, vegetation and fog-of-war appearance, remaining holder HUD and actual paired comparisons remain open.
- No additional map admitted. 8 strict, 6 opt-in, 8 blocked; scenario completeness is secondary to agreed core fidelity, not removed.
- Roadmap remains 0/36 runtime accepted; C03 offline complete; 29 partial; V01–V04 verification prepared; A06 deferred; V05 open. No HD or Adventure.
