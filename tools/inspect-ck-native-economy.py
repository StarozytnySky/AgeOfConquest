#!/usr/bin/env python3
"""Compare CK recruitment command data with the managed roster and audit economy/item scripts."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location("economy_ck_pack", Path(__file__).with_name("import-ck-art.py"))
ck = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = ck
spec.loader.exec_module(ck)

ALIASES = {"RSwordsman": "RHastatus", "RSpearman": "RPrinciple", "RHorseman": "RScout",
           "RPretorian": "RPraetorian", "GaulHero": "Hero", "RomanHero": "Hero"}
METHODS = {"train", "trainpeasant", "hirehero", "trainex"}
SCRIPTS = (
    "SUBAI\\BARRACK_TRAIN.VS", "SUBAI\\VILLAGE_TRAINPEASANT.VS",
    "SUBAI\\PEASANT_ENTER.VS", "SUBAI\\UNIT_TRAIN.VS", "SUBAI\\UNIT_TRAIN_VERIFY.VS",
    "SUBAI\\HERO_TRAIN.VS", "SUBAI\\UNIT_GIVEITEM.VS", "SUBAI\\UNIT_GETITEM.VS",
    "SUBAI\\UNIT_DROPITEM.VS", "SUBAI\\HERO_GIVEITEM.VS",
    "ITEMSCRIPTS\\RYE SPIKES.VS", "SUBAI\\TAVERN_BUYFOOD.VS",
    "SUBAI\\TOWNHALL_ADDPOP.VS", "SUBAI\\TRAIN_EX.VS",
    "CLASSES\\UNIT.SC.XML", "CLASSES\\HERO.SC.XML", "CLASSES\\BASEMAGE.SC.XML",
    "CLASSES\\BASEBARRACKS.SC.XML", "CLASSES\\RTEMPLE.SC.XML",
    "INTERFACE\\INFOBAR\\UNITS\\INFOBAR_UNIT.INI",
    "INTERFACE\\INFOBAR\\UNITS\\INFOBAR_HERO.INI", "INTERFACE\\TEMPLATE.INI",
)


def command_rows(raw):
    """Retain original command identity, aliases, price, population and delay."""
    result = []
    for node in ET.fromstring(raw).findall("cmd"):
        method = node.get("method")
        if method not in METHODS:
            continue
        param = node.get("param", "")
        count, limit = 1, 0
        if method == "trainpeasant":
            param, count = "Peasant", 5
        elif method == "trainex":
            fields = [part.strip() for part in param.split(",")]
            if len(fields) != 5:
                raise ValueError("Unexpected trainex format")
            count, limit, param = int(fields[0]), int(fields[1]), fields[2]
        service = ("Tavern" if method == "trainpeasant" else "Arena" if method in ("hirehero", "trainex")
                   else "Religion" if param in ("GDruid", "RPriest") else "Barracks")
        result.append(dict(command=node.get("name"), source_class=param, managed_class=ALIASES.get(param, param),
                           service=service, gold=int(node.get("costgold")), population=int(node.get("costpop")),
                           duration_ms=int(node.get("execdelay")), count=count, limit=limit,
                           source_buildings=[src.get("obj") for src in node.findall("src")]))
    return result


def managed_rows(text):
    """Read the fixed typed switch rather than silently duplicating prices."""
    rows = {}
    pattern = r"case ClassicUnitClass\.(\w+): return new ClassicRecruitmentSpec\(SettlementService\.(\w+), (\d+), (\d+), (\d+)(.*?)\);"
    for name, service, gold, pop, seconds, extra in re.findall(pattern, text):
        count, limit = 1, 0
        named = re.search(r"count:\s*(\d+)", extra)
        trailing = re.search(r",\s*(\d+),\s*(\d+)\s*$", extra)
        if named:
            count = int(named[1])
        elif trailing:
            count, limit = map(int, trailing.groups())
        rows[name] = dict(service=service, gold=int(gold), population=int(pop), duration_ms=int(seconds)*1000,
                          count=count, limit=limit)
    return rows


def read_constant(text, name):
    """Parse one exact integer INI assignment, allowing an inline comment."""
    pattern = re.compile(r"\s*" + re.escape(name) + r"\s*=\s*(\d+)\s*(?:;.*)?")
    found = [match[1] for line in text.splitlines() if (match := pattern.fullmatch(line))]
    if len(found) != 1:
        raise ValueError("Missing or duplicate constant: " + name)
    return int(found[0])


def inspect(source, project):
    """Validate observed records and record evidence without distributing source assets."""
    data = ck.Pack(source / "data.pak")
    rows = command_rows(data.read("COMMANDS.XML"))
    managed = managed_rows((project / "Assets/Game/Simulation/Match.Recruitment.cs").read_text(encoding="utf-8-sig"))
    for row in rows:
        expected = managed.get(row["managed_class"])
        row["matches_managed"] = expected is not None and all(row[key] == value for key, value in expected.items())
    if not rows or not all(row["matches_managed"] for row in rows) or set(managed) != {row["managed_class"] for row in rows}:
        raise ValueError("Recruitment definitions differ from source")
    constants_text = data.read("VXCONST.INI").decode("cp1252")
    constants = {name: read_constant(constants_text, name) for name in
                 ("TrainMultipleCount", "PopGroup", "GiveDistance", "VillageTrainPeasantRadius", "MaxTrain1Level",
                  "ProductionGoldBase", "ProductionFoodBase", "InvestmentGoldRevenue")}
    scripts = {name: data.read(name) for name in SCRIPTS}
    peasants = scripts["SUBAI\\VILLAGE_TRAINPEASANT.VS"].decode("cp1252")
    rye = scripts["ITEMSCRIPTS\\RYE SPIKES.VS"].decode("cp1252")
    template = scripts["INTERFACE\\TEMPLATE.INI"].decode("cp1252")
    ordinary = scripts["INTERFACE\\INFOBAR\\UNITS\\INFOBAR_UNIT.INI"].decode("cp1252")
    facts = dict(peasant_sleep_ms=[int(x) for x in re.findall(r"Sleep\(\s*(\d+)\s*\)", peasants)],
                 peasant_variants=[name for name in ("GVillager", "GWVillager", "RVillager", "RWVillager") if name in peasants],
                 rye_military_before_peaceful=rye.index('"Military"') < rye.index('"Peaceful"'),
                 ordinary_inventory="Inventory" in ordinary and "Type = UnitInventory" in template,
                 ordinary_visible_slots=len(re.findall(r"^Slot[1-4]\s*=", template.split("[Inventory]",1)[1].split("\n[",1)[0], re.M)))
    if facts != dict(peasant_sleep_ms=[250,150], peasant_variants=["GVillager","GWVillager","RVillager","RWVillager"],
                     rye_military_before_peaceful=True, ordinary_inventory=True, ordinary_visible_slots=4):
        raise ValueError("Unexpected economy or inventory source contract")
    return dict(schema=1, source_sha256=hashlib.sha256(data.read("COMMANDS.XML")).hexdigest(),
                recruitment_command_count=len(rows), managed_class_count=len(managed), recruitment=rows,
                constants=constants, facts=facts,
                source_sha256_by_record={name:hashlib.sha256(raw).hexdigest() for name,raw in scripts.items()},
                limitations=["Source declarations and scripts only; no native engine or Unity execution.",
                             "Four visible ordinary slots do not prove the engine's full scrollable capacity.",
                             "Stable ID variant selection and deterministic ordering are implementation policies.",
                             "Exact advanceenter, return-to-formation item handoffs and holder capacity remain open."])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--project", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    args.output.write_text(json.dumps(inspect(args.source, args.project), indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
