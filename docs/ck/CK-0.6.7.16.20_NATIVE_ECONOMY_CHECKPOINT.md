# 0.6.7.16.20 — Native Economy, Recruitment, Squads & Inventory

Base: 0.6.7.16.19. Exclusive reference: Celtic Kings: Rage of War.

## Implementation

Core Classic priority: A05, U01/U02, H02/H03/H05 advance. Ordinary eligible units now use the same four visible inventory slots as heroes, with pickup, use, drop and owner-validated transfer; cursed/passive restrictions and connected approaches are enforced. Rye Spikes distributes to its holder, then military, then peaceful recipients in stable ID order. Shift recruitment queues five barracks recruits with per-order resource/population/queue validation and a queue-head progress display. Native village recruitment reuses four civilian art variants with deterministic selection, source group spacing and a village-center service anchor. Population arrivals are not deaths; zero-population holders reject population settlement pending their alternate source behavior. Retired units release live visual aliases while actual casualties retain their source model. Hero training expands to eligible roster members even when the commander is capped, and training sprites face their partner. Source audit: 20 recruitment commands, 18 managed classes, four visible ordinary inventory slots, four peasant variants and source constants verified. 308/308 Python tests in 35 suites; 14 additional NUnit cases authored and two existing cases strengthened, not executed. No Unity/.NET/shader compilation, live comparison or 20k benchmark. No art regeneration required; map admission unchanged (8 strict, 6 experimental, 8 blocked). Adventure deferred and Remastered HD blocked.

## Source evidence

- `COMMANDS.XML`: 20 recruitment command declarations mapped to 18 managed classes; costs, population, timing, group counts, limits and service types checked by the audit.
- `VXCONST` and recruitment scripts: multiple recruitment count 5; peasant group size 5; supplied/ordinary spacing 250/150 ms.
- Unit inventory template and infobar: four visible slots and ordinary-unit inventory commands. The full scrollable capacity is not established.
- Peasant recruitment script: Gallic and Roman male/female variants; existing art reused.
- Rye Spikes script: military recipients before peaceful recipients.
- Evidence: `CK-0.6.7.16.20_NATIVE_ECONOMY_EVIDENCE.json`; reproducible with `tools/inspect-ck-native-economy.py`.

## Implementation policies and outstanding fidelity

Stable-ID ordering and variant selection are deterministic substitutes, not recovered native random ordering. Four visible slots are supported, not a claim about native maximum capacity or scrolling. Transfers are between owned eligible units; allied transfers and exact return-to-formation behavior remain open. Village-center approach geometry, native advanceenter in combat, alternative zero-population holder behavior, and exact training partner selection and cadence remain open. Existing economic balance, map admission and art packs are preserved. No new proprietary artwork is distributed.

## Verification

Python suite: 308 passed, 35 test files. 14 new NUnit cases and two strengthened cases are authored only. Unity, .NET and shaders were not compiled or executed here. Live visual acceptance, 20,000-unit benchmark and all 36 runtime acceptance gates remain open. C03 remains offline-verified; 29 tasks partially implemented, V01–V04 verification prepared, A06 deferred, V05 open.

## Update

No art regeneration required if the current Fidelity pack is installed.

`py -3 tools/run-classic-acceptance.py --tests-only`
