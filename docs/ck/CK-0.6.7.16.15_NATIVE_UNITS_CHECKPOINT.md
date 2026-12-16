# Age of Conquest 0.6.7.16.15 — Native Units, Projectiles & Combat Continuation

Base: 0.6.7.16.14. Reference: original Celtic Kings: Rage of War only.

## Implementation
U01/U02/U03/U04/E02/E06 advance: 11 authored hero identities (including Keltill and Larax), four native poses and matched shadows; preserve authored aliases and representative fallback. 32 placed heroes on five original scenarios audited. Catapult turn left/right gallery uses 7x8 physical grid, 504 ms, shared source with reversed row order for right; runtime turn scheduling remains open. Unit casualty presentation retention raised to 15 seconds for 14234 ms source death clips, bounded at 4096 with dropped-event diagnostics; old fog-hidden known corpses are retained until expiry without rendering through fog. Ordinary arrow fallback uses available variants without replacing fire arrows. Independent supplemental hero cache caps 240 MiB body and 144 MiB shadow; map audit peak 228 MiB body and 35.5 MiB R8 shadow (142 MiB RGBA fallback), not a whole-match GPU benchmark. 7280 body and 7280 shadow crops and origins matched; 255 previous textures unchanged. Full pack verifier: 124 body atlases/15278 frames, 110 shadow atlases/16380 frames, 111 HUD textures. 285/285 Python tests in 30 suites, 40 new NUnit cases authored, not executed. No Unity/.NET/shader or runtime acceptance result. No admission changes or gameplay projectile trajectory changes; exact hero portraits, source turn scheduling, death/flight timing, blends and dense-battle performance remain open. No acceptance gate closed.

## Source evidence and decisions
- Original named/variant heroes: GHero02, GHero03, GHeroWoman, NHero01, NHero02, RHero08, RHero09, RHero10, RHero11, Keltill, Larax. Source class aliases map to the actual entity rather than a guessed faction. TeutonWolf class points to TeutonMetal; unchanged.
- Catapult turning: ToLeft/ToRight share physical frames with reverse logical order; 7 rows x 8 headings, 72 ms per row. Gallery only; actual RotateTo scheduling has not been established.
- Hero death clips: 14234 ms source duration. Retention 15 seconds and 4096 records are presentation policy, not source rules. Unseen deaths are conservatively omitted; rendering and simulation event eviction remain bounded.
- Hero supplemental cache limits are our own memory policy. Atlas totals represent export allocations; actual peak and frame timing must be measured in Unity. Five source-map audit: peak body 228 MiB, shadow 35.5 MiB R8 / 142 MiB RGBA fallback. Other unit/effect caches are additional. Gallery resets caches when switching variant identity.
- Arrow fallback substitutes only other ordinary arrows when the preferred clip is unavailable. No native launch/flight formula is inferred.
- Local source art only, not bundled. Prior pack compatibility and generic fallback retained; identity-specific HUD portraits still open.

## Verification
- 285/285 Python tests, 30 suites. Mocked Unity outcomes in test fixtures are not real Unity executions.
- Independent source crop/origin comparison: 7280 body + 7280 shadow; 255 old PNGs byte-identical.
- Independent local Fidelity verifier succeeded: 124 body atlases / 15278 frames, 110 shadow atlases / 16380 frames, 111 HUD textures.
- 40 new NUnit cases authored, not executed. Unity, .NET, shader compilation, CK runtime comparison and 20000-unit performance acceptance are not available here.
- Acceptance: 0/36 runtime gates closed; 1 offline complete, 29 partial, 4 verification prepared, A06 deferred, V05 open.

## Update
`py -3 tools/manage-ck-local-art.py update --source "$ck" --pack fidelity`
`py -3 tools/run-classic-acceptance.py --tests-only`

## Remaining gates
- A01–A05: original scenario starts, ownership/team semantics, AI, collision/path parity, interactive objects and logistics. Existing admission unchanged.
- U01–U06: complete visual identity and all actions, exact turn/death timing, original blend and depth, water reflections.
- E01–E06: projectile launch, flight, impacts, environmental triggers, source blends, dense-battle performance.
- H01–H06: exact command/selection/menu semantics, portraits/items, minimap, cursors/fonts and scaling.
- T01–T04: exact terrain transition, shoreline/water, vegetation cadence, light/fog.
- C01–C02: original viewport/projection and runtime capture; C03 remains complete offline.
- V01–V05: real builds/tests, comparisons, performance and final acceptance evidence.
- Adventure remains deferred; Remastered HD blocked.

Prioritize real acceptance evidence and concrete remaining source-backed gaps over expanding experimental modes.
