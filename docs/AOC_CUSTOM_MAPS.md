# Age of Conquest — custom map authoring

Age of Conquest 0.6.7.16.61.17 includes an independent format for original player-authored maps. It does not contain copies of existing game levels. Use a map layout that you created or have permission to use.

## Open a map

Open Single Player / Skirmish, select **Custom Map**, choose an entry marked **[AOC]**, choose a local player, and press Start. The original source-catalog entries remain separate. The authored layout is fixed and is not generated using a random seed.

The nine bundled definitions are stored in `Assets/Game/Frontend/Resources/AocCustomMaps`. They are ordinary editable JSON resources.

## Add your own map

In the Unity editor place a new JSON file in `CustomMaps/` at the project root (not Assets). In a built player place it in `CustomMaps/` under Unity's persistent data directory. Reopen the custom-map screen to load the files. Create the directory if needed. No original-game export is required for these maps. The catalog skips malformed or duplicate IDs and reports the reason while keeping valid maps available.

Example:

```json
{
  "schema": 1,
  "id": "my-original-map",
  "name": "My Original Map",
  "description": "A two-player authored test battlefield.",
  "season": "spring",
  "size": 8192,
  "nations": ["Gaul", "Roman"],
  "layout": [
    "................",
    "................",
    "..A.............",
    "................",
    "................",
    "................",
    "................",
    "......v..o......",
    "................",
    "................",
    "................",
    "................",
    "................",
    ".............B..",
    "................",
    "................"
  ]
}
```

- A unique lowercase ID, 3–48 ASCII letters/digits/hyphens, is required.
- Seasons: spring, summer, autumn, winter. Summer uses the spring pack if local art is enabled, otherwise the built-in seasonal palette.
- Size: 8192, 12288 or 16384 authoring units, corresponding to 128m, 192m and 256m square in the current engine projection.
- Exactly 16 rows of 16 characters, north to south.
- Nations: 2–8 entries, in A–H order, each Gaul or Roman.
- Player markers A–H must appear once for every declared player. No extras.
- Every map must have at least one neutral village/outpost and all homes/economic sites must be connected via land or ford tiles.

| Symbol | Definition |
|---|---|
| `.` | Grassland |
| `:` | Dirt |
| `#` | Blocked rocky ground |
| `~` | Deep water, not walkable |
| `=` | Shallow water/ford, walkable |
| `A`–`H` | Town, six service/center buildings and seven starting units |
| `v` | Neutral economic village with two side houses |
| `o` | Neutral outpost |
| `d` | Deer |
| `w` | Wolf |
| `t` | Independent Teuton camp |

The blueprint reserves initial building footprint masks and supplies validated access points. It is intentionally compact and not a reproduction of any existing map or castle layout. No walls, gates, cave pairs, ports, triggers, campaigns or custom scenario script interpreter are authored by schema 1. Existing project simulation mechanics still apply. New original level designs may expand the schema later.

## Validation

```powershell
py -3 tools/test-aoc-authored-maps.py
dotnet test Developer/AgeOfConquest.Dev.sln -c Release
py -3 tools/run-classic-acceptance.py --tests-only
```

The Python checks inspect the nine bundled map layouts. Managed and Unity tests exercise compilation into world/scenario records, explicit player selection, actual match creation and initial simulation ticks. Playtest these cases before declaring the update accepted.
