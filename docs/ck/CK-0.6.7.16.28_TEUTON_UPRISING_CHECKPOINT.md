# Classic Teuton Uprising — 0.6.7.16.28

Base: 0.6.7.16.27.1 from AgeOfConquest_NEW.7z. Reference: original Celtic Kings: Rage of War.

Teuton Uprising is an executable, explicitly provisional Stonehenge ritual. Original source confirms ten mages, 300 seconds, a no-tents prerequisite, cancellation when all contributors are gone, and a single native TeutonDisaster call at the deadline before the surviving mages are sacrificed. The manual describes a horde from every tent; the source constant TeutonDisasterCount=20 does not reveal its scope. This candidate creates up to 20 living independent neutral raiders per tent (including captured tents), tops up rather than stacks repeated waves, and preserves normal patrol capacity and player population. Raids choose the nearest statically reachable player-owned settlement, use bounded navigation and free camp exits without changing collision bits, fight nearby defenders, weaken outposts and reduce uncontested settlement loyalty to neutral ownership. Sites with a simultaneous player capture or player field presence cannot be seized by raiders. Exact ownership, count distribution, combat, dynamic routing, targeting and native takeover semantics remain unverified. HUD and existing Teuton sprites use shared admission and neutral tint; no art regeneration required. The pinned 150-command ledger now records 148 partial core commands, zero missing and two deferred Adventure commands. 336/336 Python tests across 39 suites passed; six NUnit cases authored (one old missing-ritual case removed), not executed. Unity/.NET, paired runtime acceptance, audio playback and 20k benchmark remain unavailable; Starvation remains provisional, map admission unchanged, Adventure deferred and HD blocked. No acceptance gate closed.

## Source evidence and implementation decisions

| Evidence | Implemented candidate | Open |
| --- | --- | --- |
| `STONEHENGE_TEUTON_DISASTER_VERIFY.VS` | Rejects no tents; shared HUD/order check. | Native NoTents definition for captured camps. |
| `STONEHENGE_TEUTON_DISASTER.VS` | Ten controllable mages, no concurrent ritual. | Exact native contributor ordering. |
| `STONEHENGE_WAIT_FOR_FINISH_SACRIFICE.VS` | Deadline-only launch; no launch when all casters lost; sacrifice survivors. | Native command-cancellation behavior. |
| `VXCONST.INI` and original manual | 300 s, 20 count constant, wave from each tent. | Count scope; chosen per-tent living cap/top-up rather than cumulative spawn. |
| `TTENT_BEHAVIOR.VS` | Regular roster and active patrol unchanged; independent neutral raiders use stable IDs and original class choices. | Native ownership, mix, departure positions and interaction with captured tents. |
| Manual describes settlement takeover | Closest statically connected player-owned site, neutralization via shared loyalty and ownership transition. | Native targeting, garrison combat, dynamic gate routes, explicit attack orders against independent troops, exact damage and owner. |

## Local acceptance
- Restore/preserve the existing LocalClassicArt directory. No pack changes.
- Run `py -3 tools/run-classic-acceptance.py --tests-only`.
- Compare original and candidate with no tents, fewer than ten mages, all contributors cancelled, one survivor, deadline completion, multiple tents, captured tents, blocked tent center, outposts and defended settlements; verify no hidden sprite leaks, repeat wave and capture/retarget behavior.
- Run paired game/audio captures, V01–V05 and 20k stress on actual Windows/Unity hardware.

## Known limitations
- Source-only candidate; Unity, C# compilation, authored-map pathfinding behavior, playback and benchmark not executed here. The original implementation of TeutonDisaster is native and unavailable from the scripts.
- Static connectivity is not a guarantee of a dynamically traversable route. Existing neutral retaliation and instant damage are provisional and explicit direct-target controls and tower interactions remain open. No new audio routing or art is claimed.
- The package is based on the actual uploaded 0.6.7.16.27.1 hotfix, not the older Git HEAD. It does not contain or delete LocalClassicArt, Git history, builds or caches.
