#!/usr/bin/env python3
"""Audit original seasonal terrain, water and light declarations without shipping original art."""
import argparse
from collections import Counter
import hashlib
import importlib
import json
from pathlib import Path
import xml.etree.ElementTree as ET

terrain = importlib.import_module("prepare-ck-terrain")
maps = importlib.import_module("prepare-ck-maps")
decor = importlib.import_module("prepare-ck-native-decor")


def nibbles(raw, count):
    """Expand low-nibble-first source cells, excluding any final padding nibble."""
    if len(raw) != (count+1)//2:
        raise ValueError("Invalid nibble payload size")
    return bytearray(v for b in raw for v in (b & 15, b >> 4))[:count]


def shore_counts(cells, columns, rows):
    """Count interior 2x2 corner patches; source borders are not invented."""
    if columns < 1 or rows < 1 or len(cells) != columns*rows:
        raise ValueError("Invalid terrain lattice")
    counts = Counter()
    for y in range(rows-1):
        for x in range(columns-1):
            i = y*columns+x
            c = (cells[i], cells[i+1], cells[i+columns+1], cells[i+columns])
            shallow, deep = 12 in c, 13 in c
            land = 15 not in c and any(v < 12 or v == 14 for v in c)
            if shallow and land:
                counts["shallow_land"] += 1
            if deep and land:
                counts["deep_land"] += 1
            if shallow and deep:
                counts["shallow_deep"] += 1
            if shallow and deep and land:
                counts["all_three"] += 1
    return dict(counts)


def animation_declarations(data, assets, season):
    """Retain actual tree/decoration row and time metadata without inventing pingpong mapping."""
    records = []
    for name, entity, _ in decor.candidates(data,assets,season):
        if not entity:
            continue
        key = decor.ck.canonical(entity[7:])
        root = ET.fromstring(assets.read(key))
        for anim in root.findall("./anims/anim"):
            durations = [int(f.get("duration")) for f in anim.findall("frame")]
            replacements = []
            for replace in anim.findall("replace"):
                image = root.find(f"./images/image[@idx='{replace.get('image')}']")
                if image is None:
                    raise ValueError("Missing animated decoration image")
                replacements.append(dict(layer=int(replace.get("layer")), rows=int(image.get("rows")),
                    columns=int(image.get("columns")), remap=image.get("remaping"),
                    drawmode=image.get("drawmode")))
            if not any(r["rows"] > 1 for r in replacements):
                continue
            records.append(dict(id=name, entity=key, animation=anim.get("name"),
                declared_duration=int(anim.get("duration")), frame_duration_sum=sum(durations),
                frame_count=len(durations), positive_frames=sum(t>0 for t in durations),
                replacements=replacements))
    return records


def inspect(root):
    """Record exact native source metadata, map histograms and texture checksums."""
    ck = terrain.load_importer()
    assets = ck.Pack(root/"assets.pak")
    data = ck.Pack(root/"data.pak")
    seasons = {}
    for season in terrain.SEASONS:
        layers = terrain.read_layers(assets, season)
        textures = {}
        for layer in layers:
            entry = layer["entry"]
            if entry not in textures:
                raw = assets.read(entry)
                width, height, rgba = ck.decode_vq(raw)
                textures[entry] = dict(width=width, height=height, sha256=hashlib.sha256(raw).hexdigest(),
                    rgba_sha256=hashlib.sha256(rgba).hexdigest())
                if layer["z"] in (12,13):
                    frames = terrain.water_frame_pixels(width,height,rgba)
                    textures[entry]["frame_sha256"] = [hashlib.sha256(frame).hexdigest() for frame in frames]
        seasons[season.lower()] = dict(layers=layers,textures=textures,
            decor_animations=animation_declarations(data,assets,season.lower()))
    masks = {}
    for variant in terrain.VARIANTS:
        for i in range(1,15):
            key = variant+f"{i:04b}"
            raw = assets.read("TERRAIN/TRANSITIONS/"+key+".BMP")
            mask = terrain.read_mask(raw)
            masks[key] = dict(sha256=hashlib.sha256(raw).hexdigest(),
                              grayscale_sha256=hashlib.sha256(mask).hexdigest())
    rows, layers_total, transition_total, light_total, shore_total, fish_total = [], Counter(), Counter(), Counter(), Counter(), Counter()
    wreck_total = Counter()
    for path in sorted((root/"Scenarios").iterdir()):
        if path.suffix.lower() != ".bfhp":
            continue
        info,payloads,objects = maps.read_map(path)
        width,height = info["width"],info["height"]
        columns, grid_rows = width//64,height//64
        count = columns*grid_rows
        for name in ("Terrain.terrain.grid","Terrain.trans.grid","Terrain.light.grid"):
            maps.grid_header(payloads[name],name,width,height)
        cells = nibbles(payloads["Terrain.terrain.grid"][20:],count)
        trans = nibbles(payloads["Terrain.trans.grid"][20:],count)
        layers, transitions = Counter(cells), Counter(trans)
        lights = Counter(payloads["Terrain.light.grid"][20:])
        shores = Counter(shore_counts(cells,columns,grid_rows))
        fish, wrecks = Counter(), Counter()
        for obj in objects.iter("scriptobj"):
            kind = obj.get("class","").lower()
            if kind in decor.WRECKS:
                wrecks[kind] += 1
            if kind != "fish":
                continue
            fish["objects"] += 1
            if obj.get("dir.x") is not None and obj.get("dir.y") is not None:
                fish["explicit_directions"] += 1
                if int(obj.get("dir.x")) or int(obj.get("dir.y")):
                    fish["nonzero_directions"] += 1
        layers_total.update(layers); transition_total.update(transitions); light_total.update(lights)
        shore_total.update(shores); fish_total.update(fish); wreck_total.update(wrecks)
        rows.append(dict(map_id=info["id"],name=info["name"],layers=dict(sorted(layers.items())),
                         transitions=dict(sorted(transitions.items())),lights=dict(sorted(lights.items())),
                         shores=dict(shores),fish=dict(fish),wrecks=dict(wrecks)))
    return dict(schema=1,map_count=len(rows),seasons=seasons,masks=masks,maps=rows,
                totals=dict(layers=dict(sorted(layers_total.items())),
                            transitions=dict(sorted(transition_total.items())),lights=dict(sorted(light_total.items())),
                            shores=dict(shore_total),fish=dict(fish_total),wrecks=dict(wreck_total)),
                fish_script_sha256=hashlib.sha256(data.read("SUBAI/FISH_IDLE.VS")).hexdigest(),
                limitations=["Source transition values do not establish nonzero mask-family semantics.",
                             "Water strip order, cadence and shoreline blend remain candidate presentation.",
                             "The source fish script moves units in water; this release animates static authored placements only.",
                             "Raw light histograms do not establish the engine lighting equation."])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source",type=Path,required=True)
    parser.add_argument("--output",type=Path,required=True)
    args = parser.parse_args()
    if args.output.exists():
        raise FileExistsError(args.output)
    result = inspect(args.source)
    args.output.parent.mkdir(parents=True,exist_ok=True)
    with args.output.open("x",encoding="utf-8") as output:
        json.dump(result,output,indent=2)
        output.write("\n")
    print(f"Audited {result['map_count']} maps and {len(result['masks'])} masks.")


if __name__ == "__main__":
    main()
