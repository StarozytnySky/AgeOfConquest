# 0.6.7.10.10 — Native Scenario Rules, Object Integration & Map Expansion (candidate)

## Baseline and scope

Built on 0.6.7.10.9. Hotfix 1 from 0.6.7.10.8 remains included; the owner previously confirmed compilation after that hotfix only. No Unity or .NET compiler available here. Do not equate metadata compatibility with native gameplay parity.

## Recruitment and garrison lifecycle

The original BARRACK_TRAIN.VS calls GetExitPoint toward the central building; when no exit is returned, it creates the recruit and adds it to the settlement. The arena and village scripts also call GetExitPoint, but do not use that same AddUnit(newunit) fallback. Their hashes and observed calls are recorded in the accompanying JSON.

The opt-in native access experiment now creates an already-held barracks recruit atomically (positive HolderSite, stable ID, normal health/XP/items and population accounting). It bypasses field placement only for the validated authored holder. Ownership, supported class and holder capacity are checked; a full holder defers the already-paid job. The normal field recruit path and generated maps retain their behavior. Other services still defer when access is missing. Exit uses the existing safe candidate release; no static pass bit is cleared. Source candidate type-2 semantics, holder fallback for other classes, exact selection, movement and native animations remain open.

## Scenario review and preview admission

The local metadata policy requires a strategic spring, single-map elimination declaration, standard threshold, no special interface, contiguous human/AI slots, supported nations, default observed difficulty/bonus/alliance/AI attributes and the exact observed self-only relation string. No flags are decoded or interpreted from other relation strings. The source owner candidate is slot+1; each selected owner requires exactly one correctly typed town hall with a unique source anchor. All economic anchors, nonnegative source inventory and every declared source owner are preflighted. Only neutral codes 15 and 16 and absent owners retain the existing preview policy.

The source audit covers 22 maps; 8 satisfy the metadata subset. The rest contain one or more explicit blockers. The browser now shows a first blocking reason or a candidate metadata result. The offline audit reports all independent blockers. Neither result proves the original scripts, native AI, object initialization, diplomacy or naval gameplay.

Mountain Battlegrounds (16384 x 16384, four Both slots, Gaul/Roman/Gaul/Roman) joins Riverside as the only additional explicitly allowlisted development preview. It uses exact authored terrain, home identity and camera starts, local slot zero, existing provisional AI and full visibility. Existing local gate/access packs are map-identity/digest checked before the separate experiments are enabled. All other maps retain disabled normal Start. Volcano is deliberately blocked by non-default relation declarations; no alliances are guessed. Existing Riverside preview remains available even if the new stricter diagnostic has a blocker. No generated substitute or fabricated starter armies are introduced.

## Object integration

World initialization logs a deterministic role/class summary of unbound source IDs, explicitly including renderer-only static art. This is diagnostic accounting, not an implementation of missing item holders, Fish, naval units, special AI, or scenario triggers. No unsupported object is silently reported as a simulated one. Static fortress collision ownership and the exact destruction/repair semantics are still unresolved.

## Local verification

From project root (PowerShell):

```powershell
$ck = "D:\\Steam\\steamapps\\common\\CK_RageOfWar"
py -3 tools/inspect-ck-native-admission.py --source "$ck" --output "native-admission-review.json"
```

Existing local map/terrain/architecture/decor packs remain compatible; existing gate and access packs are optional. No need to regenerate them unless the local pack is missing. Select Mountain Battlegrounds > development preview (or a validated optional experiment), then inspect the Unity Console for the binding summary. Test four source starts, recruitment with empty exits, held identity/XP and safe release. Compare Riverside and Random Map regressions. Normal Custom Map launch remains disabled.

## Verification and roadmap

179 Python cases passed across 20 suites (five new admission tests); the projectile suite was rerun with the missing-Pillow child isolated after an environment-related false failure. Nine new NUnit cases authored but not executed. Neither Unity nor original game was run. No claim of full compilation or runtime acceptance. A01–A05 and six other tasks remain partial; A06 deferred. 0 accepted / 11 partial / 25 other open. Remastered HD blocked; Adventure deferred.

Next: validate both development previews in Unity, resolve original initial armies and relationships, source AI and missing object subsystems, exact access/fortification ownership and actual routes before further map admission. Track gameplay changes against 0.6.6.
