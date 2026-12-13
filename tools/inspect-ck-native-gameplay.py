#!/usr/bin/env python3
"""Audit authored settlement inventory and collision at capture anchors; no runtime parity claim."""
import argparse
from collections import Counter
import hashlib
import importlib.util
import json
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location("gameplay_layout", Path(__file__).with_name("inspect-ck-native-layout-preview.py"))
layout = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = layout
spec.loader.exec_module(layout)
maps = layout.backlog.admission.source.footprints.maps
ECONOMIC = {"gtownhall", "rtownhall", "gvillage", "rvillage", "goutpost", "routpost"} | {
    f"{nation}shipyard{i}" for nation in ("g", "r") for i in range(1, 5)
}


def sample(raw, header, x, y):
    """Read one low-bit-first sample without decoding the entire map."""
    if not (0 <= x < header["columns"] * header["step"] and 0 <= y < header["rows"] * header["step"]):
        raise ValueError("Source point outside grid")
    index = (y // header["step"]) * header["columns"] + x // header["step"]
    bit = index * header["bits"]
    return (raw[20 + bit // 8] >> (bit % 8)) & ((1 << header["bits"]) - 1)


def inventory(settlement):
    """Return exact authored stock/capacity pairs; missing values are not defaulted."""
    result = {}
    for key, limit in (("population", 1000000), ("gold", 100000), ("food", 100000)):
        raw, maximum = settlement.get(key), settlement.get("max" + key)
        stock = int(raw) if raw is not None else None
        capacity = int(maximum) if maximum is not None else None
        if stock is not None and not 0 <= stock <= limit:
            raise ValueError("Invalid source stock")
        if capacity is not None and not (stock or 0) <= capacity <= limit:
            raise ValueError("Invalid source capacity")
        result[key] = [stock, capacity]
    return result


def inspect(root):
    data = layout.backlog.admission.source.footprints.ck.Pack(root / "data.pak")
    scripts = {k: hashlib.sha256(data.read(k)).hexdigest() for k in (
        "SUBAI\\UNIT_CAPTURE.VS", "SUBAI\\TOWNHALL_ADDPOP.VS", "SUBAI\\PEASANT_ENTER.VS",
        "AI\\ES_VILLAGE.VS", "AI\\ESH_BUILDARMY.VS")}
    rows = []
    for path in sorted((root / "Scenarios").iterdir()):
        if path.suffix.lower() != ".bfhp":
            continue
        info, payloads, objects = maps.read_map(path)
        width, height = info["width"], info["height"]
        ph = maps.grid_header(payloads["Terrain.pass.grid"], "Terrain.pass.grid", width, height)
        th = maps.grid_header(payloads["Terrain.terrain.grid"], "Terrain.terrain.grid", width, height)
        def blocked(x, y):
            return sample(payloads["Terrain.pass.grid"], ph, x, y) != 0 or sample(payloads["Terrain.terrain.grid"], th, x, y) in (12, 13)
        counts = Counter()
        capacities = Counter()
        for site in objects.findall("settlement"):
            cls = site.get("classoffirstbuilding", "").lower()
            if cls not in ECONOMIC:
                continue
            values = inventory(site)
            counts["economic_sites"] += 1
            if all(None not in pair for pair in values.values()):
                counts["complete_inventory"] += 1
            capacities[str(values["population"][1])] += 1
            anchors = [o for o in site.iter("scriptobj") if o.get("class", "").lower() == cls]
            if len(anchors) != 1:
                counts["ambiguous_anchors"] += 1
                continue
            x, y = int(anchors[0].get("x")), int(anchors[0].get("y"))
            if not (0 <= x < width and 0 <= y < height):
                counts["out_of_bounds_anchors"] += 1
                continue
            if blocked(x, y):
                counts["blocked_anchor"] += 1
                # Same 250-source-unit search radius; this proves geometry only, not connectivity.
                step = ph["step"]
                free = any((cx*step+step//2-x)**2+(cy*step+step//2-y)**2 <= 250**2
                           and not blocked(cx*step+step//2, cy*step+step//2)
                           for cy in range(max(0,(y-250)//step), min(ph["rows"],(y+250)//step+1))
                           for cx in range(max(0,(x-250)//step), min(ph["columns"],(x+250)//step+1)))
                counts["blocked_with_free_approach" if free else "blocked_without_free_approach"] += 1
        props = ET.fromstring(payloads["game.xml"]).find("properties").attrib
        players = [ET.fromstring(payloads[f"player{i}.xml"]) for i in range(16)]
        review = layout.review_layout(props, players, objects, width, height, teams=True, layout=True, victory=True)
        rows.append(dict(name=info["name"], filename=path.name, source_sha256=info["sourceSha256"],
                         counts=dict(counts), population_capacities=dict(capacities), preview=review))
    totals = Counter()
    capacities = Counter()
    for row in rows:
        totals.update(row["counts"])
        capacities.update(row["population_capacities"])
    return dict(schema=1, map_count=len(rows), totals=dict(totals), population_capacities=dict(capacities),
                opt_in_candidates=sum(row["preview"]["compatible"] for row in rows), scripts=scripts, maps=rows,
                limitations=["The pass/terrain interpretation and capture approach are provisional; no route or Unity execution proven.",
                             "Natural growth uses the authored capacity as a target; explicit population addition remains unchanged.",
                             "Unmapped computer armies, human-only maps, source AI and static collision ownership remain unresolved."])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    args.output.write_text(json.dumps(inspect(args.source), indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
