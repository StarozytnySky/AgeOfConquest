# RTS-02.5 — Classic Map Types (0.2.3)

## Implementation

| Family | Stable ID | Shape |
| --- | ---: | --- |
| Continent | 0 | Existing seeded land with hills and settlement corridors |
| Coastal | 1 | One irregular coast with seeded orientation |
| Island | 2 | One large island surrounded by water |
| Small Islands | 3 | One playable principal island and three smaller islands |
| Large Islands | 4 | Two substantial separated islands |
| Mountainous | 5 | Stronger seeded ridge relief and blocked slopes |
| Mediterranean | 6 | Two mainland shores and a central island |

- Generator version 2. Stable explicit enum IDs. Integer normalized topology, bounded seeded noise perturbation, and mirrored coast orientation. Continents retain the version-1 height algorithm. Mountain relief is bounded by the existing ±6 m lattice.
- Five water families: each water cell has four sea-level vertices and an immutable blocked navigation cell. Land relief is 0–1.2 m, so adjacent land remains traversable. A fourth shared material renders the water cells in the pooled chunk mesh, with no extra per-cell objects or colliders. This is placeholder water, not depth-aware or animated water geometry.
- Four-neighbor labeling keeps separate islands walkable locally. A deterministic greedy placement selects the first home on the western edge of the usable candidate set, then farthest-from-selected sites. It requires a 7×7 land-cell footprint (14×14 m), at least 12 m between centers and a common connected land region. All five prototype settlements stay on the largest component; starting/recruitment positions stay within their home pad. Generation rejects an infeasible layout rather than silently bridging water. The rule is a temporary guarantee of land-based victory, not a fairness metric. There are no naval units, harbors, ferries, or settlements on the other islands yet.
- EN/PL dropdown and Inspector family option; scene restart retains family, seed and size. Flat reference and performance scenarios unchanged. The full-map strategic camera uses the same pooled geometry. No per-tick topology work is added; generation is synchronous and uses temporary linear scratch arrays and bounded scans.

## Verification

19 shared NUnit cases authored (14 reproducibility/playability cases, three disconnected-land route cases, one mountain distinction and one invalid-family case); existing PlayMode restart case extended. Managed/Unity compilation and execution are pending. The independent mathematical cross-check reproduced normalized masks and connected-site selection for seeds -100..100, int.MinValue, int.MaxValue, -792389973 and 1729 (205 seeds per water family at Small), plus scales 2, 4 and 8 for seed -792389973, for 1,040 water configurations. Each admitted five sites with the stated clear pad/separation. Component counts in the sweep were Coastal 1, Island 1, Small Islands 4, Large Islands 2, Mediterranean 3. Mountain relief and connected original settlements independently checked for four seeds × four scales (16 configurations). No runtime results inferred.

## Acceptance still open

- Compile in Unity and .NET, run shared/EditMode/PlayMode tests, verify both renderers and Space switching. Inspect coast edges, picking, recruitment, movement on separated islands and restarts. Profile generation time and memory at Huge; no 20k gameplay result claimed.
- RTS-02.6: richer water surface/depth/shorelines, river/lake generation, explicit water connectivity/traversal foundation. Naval units and transport gameplay follow the appropriate systems. RTS-02.8: natural settlement distribution, including island settlements when reachable. RTS-02.14: fairness, broad seed validation and generation diagnostics. RTS-02.7/02.13: vegetation, art and streaming/LOD.
