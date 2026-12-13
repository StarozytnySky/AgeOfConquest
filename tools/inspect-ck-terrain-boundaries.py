#!/usr/bin/env python3
"""Measure source terrain mask boundaries and environment declarations, not engine behavior."""
import argparse
import hashlib
import importlib
import json
from pathlib import Path
import xml.etree.ElementTree as ET

terrain = importlib.import_module("prepare-ck-terrain")
WIDTH, HEIGHT = 64, 46


def mask_corners(mask):
    """Sample source TL, TR, BR and BL grayscale bytes."""
    if len(mask) != WIDTH * HEIGHT:
        raise ValueError("Invalid source mask size")
    return [mask[0], mask[WIDTH-1], mask[-1], mask[-WIDTH]]


def edge_metrics(masks):
    """Compare every compatible rectangular neighbor, including synthetic empty/full masks."""
    if set(masks) != set(range(1,15)):
        raise ValueError("Expected fourteen source masks")
    masks = {**masks, 0: bytes([255]) * (WIDTH * HEIGHT), 15: bytes(WIDTH * HEIGHT)}
    if any(len(mask) != WIDTH*HEIGHT for mask in masks.values()):
        raise ValueError("Invalid source mask size")
    result = {}
    for axis in ("horizontal", "vertical"):
        pairs = count = changed = maximum = total = 0
        for a in range(16):
            for b in range(16):
                if axis == "horizontal":
                    if (a >> 2 & 1, a >> 1 & 1) != (b >> 3 & 1, b & 1):
                        continue
                    left, right = masks[a][WIDTH-1::WIDTH], masks[b][::WIDTH]
                else:
                    if (a >> 1 & 1, a & 1) != (b >> 2 & 1, b >> 3 & 1):
                        continue
                    left, right = masks[a][-WIDTH:], masks[b][:WIDTH]
                pairs += 1
                for x,y in zip(left,right):
                    delta = abs(x-y)
                    count += 1
                    changed += bool(delta)
                    total += delta
                    maximum = max(maximum,delta)
        result[axis] = dict(pairs=pairs, samples=count, changed=changed,
                            max_delta=maximum, mean_delta=round(total/count,6))
    return result


def shared_weights(corners, x, y):
    """CPU reference of the optional shader's bilinear boundary weights (world-up Y)."""
    weights = {}
    for layer, weight in zip(corners, ((1-x)*y, x*y, x*(1-y), (1-x)*(1-y))):
        weights[layer] = weights.get(layer,0) + weight
    return {layer: weight for layer,weight in weights.items() if weight}


def compare_shores(source):
    """Compare old and corrected coast predicates on the 22 authored maps."""
    maps = importlib.import_module("prepare-ck-maps")
    env = importlib.import_module("inspect-ck-native-environment")
    folder = source/"Scenarios"
    if not folder.is_dir():
        return None
    rows = []
    for path in sorted(folder.iterdir()):
        if path.suffix.lower() != ".bfhp":
            continue
        info,payloads,_ = maps.read_map(path)
        width,height = info["width"]//64,info["height"]//64
        cells = env.nibbles(payloads["Terrain.terrain.grid"][20:],width*height)
        row = dict(id=info["id"],name=info["name"],patches=(width-1)*(height-1),
            shallow_land_old=0,shallow_land_corrected=0,deep_land_old=0,deep_land_corrected=0,
            shallow_roman_road=0,shallow_invalid=0,newly_included_shallow=0,excluded_shallow=0,
            source_sha256=hashlib.sha256(path.read_bytes()).hexdigest())
        for y in range(height-1):
            for x in range(width-1):
                i = y*width+x
                c = (cells[i],cells[i+1],cells[i+width+1],cells[i+width])
                shallow,deep = 12 in c,13 in c
                if not shallow and not deep:
                    continue
                old = any(v<12 for v in c)
                invalid = 15 in c
                road = 14 in c
                new = not invalid and (old or road)
                row["shallow_land_old"] += shallow and old
                row["shallow_land_corrected"] += shallow and new
                row["deep_land_old"] += deep and old
                row["deep_land_corrected"] += deep and new
                row["shallow_roman_road"] += shallow and road and not invalid
                row["shallow_invalid"] += shallow and invalid
                row["newly_included_shallow"] += shallow and new and not old
                row["excluded_shallow"] += shallow and old and not new
        rows.append(row)
    totals = {key:sum(row[key] for row in rows) for key,value in rows[0].items()
              if isinstance(value,int)} if rows else {}
    return dict(map_count=len(rows),totals=totals,maps=rows)


def inspect(source):
    """Record original mask polarity, border disagreement and source declarations."""
    ck = terrain.load_importer()
    assets, data = ck.Pack(source/"assets.pak"), ck.Pack(source/"data.pak")
    families = {}
    for family in terrain.VARIANTS:
        masks, corners, errors = {}, {}, 0
        for bits in range(1,15):
            raw = assets.read("TERRAIN/TRANSITIONS/"+family+f"{bits:04b}"+".BMP")
            mask = masks[bits] = terrain.read_mask(raw)
            samples = mask_corners(mask)
            errors += sum((value < 128) != bool(bits & bit)
                          for value,bit in zip(samples,(8,4,2,1)))
            corners[f"{bits:04b}"] = dict(values=samples,sha256=hashlib.sha256(raw).hexdigest())
        families[family] = dict(corners=corners, polarity_mismatches=errors, edges=edge_metrics(masks))
    layers = {season.lower(): terrain.read_layers(assets,season) for season in terrain.SEASONS}
    entries = []
    for layer in layers["spring"]:
        name = layer["attributes"].get("minimap","")
        for season in terrain.SEASONS:
            # Search both packs by the referenced basename, without assuming the file's directory.
            basename = name.replace("%Season%",season).replace("/", "\\").rsplit("\\",1)[-1].upper()
            matches = sorted(key for pack in (assets,data) for key in pack.entries
                             if key.rsplit("\\",1)[-1] == basename)
            entries.append(dict(layer=layer["z"],season=season.lower(),reference=name,matches=matches))
    effects = {}
    for key in (r"CLASSES\FOGS.SC.XML",r"CLASSES\WATERSTEPS.SC.XML"):
        raw = data.read(key)
        node = ET.fromstring(raw)
        entity = ck.canonical(node.attrib["entity"][7:])
        ent = assets.read(entity)
        visual = ET.fromstring(ent)
        effects[node.attrib["id"]] = dict(class_sha256=hashlib.sha256(raw).hexdigest(),
            cpp_class=node.attrib["cpp_class"], entity=entity, entity_sha256=hashlib.sha256(ent).hexdigest(),
            animations=[dict(name=a.get("name"),duration=a.get("duration"),
                             frames=[int(f.get("duration")) for f in a.findall("frame")])
                        for a in visual.findall("./anims/anim")])
    return dict(schema=1, families=families, layers=layers, minimap_references=entries, effects=effects, map_shores=compare_shores(source),
        limitations=["Rectangular edge comparison is a renderer diagnostic, not native projection.",
                     "Declared layer attributes do not establish transition family selection or water cadence.",
                     "Minimap filenames alone do not establish the native palette.",
                     "Visual fog decoration does not establish fog-of-war or weather behavior."])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source",type=Path,required=True)
    parser.add_argument("--output",type=Path,required=True)
    args = parser.parse_args()
    result = inspect(args.source)
    with args.output.open("x",encoding="utf-8") as output:
        json.dump(result,output,indent=2)
        output.write("\n")


if __name__ == "__main__":
    main()
