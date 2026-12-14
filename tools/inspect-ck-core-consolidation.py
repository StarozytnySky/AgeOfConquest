#!/usr/bin/env python3
"""Audit original player colors, cursor declarations and building animation evidence."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location("core_ck_pack", Path(__file__).with_name("import-ck-art.py"))
ck = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = ck
spec.loader.exec_module(ck)


def player_colors(raw):
    """Read the exact RGB values in the PlayerColors section, in numeric slot order."""
    section = re.search(r"^\[PlayerColors\]\s*\n(.*?)(?=^\[|\Z)", raw.decode("cp1252"), re.M | re.S)
    if not section:
        raise ValueError("Missing PlayerColors")
    values = {}
    for line in section.group(1).splitlines():
        line = line.split(";", 1)[0].strip()
        if not line:
            continue
        match = re.fullmatch(r"id(\d+)\s*=\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)", line)
        if not match:
            raise ValueError("Invalid PlayerColors record")
        slot, *rgb = map(int, match.groups())
        if slot in values or any(c > 255 for c in rgb):
            raise ValueError("Invalid or duplicate color")
        values[slot] = rgb
    if set(values) != set(range(1, 14)):
        raise ValueError("Expected 13 source color slots")
    return [values[i] for i in range(1, 14)]


def entity_record(raw):
    """Distinguish declared timelines from alternate image rows and static building layers."""
    root = ET.fromstring(raw)
    if root.tag != "entity":
        raise ValueError("Expected building entity")
    return dict(animations=[dict(node.attrib) for node in root.findall("anims/anim")],
                multirow_images=[dict(node.attrib) for node in root.findall("images/image")
                                 if int(node.get("rows", "1")) > 1 or int(node.get("columns", "1")) > 1],
                body_layers=sum(1 for node in root.findall("images/image") if node.get("drawmode") != "shadow"))


def cursor_roles(raw):
    """Keep resource identifiers as declarations, not claimed mappings to standalone CUR files."""
    root = ET.fromstring(raw)
    if root.tag != "cursors":
        raise ValueError("Expected cursor declarations")
    return [dict(node.attrib) for node in root.findall("cursor")]


# Stable managed class names intentionally differ from a few source class IDs.
SELECTION_ALIASES = {"RHastatus":"RSwordsman", "RPrinciple":"RSpearman",
                     "RScout":"RHorseman", "RPraetorian":"RPretorian", "Wagon":"Trader"}


def inherited_properties(pack, name, seen=()):
    """Follow class inheritance from the source records, with cycle rejection."""
    key = "CLASSES\\" + name.upper() + ".SC.XML"
    if key in seen:
        raise ValueError("Class inheritance cycle")
    raw = pack.read(key)
    root = ET.fromstring(raw)
    parent = root.get("parent")
    props, chain = inherited_properties(pack, parent, seen+(key,)) if parent else ({}, [])
    for node in root.findall("properties"):
        props.update(node.attrib)
    return props, [{"path":key, "sha256":hashlib.sha256(raw).hexdigest()}] + chain


def selection_records(data, project):
    """Compare actual inherited radii to the managed class table and explicit overrides."""
    catalog = (project / "Assets/Game/Simulation/ClassicUnitCatalog.cs").read_text(encoding="utf-8-sig")
    radii = {}
    for line in catalog.splitlines():
        match = re.search(r'new ClassicUnitDefinition\(ClassicUnitClass\.(\w+),.*?DamageType\.\w+,\s*(.*)',line)
        if match:
            # First nine numeric fields through physical radius, before optional string metadata.
            numbers = match.group(2).split(",")
            radii[match.group(1)] = int(numbers[7].strip())
    switch = catalog.split("public static int SelectionRadiusReference",1)[1].split("};",1)[0]
    for arms, radius in re.findall(r"((?:ClassicUnitClass\.\w+\s*(?:or\s*)?)+)\s*=>\s*(\d+)",switch):
        for name in re.findall(r"ClassicUnitClass\.(\w+)",arms):
            radii[name] = int(radius)
    if len(radii) != 30:
        raise ValueError("Expected 30 concrete managed unit classes")
    records = []
    for name,radius in radii.items():
        source_name = SELECTION_ALIASES.get(name,name)
        props, chain = inherited_properties(data, source_name)
        actual = int(props["selection_radius"])
        if radius != actual:
            raise ValueError("Selection radius differs: " + name)
        records.append(dict(managed=name, source=source_name, selection_radius=actual,
                            physical_radius=int(props["radius"]), inheritance=chain))
    return records


def inspect(source, project):
    assets, data = ck.Pack(source / "assets.pak"), ck.Pack(source / "data.pak")
    constants = data.read("VXCONST.INI")
    colors = player_colors(constants)
    code = (project / "Assets/Game/Prototype/ClassicPlayerColors.cs").read_text(encoding="utf-8-sig")
    actual = {int(i): [int(r), int(g), int(b)] for i,r,g,b in re.findall(
        r"(\d+)\s*=>\s*new Color32\((\d+),(\d+),(\d+),255\)", code)}
    if actual != dict(enumerate(colors[:12])):
        raise ValueError("Managed Classic default palette differs from source")
    records = []
    for key in sorted(assets.entries):
        if not key.startswith("ENTITIES\\BUILDINGS\\") or not key.endswith(".ENT.XML"):
            continue
        raw = assets.read(key)
        records.append(dict(path=key, sha256=hashlib.sha256(raw).hexdigest(), **entity_record(raw)))
    if not records:
        raise ValueError("No building definitions")
    cursors = [cursor_roles(assets.read("CURSORS\\CURSORS.XML")), cursor_roles(data.read("CURSORS.XML"))]
    if [[r["name"] for r in rows] for rows in cursors] != [
        ["default", "attack", "wait", "do_something", "move_in_fight", "select"]] * 2:
        raise ValueError("Unexpected cursor roles")
    return dict(schema=1, player_colors=colors, default_player_slots=12,
                color_source_sha256=hashlib.sha256(constants).hexdigest(),
                building_count=len(records),
                timeline_entities=sum(bool(r["animations"]) for r in records),
                multirow_entities=sum(bool(r["multirow_images"]) for r in records),
                building_records=records, cursor_declarations=cursors,
                selection_records=selection_records(data, project),
                limitations=["Source palette values only; player-color remap ramp and blend still provisional.",
                             "Slot 13 and neutral fallback are not reinterpreted.",
                             "Circular hit proxy with screen margins; original sprite picking algorithm not recovered.",
                             "Multirow images are not evidence of animation timing.",
                             "IDC identifiers do not establish standalone CUR mapping.",
                             "No Unity, C# or original executable runtime verification."])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--project", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    args.output.write_text(json.dumps(inspect(args.source, args.project), indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
