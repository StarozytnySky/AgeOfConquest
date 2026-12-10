# CK-13.5 / CK-13.6 — Individual supply and physical cargo

Implemented in 0.3.7 on the 0.3.6.2 hotfix baseline. Engine-independent authoritative state; Unity HUD is a command/inspection layer.

## Reference and decisions

`CK-02_MECHANICS.md` records manual pages 10–11, 14–19, 30 and VXCONST.INI: local gold/food, mule/boat transport, food consumption every 10000 ms, health loss 5 every 5000 ms, health boundary parameter 10%. `UNIT_REFERENCE.csv` provides individual `max_food=20` for the currently enabled land combat/religious units. The base Wagon has 200 HP and speed 50, while the manual's mule has 400 HP (D05). We retain the base class values; the final mule definition is not established.

Provisional gameplay choices, not claimed original formulas:

- Full individual provisions at spawn (20 for current combat/religious classes); no extra recruitment food debit yet. One food per ten-second global meal pulse; +5 HP when eating, capped at maximum. No passive healing without food. At five-second hunger pulses, an empty unit loses 5 HP down to the rounded-up 10% floor, without healing a unit already below it. The original boundary meaning and consumption/healing formula remain open.
- Refill at a meal or when empty, using the closest stocked owned settlement within 4500 mm first, then the closest stocked friendly mule within the same radius. Refills are bounded by personal capacity and debit the source. Radius and auto-refill policy are provisional; no terrain/LOS check yet. A pulse can draw from one site and one mule. Dense traversal is deterministic for the same command stream; no fairness guarantee between competing units.
- Shared cargo capacity 1000 gold+food, mule price 50 gold and one resident from an owned settlement (including villages, if affordable). Cargo mule has no personal food requirement; it cannot attack or capture. The raw reference catalog keeps the Wagon price as unknown (-1). No gold/food materializes on transfer.
- Load/unload is a one-shot order, not a repeating trade route. Mule walks to an owned site, with transfers within 2000 mm, and rechecks ownership, life and walkability. Invalid targets/cancelled orders do not transfer. A blocked site cancels the command; an unreachable but walkable site may leave it pending. Cargo remaining when a mule dies is lost; loot/capture is deferred. No allied/enemy logistics, ship transport or automatic convoy routing yet.
- Existing legacy and isolated classic combat benchmarks do not execute supply, preserving previous comparisons. The full-world stress benchmark is still legacy, so no 20k logistics performance claim.
- The active cargo list uses sorted stable IDs; grid includes separate mule-only cell chains (including empty mules, since loading may occur after rebuild). Pulse complexity is a unit scan plus settlement and local carrier queries. No per-unit GameObjects or new per-tick allocations in the supply path. Large synchronized pulses require measurement and possibly bucketing in CK-14.

## How to play

1. Start a strategic game. Select your fortress, or use the home stock with no selected site.
2. Click Roster twice to reach page 3. Recruit Mule (50 gold); it uses a temporary cavalry sprite, not a new final asset.
3. Select only your mule(s). The first four command slots become Food Load, Food Unload, Gold Load and Gold Unload.
4. Click the desired command; right-click your owned settlement. The mule travels there and transfers up to available stock/cargo capacity.
5. Right-click ground without an armed cargo command to move normally. Clicking an armed command again, changing selection or right-clicking an invalid target cancels the pending UI action.
6. Move stocked mules close to hungry troops. HUD shows individual/aggregate food and cargo. To carry village food home, capture a village with soldiers, then send a mule to load there and unload at the fortress.

## Verification

17 NUnit cases authored (shared EditMode and headless .NET project); exercise reference capacity, timing, healing, hunger floor, resource conservation and overflow, local recruitment, physical arrival, ownership/cancellation, legacy isolation, grid/full-scan supply parity and actual transfer between sites after capture. Tests have not been executed: the current environment has no Unity editor or .NET SDK.

Run from repository root:

```powershell
dotnet test Developer/AgeOfConquest.Dev.sln -c Release --filter FullyQualifiedName~ClassicSupplyTests
```

Then run the full suite and Unity EditMode/PlayMode. Verify HUD labels and orders, food depletion and supply in a longer game, no capture by mule alone, cancellation and ownership change during travel. The earlier Entities Graphics editor exception (RootsHandlerDelegate during NewScene/OpenScene) remains unconfirmed and is not modified in this gameplay release. Next: CK-13.7/13.8 hero squads, experience and specialities. Original formula calibration, complete transport/boat mechanics, AI logistics and profiling remain open.
