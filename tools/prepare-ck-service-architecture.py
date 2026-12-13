#!/usr/bin/env python3
"""Export local original service building layers and silhouettes, preserving source identity."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import sys
import tempfile
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location("ck_services_arch", Path(__file__).with_name("prepare-ck-architecture.py"))
arch = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = arch
spec.loader.exec_module(arch)
ck = arch.ck

# The first ten slots are the five simulation services in enum order, by founding nation.
# Alternate arena/tavern variants are retained for future native settlement templates.
SERVICES = (
    ("gaul-barracks", "BARRACK"), ("gaul-blacksmith", "BLACKSMITH"),
    ("gaul-tavern", "TAVERN"), ("gaul-arena", "ARENA 1"), ("gaul-religion", "DRUIDHOUSE"),
    ("roman-barracks", "RBARRACKS"), ("roman-blacksmith", "RBLACKSMITH"),
    ("roman-tavern", "RTAVERN"), ("roman-arena", "RARENA"), ("roman-religion", "RTEMPLE"),
    ("gaul-arena-alt", "ARENA 2"), ("roman-tavern-alt", "RTAVERN2"),
)


def entity_key(data, cls, season):
    """Use the original class declaration rather than a guessed building filename."""
    key = "CLASSES\\" + cls + ".SC.XML"
    raw = data.read(key)
    node = ET.fromstring(raw)
    entity = node.get("entity_winter" if season == "W" else "entity_spring") or node.get("entity")
    ck.require(entity and entity.lower().startswith("assets/"), "Missing service entity: " + cls)
    return ck.canonical(entity[7:]), key, hashlib.sha256(raw).hexdigest()


def atlas(items, entries, season, schema):
    """Build the same padded, hashed atlas format for separate bodies and shadows."""
    height, positions, pixels = arch.build_atlas(items)
    for entry, (x, y) in zip(entries, positions):
        entry.update(x=x, y=y)
    png = ck.png_bytes(arch.ATLAS_WIDTH, height, pixels)
    return dict(schema=schema, season=season, width=arch.ATLAS_WIDTH, height=height,
                sha256=hashlib.sha256(png).hexdigest(), pixelsPerWorldUnit=44.0, entries=entries), png


def export(source, output, season):
    """Publish a complete optional pack; absent native shadows are not fabricated."""
    ck.require(season in ("AS", "W"), "Expected AS or W")
    ck.require(not output.exists(), "Output directory already exists")
    data, assets = ck.Pack(source/"data.pak"), ck.Pack(source/"assets.pak")
    bodies, body_entries, shadows, shadow_entries, evidence = [], [], [], [], []
    with (source/"rle.mmp").open("rb") as stream:
        for slot, (id, cls) in enumerate(SERVICES):
            key, class_key, class_hash = entity_key(data, cls, season)
            _, digest, layers = arch.load_entity_key(assets, stream, key)
            for layer in sorted((l for l in layers if l["mode"] != "shadow"), key=lambda l: l["index"]):
                crop = arch.compose([layer])
                left, top, width, height, _ = crop
                bodies.append(crop)
                body_entries.append(dict(id=f"{id}-layer-{layer['index']}", wallIndex=slot,
                    layerIndex=layer["index"], layerZ=layer["z"], sortX=layer["sortX"], sortY=layer["sortY"],
                    left=left, top=top, width=width, height=height))
            has_shadow = any(l["mode"] == "shadow" for l in layers)
            if has_shadow:
                crop = arch.compose_shadow(layers)
                left, top, width, height, _ = crop
                shadows.append(crop)
                shadow_entries.append(dict(id=id, wallIndex=slot, left=left, top=top, width=width, height=height))
            evidence.append(dict(id=id, classEntry=class_key, classSha256=class_hash,
                entity=key, entitySha256=digest, hasShadow=has_shadow,
                layers=[{k:v for k,v in l.items() if k != "pixels"} for l in layers]))
    body, body_png = atlas(bodies, body_entries, season, 5)
    shadow, shadow_png = atlas(shadows, shadow_entries, season, 6)
    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix=".ck-services-", dir=output.parent) as temp:
        stage = Path(temp)/"pack"
        stage.mkdir()
        for name, descriptor, png in (("body-layers",body,body_png),("shadows",shadow,shadow_png)):
            (stage/(name+".json")).write_text(json.dumps(descriptor, indent=2), encoding="utf-8")
            (stage/(name+".png")).write_bytes(png)
        (stage/"layers.json").write_text(json.dumps(evidence, indent=2), encoding="utf-8")
        stage.rename(output)
    return body, shadow, evidence


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--season", choices=("AS","W"), required=True)
    args = parser.parse_args()
    body, shadow, evidence = export(args.source, args.output, args.season)
    print(f"Exported {len(evidence)} service variants, {len(body['entries'])} body layers and {len(shadow['entries'])} shadows.")
