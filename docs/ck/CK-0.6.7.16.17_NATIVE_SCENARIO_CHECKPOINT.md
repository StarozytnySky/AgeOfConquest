# 0.6.7.16.17 — Native Scenario, AI & Navigation Completion candidate

## Implemented
- A01/A02/A05: optional computer-only participants are limited to original player slots 0–7 with exactly one authored town hall, valid metadata and economic anchors. Local selection remains restricted to original human/AI slots. Sparse 16-field relation rows are mapped by original slot, not compressed participant index. Asymmetric, unsupported or out-of-participant links remain rejected. The separate `allied=1` exception requires the computer and team previews; original allied flags are not independently decoded.
- A02/A05: Battle for Stonehenge becomes a metadata candidate with the team, layout and computer preview switches enabled together. The original source description identifies a Roman AI, while player slot 7 declares Gaul and owns a Roman town hall. Under the explicit mixed-home policy, the computer uses the fortress nation for recruitment. Human mixed-home policies and all default previews are unchanged. Source declarations remain available unchanged. Owner code 8 is not neutralized. Preserve the computer participant count when composing optional gate/access/water plans.
- A04/A05: lazily label immutable land regions by four-neighbour flood fill using the existing navigation queue. The index costs 4 bytes per cell (1 MiB small, 4 MiB normal, 16 MiB huge); no per-query global routing or dynamic-component rebuilding. Static disconnection rejects candidate capture approaches and provisional AI sweeps; mixed selections retain individually reachable soldiers. Dynamic gate panels are not assumed passable by this index. Experimental garrison entry selects a statically connected declared point and periodically retries an alternate free point when the current target becomes blocked. No source bits are cleared.
- A03: no topology changes in this package; previously indexed cave links are retained.
- Source audit records named AI script hashes and explicitly distinguishes disabled owners and computer owners without a fortress. No named AI interpreter, new difficulty mapping or automatic conversion of disabled armies was introduced.
- Correct the previously stale Unity bundleVersion to match VERSION.

## Offline evidence
- 22/22 original strategic scenarios audited; previous 13 opt-in metadata candidates, now 14; 8 strict candidates unchanged; 8 remain blocked with all switches.
- Battle for Stonehenge: five selectable slots (source IDs 0–4), one computer (source ID 7, owner code 8), 577 explicitly owned source object records. This is not a count of successfully bound runtime entities. The source relation rows form a provisional group of five against the computer.
- Independent NumPy/SciPy four-neighbour audit: 18,412,146 free cells, 2,479 static regions; 735 economic anchors, 8 with no free approach, 9 with multiple approach regions, 628 with a candidate connected to at least one free declared local start. Of 113 declared local starts, 36 sample blocked cells. No start relocation inferred.
- 295/295 Python tests in 32 suites; five new NUnit cases authored, not executed. Mock acceptance runner output in Python tests is not a real Unity or .NET result.
- No local art pack schema or exporter changes.

## Remaining blockers / decisions
A01–A05 remain partial; no runtime gate closed. Disabled-owner garrisons, computer owners outside the first eight slots or without a unique town hall, human-only multiplayer scenarios, named AI scripts, precise start armies, static footprint ownership, dynamic gate/entry rules and exact victory semantics remain unverified. The new computer and team policy is an opt-in approximation, not an original AI interpreter. Static connectivity is a necessary but insufficient condition for live routes and does not guarantee passage through closed gates; no collision bits removed. The eight no-approach anchors remain unresolved. No Unity, .NET compiler, shader execution or 20k benchmark was available. All 36 runtime acceptance gates remain open. A06 remains deferred, Adventure optional/deferred, Remastered HD blocked.

## Local verification
1. Run `py -3 tools/run-classic-acceptance.py --tests-only`.
2. In Custom Map choose Battle for Stonehenge and enable Experimental team grouping, Experimental mixed homes / owner-independent landmarks and Experimental computer-only fortress owners. Verify five local choices, correct ownership and Roman AI behavior; this is a development preview, not acceptance.
3. Exercise capture with units on different land regions; test experimental access points with dynamic gates, compare against original CK and retain evidence.
4. Reproduce the metadata audit with `py -3 tools/inspect-ck-native-computer-preview.py --source "$ck" --output .local-native-computer-preview.json`. Optional `--connectivity` requires NumPy and SciPy, not required for gameplay or normal tools.
