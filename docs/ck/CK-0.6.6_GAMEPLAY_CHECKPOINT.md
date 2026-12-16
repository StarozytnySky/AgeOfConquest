# 0.6.6 — Complete Classic Gameplay checkpoint

## Evidence and scope

Reference: uploaded Celtic Kings: Rage of War (not Imperivm). `data.pak` SHA-256 `763580361887d7a330cf3f332e406303734412d85e23fca22365452246f3a7d4`. Original manual SHA-256 `32e79b76e0797f30ffef907ca1535426a8e74b0fca395445b649de4c3abf8576`. `COMMANDS.XML` pinned hash remains unchanged. This ledger reports code counterparts, never final parity.

| Original command | Source-supported behavior | Candidate scope |
| --- | --- | --- |
| `attack_unit_type` (11) | Attack a selected type of unit | Select visible hostile example; continue on another visible matching class when original target is lost. Pick nearest to current group centroid, tie by stable ID; terminate if none. No whole-map hidden-target search. Land tactical units only; native BestTargetInSquadSight priority and engage behavior remain unverified. Original XML specifies the Ctrl modifier. |
| `approach` (12) | Approach an object | API accepts visible units, uses their observed position as a finite move; no live tracking, structure targets or native stopping radius. Existing tactical queue and formation rules. |
| `transport` (9), `teleport` (16) | Inn transport and cave entrance | Require scenario transition/object system. Not implemented. |
| `moveinfight` (29) | Move the hero to a position | Original verification script checks enemies in sight, distance below half sight and not stand-position; execution script calls Goto then Sleep(7000). Candidate uses a hero-only finite move and seven-second hold, preserving army orders; native Goto/engage semantics remain unverified. |
| `help-sacrifice` (30) | Join a mage ritual, research-gated; removal script reveals caster | Need native prerequisite and contribution semantics. Existing group ritual creation is not late joining. |
| `starvation` (1) | Three mages, settlement and mule food reduction | Manual p. 20 says five-second pulses for two minutes; wait script uses two-second pulses and existing source metadata specifies 300 seconds. Native food decrement not disclosed. No guessed amount added. |
| `teuton_disaster` (5) | Ten mages, requires Teuton tents; native disaster call after spell | Manual describes hordes emerging from tents and seeking settlements. Need neutral tent entities and verified spawn count/capture behavior; no guessed horde. |

Tactical UI: Ctrl+right-click hostile unit = typed attack, Ctrl+right-click friendly unit = approach, Ctrl+right-click ground retains Attack Move. Explicit pending orders and structure/settlement interactions retain their existing priority. API supports visible enemy approach but UI shortcut selects friendly units. No strategic marker class guesses. Shift continues to use existing append semantics. A lone selected hero can use ordinary tactical ground right-click for combat reposition when the source conditions hold; explicit orders retain priority. Existing unit-type commands have ordinary AttackTarget tactical status, not a new HUD icon. Controller and owner visibility/hostility are checked when selecting a class target; ongoing pursuit uses existing owner visibility logic. All behaviors require paired original testing.

## Multi-faction stress

All faction counts now request full infrastructure, including 4/8-player fixtures and corresponding warmup. Warmup size is rounded down to a valid even multiple of player count. Review and runner reject reports that omit infrastructure. This is a more demanding workload; earlier simplified 4/8-faction results do not qualify. Map placement, AI/economy intensity, 20k tick budget and stability remain runtime gates. The fixture still starts with distributed stress units and is not a complete player-build or multiplayer simulation.

## Verification

- Previous 0.6.5.1 tests passed per user report; no full report was supplied in that message.
- New tests: typed target retarget on visibility loss, positional approach without target, hero-only combat reposition and its source conditions, infrastructure and 120-tick small fixture for 4/8 players (six NUnit cases). C# and Unity execution unavailable in authoring environment.
- All 108 offline Python tests passed (12 suites); review regression explicitly rejects infrastructure-disabled 4/8-player results.
- No local original assets, Library, build cache or executables included in release source ZIP. Preserve local files by applying patch.

Run from the root:

```powershell
dotnet test Developer/AgeOfConquest.Dev.sln -c Release
python tools/run-classic-acceptance.py --quick --profile --stress --repeat
```

Full `--final` and paired original tests are final gates, not required after every incremental batch. No Remastered HD work until all original gameplay, visuals, modes and stability are verified. Next stage remains 0.6.6 (open).
