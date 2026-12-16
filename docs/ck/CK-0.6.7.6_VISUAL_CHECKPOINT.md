# 0.6.7.6 — Classic Fortification References & Gate Controls

Exclusive reference: Celtic Kings: Rage of War. Adventure is optional; Remastered HD remains blocked until in-scope Classic parity.

## Implemented

- Add a separate, optional schema-3 fortification atlas: eight short and eight long wall variants for each of the two nations, with standard (AS) and winter (W) packs. Retain the original projected crop offsets, the complete layer records and their source SHA-256 values, and the two type-7 connection points per variant in `layers.json`.
- Export a matching, independently validated silhouette atlas for each season. Union overlapping source shadow pixels by maximum alpha. Reuse the silhouette compositor in the existing shadow exporter. No generated game art is included in release ZIPs.
- Extend the existing architecture comparison gallery with four pages of directional wall references, an origin cross and the optional matched silhouettes. The gameplay architecture pack retains its original schema-1/2 contract. Schema 3 is accepted only through the dedicated gallery path.
- Replace the gate HUD's cycling action with explicit Automatic, Keep open and Keep closed buttons, showing the active policy and reusing existing original open/close icons. Keep right-click repair on the first action and consume clicks over the new rows. These are existing simulation policies; no timing, collision, economy or combat changes.

## Source evidence

`assets.pak`: all 64 seasonal entity XML definitions were read directly, covering `GWALLS0..7`, `GWALLL00..07`, `RWALLS0..7`, and `RWALLL00..07`. The long variants have multiple independently sorted body layers. Their connection points are stored in original coordinates; the source does not establish a mapping onto our current provisional world geometry. Static composites retain the existing provisional z/sort-Y/index ordering. Long wall samples must not be interpreted as confirmed gate-opening animations.

The original Gate class delegates to native CVXGate methods. The idle script scans 350 units and sleeps 500 ms; open/close scripts invoke OpenNow/CloseNow and sleep 10000 ms; permanent scripts loop. The UI uses only the existing permanent/automatic policies. Temporary gate behavior, original animation assets and exact command-bar layout remain open.

| Data entry | SHA-256 |
| --- | --- |
| `CLASSES\GATE.SC.XML` | `2708f1a4a8025c03f1580a4c975e5eb1536173c101e2fa776bf7e2dd5e433640` |
| `SUBAI\GATE_IDLE.VS` | `362ed5531a2615885f0ccc3eaf7b20a665fe7de500a34d43091d0e5e34aee2f8` |
| `SUBAI\GATE_OPEN.VS` | `48c7dfa50fa84b3966e42f217a448beebb3eab109a5f176a73dec84825f5143f` |
| `SUBAI\GATE_CLOSE.VS` | `d58da0c307a6fadb83b817a51dfa24d7ae6d37d5e5e051021b2932a8dfd4caca` |
| `SUBAI\GATE_OPEN_PERMANENT.VS` | `ec77a3a687bdae947a5ba9d57b6fe5257dcff85729a4a7ab7c036001397ad24b` |
| `SUBAI\GATE_CLOSE_PERMANENT.VS` | `5290f12328de2d6b48938b97d5de51240ad5c78ece15fb8eb82285456822710e` |

## Local export (optional gallery, PowerShell)

Run from the project root using the installed original game. Export targets must not exist; preserve older exports separately if needed.

```powershell
py -3 tools/prepare-ck-architecture.py --source "D:\Steam\steamapps\common\CK_RageOfWar" --output "LocalClassicArt/fortifications-as" --season AS --fortifications
py -3 tools/prepare-ck-architecture.py --source "D:\Steam\steamapps\common\CK_RageOfWar" --output "LocalClassicArt/fortifications-w" --season W --fortifications
```

Open the existing Classic Architecture Comparison and select Directional walls. Previous gameplay architecture, fidelity, terrain and shadows packs do not require re-export for this checkpoint.

## Verification

- Real source export succeeded for both seasonal packs: 32 bodies and 32 silhouettes per season. All four PNGs are 2048 × 2048; checks passed for SHA-256, dimensions, nonempty alpha, nonoverlapping padded crop rectangles, matching IDs and connection point counts.
- 127 Python tests passed (14 suites). Four Unity EditMode cases authored (one descriptor test and three gate row cases), not run.
- C# compilation, Unity gallery, HUD interaction and visual pairing not executed in this environment.

## Remaining work

- Connect source wall variants and individual layers to actual authored fortress geometry, with verified original coordinate mapping and occlusion; preserve gameplay layout until then.
- Recover gate visuals and temporary commands; verify actual native state transitions.
- Runtime arrows, hit effects, exact contextual HUD and paired original/candidate comparisons remain open.
- No claim of full Classic acceptance; no gameplay, Library or local user asset changes. HD stays blocked.
