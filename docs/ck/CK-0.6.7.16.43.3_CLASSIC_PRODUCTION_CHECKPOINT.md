# 0.6.7.16.43.3 — Classic production and cancellation

Base: 0.6.7.16.43.2. Scope: H01–H03, A04, 0.6.6. Candidate, not a Unity-verified release.

## Changes

- Generated service recruitment starts from the actual service structure's ground anchor, with the existing local placement search. Village recruitment retains its previous placement. Authored candidate exits retain their requested-position ordering. An authored arena with no usable access candidate searches for a free cell within 8,000 mm of its own anchor; no collision bit is cleared.
- A successfully spawned recruit uses the existing safe garrison-entry order; the actual move is now from the building rather than a settlement-centred spawn. A fully inaccessible authored barracks/temple retains the original direct-holder fallback. If no free arena cell exists, the paid job stays ready and can be cancelled.
- Class-specific counts and active durations are read without allocating a queue snapshot. The HUD shows queue status, countdown, progress and ready state on the exact command; normal click cancels one pending job, Shift-click preserves the existing batch recruitment behavior. A click that changes between the pending and idle state is rejected rather than starting an unintended action.
- Cancellation is applied through ordered simulation commands with ownership, class/index and service validation. Cancelling recruitment removes the last matching job without changing FIFO order of other jobs. Remaining, unproduced resources are refunded proportionally; completed recruits and upgrades are not undone. Unfinished research, timed tavern actions and ship construction refund reserved costs subject to current stock caps. Repair can be stopped, retaining restored health and its consumed fee. Instant transactions are not reversible.

## Original evidence

Read from the local Celtic Kings Rage of War data.pak:
- `SUBAI/ARENA_HIREHERO.VS`: `.Progress()`, then `.GetExitPoint` and spawn + `advanceenter`; the no-exit branch calls `Place(..., Point(0,0), ...)`. The exact engine semantics of that coordinate are not established; the bounded arena free-cell fallback is provisional.
- `SUBAI/BARRACK_TRAIN.VS`: `.GetExitPoint`, then `enter` if safe or `advanceenter` if enemies exist; only no-exit branch uses `.settlement.AddUnit(newunit)`. Current simulation retains its safe-only automatic entry policy, not the complete source `advanceenter` behavior under enemies.
- `SUBAI/RESEARCH.VS` uses `.Progress()` and sets research flags. `SUBAI/ONFINISH_RESEARCH.VS` explicitly clears researching flags when `bCanceled` and applies effects only when not cancelled. Exact refund rules are engine-owned and not determined by these scripts; current refund policy is provisional.

## Regression coverage and limits

New NUnit cases (7): hero and swordsman origin and movement on generated worlds (2); recruitment FIFO cancellation and refunds (1); hero cancellation (1); blacksmith-specific research cancellation (1); authored arena without exit candidate (1); repair cancellation (1). Unity/.NET unavailable here; these tests have not executed. Tooling Python suite: 349 tests passed in 39 modules. The original source scripts were inspected offline. No original art is bundled or changed.

## Manual acceptance

1. Close Unity and run `py -3 tools/run-classic-acceptance.py --tests-only`.
2. Start a generated Gallic game; select arena, start hero, check countdown and cancel. Start again and observe hero emerging from arena, then walking to the hall.
3. Select barracks, recruit several units, observe emergence and walking to hall. Shift-click to add a batch; click its active/pending icon to remove one matching job. Verify costs and remaining queue.
4. Select blacksmith, start an upgrade, observe its progress, cancel and confirm it is available again. Repeat and complete it; verify effects only after completion.
5. Repeat on an authored map and with a port and a damaged building. Confirm source access and collision behavior, including a fully blocked exit. No final Classic acceptance is claimed.
