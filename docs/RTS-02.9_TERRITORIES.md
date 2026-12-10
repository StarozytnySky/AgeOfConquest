# RTS-02.9 — Territory & Ownership (0.2.7)

## Rules

- Territory generator v1 is a separate, derived layer. Terrain v3, settlement v1 and vegetation v1 are unchanged. The simulation owns the region table; presentation reads snapshots.
- Seed every settlement's 2 m cell in stable ascending ID order. A multi-source four-neighbor breadth-first traversal assigns each eligible cell to the nearest reachable settlement. FIFO ordering gives lower-ID ties. Water, rock and isolated dry land with no settlement remain unclaimed. Flat reference worlds treat all cells as dry; terrain topology, not temporary obstacles or trees, defines catchments.
- Region IDs are settlement IDs. Neutral ownership (-1) is distinct from an unclaimed cell (no region). Capture transfers the complete region; simultaneous opposing presence or incomplete hostile capture marks it disputed. When pressure ends or capture succeeds, the dispute clears unless both factions are present. Disputed cells overlap the ownership categories; they are not an additional owner.
- Existing combat, capture radius/timing, income, movement, home-only victory and benchmark scenarios remain unchanged. No per-unit occupation rule or movement blockade. No territorial economic bonuses yet. Current match supports two factions plus neutral.

## Presentation

Space toggles the full-world view. T toggles the overlay in the current camera mode (strategic default on, tactical off). Blue/red/gold fill and borders show owner; orange outlines show disputes. The HUD displays ownership shares, unclaimed eligible land and disputed land as percentages of eligible cells (excluding water/rock). Same-owner adjacent regions retain their administrative outlines, rather than recalculating political borders. Shader is a Resources asset; mesh construction is deferred until first use. A shader/load failure disables the overlay without stopping the game.

The mesh uses the same terrain triangles for fills and clips border strips at the terrain diagonal. One mesh and renderer per region (up to 96), two submeshes, seven shared materials, no cell GameObjects or colliders. Materials change only on region revisions, with no geometry rebuild on capture. Geometry is retained until match exit; Unity frustum culling acts on region bounds. First-use CPU mesh generation and upload are synchronous; costs must be profiled. Borders are provisional 0.35 m strips, not constant-screen-width outlines.

## Complexity and validation

- Generation O(C + S), C = number of cells, S = settlement count. At preset Huge (98,304 cells), the persistent integer region index is 384 KiB plus region snapshots and counters. Temporary queue and land mask are discarded after construction. Region queries O(1); ownership and disputed area transfers O(1). Existing settlement capture loop continues O(S) plus local spatial queries. Benchmarks without settlements do not construct this layer.
- An independent numerical model checked 102 partitions (two flat preset sizes and 100 synthetic obstacle maps) against a separate per-settlement BFS oracle, and checked strip clipping for all 16 boundary masks. This is not execution of C# or verification of actual generated map seeds or shader output.
- Eleven shared NUnit cases authored, plus assertions in the two existing strategic PlayMode cases. Verify all seven families, flat tie-breaks, connected regions, forest independence, capture transitions, movement independence and benchmarks. Test the overlay in both rendering backends, on Windows and at differing resolutions; verify performance on Huge maps and under 20k active-unit load. Compilation and execution are pending: Unity and .NET SDK are unavailable in the authoring environment.
- Roads, transport, dynamic physical occupation, fog visibility, multi-faction diplomacy, save/replay persistence, detailed economics and advanced overlay batching/LOD remain future stages. Next: RTS-02.10 roads and transportation.
