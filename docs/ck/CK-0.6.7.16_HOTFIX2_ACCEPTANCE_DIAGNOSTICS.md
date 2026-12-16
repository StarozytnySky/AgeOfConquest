# 0.6.7.16 Hotfix 2 — acceptance diagnostics

Base: 0.6.7.16 Hotfix 1. No gameplay, renderer, art exporter or schema changes.

## Regressions and evidence
- Owner baseline before Hotfix 1: 530/532 managed cases, 13/13 simulation benchmark jobs passed, Windows build passed, both Unity test modes failed. No updated owner results available.
- Offline verification: 230/230 Python tests in 25 suites, including four new diagnostic/selection cases. Two suites were rerun with the tools directory on the test process import path. Synthetic NUnit reports are test fixtures, not runtime evidence.
- Local `--tests-only` invocation: all three jobs blocked by missing dotnet. No Unity execution or post-fix managed test confirmation.
- V01–V05 and all Classic acceptance gates remain open.

## Targeted local run
Close Unity, apply Hotfix 2 on top of Hotfix 1, then run:

```powershell
py -3 tools/run-classic-acceptance.py --tests-only
```

This runs managed tests, player-launcher tests and both Unity modes. It does not rebuild the player or repeat simulation benchmarks. Send `summary.json`, `unity-test-diagnostics.json` if produced, and any failing log. Missing XML must be investigated in `unity/EditMode.log` or `unity/PlayMode.log`. If managed tests fail, send `managed-tests.log`. After targeted regression succeeds, rerun `--final` to produce a fresh unified evidence set.

The XML reporter preserves failures and stack traces; it does not infer a cause when XML is absent. Existing local art is unchanged. The reported minimum counts follow the existing launcher thresholds (339 EditMode, 26 PlayMode); they are not exact test inventory counts.
