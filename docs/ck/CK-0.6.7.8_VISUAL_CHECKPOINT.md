# 0.6.7.8 — Classic Layered Fortifications & Timed Gate Commands

Candidate source checkpoint. Reference: original Celtic Kings: Rage of War only. Adventure remains deferred; Remastered HD remains blocked. No original proprietary assets are distributed.

## Implemented

- The fortification exporter keeps its schema-3 composite and shadow files byte-identical to the previous real exports. It additionally writes `body-layers.json` and `body-layers.png`, schema 4, with all 72 separate body layers per season, cropped exactly as in the source, preserving the original index, wall slot, z, and sort offsets. Both seasons use 2048 × 2048 textures. Original shadows remain unioned per structure.
- The match renderer prefers the optional validated layer atlas rather than loading it in addition to the composite atlas; old packs work unchanged. It submits separate layers for the existing short-wall sample and the existing closed-gate long-wall placeholder. A projected ground-sort depth offset from source sort Y preserves screen-plane placement. This is a provisional interpretation of native sort points, not proof of native occlusion. Sort X and source z are retained; all exported body layers have z=1000. The previously used gate placeholder is not an animated gate. No additional wall geometry or obstacles were introduced. The original long-wall connection-point coordinate mapping remains unresolved.
- Source scripts `gate_open.vs` and `gate_close.vs` call OpenNow/CloseNow and sleep for 10000ms. The default idle script checks friends/enemies every 500ms. Added temporary open/close gate policies with a 10-second deadline, immediate obstacle update when accepted, and automatic policy resumed at the next existing half-second structure poll. Closing on occupied cells still waits safely. Permanent policies cancel the override; capture/death clear it. Existing permanent/automatic modes remain available.
- Gate HUD presents temporary and permanent modes separately, remaining seconds, and a distinct repair action. Source O/C/R hotkeys act on selected owned gates; recruitment shortcuts and bottom-bar recruitment slots no longer leak into a gate selection. Original icon art is reused. Side panel and remaining layout are still provisional.
- No changes to arrow damage, launch/impact timing, terrain generation, unit combat or connected fortress geometry. The new gate behavior is an intentional simulation change; prior repair duration and original temporary gate interruption/capture semantics beyond the implemented scope remain unverified.

## Evidence

Original data.pak entry SHA-256:

- `COMMANDS.XML`: `ed62dd6faea1d3d3a45297122a6d6992f936caf3828193f57d043412cc1eebbd`
- `CLASSES\GATE.SC.XML`: `2708f1a4a8025c03f1580a4c975e5eb1536173c101e2fa776bf7e2dd5e433640`
- `SUBAI\GATE_OPEN.VS`: `48c7dfa50fa84b3966e42f217a448beebb3eab109a5f176a73dec84825f5143f`
- `SUBAI\GATE_CLOSE.VS`: `d58da0c307a6fadb83b817a51dfa24d7ae6d37d5e5e051021b2932a8dfd4caca`
- `SUBAI\GATE_IDLE.VS`: `362ed5531a2615885f0ccc3eaf7b20a665fe7de500a34d43091d0e5e34aee2f8`
- `SUBAI\GATE_OPEN_PERMANENT.VS`: `ec77a3a687bdae947a5ba9d57b6fe5257dcff85729a4a7ab7c036001397ad24b`
- `SUBAI\GATE_CLOSE_PERMANENT.VS`: `5290f12328de2d6b48938b97d5de51240ad5c78ece15fb8eb82285456822710e`

Real seasonal exports and independent PNG crop comparisons against decoded RLE source:

| Season | Layers | Dimensions | SHA-256 |
| --- | ---: | --- | --- |
| AS | 72 | 2048×2048 | `416b99811799242735308101d8bf5c207f647fbf2d6efee3c4c6fc6b4000d367` |
| W | 72 | 2048×2048 | `6633b3eb4cfac7d1d75021c53f847d93f6ec8feb34e372fda3e33b27402c8d41` |

All 144 layer crops matched pixel-for-pixel, including coordinates and original sort metadata. Legacy body/shadow PNGs and JSON descriptors matched the previous real exports byte-for-byte. The schema-4 texture replaces the schema-3 body texture for runtime, so the two resident wall textures remain nominally 32 MiB for the verified packs; this is not measured GPU memory.

## Local preparation

Existing exports remain supported. To add the layered assets, use fresh directories with the original installed game:

```powershell
$ck = "D:\\Steam\\steamapps\\common\\CK_RageOfWar"
py -3 tools/prepare-ck-architecture.py --source $ck --output "LocalClassicArt/fortifications-as-new" --season AS --fortifications
py -3 tools/prepare-ck-architecture.py --source $ck --output "LocalClassicArt/fortifications-w-new" --season W --fortifications
```

After successful export, back up existing `fortifications-as` / `fortifications-w` directories and rename the new directories to these expected names. Do not delete the original game data. Restart the match to reload the packs. No need to regenerate fidelity, terrain or other packs for this source batch.

## Verification and remaining acceptance

- 128/128 Python tests passed across 14 suites (one added exporter test).
- Eleven new C# NUnit cases authored (two gate HUD mappings, five deadline cases, one queued gate fixture, three layered atlas tests), not compiled or executed here. Unity and .NET are unavailable.
- Check temporary gate override with O/C, cancellation by a permanent policy, capture, vacant vs occupied cells, and both nations. Verify no hidden recruitment or invalid repair clicks. At normal 20Hz, the override deadline is 200 ticks; the automatic policy is sampled at the existing 10-tick cadence.
- Compare overlapping units/wall layers in both seasons, legacy and new packs, and both camera modes. Native connected wall geometry, actual animated gates, the original exact sort/occlusion algorithm, full contextual HUD, arrow flight/impact synchronization and fire/hit effects remain open. No paired runtime captures or full 20k rendering test were performed. See prior visual audit for other open criteria. The gameplay ledger remains partial; no full Classic acceptance claim.
