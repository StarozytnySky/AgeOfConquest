# RTS-01 continuation — 0.1.3

Historical release record. For current status see `RTS-01_COMPLETION.md`.

## Scope and ownership

Match continues to own units, commands, combat, capture, recruitment and economy. The three
movement backends implement the same contract; the managed backend is the default.
Burst/Jobs and the optional ECS slice consume the same tick inputs and publish positions in
stable index order. The ECS slice owns a private World, a manually ticked system group,
persistent slot components and reusable native arrays. It is not a second authoritative
simulation and is not yet a full ECS migration. Its copy and synchronization costs must be
measured before selecting the next architecture.

## Navigation

The static 96 x 64 world uses 2-world-unit cells. Reverse breadth-first distance fields are
cached by goal cell in a bounded 32-entry cache. Fixed neighbor order makes tie-breaking
reproducible; direct movement is retained when the map has no obstacles. The match retains
the original destination and supplies each backend with the current waypoint. The prototype
shows two static walls. Blocked movement destinations are rejected and disconnected routes
do not cause movement through obstacles. This is a point-unit static navigation spike:
unit collision, dynamic obstacles, projectile line of sight, clearance, formation avoidance
and larger maps remain open. The simulation benchmark does not include obstacle routing.

## Rendering

Open Prototype and Build Windows Prototype generate the URP baseline using Unity editor APIs.
Alternatively use Age of Conquest > Setup Universal Render Pipeline outside Play Mode.
The renderer, pipeline and retained Lit material are generated locally, not fabricated YAML.
Existing scenes and unrelated render-pipeline assignments are not silently overwritten.
Review all quality levels, shader appearance and player build after import. Commit the actual
generated assets, metadata, project settings and package lock only after successful verification.
Entities Graphics is a dependency candidate, not an implemented rendering path; unit views
remain GameObjects.

## Acceptance

1. Open Developer/AgeOfConquest.Dev.sln in Rider and restore dependencies.
2. Run `dotnet test Developer/AgeOfConquest.Dev.sln` (28 expected managed cases).
3. Open the project in Unity 6000.7.0f1; resolve all package candidates, verify compilation.
4. Open the prototype. Confirm URP is active, materials render, walls appear and units detour.
5. In the PrototypeView Inspector compare default Managed, Use Burst Movement, and Use Ecs
   Movement (ECS wins if both flags are selected). Re-enter Play Mode for each configuration.
   Verify movement, combat, capture, recruitment, reset and scene exit.
6. Run Unity EditMode tests (33 expected cases). Keep XML and editor logs.
7. Run Age of Conquest > Benchmarks > Run Simulation Suite. Collect CSV and environment
   report in Logs. Compare identical workloads with managed, jobs and ecs-slice, with full
   scan as a small-scenario reference. Measure player rendering separately.
8. Build and launch the Windows player; commit verified generated assets and package lock.

## Validation and release boundary

The baseline source was reconstructed from the prior three patches because the original
0.1.2 archive could not be copied. All 58 reconstructed file blob hashes match the final
patch indices. The complete project ZIP contains the source tree, not the original Git
history; use the 0.1.2-to-0.1.3 patch to preserve the existing repository.

The authoring environment has no Unity Editor, Rider, .NET SDK, C# compiler or Windows.
The new C# tests, package compatibility, generated URP assets, actual benchmark timings
and executable are not verified. The independent navigation reference model was checked
against representative and randomized routes; this does not execute the C# implementation.
The stage remains in progress.

## Next implementation gates

- Validate the packages, renderer setup and all three backends in Unity.
- Migrate authoritative unit components and tick phases incrementally while retaining
  deterministic managed regression coverage.
- Implement actual Entities Graphics rendering and measure CPU/GPU frame time.
- Expand navigation to clearance, dynamic obstacles and local avoidance; add load scenarios.
