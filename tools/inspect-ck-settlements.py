#!/usr/bin/env python3
"""Extract exact native settlement records from local CK skirmish HPFS maps.

The default uses the bounded sector reader. --raw-scan retains the historical
fragment scan for investigation only. Coordinates remain in native map units.
"""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location("ck_settlement_import", Path(__file__).with_name("import-ck-art.py"))
ck = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = ck
spec.loader.exec_module(ck)

map_spec = importlib.util.spec_from_file_location("ck_map_import", Path(__file__).with_name("prepare-ck-maps.py"))
native_maps = importlib.util.module_from_spec(map_spec)
map_spec.loader.exec_module(native_maps)

MAX_MAP_BYTES = 64 * 1024 * 1024
MAX_BLOCKS = 4096
MAX_BLOCK_BYTES = 8 * 1024 * 1024
SETTLEMENT = re.compile(rb"<settlement\b[^>]*>.*?</settlement>", re.S)


def class_catalog(data, assets):
    """Resolve class IDs and type-7 connection points from original class/entity definitions."""
    catalog = {}
    for key in sorted(data.entries):
        if not key.startswith("CLASSES\\") or not key.endswith(".SC.XML"):
            continue
        raw = data.read(key)
        try:
            node = ET.fromstring(raw)
        except ET.ParseError:
            continue
        parent = node.get("parent")
        if parent not in ("Wall", "Gate", "Tower"):
            continue
        path = node.get("entity")
        if not path or not path.lower().startswith("assets/"):
            continue
        entity = ck.canonical(path[7:])
        payload = assets.read(entity)
        root = ET.fromstring(payload)
        points = [[int(pt.get("x")), int(pt.get("y"))] for pt in root.findall("./points/point")
                  if pt.get("type") == "7"]
        if parent in ("Wall", "Gate"):
            ck.require(len(points) == 2, "Expected exactly two original connection points: " + key)
        catalog[node.get("id").lower()] = dict(id=node.get("id"), kind=parent.lower(),
            classEntry=key, classSha256=hashlib.sha256(raw).hexdigest(),
            entity=entity, entitySha256=hashlib.sha256(payload).hexdigest(), points=points)
    return catalog


def nearest_tower(endpoint, towers):
    """Return a stable closest-tower candidate; do not silently claim approximate joints are exact."""
    if not towers:
        return None
    x, y = endpoint
    best = min(towers, key=lambda tower: ((tower["x"]-x)**2+(tower["y"]-y)**2, tower["num"]))
    distance = (best["x"]-x)**2+(best["y"]-y)**2
    ties = sum((tower["x"]-x)**2+(tower["y"]-y)**2 == distance for tower in towers)
    return dict(tower=best["num"], distanceSquared=distance, ambiguous=ties > 1)


def settlement_record(node, catalog):
    """Keep the original classes, object numbers, coordinates and raw anchor-relative offsets."""
    objects = []
    for child in node.findall("scriptobj"):
        if not all(child.get(key) is not None for key in ("class", "num", "x", "y")):
            continue
        objects.append(dict(cls=child.get("class"), num=int(child.get("num")),
            x=int(child.get("x")), y=int(child.get("y"))))
    ck.require(len({o["num"] for o in objects}) == len(objects), "Duplicate native object number")
    primary = node.get("classoffirstbuilding", "")
    center = next((o for o in objects if o["cls"].lower() == primary.lower()), None)
    if center is None:
        center = next((o for o in objects if o["cls"].lower() in
                      ("gtownhall","rtownhall","townhall","gvillage","rvillage","goutpost","routpost")), None)
    towers = [o for o in objects if catalog.get(o["cls"].lower(), {}).get("kind") == "tower"]
    for obj in objects:
        if center is not None:
            obj.update(dx=obj["x"]-center["x"], dy=obj["y"]-center["y"])
        definition = catalog.get(obj["cls"].lower())
        if definition is None:
            continue
        obj["kind"] = definition["kind"]
        if definition["kind"] in ("wall", "gate"):
            obj["connections"] = []
            for x, y in definition["points"]:
                endpoint = [obj["x"]+x,obj["y"]+y]
                obj["connections"].append(dict(point=endpoint, nearestTower=nearest_tower(endpoint,towers)))
    return dict(id=node.get("id"), primary=primary, anchor=None if center is None else center["num"],
                objects=objects)


def inspect_map(path, catalog):
    """Scan only readable settlement blocks, reporting malformed or fragmented records."""
    ck.require(path.stat().st_size <= MAX_MAP_BYTES, "Map exceeds reference scan budget")
    raw = path.read_bytes()
    ck.require(raw.startswith(b"HPFS"), "Expected original HPFS map container")
    ck.require(b"<mapobject>" in raw, "No readable mapobject section")
    records, errors = [], []
    for match in SETTLEMENT.finditer(raw):
        ck.require(len(records)+len(errors) < MAX_BLOCKS, "Too many native settlement blocks")
        ck.require(len(match.group()) <= MAX_BLOCK_BYTES, "Settlement block exceeds scan budget")
        try:
            node = ET.fromstring(match.group())
            records.append(settlement_record(node,catalog))
        except (ET.ParseError, ValueError, TypeError) as ex:
            errors.append(dict(offset=match.start(), reason=str(ex)))
    ck.require(records, "No complete readable settlement records")
    return dict(name=path.name, sha256=hashlib.sha256(raw).hexdigest(),
                readableSettlements=records, unreadableBlocks=errors,
                # Count the raw opening tags too: fragmented/unmatched records must stay visible.
                openingTags=len(re.findall(rb"<settlement\b",raw)))


def inspect_map_exact(path, catalog):
    """Read the entire map-object XML through the HPFS directory, not byte scanning."""
    meta, _, objects = native_maps.read_map(path)
    nodes = objects.findall("settlement")
    records, errors = [], []
    for node in nodes:
        try:
            records.append(settlement_record(node, catalog))
        except (ValueError, TypeError) as ex:
            errors.append(dict(id=node.get("id"), reason=str(ex)))
    return dict(name=path.name, sha256=meta["sourceSha256"], mapId=meta["mapId"],
                method="hpfs-sector-reader", readableSettlements=records,
                unreadableBlocks=errors, openingTags=len(nodes))



def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True, help="Local original installation containing data.pak and assets.pak")
    parser.add_argument("--map", type=Path, action="append", required=True, help="Original skirmish BFHP; repeat for more maps")
    parser.add_argument("--output", type=Path, required=True, help="Local reference JSON (not a distributable game asset)")
    parser.add_argument("--raw-scan", action="store_true", help="Historical fragment scanner; not complete")
    args = parser.parse_args()
    catalog = class_catalog(ck.Pack(args.source/"data.pak"),ck.Pack(args.source/"assets.pak"))
    inspect = inspect_map if args.raw_scan else inspect_map_exact
    report = dict(schema=1, coordinateSpace="native-map-units", classes=list(catalog.values()),
                  maps=[inspect(path,catalog) for path in args.map])
    args.output.parent.mkdir(parents=True,exist_ok=True)
    with args.output.open("x",encoding="utf-8") as stream:
        json.dump(report,stream,indent=2)
    print(f"Inspected {len(report['maps'])} maps and {len(catalog)} native fortification classes.")


if __name__ == "__main__":
    main()
