#!/usr/bin/env python3
"""Audit original maps and export optional water port candidates, not native runtime rules."""
import argparse
from collections import Counter
import hashlib
import importlib
import json
from pathlib import Path
import re
import xml.etree.ElementTree as ET

admission = importlib.import_module("inspect-ck-native-admission")
fp = admission.source.footprints


def sample(raw, x, y, width, step, bits):
    """Read one low-bit-first DIRG sample from a verified grid."""
    offset = ((y // step) * (width // step) + x // step) * bits
    return (raw[20 + offset // 8] >> (offset % 8)) & ((1 << bits) - 1)


def candidate_pair(points, x, y, width, height, blocked, wet):
    """Choose a deterministic pair of exact type-2 points, never a fabricated shore."""
    land, water = set(), set()
    for dx, dy in points:
        px, py = x + dx, y + dy
        if abs(dx) > 512 or abs(dy) > 512 or not (0 <= px < width and 0 <= py < height):
            continue
        if blocked(px, py):
            continue
        (water if wet(px, py) else land).add((px, py))
    if not land or not water:
        return []
    a, b = min(((a, b) for a in land for b in water),
               key=lambda pair: ((pair[0][0]-pair[1][0])**2 + (pair[0][1]-pair[1][1])**2, pair))
    return [*a, *b]


def inspect_templates(data):
    """Validate original template anchors and summarize placement declarations."""
    raw = data.read("RANDOM_MAP.OBJ.XML")
    placement = data.read("RANDOMMAP\\PLACEOBJECTS.XML")
    templates = []
    for site in ET.fromstring(raw).findall("settlement"):
        members = site.findall("scriptobj")
        anchors = [obj for obj in members if obj.get("class") == site.get("classoffirstbuilding")]
        if len(anchors) != 1:
            raise ValueError("Missing or ambiguous random template anchor")
        anchor = anchors[0]
        x, y = int(anchor.get("x")), int(anchor.get("y"))
        offsets = [(int(obj.get("x"))-x, int(obj.get("y"))-y) for obj in members]
        templates.append(dict(id=int(site.get("id")), primary=site.get("classoffirstbuilding"),
                              members=len(members), max_offset=max(max(abs(dx),abs(dy)) for dx,dy in offsets)))
    if len({item["id"] for item in templates}) != len(templates):
        raise ValueError("Duplicate random template ID")
    rules = [dict(size=int(group.get("mapsize")), declarations=len(list(group.iter("GameObj"))))
             for group in ET.fromstring(placement).findall("PlaceGameObjects")]
    return dict(count=len(templates), members=sum(item["members"] for item in templates),
                templates=templates, placement_groups=rules,
                template_sha256=hashlib.sha256(raw).hexdigest(),
                placement_sha256=hashlib.sha256(placement).hexdigest())


def inspect(root):
    """Inspect all map declarations and seasonal shipyard point types."""
    data, assets = fp.ck.Pack(root / "data.pak"), fp.ck.Pack(root / "assets.pak")
    classes = {}
    for entry in sorted(data.entries):
        if not entry.startswith("CLASSES\\") or not entry.endswith(".SC.XML"):
            continue
        node = ET.fromstring(data.read(entry))
        name = node.get("id", "").lower()
        if not re.fullmatch(r"[gr]shipyard[1-4]", name):
            continue
        classes[name] = {}
        for season in fp.SEASONS:
            entity = node.get("entity_" + season) or node.get("entity")
            key = fp.ck.canonical(entity[7:])
            definition = ET.fromstring(assets.read(key))
            classes[name][season] = [(int(pt.get("x")), int(pt.get("y")))
                                     for pt in definition.findall("./points/point") if pt.get("type") == "2"]
    if len(classes) != 8:
        raise ValueError("Unexpected shipyard class coverage")
    code = (Path(__file__).resolve().parents[1] / "Assets/Game/Simulation/ClassicUnitCatalog.cs").read_text()
    enum = re.search(r"enum ClassicUnitClass\s*\{([^}]+)\}", code).group(1)
    units = {item.split("=")[0].strip().lower() for item in enum.split(",")}
    units.update(("ghero01", "ghero02", "ghero03", "gherowoman", "rhero6", "rhero08",
                  "rhero09", "rhero10", "rhero11", "nhero02", "keltill", "larax",
                  "rvillager", "rwvillager", "wolfunit", "trader"))
    units.difference_update(("legacy", "wolf", "deer", "crow", "eagle"))
    reports, maps, totals = [], [], Counter()
    for path in sorted((root / "Scenarios").iterdir()):
        if path.suffix.lower() != ".bfhp":
            continue
        info, payloads, objects = fp.maps.read_map(path)
        props = ET.fromstring(payloads["game.xml"]).find("properties").attrib
        players = [ET.fromstring(payloads[f"player{i}.xml"]) for i in range(16)]
        review = admission.review(props, players, objects, info["width"], info["height"])
        slots = {str(i+1) for i in range(8) if players[i].get("control") in ("Both", "Human")}
        w, h = info["width"], info["height"]
        raw, terrain = payloads["Terrain.pass.grid"], payloads["Terrain.terrain.grid"]
        def blocked(x, y):
            return sample(raw, x, y, w, 16, 1) != 0
        def wet(x, y):
            return sample(terrain, x, y, w, 64, 4) in (12, 13)
        counts, entries = Counter(), []
        for obj in objects.iter("scriptobj"):
            name = obj.get("class", "").lower()
            x, y = int(obj.get("x")), int(obj.get("y"))
            on_map = 0 <= x < w and 0 <= y < h
            free_water = on_map and wet(x, y) and not blocked(x, y)
            if name in units:
                counts["explicit_units"] += 1
                counts["selectable_owned_units"] += int(obj.get("player") in slots)
            if name in ("fish", "shipl", "ships"):
                counts[name] += 1
                counts[name + "_free_water"] += int(free_water)
            if name == "defitemholder":
                counts["leather_bags"] += 1
                counts["leather_bag_slots"] += int(obj.get("inventorysize", "0"))
                counts["leather_bags_free_land"] += int(on_map and not wet(x, y) and not blocked(x, y))
            if name in classes:
                points = candidate_pair(classes[name][props["season"]], x, y, w, h, blocked, wet)
                counts["ports"] += 1
                counts["ports_with_pair"] += int(bool(points))
                entries.append(dict(sourceId=int(obj.get("num")), className=name, points=points))
        totals.update(counts)
        maps.append(dict(mapId=info["id"], width=w, height=h, season=props["season"],
                         passSha256=hashlib.sha256(raw).hexdigest(),
                         terrainSha256=hashlib.sha256(terrain).hexdigest(),
                         objectSha256=hashlib.sha256(payloads["map.obj.xml"]).hexdigest(),
                         entries=sorted(entries,key=lambda x:x["sourceId"])))
        profiles = [dict(id=i, race=players[i].get("race"), control=players[i].get("control"),
                         ai=players[i].get("AI"), difficulty=players[i].get("difficulty"),
                         bonus=players[i].get("bonus"), allied=players[i].get("allied"),
                         relation_sha256=hashlib.sha256(players[i].get("relations", "").encode()).hexdigest())
                    for i in range(8) if players[i].get("control") in ("Both", "Human")]
        reports.append(dict(filename=path.name,name=info["name"],width=w,height=h,
                            compatible_metadata=review["compatible_metadata"], blockers=review["blockers"],
                            counts=dict(counts), profiles=profiles))
    script_names = ("GAMESCRIPTS\\1 ELIMINATION.VS", "SUBAI\\SHIPYARD_BUILD_SHIP.VS",
                    "SUBAI\\SHIPYARD_IDLE.VS", "SUBAI\\FISH_IDLE.VS", "CLASSES\\FISH.SC.XML",
                    "CLASSES\\DEFITEMHOLDER.SC.XML", "INTERFACE\\EDITOR\\ADVDIPLOMACY.INI")
    evidence = {name: hashlib.sha256(data.read(name)).hexdigest() for name in script_names}
    return dict(schema=1,maps=maps), dict(schema=1,map_count=len(maps),port_classes=len(classes),
        totals=dict(totals),maps=reports,source_hashes=evidence,random_templates=inspect_templates(data),limitations=[
            "Type-2 positive Y points and water IDs 12/13 with pass bit zero are candidate semantics.",
            "A complete pair does not establish native berth or path clearance.",
            "Explicit unit records exclude engine-created starting armies; no army is fabricated.",
            "Relation hashes preserve differing declarations but do not decode native diplomacy."])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--report", type=Path, required=True)
    args = parser.parse_args()
    pack, report = inspect(args.source)
    for path, obj in ((args.output, pack), (args.report, report)):
        with path.open("x", encoding="utf-8") as file:
            json.dump(obj,file,indent=2)
            file.write("\n")
    print(report["totals"])


if __name__ == "__main__":
    main()
