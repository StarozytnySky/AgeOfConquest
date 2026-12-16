# 0.6.7.4 — Classic Mule, Camp Shadows & Projectile Preview

Exclusive reference: Celtic Kings: Rage of War. Adventure remains optional and Remastered HD is blocked until in-scope Classic parity.

## Implemented

- `CLASSES\TRADER.SC.XML` explicitly identifies Trader as a descendant of Wagon and its display name as Mule. Its original entity is `ENTITIES\UNITS\TRADER\TRADER.ENT.XML`. Export all twelve directions of idle (84 frames, 1050 ms), walk (180 frames, 825 ms) and death (240 frames, 8800 ms) with matching source shadows. The existing Wagon class maps to slot 64; earlier IDs remain unchanged. No attack clip is invented. Retain the packaged fallback for absent local art.
- Successful full cargo delivery retires the carrier rather than killing it visually. Keep a five-tick presentation-only record of the consumed carrier ID and exclude it from the death renderer. Ordinary combat casualties are unaffected. This does not change cargo amounts, retirement timing or population accounting.
- Append one original Teuton camp shadow to each seasonal architecture atlas, preserving the original twelve-entry prefix. Both original cave entities lack shadow layers, so no cave shadow is fabricated. Accept both legacy 12-entry and extended 13-entry shadow atlases. Render the camp shadow only when the local body and matching atlas are available and the camp is visible.
- Append four projectile art slots after Trader (65–68). The shared loader validates 32 directions and 16 rows exclusively for projectile assets; the existing gallery presents all 32 directions and their matched shadow frames. No live arrow-flight implementation: the original native trajectory, launch/impact timing, frame orientation convention, and damage timing are not yet established. No change to combat rules.
- Independent atlas limits preserve existing budgets (Trader bodies/shadows: 32 MiB each; projectile bodies/shadows: 48 MiB each). Real Trader export uses 20 MiB body textures and 3.5 MiB R8 shadows (14 MiB RGBA32 fallback). Seasonal architecture shadow atlases are 2048 × 2048; their thirteenth crop is 409 × 277 at source offset (-223,-130). These are nominal texture sizes, not measured GPU residency.

## Source evidence

| Source | SHA-256 |
| --- | --- |
| `CLASSES\TRADER.SC.XML` | `b5c05e961ea80eb1fb74de1b184eac94592961346ee71842cbeb33c5a7258ea0` |
| `ENTITIES\UNITS\TRADER\TRADER.ENT.XML` | `a3f62df3ac3ee40af8b48b31ccb1a6d5a280f069efd75cdebc9d40841a036d36` |
| `ENTITIES\BUILDINGS\TEUTON_CAMP\TEUTON_CAMP_AS.ENT.XML` | `1b24d4f1a3bfd940483bf319aae2349baa1d30a46d4345622218d4b93b747ccb` |
| `ENTITIES\BUILDINGS\TEUTON_CAMP\TEUTON_CAMP_W.ENT.XML` | `d153dbc253f7fe38b3ab017fa6b9115cc4a72ae442ca181f3dbf013fc2796d42` |
| `ENTITIES\MAPOBJECTS\TELEPORT_1\TELEPORT_1.ENT.XML` | `277781f0695cddfa25d68f935c8c6dc218de7ceaa46022965e7abc71a247b677` |
| `ENTITIES\MAPOBJECTS\TELEPORT_2\TELEPORT_2.ENT.XML` | `e5c080663e3d4d6e9af98ff004bb772a4cf09a9a9472ba0f152abf23c47949cd` |

## Local preparation

From the repository root in PowerShell, with Unity closed:

```powershell
$ck = "D:\Steam\steamapps\common\CK_RageOfWar"
py -3 -m pip install -r requirements.txt
py -3 tools/prepare-ck-fidelity-art.py --source $ck --output "LocalClassicArt/fidelity-new"
py -3 tools/verify-ck-fidelity-art.py --pack "LocalClassicArt/fidelity-new"
py -3 tools/prepare-ck-shadows.py --source $ck --output "LocalClassicArt/shadows-new"
py -3 tools/verify-ck-atlas-streaming.py --units "LocalClassicArt/units" --shadows "LocalClassicArt/shadows-new"
```

The tools refuse existing destinations. After verification, move the current `fidelity` and `shadows` directories to backup names (outside the selected active folder names), then rename the new directories to `fidelity` and `shadows`. Do not replace active local assets on a failed export. Keep the 0.6.7.1 or later architecture body packs for the camp itself. Without re-export, older packs continue to work; new assets will be absent.

In Unity inspect `Age of Conquest → Classic Unit Comparison` and `Age of Conquest → Classic Architecture Comparison`; then run an actual match with local reference art, recruit a mule, load/unload, and observe a combat casualty. Confirm camp shadows in both seasonal variants.

## Verification

- 125/125 Python regression cases passed across 14 independently run suites. A syntax error in a new test was corrected before the final suite passed.
- Real targeted source exports: 3 Trader body atlases and 3 matched shadows, 504 frames each; both seasonal architecture shadow atlases independently verified. All 8 PNG files passed digest, bounds and independent pixel verification. The production fidelity verifier also passed the isolated Trader pack.
- Ten new Unity EditMode cases authored (two mapping/descriptor cases, four direction cases, four architecture count cases) and one existing cargo lifecycle test extended. No C# compiler or Unity present; these were not executed.
- Full local fidelity and shadow pack exports were not repeated end-to-end. Native shoreline transitions, layer sorting/occlusion, contextual HUD, live projectile flight, paired visual evidence, runtime compatibility and 20k full-render verification remain open.

No original CK art, `Library`, or local game resources are distributed by this source update.
