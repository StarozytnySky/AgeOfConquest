# CK-13 — Classic Logistics & Fidelity Preparation (0.5.10)

Reference: original Celtic Kings: Rage of War only. No Imperivm material and no redistributed native assets.

## Independent coastal ports

`BASESHIPYARD.SC.XML` defines a capturable settlement with 5,000 HP, 900 sight, initial 150 food and zero gold/population, a 10,000 stock limit per resource, and no production or unit garrison. The match now creates separate coastal site identities before allocating fog, territory, research, loyalty and economy arrays. A potential dock is chosen near each generated town hall, with clear land and a reachable land endpoint; the initial owner follows the nearby town. This is a provisional procedural placement rule, not a reconstruction of native templates. Some towns will have no port. Roads and the original terrain fingerprint are not rebuilt for these match-owned sites. Port capture uses existing loyalty rules; port loss does not count as losing a town hall for Elimination. Native auto-repair remains open. Shipyard stock is distinct from nearby town inventory; warships and loaded cargo boats draw directly from port stock. Supplemental building graphics from 0.5.9 are reused.

## Persistent supply

Select an owned settlement, then right-click another visible owned settlement to set its supply destination. Right-click the source itself to stop new dispatches. Existing carriers are not recalled. The original `SHIPYARD_IDLE.VS`/`VILLAGE_IDLE.VS` check every 3 seconds, prefer gold over food and require stock above 100. The implementation uses one outstanding physical transport per source, chooses a loaded boat between live ports on the same water region or a land mule with a reachable route, and checks current owners at every dispatch and unloading. The source pays only on successful spawn. It does not teleport resources. A full automatic unload consumes the carrier, following `WAGON_UNLOAD.VS`; partial cargo is preserved and blocks additional dispatch until cleared. Manual transports retain prior reusable semantics. Town hall dispatch is a deliberate extension for AI port funding. Native concurrency, exact loaded quantity/fees, unloading semantics when stock is full and departure behavior still need runtime comparison. Existing routes are cancelled if ownership changes; a carrier unable to deliver can retain its cargo.

## Stocks and AI

Native class definitions specify capacity per resource: town hall 100,000; village 5,000; port 10,000. The cap applies to production and unloading, without destroying overflow cargo. Loan debt is still bounded separately using the previous provisional ceiling. AI chooses the nearest owned port, requests a physical land funding route when the port lacks gold, and uses port stocks for existing cargo routing. This is a bounded heuristic, not native AI parity.

## Directional diplomacy

`INTERFACE/MENU/DIPLOMACY.INI` separates Your policy and Their policy. The match now stores directional grants of vision, support and tactical control per player pair. Existing scenario settings seed initial grants; any active direct ally may receive explicit grants. Shared sight is not transitive, revoked sight retains exploration, food support is directional, and delegated tactical orders are revoked when permission or alliance ends. F5 displays both directions and allows editing outgoing grants. Existing symmetric relation changes remain immediate; treaty negotiations, ceasefire consent, shared victory rules, shared economy, structures, ships and item management are not implemented. No claim of full native diplomacy.

## Deferred work and verification

No new native art is distributed or exported in this release. Native city templates, supplemental shadows, reflections and ritual effect decoding remain open. The observed ritual textures include layouts not supported by the current decoder; do not silently substitute guessed original graphics. Remaining quest items, services, wolf hunting, full naval/siege AI, formation bonus arithmetic and native score functions are also open. Six NUnit cases are authored for stock caps, port production and recruitment, directional policy and invalid tribute targets; PlayMode restart expectation now permits match-owned ports. Unity and .NET compilation/runtime, native comparison, and 20,000 active-unit benchmark are unverified. All 90 offline Python tests passed (asset, reference and tooling suites, not gameplay). See the separate validation report for checks actually executed.
