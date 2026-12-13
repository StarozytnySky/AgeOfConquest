#!/usr/bin/env python3
"""Audit original fortification footprints, terrain grids and scenario declarations.

This is evidence for later dynamic navigation and light calibration, not a
runtime collision overlay. No original binary assets are written.
"""
import argparse
from collections import Counter
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET


def load_module(name, filename):
    """Load a sibling tool with an explicit module name."""
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(filename))
    module = importlib.util.module_from_spec(spec)
    sys.modules[name] = module
    spec.loader.exec_module(module)
    return module


maps = load_module("ck_footprint_maps", "prepare-ck-maps.py")
ck = load_module("ck_footprint_art", "import-ck-art.py")
CLASS_PATTERN = re.compile(r"(ggate[0-7]|[gr]walls[0-7]|rwalll0[0-7]|[gr]tower0[12])")
SEASONS = ("spring", "autumn", "winter")


def mask_summary(raw):
    """Summarize the observed 128-square, low-bit-first DIRG footprint lattice."""
    values = maps.grid_samples(raw, "Terrain.pass.grid", 2048, 2048)
    points = [(i % 128 - 64, i // 128 - 64) for i, bit in enumerate(values) if bit]
    if not points:
        raise ValueError("Empty fortification footprint")
    return points, dict(sha256=hashlib.sha256(raw).hexdigest(),
                        step=16, columns=128, rows=128, blocked=len(points),
                        centered_bounds=[min(x for x, y in points), min(y for x, y in points),
                                         max(x for x, y in points), max(y for x, y in points)])


def compare_centered_mask(points, raw, width, height, x, y):
    """Measure overlap under nine centered-origin hypotheses, without asserting placement."""
    stride, rows = width // 16, height // 16
    values = list(maps.grid_samples(raw, "Terrain.pass.grid", width, height))
    best = None
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            cx, cy = x // 16 + dx, y // 16 + dy
            in_bounds = [(cx + px, cy + py) for px, py in points
                         if 0 <= cx + px < stride and 0 <= cy + py < rows]
            overlap = sum(values[yy * stride + xx] for xx, yy in in_bounds)
            candidate = dict(dx=dx, dy=dy, in_bounds=len(in_bounds), overlap=overlap)
            if best is None or overlap > best["overlap"]:
                best = candidate
    return best


def inspect(source):
    """Resolve source declarations and audit every supplied single-map strategic scenario."""
    data, assets = ck.Pack(source / "data.pak"), ck.Pack(source / "assets.pak")
    classes, points_by_class = {}, {}
    for entry in sorted(data.entries):
        if not entry.startswith("CLASSES\\") or not entry.endswith(".SC.XML"):
            continue
        node = ET.fromstring(data.read(entry))
        cls = node.get("id", "").lower()
        if not CLASS_PATTERN.fullmatch(cls):
            continue
        seasonal = {}
        for season in SEASONS:
            entity = node.get("entity_" + season) or node.get("entity")
            ck.require(entity and entity.lower().startswith("assets/"), "Missing fortification entity")
            key = ck.canonical(entity[7:])
            definition = ET.fromstring(assets.read(key))
            filename = definition.get("pass_file")
            ck.require(filename and "/" not in filename and "\\" not in filename, "Invalid footprint filename")
            path = key.rsplit("\\", 1)[0] + "\\" + filename.upper()
            points, summary = mask_summary(assets.read(path))
            summary.update(entry=path, entity=key,
                           type10_count=sum(p.get("type") == "10" for p in definition.findall("./points/point")))
            seasonal[season] = summary
            if season == "spring":
                points_by_class[cls] = points
        ck.require(cls not in classes, "Duplicate fortification class")
        classes[cls] = dict(seasons=seasonal,
                            same_mask=len({s["sha256"] for s in seasonal.values()}) == 1)
    ck.require(len(classes) == 36, "Expected 32 wall/gate and four tower classes")
    records, terrain, light, transition = [], Counter(), Counter(), Counter()
    for path in sorted((source / "Scenarios").iterdir()):
        if path.suffix.lower() != ".bfhp":
            continue
        info, payloads, objects = maps.read_map(path)
        w, h = info["width"], info["height"]
        histograms = {}
        for key, counts in (("Terrain.terrain.grid", terrain), ("Terrain.light.grid", light),
                            ("Terrain.trans.grid", transition)):
            histogram = Counter(maps.grid_samples(payloads[key], key, w, h))
            counts.update(histogram)
            histograms[key] = dict(sorted(histogram.items()))
        game = ET.fromstring(payloads["game.xml"]).find("properties")
        row = dict(name=info["name"], sha256=info["sourceSha256"], histograms=histograms,
                   scenario={k: game.get(k) for k in ("victory_condition", "victory_threshold", "start_player", "single_only")},
                   human_slots=info["humanSlots"], ai_slots=info["aiSlots"])
        if info["name"].startswith("Riverside"):
            row["gate_overlap"] = []
            for obj in objects.iter("scriptobj"):
                cls = obj.get("class", "").lower()
                if cls.startswith(("ggate", "rwalll")):
                    points = points_by_class[cls]
                    row["gate_overlap"].append(dict(id=int(obj.get("num")), cls=cls, mask_bits=len(points),
                        best=compare_centered_mask(points, payloads["Terrain.pass.grid"], w, h,
                                                   int(obj.get("x")), int(obj.get("y")))))
        records.append(row)
    return dict(schema=1, map_count=len(records), classes=classes, terrain=dict(sorted(terrain.items())),
                light=dict(sorted(light.items())), transition=dict(sorted(transition.items())), maps=records,
                limitations=["Centered footprint placement is a hypothesis, not a native transform.",
                             "Map pass bits are not established as the complete dynamic obstacle layer.",
                             "Light equation, gate panel rasterization and scenario execution remain unresolved."])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    report = inspect(args.source)
    with args.output.open("x", encoding="utf-8") as output:
        json.dump(report, output, indent=2)
        output.write("\n")
    print(f"Audited {len(report['classes'])} fortification classes and {report['map_count']} maps.")


if __name__ == "__main__":
    main()
