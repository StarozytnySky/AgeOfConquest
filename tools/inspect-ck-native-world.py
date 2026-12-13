#!/usr/bin/env python3
"""Audit native assembly inputs and diagnostic navigation, without distributing original assets."""
import argparse
import collections
import importlib.util
import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

SPEC = importlib.util.spec_from_file_location("native_assembly_topology", Path(__file__).with_name("inspect-ck-settlements.py"))
topology = importlib.util.module_from_spec(SPEC)
sys.modules[SPEC.name] = topology
SPEC.loader.exec_module(topology)
maps = topology.native_maps


def coarse_navigation(pass_raw, terrain_raw, width, height):
    """Count conservative 128-source-unit cells; bit 1 and terrain IDs 12/13 block land."""
    maps.grid_header(pass_raw, "Terrain.pass.grid", width, height)
    maps.grid_header(terrain_raw, "Terrain.terrain.grid", width, height)
    maps.require(width % 128 == 0 and height % 128 == 0, "Unaligned diagnostic navigation")
    pass_data, terrain = pass_raw[20:], terrain_raw[20:]
    stride = width // 128
    blocked, water, both, fine_blocked = 0, 0, 0, 0
    for cy in range(height // 128):
        for cx in range(stride):
            obstacle = any(pass_data[(cy * 8 + row) * stride + cx] != 0 for row in range(8))
            wet = False
            for row in range(2):
                value = terrain[(cy * 2 + row) * stride + cx]
                wet |= (value & 15) in (12, 13) or (value >> 4) in (12, 13)
                water_bits = (15 if (value & 15) in (12, 13) else 0) | (240 if (value >> 4) in (12, 13) else 0)
                for sub in range(4):
                    bits = pass_data[(cy * 8 + row * 4 + sub) * stride + cx] | water_bits
                    fine_blocked += bin(bits).count("1")
            blocked += obstacle
            water += wet
            both += obstacle and wet
    cells = stride * (height // 128)
    return dict(cells=cells, passBlocked=blocked, water=water, both=both,
                blocked=blocked + water - both, clear=cells - blocked - water + both,
                fineCells=cells * 64, fineBlocked=fine_blocked, fineClear=cells * 64 - fine_blocked)


def runtime_offsets(code):
    """Read the fixed numerical offset table for comparison to original class/entity points."""
    pattern = r'case "([^"]+)": first = new Position\((-?\d+), (-?\d+)\); second = new Position\((-?\d+), (-?\d+)\); return true;'
    rows = re.findall(pattern, code)
    result = {name: [[int(x), int(y)], [int(xx), int(yy)]] for name, x, y, xx, yy in rows}
    maps.require(len(rows) == len(result) == 32, "Unexpected runtime fortification table")
    return result


def inspect(pack, source):
    """Verify all 25 payloads per map, original numeric offsets and authored geometry."""
    catalog = maps.verify(pack)
    definitions = topology.class_catalog(topology.ck.Pack(source / "data.pak"), topology.ck.Pack(source / "assets.pak"))
    offsets = {name: entry["points"] for name, entry in definitions.items() if entry["kind"] in ("wall", "gate")}
    assembly_code = (Path(__file__).resolve().parents[1] / "Assets/Game/Simulation/NativeWorldAssembly.cs").read_text(encoding="utf-8")
    maps.require(runtime_offsets(assembly_code) == offsets, "Runtime fortification offsets differ from original")
    classify = assembly_code.split("public static NativeObjectRole Classify", 1)[1].split("public static bool TryWallOffsets", 1)[0]
    known = set(re.findall(r'case "([^"]+)"', classify)) | set(offsets)
    unit_code = (Path(__file__).resolve().parents[1] / "Assets/Game/Simulation/ClassicUnitCatalog.cs").read_text(encoding="utf-8")
    enum_body = re.search(r'enum ClassicUnitClass\s*\{([^}]+)\}', unit_code).group(1)
    known.update(v.split("=")[0].strip().lower() for v in enum_body.split(","))
    known.discard("legacy")
    reports = []
    total = collections.Counter()
    all_classes = set()
    unknown_classes = collections.Counter()
    for entry in catalog:
        folder = pack / entry["id"]
        root = ET.parse(folder / "map.obj.xml").getroot()
        native_objects = list(root.iter("scriptobj"))
        settlements = root.findall("settlement")
        class_counts = collections.Counter(obj.get("class") for obj in native_objects)
        all_classes.update(name.lower() for name in class_counts)
        unknown = {name: count for name, count in class_counts.items() if name.lower() not in known}
        unknown_classes.update(unknown)
        unique_anchors = sum(sum(obj.get("class").lower() == (settlement.get("classoffirstbuilding") or "").lower()
                                 for obj in settlement.iter("scriptobj")) == 1 for settlement in settlements)
        exact, joint_count, ambiguous, missing = 0, 0, 0, 0
        for settlement in settlements:
            towers = collections.Counter((int(obj.get("x")), int(obj.get("y")))
                                         for obj in settlement.iter("scriptobj")
                                         if obj.get("class").lower() in definitions and definitions[obj.get("class").lower()]["kind"] == "tower")
            for obj in settlement.iter("scriptobj"):
                for dx, dy in offsets.get(obj.get("class").lower(), []):
                    count = towers[(int(obj.get("x")) + dx, int(obj.get("y")) + dy)]
                    joint_count += 1
                    exact += count == 1
                    ambiguous += count > 1
                    missing += count == 0
        grouped_ids = {int(obj.get("num")) for settlement in settlements for obj in settlement.iter("scriptobj")}
        standalone = sum(len(offsets.get(obj.get("class").lower(), [])) for obj in native_objects if int(obj.get("num")) not in grouped_ids)
        joint_count += standalone
        missing += standalone
        width, height = entry["width"], entry["height"]
        inactive_outside = [p["id"] for p in entry["players"] if not (0 <= p["x"] <= width and 0 <= p["y"] <= height)]
        maps.require(not any(p["id"] in inactive_outside and p["id"] < 8 and p["control"] in ("Human", "Both")
                             for p in entry["players"]), "Selectable player outside map")
        for obj in native_objects:
            for field in ("dir.x", "dir.y", "healthperc", "destination_set"):
                if field in obj.attrib:
                    int(obj.get(field))
        for settlement in settlements:
            for field in ("player", "population", "food", "gold", "maxpopulation", "maxfood", "maxgold"):
                if field in settlement.attrib:
                    int(settlement.get(field))
        nav = coarse_navigation((folder / "Terrain.pass.grid").read_bytes(),
                                (folder / "Terrain.terrain.grid").read_bytes(), width, height)
        counts = dict(objects=len(native_objects), unclassifiedObjects=sum(unknown.values()), settlements=len(settlements), uniqueAnchors=unique_anchors,
                      joints=joint_count, exactJoints=exact, ambiguousJoints=ambiguous, missingJoints=missing,
                      sourcePlayers=len(entry["players"]), inactiveOffMapSlots=len(inactive_outside),
                      navigationCells=nav["cells"], navigationBlocked=nav["blocked"],
                      fineNavigationCells=nav["fineCells"], fineNavigationBlocked=nav["fineBlocked"])
        total.update(counts)
        reports.append(dict(name=entry["name"], id=entry["id"], sourceSha256=entry["sourceSha256"],
                            counts=counts, classes=dict(class_counts), navigation=nav, inactiveOffMapSlots=inactive_outside))
    return dict(schema=1, mapCount=len(reports), runtimeFortificationClasses=len(offsets),
                totals=dict(total), distinctSourceClasses=len(all_classes), unclassifiedClasses=dict(unknown_classes), maps=reports,
                limitations=["Independent Python source audit, not an execution of C# or Unity.",
                             "64 source units = 1000 mm is a diagnostic scale, not native calibration.",
                             "Conservative navigation is not dynamic native pathfinding; owner codes remain unmapped.",
                             "Static class recognition is not runtime behavior or sprite coverage.",
                             "No native Match or scenario script execution is enabled."])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--pack", type=Path, required=True)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    report = inspect(args.pack, args.source)
    with args.output.open("x", encoding="utf-8") as stream:
        json.dump(report, stream, indent=2)
        stream.write("\n")
    print(f"Audited {report['mapCount']} authored worlds and {report['runtimeFortificationClasses']} original wall/gate classes.")


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, KeyError, TypeError, ET.ParseError) as error:
        raise SystemExit(f"Native assembly audit failed: {error}")
