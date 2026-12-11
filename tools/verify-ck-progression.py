#!/usr/bin/env python3
"""Check CK-13.8 numeric references against a local original data.pak without exporting copyrighted assets."""
import argparse
import csv
import hashlib
import importlib.util
import json
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parent.parent
spec = importlib.util.spec_from_file_location("progression_ck", ROOT / "tools/import-ck-art.py")
ck = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = ck
spec.loader.exec_module(ck)

EXPECTED = {
    "LevelExpDivider": 8, "ExpA": 100, "ExpB": 180, "ExpT": 10,
    "ExpFromArmyDivider": 10, "HealthPerLevel": 5, "HeroHealthPerLevel": 20,
    "DeathBlowPerc": 40, "SpreadPerc": 20, "ChargeTime": 10000,
    "ChargeBonusPerc": 600, "SpikePerc": 100, "TramplePerc": 50,
    "VampireBlowPerc": 50, "MaxTrain1Level": 4,
}


def parse_constants(data):
    """Read exact integer keys while ignoring comments, failing on duplicates or malformed expected values."""
    result = {}
    for line in data.decode("cp1252").splitlines():
        content = line.split(";", 1)[0].strip()
        if "=" not in content:
            continue
        key, value = (part.strip() for part in content.split("=", 1))
        if key in EXPECTED:
            if key in result:
                raise ValueError(f"Duplicate constant: {key}")
            result[key] = int(value)
    if result != EXPECTED:
        raise ValueError(f"Unexpected CK progression constants: {result}")
    return result


def verify(source):
    """Verify constants, hero leadership property and 20 directly observed/inherited military class fields."""
    pack = ck.Pack(source / "data.pak")
    raw = pack.read("VXCONST.INI")
    constants = parse_constants(raw)
    hero_raw = pack.read("CLASSES\\HERO.SC.XML")
    hero = ET.fromstring(hero_raw)
    leadership = [int(p.get("heroarmyexpgain")) for p in hero.findall("properties") if "heroarmyexpgain" in p.attrib]
    if leadership != [25]:
        raise ValueError(f"Unexpected heroarmyexpgain: {leadership}")
    verified = []
    with (ROOT / "docs/ck/UNIT_REFERENCE.csv").open(encoding="utf-8", newline="") as stream:
        for row in csv.DictReader(stream):
            if row["nation"] not in ("Gaul", "Roman", "Teuton") and row["class_id"] != "Hero":
                continue
            root = ET.fromstring(pack.read(row["source_path"]))
            if root.get("id", "").lower() != row["class_id"].lower():
                raise ValueError(f"Class identity mismatch: {row['class_id']}")
            values = [node.get("speciality") for node in root.findall("properties") if "speciality" in node.attrib]
            # The original military definitions without a local speciality have no observed speciality in the reference table.
            actual = values[-1] if values else ""
            if actual != row["speciality"]:
                raise ValueError(f"Speciality mismatch: {row['class_id']}: {actual!r}")
            verified.append({"class": row["class_id"], "speciality": actual})
    return {"source": "Celtic Kings: Rage of War data.pak", "vxconst_sha256": hashlib.sha256(raw).hexdigest(),
            "hero_xml_sha256": hashlib.sha256(hero_raw).hexdigest(), "constants": constants,
            "heroarmyexpgain": leadership[0], "classes": verified}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", required=True, type=Path, help="Original local CK directory containing data.pak")
    args = parser.parse_args()
    print(json.dumps(verify(args.source), indent=2))
