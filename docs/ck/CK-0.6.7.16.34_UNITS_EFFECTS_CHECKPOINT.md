# Classic Units, Animations & Combat Effects — 0.6.7.16.34

Base: 0.6.7.16.33. Reference: original Celtic Kings: Rage of War only.

## Implementation and decisions

U01/U02/U04/U06/E03/E04: non-legacy unit attack playback now derives phase from the authoritative windup/recovery countdown rather than the first rendered frame; structure attacks retain their explicit start and legacy units their existing observation policy. Runtime and comparison gallery share the repeat policy for active heal/teach, ritual and taunt clips; unsupported transitions and one-shot effects are not looped. When a requested native movement/attack clip is unavailable, the renderer attempts the same identity's idle (and a base-hero idle if necessary) with a stable idle phase before generic fallback. Secondary reflection timelines must also share source pixel scale; matched frames still use the same body/shadow index. Visible mage actions pre-request their effect atlas and built visible catapults pre-request stone, shadow and explosion atlases, within existing budgets; this is best-effort streaming, not a guarantee of first-frame availability. Construction frame selection uses bounded long arithmetic and handles invalid maximum health. No simulation timing, damage, pathfinding, media or map admission changes. 346/346 Python tests across 39 suites passed; 32 new parameterized NUnit cases plus an extended reflection compatibility assertion authored, not executed. Unity/.NET unavailable. V01 was passed on owner-reported 0.6.7.16.32.3; neither 0.6.7.16.33 nor this candidate has a new owner test report. All 36 formal current-candidate gates remain open; C03 complete offline, A06 deferred, 148 partial core command implementations, 0 missing and 2 Adventure deferred. Native flight/launch, missing shadows, bird transitions, reflection occlusion, ambient triggers and exact blend remain unresolved; HD remains blocked.

### Source anchors

- `Assets/Game/Simulation/Match.cs`: direct attacks set `AttackWindup = ClassicCombat.ActionFor` and `Cooldown = ClassicCombat.PeriodFor`; windup decrements until the actual strike. This presentation samples the current countdown; simulation is untouched.
- `Assets/Game/Simulation/Match.Progression.cs`: practice exchange sets the same class-specific cooldown. Legacy/structure presentation retains the old explicit handling.
- `Assets/Game/Simulation/ClassicUnitCatalog.cs`: GSwordsman period 22 and action 13 ticks; the new cases cover delayed observation and bounds. Source timeline discrepancies are not resolved by these changes.
- `docs/ck/CK-0.6.7.12_EFFECT_CHECKPOINT.md`, `CK-0.6.7.16.15_NATIVE_UNITS_CHECKPOINT.md`: current local effect atlas IDs, provisional flight and blends, matched source silhouettes and known native gaps. No art re-export performed.
- Runtime previously looped the three active special ritual/taunt clips while the gallery clamped them. Shared playback policy preserves the active runtime behavior; gallery transition clips remain clamped.

## Verification

- Python: 346/346 in 39 suites. Existing offline tests only; these do not execute the new C# behavior.
- NUnit: 8 attack-phase cases, 17 playback-policy cases, 7 construction-frame cases; existing secondary layer test extended for mismatched scale. Authored, not executed.
- No Unity, .NET or GPU profiling in delivery environment. Streaming changes can reorder atlas requests and need real frame-time/visual testing; no promise of reduced latency before measurements.
- `LocalClassicArt` untouched and not included. No new visual resources required.
- Current formal acceptance remains open; owner-confirmed full automatic test is historical baseline 0.6.7.16.32.3.

## Owner validation

```powershell
py -3 tools/run-classic-acceptance.py --tests-only
py -3 tools/run-classic-acceptance.py --final
```

In a Classic match, compare attacks at normal and accelerated speed, re-enter tactical zoom during a windup, view active druid/priest/taunt clips in the gallery, exercise first heal/teach and catapult shot with cold local atlas caches, and verify F8 pending/failed atlas counts. Re-record schema-2 render reports on the current candidate before formal V03 acceptance.

Next: H01–H06 and T01–T04 source-backed gaps, then paired runtime evidence. No HD or Adventure.
