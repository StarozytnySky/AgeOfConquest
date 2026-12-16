# 0.6.6.1 — Classic commands and scenario caves

## Source evidence and scope

Reference: uploaded Celtic Kings: Rage of War, `data.pak` SHA-256 `763580361887d7a330cf3f332e406303734412d85e23fca22365452246f3a7d4`. The command ledger retains the pinned `COMMANDS.XML` hash. Re-read `UNIT_APPROACH.VS`, `HERO_APPROACH.VS`, `DRUID_HELP_SACRIFICE.VS`, `DRUID_HELP_VERIFY.VS`, `HELPSACRIFICE_ONADDREMOVE.VS`, `VERIFY_ISRESEARCHED.VS`, `UNIT_TELEPORT.VS`, `HERO_TELEPORT.VS`, `TELEPORT*.SC.XML` and `VXCONST.INI`. All implementation classifications remain partial.

| Original command | Implemented candidate | Remaining native behavior |
| --- | --- | --- |
| `approach` (12) | Follow latest visible unit position; refresh at most every five ticks for substantial changes, or on arrival at stale destination. Native script uses Goto with distance 20; candidate uses 500 mm center distance. A hidden/dead target cancels pursuit and resumes a queued waypoint if present. | Native object/structure targets, live path-to semantics, hero formation approach distance and exact arrival geometry. No hidden target tracking. |
| `help-sacrifice` (30) | Join an existing active same-owner mage ritual. Queue validates the original `Help Sacrifice` player research flag and visible mage; join adds one contributor to existing health budget; invisibility starts on arrival and ends when cancelled. | Native animation-time contribution, ally participation, all other ritual variants and default unlock. No matching research grant was located in the original inspected scripts/XML; the candidate only grants it via explicit authored `helpSacrificePlayers` options. |
| `teleport` (16) | Authored linked cave endpoints, original SW/SE direction variants; validated walkable entrance, grouped travel, stable identity, chunk accounting, cancellation, integer deterministic exit selection and visible UI markers. | Native holder transition, exit geometry and exact RNG/FOV, emergence movement, capacity under very large groups, cave art, procedural map placement and full scenario editor integration. |
| `transport` (9) | Unresolved; native inn transport requests a scenario transition. | Adventure cross-map transition and party transfer. |

The original cave class uses radius 200 reference units and maximum holder capacity 10000; two variants use exit vector (-250,250) or (250,250). `VXCONST.INI` gives TelMinDist 20, TelFOV 120 and random-map minimum placement distance 33 percent. Candidate uses the existing 25 mm scale, an integer diagonal approximation and deterministic sampled 10-degree bins for single-unit exit direction; groups use the centerline and formation slots. The authored coordinate represents a walkable entry point. The group waits for every remaining participant to reach it, relocates together before spatial-grid rebuild, refuses invalid or distant exit slots and resumes an intact hero roster. Cancelled or lost members are omitted; this is not the native holder state machine. Capacity under congestion has not been measured. No caves are inserted automatically in ordinary skirmishes; map authoring and random generation remain open. A scenario may specify `caves` and `helpSacrificePlayers` in `ClassicMatchOptions`; both are copied and validated. No production scenario importer or menu has been added in this release.

The contextual cave marker is shown only when visible in tactical view. A valid right-click requests travel; a granted ritual join is considered before contextual healing. UI presentation is a prototype label, not a native cave graphic.

## Verification

- Source ledger: 146 partial, 2 missing (Starvation and Teuton Uprising), 1 unresolved (inn transport), 1 scenario (Adventure). All 150 manual comparison cases stay open.
- Shared NUnit cases: moving-target refresh, hidden-target execution rejection, queued continuation and stopping distance; scenario-granted/denied late ritual joining; invalid cave configuration, deterministic travel/chunk accounting, cancellation and hero roster travel. The previous positional approach test was replaced. C# and Unity were not executed here.
- Offline Python regression suite: 109/109 passed across 12 suites. Patch/ZIP validation is independent of runtime acceptance.

Run when convenient after a larger batch:

```powershell
dotnet test Developer/AgeOfConquest.Dev.sln -c Release
python tools/run-classic-acceptance.py --quick --profile --stress --repeat
```

Full paired gameplay, Unity rendering, all original modes, stability and release audit are still required. No Remastered HD development until full Classic acceptance. Preserve local `Library` and original art by applying the version-to-version patch.
