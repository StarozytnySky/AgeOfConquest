# CK-12.9 — Local original HUD (0.4.5)

## Source and verified export

Only original Celtic Kings: Rage of War `assets.pak` is used (no Imperivm).
The new standard-library Python exporter decodes observed uncompressed
RGB555/BGR24 BMPs, including padded bottom-up/top-down rows. It retains
source SHA-256, output SHA-256, dimensions and source state indices.
Exact pure green is used as the observed key for portraits/command strips;
exact black is keyed only for small stat icons. Final key/opacity and
the meaning of each state need visual acceptance in the actual game.

The actual archive produced 233 local PNGs:
- six faction panel/frame assets (Gaul and Rome);
- 195 command-state assets (65 source strips, 3 states of 51×51 each);
- 26 portrait entries (includes multi, mule, generic national hero and site samples);
- six common stat icons (gold, food, population, health, level, army).
One requested strip, Roman CREATE MULE, is absent; the manifest lists it and
runtime uses a portrait or packaged fallback. Viking Lord has no dedicated
selected training strip; generic heroes use representative national portraits.
Fortress and city samples share town hall art; village uses house art.
Exact class-specific hero and settlement panels are still to be verified.

The PNGs were independently opened and compared to their source BMP RGB
channels (maximum per-channel delta <= 1); hashes, source state crops and
binary alpha were checked. Nominal RGBA32 payload: 4,314,972 bytes (~4.12 MiB),
not a measured GPU allocation. No original textures are shipped.

## Use

Extract your own authorized original files outside the project. From the
project root in PowerShell:

```powershell
py -3 tools/prepare-ck-hud.py --source "D:\\Games\\CK_RageOfWar" --output "LocalClassicArt/hud"
```

The exporter refuses to overwrite an existing output folder; rename it first
if re-exporting. The existing original-graphics setting is now named
**Local original CK graphics and HUD (next match)**. Enable it before a new
match. The HUD is independently optional; if its manifest or textures are
missing/corrupt, existing packaged HUD works even when terrain or other
local packs are available. No change to already exported packs is required.
For a standalone player, the local folder is under Application.persistentDataPath
(the same convention as the existing local graphics packs). Never add local
original assets to Resources, StreamingAssets or Git.

The editor menu **Age of Conquest > Classic HUD Comparison** opens an
isolated preview scene. Enter Play Mode to switch Gaul/Rome and preview
three states of representative command/skill icons. No gameplay action runs.

## Runtime integration

- Retained UI Toolkit panel; existing pointer routing and command rectangles
  are shared. Original top and bottom textures replace the appearance of
  existing bars (not a measured recreation of original window geometry).
- The player's founding nation determines skin; selected class determines
  portrait, with multi-selection and known settlement snapshots. Health
  uses existing aggregate HP/max HP, not additional gameplay state.
- Recruitment icons use exact selected class and status where available;
  hover/armed state selects the highlighted image, unavailable recruitment
  selects disabled art. Missing icons preserve text or independent art.
  Load food/gold and map icons are integrated; other exported order/ability
  images are gallery-only until corresponding mechanics exist.
- Resource row uses owned local or home stock and living friendly units.
  The HUD does not reveal enemy stock. Food in selection summary is preserved.
- Read-only minimap (max 96×96 pixels, map-aspect-preserving) caches
  static terrain colors, darkens remembered terrain, hides unexplored
  terrain and uses CanSeeUnit / TryGetKnownSettlement for markers.
  Refresh is at most four times per second, with reusable buffers and
  one texture. It does not replace the existing interactive strategic map;
  click-to-pan and camera footprint are future work.
- Local original skin scale is bounded by 3x, width/1024 and height/720.
  Portrait/info/minimap and command hitboxes are derived from shared layout.
  Existing fallback scale is unchanged. Add 2560×1080 and 3440×1440 to
  in-game and launcher resolution presets. Existing resolution pairs retain
  their meaning.

## Verification and open gates

All 62 Python tests passed (7 new). The geometry equations were checked
independently for 9 resolution pairs (640×480 through 5120×1440).
Authored 10 Unity EditMode cases for geometry, manifest, class mapping and
ultrawide preferences. Unity and .NET SDK are not installed here; those
cases, C# compilation, runtime interaction, FPS and visual comparisons
were not executed. The launcher changes are source-only verified.

HUD remains a first integration, not a 1:1 original interface: original
font metrics, exact panel placement/spacing, multi-unit roster cards,
individual city/fortress panels, item inventory/ability actions, original
minimap interactions, experience state and exact portrait mapping remain
open. No experience number is fabricated because authoritative XP is not
present in UnitState. Original art is not used for unimplemented mechanics.
Existing simulation, navigation, Jobs and balance remain unchanged.
The minimap performs a linear scan of active unit storage at 4 Hz; profile
that cost at 20,000 active units in CK-12.12. All prior visual/runtime gates
remain tracked. Next: CK-12.10 visual comparison and calibration.
