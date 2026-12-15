#!/usr/bin/env python3
"""Audit native building points and export a local, provisional type-2 access pack."""
import argparse
from collections import Counter
import hashlib
import importlib.util
import json
import math
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location("ck_access_footprints", Path(__file__).with_name("inspect-ck-native-footprints.py"))
fp = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = fp
spec.loader.exec_module(fp)
CLASS_PATTERN = re.compile(r"[gr](townhall|village|outpost|barracks|arena[12]?|tavern2?|temple|druidhouse)")


def project_points(points, x, y, width, height, blocked, land, sign=1):
    """Retain exact in-bounds free source points; never snap or clear a pass bit."""
    result = set()
    for dx, dy in points:
        px, py = x + dx, y + sign * dy
        if 0 <= px < width and 0 <= py < height and not blocked(px, py) and land(px, py):
            result.add((px, py))
    return sorted(result)


def ground_access_points(cls, points):
    """Correct the audited Gallic producer image-plane Y at the authored 45-degree pitch."""
    if cls in ("garena1", "garena2", "gbarracks"):
        return [(dx, round(dy * math.sqrt(2))) for dx, dy in points]
    return points


def inspect(source):
    """Read seasonal declarations and compare both Y hypotheses across authored maps."""
    data, assets = fp.ck.Pack(source / "data.pak"), fp.ck.Pack(source / "assets.pak")
    classes = {}
    for entry in sorted(data.entries):
        if not entry.startswith("CLASSES\\") or not entry.endswith(".SC.XML"):
            continue
        node = ET.fromstring(data.read(entry))
        cls = node.get("id", "").lower()
        if not CLASS_PATTERN.fullmatch(cls):
            continue
        seasons = {}
        for season in fp.SEASONS:
            key = fp.ck.canonical((node.get("entity_" + season) or node.get("entity"))[7:])
            definition = ET.fromstring(assets.read(key))
            seasons[season] = [(int(pt.get("x")), int(pt.get("y")))
                               for pt in definition.findall("./points/point") if pt.get("type") == "2"]
        classes[cls] = seasons
    if len(classes) != 16:
        raise ValueError("Unexpected building class coverage")
    maps, rows = [], []
    total = Counter()
    for path in sorted((source / "Scenarios").iterdir()):
        if path.suffix.lower() != ".bfhp":
            continue
        info, payloads, objects = fp.maps.read_map(path)
        season = ET.fromstring(payloads["game.xml"]).find("properties").get("season")
        w, h = info["width"], info["height"]
        raw, terrain = payloads["Terrain.pass.grid"][20:], payloads["Terrain.terrain.grid"][20:]
        def blocked(x, y):
            i = (y // 16) * (w // 16) + x // 16
            return bool((raw[i // 8] >> (i % 8)) & 1)
        def land(x, y):
            i = (y // 64) * (w // 64) + x // 64
            return ((terrain[i // 2] >> (4 * (i % 2))) & 15) not in (12, 13)
        entries, counts = [], Counter()
        for obj in objects.iter("scriptobj"):
            cls = obj.get("class", "").lower()
            if cls not in classes:
                continue
            points = ground_access_points(cls, classes[cls][season])
            x, y = int(obj.get("x")), int(obj.get("y"))
            plus = project_points(points, x, y, w, h, blocked, land)
            minus = project_points(points, x, y, w, h, blocked, land, -1)
            counts.update(objects=1, declared=len(points), plus=len(plus), minus=len(minus),
                          withCandidate=int(bool(plus)))
            entries.append(dict(sourceId=int(obj.get("num")), className=cls,
                                points=[v for point in plus for v in point]))
        total.update(counts)
        maps.append(dict(mapId=info["id"], width=w, height=h, season=season,
                         passSha256=hashlib.sha256(payloads["Terrain.pass.grid"]).hexdigest(),
                         terrainSha256=hashlib.sha256(payloads["Terrain.terrain.grid"]).hexdigest(),
                         objectSha256=hashlib.sha256(payloads["map.obj.xml"]).hexdigest(),
                         entries=sorted(entries,key=lambda e:e["sourceId"])))
        rows.append(dict(name=info["name"], **counts))
    scripts = {name: hashlib.sha256(data.read(name)).hexdigest() for name in
               ("SUBAI\\BARRACK_TRAIN.VS", "SUBAI\\ARENA_HIREHERO.VS", "SUBAI\\UNIT_ENTER.VS",
                "SUBAI\\VILLAGE_TRAINPEASANT.VS")}
    return dict(schema=1, maps=maps), dict(schema=1, totals=dict(total), maps=rows,
            classes=len(classes), scripts=scripts,
            limitations=["Type 2 and positive local Y are candidate access semantics, not native API parity.",
                         "Gallic arena/barracks Y is unprojected at 45 degrees; other classes unchanged.",
                         "Points are filtered against source land and pass bits without relocation.",
                         "No native or Unity runtime comparison."])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--report", type=Path, required=True)
    args = parser.parse_args()
    pack, report = inspect(args.source)
    for path, content in ((args.output, pack), (args.report, report)):
        with path.open("x", encoding="utf-8") as stream:
            json.dump(content, stream, indent=2)
            stream.write("\n")
    print(report["totals"])


if __name__ == "__main__":
    main()
