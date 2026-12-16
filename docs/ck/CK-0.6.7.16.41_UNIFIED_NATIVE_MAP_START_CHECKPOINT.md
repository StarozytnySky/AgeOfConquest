# Age of Conquest 0.6.7.16.41 — Unified Native Map Start

Base: 0.6.7.16.40.

## Implemented
A02/A05/H01: the authored-map menu exposes a single Start action. It composes the reviewed baseline with locally available, source-validated gate, access and water/port packs in that order. A missing or rejected optional pack leaves the last validated plan intact and is reported alongside the active feature status. No unreviewed scenario is admitted; blocked scenarios retain a disabled Start with an explanation. Explicit experimental scenario policies remain opt-in in a collapsed advanced section; local player selection and fog settings are retained. The load screen no longer labels the combined match a gate-only experiment. The existing frontend PlayMode test now checks a single Start action with or without a catalog, label changes when selecting a different map, and no match on browsing. LocalClassicArt and gameplay rules are unchanged; automatic use of the access pack retains its existing stricter access semantics.

The previous water profile already layered water over access and gate profiles when available; the single action now uses that composition automatically. The source digests and candidate validation are unchanged. Invalid packs are not applied. The remaining admitted baseline can start with visible warnings, not a silently altered source map. The advanced scenario toggles retain their prior defaults; experimental maps still require appropriate explicit opt-ins. There is no generated-map substitute.

## Verification

- Existing PlayMode frontend regression expanded; Unity execution pending.
- No Unity or .NET installed in this environment.
- Python tool regression: 349/349 tests passed in 39 suites. Patch application and archive content are checked during packaging.

## Manual playtest

1. Overlay this update on 0.6.7.16.40 and keep LocalClassicArt.
2. With Unity closed, execute `py -3 tools/run-classic-acceptance.py --tests-only`.
3. Open main menu > Play > Strategic game > Custom Map (original CK). Select Riverside and the local player. Confirm a single Start Riverside button and the status of gate, access and water/port packs.
4. Start; verify gates, garrison entry/exit, recruitment and naval movement if the relevant packs are active. Repeat with fog enabled; return to menu and verify selection is preserved. Restart should use the same composed plan.
5. Check an unsupported scenario: Start remains disabled, with its reason. Check that the random-map mode remains separate.
6. If a pack is absent or invalid, verify the warning and that the corresponding feature is not enabled. Do not remove working local packs from the live project solely for this check; use a separate test copy.
7. For experimental maps, use Advanced scenario policies as required by the existing admission guide. No claim of full CK scenario parity.

The historical playtest sequence in the 0.6.7.16.40 checkpoint referred to multiple start buttons. Steps 2–3 of that guide are superseded by this single-start sequence. The remaining fidelity and performance checks still apply.
