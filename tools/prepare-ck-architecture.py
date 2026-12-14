#!/usr/bin/env python3
"""Build a local-only architecture atlas from original entity layer definitions."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import sys
import tempfile
import xml.etree.ElementTree as ET

SPEC = importlib.util.spec_from_file_location("ck_arch_importer", Path(__file__).with_name("import-ck-art.py"))
ck = importlib.util.module_from_spec(SPEC)
sys.modules[SPEC.name] = ck
SPEC.loader.exec_module(ck)

# Stable runtime IDs. Walls and gates are reference samples, not new gameplay objects.
ENTITIES = (
    ("gaul-city", r"TOWNHALL\TOWNHALL"),
    ("roman-city", r"RTOWNHALL\RTOWNHALL"),
    ("gaul-fortress", r"GOUTPOST\GOUTPOST"),
    ("roman-fortress", r"ROUTPOST\ROUTPOST"),
    ("gaul-village", r"HOUSE1\HOUSE 01"),
    ("roman-village", r"RHOUSE01\RHOUSE01"),
    ("gaul-tower", r"TOWER01\TOWER01"),
    ("roman-tower", r"RWALLS\RTOWER01\RTOWER01"),
    ("gaul-wall", r"GWALLS\GWALLS0\GWALLS0"),
    ("roman-wall", r"RWALLS\RWALLS0\RWALLS0"),
    ("gaul-gate", r"GWALLS\GWALLL00\GWALLL00"),
    ("roman-gate", r"RWALLS\RWALLL00\RWALLL00"),
)
# Separate from ENTITIES: legacy architecture slots stay fixed; the shadow exporter appends only the camp.
EXTRA_ENTITIES = (
    ("teuton-camp", r"ENTITIES\BUILDINGS\TEUTON_CAMP\TEUTON_CAMP_{season}.ENT.XML"),
    ("cave-south-west", r"ENTITIES\MAPOBJECTS\TELEPORT_1\TELEPORT_1.ENT.XML"),
    ("cave-south-east", r"ENTITIES\MAPOBJECTS\TELEPORT_2\TELEPORT_2.ENT.XML"),
)
# Long-wall source classes are native CVXGate subclasses; their static layers are not animation timelines.
FORTIFICATIONS = tuple(
    (f"{nation}-{length}-wall-{direction}",
     rf"{prefix}WALLS\{stem}{direction:0{digits}d}\{stem}{direction:0{digits}d}")
    for nation, prefix in (("gaul", "G"), ("roman", "R"))
    for length, stem, digits in (("short", prefix + "WALLS", 1), ("long", prefix + "WALLL", 2))
    for direction in range(8)
)
ATLAS_WIDTH = 2048
MAX_ATLAS_HEIGHT = 4096
PADDING = 2


def compose(layers):
    """Composite opaque indexed pixels in provisional z/sort-Y/index order."""
    visible = sorted((l for l in layers if l["mode"] != "shadow"),
                     key=lambda l: (l["z"], l["sortY"], l["index"]))
    ck.require(bool(visible), "No body layers")
    left = min(l["x"] for l in visible)
    top = min(l["y"] for l in visible)
    width = max(l["x"] + l["width"] for l in visible) - left
    height = max(l["y"] + l["height"] for l in visible) - top
    ck.require(0 < width <= 1024 and 0 < height <= 1024, "Unexpected composite extent")
    rgba = bytearray(width * height * 4)
    for layer in visible:
        w, h = layer["width"], layer["height"]
        pixels = layer["pixels"]
        for y in range(h):
            dest = ((layer["y"] - top + y) * width + layer["x"] - left) * 4
            row = pixels[y*w*4:(y+1)*w*4]
            for x in range(0, len(row), 4):
                if row[x+3] == 255 or (row[x+3] == 254 and layer["mode"] == "player_color"):
                    rgba[dest+x:dest+x+4] = row[x:x+4]
                elif row[x+3]:
                    raise ValueError("Unexpected partial body alpha")
    return left, top, width, height, bytes(rgba)


def compose_shadow(layers):
    """Union overlapping original silhouettes without double-darkening inside a building."""
    visible = [l for l in layers if l["mode"] == "shadow"]
    ck.require(visible, "Missing architecture shadow")
    left = min(l["x"] for l in visible)
    top = min(l["y"] for l in visible)
    w = max(l["x"]+l["width"] for l in visible)-left
    h = max(l["y"]+l["height"] for l in visible)-top
    ck.require(0 < w <= 1024 and 0 < h <= 1024, "Invalid shadow extent")
    rgba = bytearray(w*h*4)
    for l in visible:
        for y in range(l["height"]):
            for x in range(l["width"]):
                alpha = l["pixels"][(y*l["width"]+x)*4+3]
                at = ((l["y"]-top+y)*w+l["x"]-left+x)*4+3
                rgba[at] = max(rgba[at], alpha)
    return left, top, w, h, bytes(rgba)


def load_entity(pack, stream, stem, season):
    """Resolve XML image references and retain the original crop and sort metadata."""
    key = next((r"ENTITIES\BUILDINGS" + "\\" + stem + sep + season + ".ENT.XML"
                for sep in ("_", " ")
                if r"ENTITIES\BUILDINGS" + "\\" + stem + sep + season + ".ENT.XML" in pack.entries), None)
    ck.require(key is not None, "Missing entity definition: " + stem)
    return load_entity_key(pack, stream, key)


def load_entity_key(pack, stream, key):
    """Decode a specific original entity definition, including non-building map objects."""
    raw = pack.read(key)
    root = ET.fromstring(raw)
    ck.require(root.tag == "entity", "Invalid entity definition")
    images = {i.attrib["idx"]: i.attrib for i in root.findall("./images/image")}
    layers = []
    for node in root.findall("./layers/layer"):
        a = node.attrib
        image = images[a["image"]]
        mode = image["drawmode"]
        ck.require(mode in ("normal", "index", "player_color", "shadow"), "Unsupported draw mode")
        entry = key.rsplit("\\", 1)[0] + "\\" + image["file"].upper() + ".RLE.MMP"
        payload = pack.read(entry)
        sprite = ck.Sprite(payload)
        frame = sprite.frames[0]
        pixels = sprite.decode(stream, 0, player_color=mode == "player_color")
        ck.require((mode == "shadow") == (sprite.kind == 4), "Unexpected shadow encoding")
        ox, oy = int(a["offsetx"]), int(a["offsety"])
        layers.append(dict(index=int(a["idx"]), name=a["name"], mode=mode,
                           entry=entry, sha256=hashlib.sha256(payload).hexdigest(),
                           z=int(a["z"]), sortX=int(a.get("sortoffsetx", 0)),
                           sortY=int(a.get("sortoffsety", 0)), offsetX=ox, offsetY=oy,
                           cropX=frame.x, cropY=frame.y, x=ox+frame.x, y=oy+frame.y,
                           width=frame.width, height=frame.height,
                           frameCount=len(sprite.frames), rowBytes=frame.row_bytes, pixels=pixels))
    return key, hashlib.sha256(raw).hexdigest(), layers


def build_atlas(items):
    """Pack cropped body images deterministically into one padded power-of-two atlas."""
    placements = []
    x = y = PADDING
    shelf = 0
    for item in items:
        _, _, w, h, _ = item
        ck.require(0 < w <= 1024 and 0 < h <= 1024, "Invalid body dimensions")
        if x + w + PADDING > ATLAS_WIDTH:
            x, y, shelf = PADDING, y + shelf + 2*PADDING, 0
        ck.require(y+h+PADDING <= MAX_ATLAS_HEIGHT, "Architecture atlas exceeds budget")
        placements.append((x, y))
        x += w + 2*PADDING
        shelf = max(shelf, h)
    height = 1 << (y+shelf+PADDING-1).bit_length()
    rgba = bytearray(ATLAS_WIDTH*height*4)
    for (x,y), (_, _, w,h,pixels) in zip(placements,items):
        for row in range(h):
            dst = ((y+row)*ATLAS_WIDTH+x)*4
            rgba[dst:dst+w*4] = pixels[row*w*4:(row+1)*w*4]
    return height, placements, bytes(rgba)


def build_body_layers(sources, season, schema=4):
    """Preserve each original body crop and sort origin in a separate optional atlas."""
    items, entries = [], []
    for wall_index, (id, (_, _, layers)) in enumerate(sources):
        for layer in sorted((l for l in layers if l["mode"] != "shadow"), key=lambda l: l["index"]):
            left, top, w, h, pixels = compose([layer])
            items.append((left, top, w, h, pixels))
            entries.append(dict(id=f"{id}-layer-{layer['index']}", wallIndex=wall_index,
                                layerIndex=layer["index"], sortX=layer.get("sortX", 0),
                                sortY=layer["sortY"], layerZ=layer["z"],
                                left=left, top=top, width=w, height=h))
    height, positions, rgba = build_atlas(items)
    for entry, (x, y) in zip(entries, positions):
        entry.update(x=x, y=y)
    image = ck.png_bytes(ATLAS_WIDTH, height, rgba)
    return dict(schema=schema, season=season, width=ATLAS_WIDTH, height=height,
                sha256=hashlib.sha256(image).hexdigest(),
                pixelsPerWorldUnit=44.0, entries=entries), image


def export(source, output, season, fortifications=False):
    """Publish a complete atlas plus source provenance atomically into a fresh folder."""
    ck.require(season in ("AS", "W"), "Expected AS or W")
    ck.require(not output.exists(), "Output directory already exists")
    pack = ck.Pack(source / "assets.pak")
    bodies, entries, provenance, shadow_bodies = [], [], [], []
    with (source / "rle.mmp").open("rb") as stream:
        sources = [(id, load_entity(pack, stream, stem, season))
                   for id, stem in (FORTIFICATIONS if fortifications else ENTITIES)]
        if not fortifications:
            sources.extend((id, load_entity_key(pack, stream, key.format(season=season)))
                           for id, key in EXTRA_ENTITIES)
        for id, (key, digest, layers) in sources:
            body = compose(layers)
            bodies.append(body)
            left, top, w, h, _ = body
            entries.append(dict(id=id, left=left, top=top, width=w, height=h))
            record = dict(id=id, entity=key, sha256=digest,
                          layers=[{k:v for k,v in l.items() if k != "pixels"} for l in layers])
            if fortifications:
                shadow_bodies.append(compose_shadow(layers))
                # Original type-7 connection points are retained without assuming a world-axis mapping.
                points = ET.fromstring(pack.read(key)).findall("./points/point")
                record["connectionPoints"] = [
                    dict(index=int(point.attrib["idx"]), x=int(point.attrib["x"]), y=int(point.attrib["y"]))
                    for point in points if point.attrib.get("type") == "7"
                ]
                ck.require(len(record["connectionPoints"]) == 2, "Expected two wall connection points")
                if "-long-wall-" in id:
                    panel = next((l for l in layers if l["index"] == 3), None)
                    suffix = "_MIDDLE.RLE.MMP" if id.startswith("gaul-") else "_BARS.RLE.MMP"
                    ck.require(panel is not None and panel["mode"] == "normal" and panel["entry"].endswith(suffix),
                               "Unexpected native gate panel layer: " + id)
                    record["gatePanelLayer"] = 3
            provenance.append(record)
    height, positions, rgba = build_atlas(bodies)
    for entry, (x,y) in zip(entries,positions):
        entry.update(x=x,y=y)
    image = ck.png_bytes(ATLAS_WIDTH, height, rgba)
    descriptor = dict(schema=3 if fortifications else 2, season=season, width=ATLAS_WIDTH, height=height,
                      sha256=hashlib.sha256(image).hexdigest(), pixelsPerWorldUnit=44.0, entries=entries)
    if not fortifications:
        # The four central building styles have independent source sort points.
        center_descriptor, center_image = build_body_layers(sources[:4], season, schema=15)
        ck.require([sum(e["wallIndex"] == i for e in center_descriptor["entries"]) for i in range(4)]
                   == [5, 2, 2, 2], "Unexpected central layer counts")
    if fortifications:
        layer_descriptor, layer_image = build_body_layers(sources, season)
        shadow_height, shadow_positions, shadow_rgba = build_atlas(shadow_bodies)
        shadow_image = ck.png_bytes(ATLAS_WIDTH, shadow_height, shadow_rgba)
        shadow_entries = [
            dict(id=entry["id"], x=x, y=y, left=left, top=top, width=w, height=h)
            for entry, (x, y), (left, top, w, h, _) in zip(entries, shadow_positions, shadow_bodies)
        ]
        shadow_descriptor = dict(schema=3, season=season, width=ATLAS_WIDTH, height=shadow_height,
                                 sha256=hashlib.sha256(shadow_image).hexdigest(),
                                 pixelsPerWorldUnit=44.0, entries=shadow_entries)
    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix=".ck-architecture-", dir=output.parent) as temp:
        staging = Path(temp)/"pack"
        staging.mkdir()
        (staging/"architecture.png").write_bytes(image)
        (staging/"architecture.json").write_text(json.dumps(descriptor, indent=2), encoding="utf-8")
        (staging/"layers.json").write_text(json.dumps(provenance, indent=2), encoding="utf-8")
        if not fortifications:
            (staging/"center-layers.png").write_bytes(center_image)
            (staging/"center-layers.json").write_text(json.dumps(center_descriptor, indent=2), encoding="utf-8")
        if fortifications:
            (staging/"body-layers.png").write_bytes(layer_image)
            (staging/"body-layers.json").write_text(json.dumps(layer_descriptor, indent=2), encoding="utf-8")
            (staging/"shadows.png").write_bytes(shadow_image)
            (staging/"shadows.json").write_text(json.dumps(shadow_descriptor, indent=2), encoding="utf-8")
        staging.rename(output)
    return descriptor, provenance


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--season", choices=("AS","W"), required=True)
    parser.add_argument("--fortifications", action="store_true", help="Export all directional wall variants instead of the standard atlas")
    args = parser.parse_args()
    descriptor, _ = export(args.source, args.output, args.season, args.fortifications)
    print(f"Exported {len(descriptor['entries'])} architecture cards, {descriptor['width']}x{descriptor['height']}")


if __name__ == "__main__":
    main()
