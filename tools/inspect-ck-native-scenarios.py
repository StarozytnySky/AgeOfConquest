#!/usr/bin/env python3
"""Audit original strategic starts and gate masks without mutating map pass bits."""
import argparse
import base64
from collections import Counter
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location(
    "ck_scenario_footprints", Path(__file__).with_name("inspect-ck-native-footprints.py"))
footprints = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = footprints
spec.loader.exec_module(footprints)


def source_digest(raw):
    """Return a reproducible digest without redistributing the original resource."""
    return hashlib.sha256(raw).hexdigest()


def scenario_starts(properties, players, objects):
    """Report source slots and owner+1 home candidates; never assign an ambiguous home."""
    halls = {}
    for settlement in objects.findall("settlement"):
        if settlement.get("classoffirstbuilding", "").lower() not in ("gtownhall", "rtownhall"):
            continue
        owner = int(settlement.get("player", "-1"))
        halls.setdefault(owner, []).append(settlement)
    slots = []
    for player in players:
        pid = int(player.get("id"))
        if pid >= 8 or player.get("control") not in ("Human", "Both"):
            continue
        candidates = halls.get(pid + 1, [])
        nation = player.get("race")
        matches = [s for s in candidates if
                   s.get("classoffirstbuilding", "").lower() ==
                   {"Roman": "rtownhall", "Gaul": "gtownhall"}.get(nation)]
        slots.append(dict(slot=pid, owner_candidate=pid+1, race=nation,
                          control=player.get("control"), start=[int(player.get("startx")), int(player.get("starty"))],
                          difficulty=player.get("difficulty"), allied=player.get("allied"),
                          bonus=player.get("bonus"), ai=player.get("AI"),
                          home_candidates=[int(s.get("id")) for s in candidates],
                          matching_race_candidates=[int(s.get("id")) for s in matches]))
    return dict(victory=properties.get("victory_condition"), threshold=properties.get("victory_threshold"),
                start_player=properties.get("start_player"), single_only=properties.get("single_only"),
                slots=slots, other_hall_owners=sorted(set(halls)-{s["owner_candidate"] for s in slots}))


def orient(x, y, orientation):
    """Apply one of eight explicit lattice orientation hypotheses."""
    if not 0 <= orientation < 8:
        raise ValueError("Invalid orientation")
    if orientation & 4:
        x, y = y, x
    return (-x if orientation & 1 else x, -y if orientation & 2 else y)


def best_overlap(points, raw, width, height, x, y):
    """Compare centered mask hypotheses, not a reconstruction of native collision ownership."""
    columns, rows = width // 16, height // 16
    footprints.maps.grid_header(raw, "Terrain.pass.grid", width, height)
    payload = raw[20:]
    candidates = []
    for orientation in range(8):
        oriented = [orient(px, py, orientation) for px, py in points]
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                cx, cy = x // 16 + dx, y // 16 + dy
                indexes = [(cy+py)*columns+cx+px for px,py in oriented
                           if 0 <= cx+px < columns and 0 <= cy+py < rows]
                overlap = sum((payload[i >> 3] >> (i & 7)) & 1 for i in indexes)
                candidates.append(dict(orientation=orientation, dx=dx, dy=dy,
                                       in_bounds=len(indexes), overlap=overlap))
    best = max(candidates, key=lambda row: row["overlap"])
    return dict(best=best, ties=sum(c["overlap"] == best["overlap"] for c in candidates),
                hypotheses=len(candidates))


def fixed_cells(points, width, height, x, y):
    """Project the measured Y-flip/nearest-cell hypothesis into source row-major indices."""
    columns, rows = width // 16, height // 16
    cx, cy = (x + 7) // 16, (y + 7) // 16
    return [(cy-py)*columns+cx+px for px,py in points
            if 0 <= cx+px < columns and 0 <= cy-py < rows]


def fixed_overlap(points, raw, width, height, x, y):
    """Count map bits under the candidate without inferring which object owns them."""
    cells = fixed_cells(points, width, height, x, y)
    return len(cells), sum((raw[20+(i >> 3)] >> (i & 7)) & 1 for i in cells)


def inspect(source, pack_path=None):
    """Audit supplied strategic maps, native rules and actual gate point declarations."""
    data = footprints.ck.Pack(source / "data.pak")
    assets = footprints.ck.Pack(source / "assets.pak")
    rules = {}
    for name in ("SUBAI\\GATE_IDLE.VS", "SUBAI\\GATE_OPEN.VS", "SUBAI\\GATE_CLOSE.VS",
                 "SUBAI\\GATE_OPEN_PERMANENT.VS", "SUBAI\\GATE_CLOSE_PERMANENT.VS",
                 "GAMESCRIPTS\\1 ELIMINATION.VS", "VXCONST.INI"):
        raw = data.read(name)
        rules[name] = source_digest(raw)
    constants = data.read("VXCONST.INI").decode("latin1")
    timeout = int(re.search(r"(?mi)^EliminationTimeout\s*=\s*(\d+)", constants).group(1))
    idle = data.read("SUBAI\\GATE_IDLE.VS").decode("latin1")
    look = int(re.search(r"\.LookAround\((\d+)\)", idle).group(1))
    interval = int(re.findall(r"Sleep\((\d+)\)", idle)[-1])
    override = {}
    for action in ("OPEN", "CLOSE"):
        script = data.read("SUBAI\\GATE_" + action + ".VS").decode("latin1")
        override[action.lower()] = int(re.search(r"Sleep\((\d+)\)", script).group(1))
    gates, masks, pack_entries = {}, {}, []
    for entry in sorted(data.entries):
        if not entry.startswith("CLASSES\\") or not entry.endswith(".SC.XML"):
            continue
        node = ET.fromstring(data.read(entry))
        cls = node.get("id", "").lower()
        if not footprints.CLASS_PATTERN.fullmatch(cls):
            continue
        seasons = {}
        for season in footprints.SEASONS:
            key = footprints.ck.canonical((node.get("entity_"+season) or node.get("entity"))[7:])
            definition = ET.fromstring(assets.read(key))
            filename = definition.get("pass_file")
            footprints.ck.require(filename and "/" not in filename and "\\" not in filename, "Invalid footprint filename")
            path = key.rsplit("\\", 1)[0] + "\\" + filename.upper()
            raw = assets.read(path)
            points, summary = footprints.mask_summary(raw)
            type10 = [[int(p.get("idx")), int(p.get("x")), int(p.get("y"))]
                      for p in definition.findall("./points/point") if p.get("type") == "10"]
            seasons[season] = dict(mask=summary["sha256"], bits=len(points), type10=type10)
            if season == "spring":
                masks[cls] = points
                pack_entries.append(dict(className=cls, sha256=summary["sha256"],
                                         data=base64.b64encode(raw).decode("ascii")))
        if len({s["mask"] for s in seasons.values()}) != 1:
            raise ValueError("Season-specific footprint requires a new pack schema")
        if re.fullmatch(r"ggate[0-7]|rwalll0[0-7]", cls):
            gates[cls] = dict(seasons=seasons, same_points=all(
                row["type10"] == seasons["spring"]["type10"] for row in seasons.values()))
    if len(gates) != 16 or len(masks) != 36:
        raise ValueError("Expected 16 native gate and 36 fortification classes")
    scenarios, riverside, totals = [], [], Counter()
    coverage = {kind: Counter() for kind in ("wall", "gate", "tower")}
    for path in sorted((source / "Scenarios").iterdir()):
        if path.suffix.lower() != ".bfhp":
            continue
        info, payloads, objects = footprints.maps.read_map(path)
        properties = ET.fromstring(payloads["game.xml"]).find("properties")
        players = [ET.fromstring(payloads[f"player{i}.xml"]) for i in range(16)]
        row = scenario_starts(properties, players, objects)
        row.update(name=info["name"], sha256=info["sourceSha256"])
        scenarios.append(row)
        totals["slots"] += len(row["slots"])
        totals["unique_owner_home"] += sum(len(s["home_candidates"]) == 1 for s in row["slots"])
        totals["unique_matching_race_home"] += sum(len(s["home_candidates"]) == 1 and
                len(s["matching_race_candidates"]) == 1 for s in row["slots"])
        totals["human_only_slots"] += sum(s["control"] == "Human" for s in row["slots"])
        map_coverage = {kind: Counter() for kind in coverage}
        for obj in objects.iter("scriptobj"):
            cls = obj.get("class", "").lower()
            if cls not in masks:
                continue
            points = masks[cls]
            x,y = int(obj.get("x")),int(obj.get("y"))
            kind = "gate" if cls in gates else "tower" if "tower" in cls else "wall"
            in_bounds, overlap = fixed_overlap(points, payloads["Terrain.pass.grid"],
                                                info["width"],info["height"],x,y)
            sample = dict(objects=1, mask_bits=len(points), in_bounds=in_bounds,
                          overlap=overlap, exact=int(overlap == len(points)))
            coverage[kind].update(sample)
            map_coverage[kind].update(sample)
            if path.stem.lower() == "riverside" and cls in gates:
                comparison = best_overlap(points, payloads["Terrain.pass.grid"], info["width"], info["height"],x,y)
                riverside.append(dict(id=int(obj.get("num")), cls=cls, mask_bits=len(points), **comparison))
        row["candidate_coverage"] = {k:dict(v) for k,v in map_coverage.items()}
    if pack_path is not None:
        with pack_path.open("x", encoding="utf-8") as output:
            json.dump(dict(schema=1, entries=pack_entries), output, separators=(",",":"))
            output.write("\n")
    return dict(schema=1, map_count=len(scenarios), totals=dict(totals), rule_hashes=rules,
                observed_rules=dict(elimination_timeout_seconds=timeout, gate_look_source_units=look,
                                    gate_idle_interval_ms=interval, gate_override_ms=override),
                gate_classes=gates, scenarios=scenarios, riverside_gate_hypotheses=riverside,
                fixed_candidate=dict(orientation="invert local Y; nearest source cell, ties down",
                    coverage={k:dict(v) for k,v in coverage.items()}),
                limitations=["Owner candidate is slot+1, not a universal mapping.",
                             "72 orientation/origin hypotheses per gate do not establish native placement.",
                             "Static map bits and source gate points are not a proven dynamic panel mask.",
                             "No Unity/native runtime was executed."])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--footprint-pack", type=Path, help="Optional local-only raw mask pack")
    # Parse after all options are declared.
    args = parser.parse_args()
    report = inspect(args.source, args.footprint_pack)
    with args.output.open("x", encoding="utf-8") as output:
        json.dump(report, output, indent=2)
        output.write("\n")
    print(f"Audited {report['map_count']} scenarios and {len(report['gate_classes'])} gate classes.")


if __name__ == "__main__":
    main()
