# Age of Conquest 0.6.7.16.19 — Native Combat, Movement & Visual Completion

Base: 0.6.7.16.18. Reference: original Celtic Kings: Rage of War only.

## Implementation and evidence

Core Classic priority: A04/A05, U02/U04 and E01/E03 advance. Catapults now turn before the first shot of an order/automatic target, play the existing 504 ms body/shadow rotation in either direction, and commit the stone at the 300 ms action marker in the 2234 ms attack clip; shot action processing runs per tick. Explicit commands aim the first turn toward the selected point, while automatic fire uses the scattered point as in the source script. Shortest 45-degree world turn steps, ceil-to-tick timing, a full-clip minimum fire interval, cancellation of unlaunched stones and projected-column fallback are explicit implementation policies. Already launched stones retain their fixed impact. Building assaults now stop at effective range, use each class's attack period/action marker, face the structure, and do not simultaneously attack a unit; authored approach cells must be statically connected, with retry of dynamically blocked approaches. Native catapult crew orders reject disconnected approaches and require arrival in a reachable entry cell. 16/16 aligned rotation endpoints uniquely match the expected idle columns (similarity ranking, not pixel equality); 24 baseline class and 13 hero timing records, 3 catapult scripts and 3 clip timings checked. 304/304 Python tests in 34 suites; 23 additional NUnit cases authored, not executed. No Unity/.NET/shader compilation, live comparison or 20k benchmark. No art regeneration required; map admission unchanged (8 strict, 6 experimental, 8 blocked). Adventure deferred and Remastered HD blocked.

| Item | Original reference | Implementation |
| --- | --- | --- |
| Catapult attack | 2234 ms duration, 300 ms action | 45 ticks, release on tick 6 at 20 Hz |
| Rotation | ToLeft/ToRight: 504 ms, seven 72 ms physical rows, eight directions, reverse remap | 11 ticks per chosen 45-degree world step; same cached body/shadow atlas. Right turn reads the preceding left-turn column in reverse. |
| First target | CATAPULT_ATTACK, CATAPULT_ATTACK_GROUND, CATAPULT_AUTOFIRE | First turn per explicit order or acquired automatic target; scatter before auto turn, after clicked aim for explicit order, fixed at commitment in Aoc. |
| Crew fire rate | VXCONST.INI: 40 + 28 per crew member, shots per 600 s | Ceil rate to 20 Hz ticks; at least one attack clip (45 ticks). Target acquisition remains on half-second poll. |
| Structure assault | UNIT_ATTACK/MELEE_ATTACK; class-specific attack action markers | Hold in effective range, class-specific strike time and recovery, existing building damage values retained. |
| Crew entry | UNIT_BUILD_CATAPULT.VS: GetEnterPoint then GotoEnter | Free static-connected entry cell; native actual cell arrival, retry blocked entry. No static collision removal. |

## Independent source verification

`py -3 tools/verify-ck-native-combat.py --source "$ck" --output .local-native-combat-evidence.json`

The body rotation comparison decodes the original RLE crops, aligns their bounding origins and ranks absolute RGBA differences against all eight first-row attack (idle) images. Every first turn row matches the same idle column most closely; every final row matches the following column uniquely. This establishes the direction relationship for reverse playback, not equality of animated frames or source engine behavior. All 13 native hero models use 892/375 ms attack timing; no individual combat-timing change is required. Existing `verify-ck-combat-timing.py` checks 24 records (including mage heal/teach). No original assets are included in the release.

## Remaining limitations

- Native RotateTo angle/speed scheduling, initial facing, AttackWait blocking, target-point geometry, scatter distribution and projectile trajectory are unknown. Shortest world-octant turn, ceil each step and fixed scatter at commitment are our deterministic policies. The authored autofire scatter order is respected, but explicit scatter is computed earlier than the native script. Attack polling still quantizes readiness by up to nine ticks; exact cadence is not claimed. A new command or stop can cancel a pending shot; already-launched stones are not affected.
- Existing class attack animation timings are reused for structure strikes, not verified building-specific engine behavior. Current damage, target range/footprint approximation and explicit-target policy remain provisional; native melee target switching/taunt behavior is not implemented. Dynamic blockers may still prevent a full route even if static connectivity is satisfied. Native GetEnterPoint geometry and the 80-reference-unit crew approach radius are not proven engine rules.
- Original catapult rotation is used only when the projected heading pair maps to adjacent source columns and the local atlas is valid. Otherwise retain directional idle fallback; no missing-art failure. Camera projection, native corpse/destruction timing, water reflections, terrain and vegetation still require live comparison.
- 304/304 Python tests in 34 suites. Mocked acceptance messages in Python fixtures do not indicate actual Unity tests. 23 additional NUnit cases authored; compilation/execution not available. No shader run, paired CK capture, 20,000-unit benchmark or runtime acceptance.
- 0/36 runtime gates closed; 1 offline complete (C03), 29 partial, 4 verification prepared, A06 deferred, V05 open. Map admission remains 8 strict, 6 experimental, 8 blocked. Scenario compatibility is secondary to core Classic mechanics/graphics. No Adventure/HD work.

## Update

No art regeneration required if local Fidelity is current from 0.6.7.16.18.

`py -3 tools/run-classic-acceptance.py --tests-only`

Manual checks: build and man a catapult; command targets in both turn directions, observe shot at the action marker; stop before release and after release; attack a building with different classes and verify movement, timing, facing and cancellation; test crew movement around native obstacles. Run the existing 20k workload before accepting performance.
