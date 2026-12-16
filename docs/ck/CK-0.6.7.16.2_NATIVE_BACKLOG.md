# 0.6.7.16.2 — Native Teams, Logistics & Item Holders

Base: 0.6.7.16.1 Hotfix 2. Owner confirmed Open Main Menu works on the previous checkout; no new Unity test report. Original Celtic Kings: Rage of War only. No Classic acceptance gate closed.

## Implementation

- A01/A02/A05: default strict preview admission remains eight maps. Optional experimental grouping admits Island war (two groups of three), Shattered lands (two groups of four) and Volcano (two groups of two). Accept only symmetric, complete and disjoint groups of the observed 0x15 relation pattern, self 0x35 and zero outside groups; require at least two groups. Remap local slot without losing group identity. No shared control, support or vision grants inferred from flags. This is not a native diplomacy decoder or allied-victory verification. Existing Normal AI is retained; source-specific AI and unsupported metadata remain blocked. Eleven maps remain blocked even with the experimental policy.
- Authored units preserve explicit ownership instead of inheriting the settlement owner. Read raw `Level` with a provisional zero-to-base and positive-level-to-current-minimum-XP mapping; apply source health percentage after level. Reject unsupported level values. Source audit: 220 explicitly owned level records across 22 maps, none in the eleven preview candidates. No engine-generated starter armies invented.
- A04/A05 / gameplay: resolve cargo land access from admitted source access points or validated dock land points; preserve center fallback without an experimental access pack. Boats use a living registered port's water endpoint, matching navigable water region and valid ownership or nonhostile delivery. Native cargo creation and tribute use existing stock accounting and route logic, not the previously blocked authored path. Original fees, ship creation/exit behavior and full naval semantics remain unverified. Destroyed gates cannot re-close their dynamic panels. Original static collision attribution and destruction remain open.
- Item holders: source Witch hut declares respawn_time 300000 ms and respawn_item Rye spikes. Register empty neutral huts with a free nearby approach; create one ground item after 6000 ticks, restart delay on pickup, retry if blocked. Initial delay, placement and reset are provisional; native container UI and original timing behavior are open. Import complete neutral chests/bags up to 16 known source items, not 16 hero slots. Chest pickup is flattened to existing ground item interactions. Preserve the chest/hut artwork after item collection. Original source counts: 54 huts, 24 neutral empty hut records in the eleven candidates, one chest on a blocked map. Counts are not runtime binding totals.
- Art: new native-decor entries for Witch hut and Chest. Actual exports from original data in all three seasons: 195 static body variants, 125 shadow variants, 80 fish frames, zero unsupported entries per season. Local atlas coordinates may change; do not mix old and new atlas/manifest files.

## Verification

- 236/236 Python tests in 26 suites, six new backlog audit tests.
- Source audit of 22 maps, original item-holder class declarations and seven naval scripts. See companion evidence JSON.
- Ten changed C# files passed lexical/bracket checks only; 13 new NUnit cases authored, not run. No .NET/Unity compiler or runtime available. No new visual comparisons, benchmarks or runtime acceptance.

## Install and test

Close Unity. Apply the patch from Hotfix 2. Set `$ck` to your actual original game directory in this PowerShell session, then:

```powershell
py -3 tools/manage-ck-local-art.py update --source "$ck" --pack native-decor-spring --pack native-decor-autumn --pack native-decor-winter
py -3 tools/manage-ck-local-art.py verify --source "$ck" --include-experimental
py -3 tools/run-classic-acceptance.py --tests-only
```

In Custom Map enable Experimental team grouping only for the three new previews; for native cargo also enable the existing water/access candidates as needed. Check both teams, local slot remapping, loading/unloading without stock duplication, and hut item respawn. Full original initial-army generation, AI profile/script interpretation, relations and grants, remaining classes, static collision destruction, naval semantics and eleven still-blocked maps are the next backlog. A06 Random Map and Adventure remain deferred; Remastered HD blocked.
