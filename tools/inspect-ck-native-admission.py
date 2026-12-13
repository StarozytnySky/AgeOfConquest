#!/usr/bin/env python3
"""Audit local elimination preview compatibility without executing original scripts."""
import argparse
from collections import Counter
import hashlib
import importlib.util
import json
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location(
    "admission_source", Path(__file__).with_name("inspect-ck-native-scenarios.py"))
source = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = source
spec.loader.exec_module(source)


def review(properties, players, objects, width, height):
    """Apply the conservative local-preview policy; return every independent blocker."""
    blockers = set()
    required = {"victory_condition": "1 Elimination", "victory_threshold": "0",
                "season": "spring", "start_map": "1", "single_only": "0", "user_interface": "0"}
    for key, value in required.items():
        if properties.get(key) != value:
            blockers.add("game:" + key)
    if properties.get("start_player") not in ("0", "1"):
        blockers.add("game:start_player")
    slots = [player for player in players if int(player.get("id")) < 8 and
             player.get("control") in ("Both", "Human")]
    owners = {int(player.get("id")) + 1 for player in slots}
    settlements = objects.findall("settlement")
    halls = ("gtownhall", "rtownhall")
    for index, player in enumerate(slots):
        pid = int(player.get("id"))
        if player.get("control") != "Both" or pid != index:
            blockers.add("player:control_or_slot")
        race = {"Roman": "rtownhall", "Gaul": "gtownhall"}.get(player.get("race"))
        if race is None:
            blockers.add("player:race")
        for key, value in {"allied": "0", "bonus": "-1", "AI": "", "difficulty": "3"}.items():
            if player.get(key) != value:
                blockers.add("player:" + key)
        if player.get("relations") != "0"*(pid*8+6) + "35" + "0"*(120-pid*8):
            blockers.add("player:relations")
        if not (0 <= int(player.get("startx")) < width and 0 <= int(player.get("starty")) < height):
            blockers.add("player:start")
        homes = [site for site in settlements if site.get("player") == str(pid+1) and
                 site.get("classoffirstbuilding", "").lower() in halls]
        if len(homes) != 1 or homes[0].get("classoffirstbuilding", "").lower() != race:
            blockers.add("home:missing_ambiguous_or_race")
    if len(slots) < 2:
        blockers.add("player:count")
    for element in list(settlements) + list(objects.iter("scriptobj")):
        owner = element.get("player")
        if owner is not None and int(owner) not in owners | {15, 16}:
            blockers.add("owner:unmapped")
    for site in settlements:
        cls = site.get("classoffirstbuilding", "").lower()
        if cls in halls + ("gvillage", "rvillage", "goutpost", "routpost") or cls.startswith(("gshipyard", "rshipyard")):
            anchors = [obj for obj in site.iter("scriptobj") if obj.get("class", "").lower() == cls]
            if len(anchors) != 1:
                blockers.add("settlement:anchor")
            if any(int(site.get(key, "0")) < 0 for key in ("population", "food", "gold")):
                blockers.add("settlement:negative_inventory")
    return dict(slots=len(slots), compatible_metadata=not blockers, blockers=sorted(blockers),
                source_objects=sum(1 for _ in objects.iter("scriptobj")),
                source_settlements=len(settlements))


def inspect(root):
    """Review all source maps and hash the actual recruitment scripts for provenance."""
    rows = []
    data = source.footprints.ck.Pack(root / "data.pak")
    scripts = {}
    for name in ("SUBAI\\BARRACK_TRAIN.VS", "SUBAI\\ARENA_HIREHERO.VS", "SUBAI\\VILLAGE_TRAINPEASANT.VS"):
        raw = data.read(name)
        scripts[name] = dict(sha256=hashlib.sha256(raw).hexdigest(),
                             calls_exit=b"GetExitPoint" in raw,
                             adds_unit=b".settlement.AddUnit(newunit)" in raw)
    for path in sorted((root / "Scenarios").iterdir()):
        if path.suffix.lower() != ".bfhp":
            continue
        info, payloads, objects = source.footprints.maps.read_map(path)
        props = ET.fromstring(payloads["game.xml"]).find("properties").attrib
        players = [ET.fromstring(payloads[f"player{i}.xml"]) for i in range(16)]
        result = review(props, players, objects, info["width"], info["height"])
        result.update(name=info["name"], filename=path.name, sha256=info["sourceSha256"],
                      source_class_counts=dict(sorted(Counter(x.get("class") for x in objects.iter("scriptobj")).items())))
        rows.append(result)
    return dict(schema=1, map_count=len(rows), compatible_metadata=sum(r["compatible_metadata"] for r in rows),
                scripts=scripts, maps=rows, limitations=[
                    "Metadata compatibility does not prove script execution, object binding, AI or runtime parity.",
                    "Metadata-compatible maps are eligible for separately labeled development previews, not full native matches.",
                    "Original static pass bits are never cleared."])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    report = inspect(args.source)
    with args.output.open("x", encoding="utf-8") as file:
        json.dump(report, file, indent=2)
        file.write("\n")


if __name__ == "__main__":
    main()
