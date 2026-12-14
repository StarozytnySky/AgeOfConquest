#!/usr/bin/env python3
"""Audit the source-backed land carrier, cargo commands and central-building entry rules."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location("logistics_ck_pack", Path(__file__).with_name("import-ck-art.py"))
ck = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = ck
spec.loader.exec_module(ck)


def properties(raw):
    """Read direct class properties without guessing inheritance."""
    root = ET.fromstring(raw)
    values = {}
    for node in root.findall("properties"):
        values.update(node.attrib)
    return root, values


def defaults(root, target):
    """Return original command order for a class and one target."""
    return [cmd.get("name") for rule in root.findall("defaultcmd")
            if rule.get("target") == target for cmd in rule.findall("cmd")]


def inspect(source, project):
    """Compare original records with the concrete managed Mule and preserved interaction policies."""
    pack = ck.Pack(source / "data.pak")
    records = {}

    def read(name):
        raw = pack.read(name)
        records[name] = hashlib.sha256(raw).hexdigest()
        return raw

    trader, values = properties(read("CLASSES\\TRADER.SC.XML"))
    wagon, parent = properties(read("CLASSES\\WAGON.SC.XML"))
    unit, _ = properties(read("CLASSES\\UNIT.SC.XML"))
    ship, _ = properties(read("CLASSES\\SHIPS.SC.XML"))
    facts = {key: int(values[key]) for key in ("maxhealth", "speed", "radius", "selection_radius")}
    if trader.get("parent") != "Wagon" or ship.get("parent") != "Wagon" or facts != {
        "maxhealth": 400, "speed": 80, "radius": 40, "selection_radius": 45
    } or parent.get("max_load") != "1000" or parent.get("feeds") != "0":
        raise ValueError("Unexpected carrier inheritance or properties")
    managed = (project / "Assets/Game/Simulation/ClassicUnitCatalog.cs").read_text(encoding="utf-8-sig")
    match = re.search(r'ClassicUnitClass\.Wagon, Civilization\.Common, UnitKind\.Infantry, "Mule", DamageType\.None, '
                      r'(\d+), 0, 0, 0, 0, (\d+), 400, (\d+),', managed)
    if not match or tuple(map(int, match.groups())) != tuple(facts[key] for key in ("maxhealth", "speed", "radius")):
        raise ValueError("Managed Mule differs from concrete Trader")
    holder_limits = {}
    for name in ("BASETOWNHALL", "BASEVILLAGE", "OUTPOST", "BASESHIPYARD"):
        _, attrs = properties(read("CLASSES\\" + name + ".SC.XML"))
        holder_limits[name] = int(attrs["max_units"])
    if holder_limits != {"BASETOWNHALL": 10000, "BASEVILLAGE": 0, "OUTPOST": 10000, "BASESHIPYARD": 0}:
        raise ValueError("Unexpected holder capacities")
    commands = {node.get("name"): node for node in ET.fromstring(read("COMMANDS.XML")).findall("cmd")}
    loads = {}
    for resource in ("food", "gold"):
        for suffix, size, modifier in (("big", 1000, "no"), ("small", 250, "yes")):
            method = "load" + resource + suffix
            script = read("SUBAI\\WAGON_" + method.upper() + ".VS").decode("cp1252")
            command = commands["load" + resource + ("1" if suffix == "big" else "2")]
            if command.get("method") != method or command.get("mod") != modifier or not re.search(
                r"\.Load" + resource.title() + r"\(" + str(size) + r"\)", script
            ):
                raise ValueError("Unexpected load command: " + method)
            loads[method] = size
    constants = read("VXCONST.INI").decode("cp1252")
    if not re.search(r"^MinResQtyToTransport\s*=\s*100\s*(?:;.*)?$", constants, re.M):
        raise ValueError("Unexpected tribute threshold")
    tribute = {}
    for kind in ("VILLAGE", "SHIPYARD", "OUTPOST"):
        raw = read("SUBAI\\" + kind + "_IDLE.VS").decode("cp1252")
        if not all(token in raw for token in ("MinResQtyToTransport", "CreateMuleGold", "CreateMuleFood", 'SetCommand("unload"')):
            raise ValueError("Unexpected tribute script: " + kind)
        if kind != "OUTPOST" and "Sleep(3000)" not in raw:
            raise ValueError("Unexpected tribute cadence")
        tribute[kind] = {"gold_before_food": raw.index("CreateMuleGold") < raw.index("CreateMuleFood"),
                         "uses_water_region": "WaterLsa" in raw, "checks_ceasefire": "DiplGetCeaseFire" in raw}
    if not all(row["gold_before_food"] for row in tribute.values()) or not tribute["SHIPYARD"]["uses_water_region"] or not tribute["OUTPOST"]["checks_ceasefire"]:
        raise ValueError("Unexpected tribute policy")
    unload = read("SUBAI\\WAGON_UNLOAD.VS").decode("cp1252")
    enter = read("SUBAI\\UNIT_ENTER.VS").decode("cp1252")
    verify = read("SUBAI\\UNIT_ENTER_VERIFY.VS").decode("cp1252")
    if defaults(wagon, "Building") != ["unload"] or defaults(unit, "Building") != ["capture", "attack", "enter", "approach"]:
        raise ValueError("Unexpected default building commands")
    if not all(token in unload for token in ("GetEnterPoint", "GotoEnter", ".restype == 1", ".Erase()")):
        raise ValueError("Unexpected unloading lifecycle")
    if not all(token in enter for token in ("GetEnterPoint", "GotoEnter", "max_units==0", "AddUnit(this)")):
        raise ValueError("Unexpected entry lifecycle")
    if not all(token in verify for token in ("DiplGetShareView", "IsCentralBuliding", "max_units==0")):
        raise ValueError("Unexpected entry verifier")
    return dict(schema=1, trader=facts, carrier_capacity=int(parent["max_load"]), holder_limits=holder_limits,
                load_amounts=loads, tribute_threshold=100, tribute_scripts=tribute, default_wagon_building=defaults(wagon, "Building"),
                default_unit_building=defaults(unit, "Building"), ship_inherits_wagon=True,
                source_sha256_by_record=records,
                limitations=["Source declarations only; no native engine or Unity execution.",
                             "Concrete Trader selection radius is recorded, not independently implemented.",
                             "Mixed legacy cargo and overflow are retained to conserve resources.",
                             "Allied holder admission and exact holder exit geometry remain unresolved.",
                             "Connected access cells are a conservative implementation, not native GotoEnter parity."])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--project", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    args.output.write_text(json.dumps(inspect(args.source, args.project), indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
