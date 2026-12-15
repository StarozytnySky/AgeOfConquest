#!/usr/bin/env python3
"""Export original building command icons locally, without replacing existing HUD packs."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import sys
import tempfile
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location("aoc_building_hud_base", Path(__file__).with_name("prepare-ck-hud.py"))
hud = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = hud
spec.loader.exec_module(hud)
ck = hud.ck

# Command names and source roles are taken from the original COMMANDS.XML.
EXTRA = {
    "food-mule": ("createfoodmule2", "createfoodmule2"),
    "gold-mule": ("creategoldmule2", "creategoldmule2"),
    "peasant": ("trainpeasantg", "trainpeasantr"),
    "gvikinglord": ("Hire Viking Lord", None),
    "rliberatus": (None, "Hire Liberati"),
    "scout-area": (None, "Scout Area"),
    "hero-build-catapult": ("build_catapult", "build_catapult"),
    "hero-train": ("train", "train"),
}

def export(source, output):
    """Read declared source commands and publish a complete independent HUD manifest."""
    ck.require(not output.exists(), "Output directory already exists; preserve or remove only the old building-hud extension")
    assets = ck.Pack(source / "assets.pak")
    data = ck.Pack(source / "data.pak")
    commands = {c.attrib["name"].lower(): c.attrib.get("button") for c in ET.fromstring(data.read("COMMANDS.XML")).findall("cmd")}
    research_file = Path(__file__).resolve().parents[1] / "Assets/Game/Simulation/ClassicResearch.cs"
    names = re.findall(r'new ResearchDefinition\("([^"]+)"', research_file.read_text(encoding="utf-8-sig"))
    ck.require(0 < len(names) <= 64 and len(set(names)) == len(names), "Invalid research catalog")
    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix=".building-hud-", dir=output.parent) as temp:
        stage = Path(temp) / "hud"
        stage.mkdir()
        entries = []
        for i, (nation, directory) in enumerate((("gaul", "CMDBAR"), ("rome", "CMDBARROME"))):
            mappings = [(f"research-{j}", name) for j, name in enumerate(names)]
            mappings += [(key, pair[i]) for key, pair in EXTRA.items() if pair[i] is not None]
            for key, command in mappings:
                button = commands.get(command.lower())
                ck.require(button is not None, f"Missing source command: {command}")
                source_path = ck.canonical(f"INTERFACE/{directory}/{button}")
                raw = assets.read(source_path)
                w, h, pixels = hud.decode_bmp(raw, (0, 255, 0))
                ck.require((w, h) == (153, 51), f"Invalid command strip: {source_path}")
                for state in range(3):
                    id = f"{nation}-cmd-building-{key}-{state}"
                    png = ck.png_bytes(51, 51, hud.crop(w, h, pixels, state * 51, 0, 51, 51))
                    (stage / (id + ".png")).write_bytes(png)
                    entries.append(dict(id=id, width=51, height=51, sha256=hashlib.sha256(png).hexdigest(),
                                        source=source_path, sourceSha256=hashlib.sha256(raw).hexdigest(), state=state))
        ck.require(len(entries) <= 512 and len(entries) * 51 * 51 <= 2_000_000, "HUD extension exceeds runtime budget")
        (stage / "hud.json").write_text(json.dumps(dict(schema=1, entries=entries), indent=2), encoding="utf-8")
        stage.rename(output)
    return len(entries)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True, help="Original Celtic Kings installation")
    parser.add_argument("--output", type=Path, default=Path("LocalClassicArt/fidelity/building-hud"))
    args = parser.parse_args()
    count = export(args.source, args.output)
    print(f"Exported {count} local command states to {args.output}")

if __name__ == "__main__":
    main()
