#!/usr/bin/env python3
"""Audit original CK infobar declarations, local frame BMPs and approximate seasonal minimap colors."""
import argparse
import configparser
import hashlib
import importlib
import json
from pathlib import Path
import xml.etree.ElementTree as ET

terrain = importlib.import_module("prepare-ck-terrain")
hud = importlib.import_module("prepare-ck-hud")
ck = hud.ck


def mean_rgb(rgba):
    """Integer nearest-channel mean of decoded opaque terrain texels."""
    ck.require(len(rgba) > 0 and len(rgba) % 4 == 0, "Invalid RGBA samples")
    count = len(rgba) // 4
    return [(sum(rgba[channel::4]) + count // 2) // count for channel in range(3)]


def ini(raw):
    """Read original INI sections including bare visibility flags and literal percent macros."""
    result = configparser.ConfigParser(interpolation=None, allow_no_value=True, strict=True)
    result.read_string(raw.decode("latin1"))
    return result


def rect(value):
    """Parse a constant native rectangle, not arbitrary template expressions."""
    result = [int(x.strip()) for x in value.split(",")]
    ck.require(len(result) == 4 and result[2] > 0 and result[3] > 0, "Invalid native rectangle")
    return result


def class_values(raw):
    """Keep actual class-declared value indices and icon/script/visibility properties."""
    root = ET.fromstring(raw)
    values = {}
    for node in root.iter():
        if node.tag in ("value0", "value1", "value2", "value3"):
            ck.require(node.tag not in values, "Duplicate class value")
            values[node.tag] = dict(node.attrib)
    return dict(id=root.attrib["id"], parent=root.get("parent"), values=values,
                interfaces=[n.attrib["interface"] for n in root.findall("properties") if "interface" in n.attrib])


def inspect(source):
    """Audit the original layouts without claiming native rendering or minimap codec parity."""
    assets, data = ck.Pack(source/"assets.pak"), ck.Pack(source/"data.pak")
    classes = {}
    for name in ("BASETOWNBUILDING", "BASETOWNHALL", "BASEVILLAGE", "BASESHIPYARD", "BASEBARRACKS", "OUTPOST", "WAGON", "TRADER", "SHIPS"):
        key = f"CLASSES\\{name}.SC.XML"
        raw = data.read(key)
        classes[name] = dict(source=key, sha256=hashlib.sha256(raw).hexdigest(), **class_values(raw))
    for name in ("BASETOWNBUILDING", "BASEVILLAGE"):
        ck.require(list(classes[name]["values"]) == ["value0", "value1", "value2", "value3"], "Unexpected settlement rows")
    for name in ("BASESHIPYARD", "OUTPOST"):
        ck.require(list(classes[name]["values"]) == ["value1", "value2", "value3"], "Unexpected storage-only rows")
    ck.require(list(classes["WAGON"]["values"]) == ["value2", "value3"]
               and classes["TRADER"]["parent"] == classes["SHIPS"]["parent"] == "Wagon", "Unexpected transport rows")
    layouts = {}
    frames = []
    for nation in ("GAUL", "ROME"):
        key = f"INTERFACE\\INFOBAR\\INFOBAR_{nation}.INI"
        raw = data.read(key)
        info = ini(raw)
        rows = [rect(info[f"Value{i}Icon"]["RectWH"]) for i in range(4)]
        ck.require(rows == [[353,3+i*19,20,20] for i in range(4)], "Unexpected infobar geometry")
        holder, queue = info["Holder"], info["Queue"]
        ck.require(rect(holder["Rect"]) == rect(queue["Rect"]) == [504,2,1010,78]
                   and holder.getint("IconWidth") == queue.getint("IconWidth") == 70,
                   "Unexpected holder geometry")
        layouts[nation] = dict(source=key, sha256=hashlib.sha256(raw).hexdigest(), rows=rows,
                              portrait=rect(info["ThumbFrame"]["RectWH"]), holder=rect(holder["Rect"]),
                              sourceBackground=rect(info["Background"]["RectWH"]),
                              queueFrame=queue["TrainFrameImage"], holderFrame=holder["NoSelFrameImage"])
        for name in ("FRAMEMAIN", "FRAMEWNMB", "BACKFRAME"):
            path = f"INTERFACE\\INFOBAR\\{nation}\\{name}.BMP"
            payload = assets.read(path)
            width,height,pixels = hud.decode_bmp(payload, (0,255,0))
            frames.append(dict(source=path,width=width,height=height,
                               sha256=hashlib.sha256(payload).hexdigest(), rgbaSha256=hashlib.sha256(pixels).hexdigest()))
    path = r"INTERFACE\INFOBAR\COMMON\HEART_ICO.BMP"
    payload = assets.read(path)
    width,height,pixels = hud.decode_bmp(payload,(0,0,0))
    frames.append(dict(source=path,width=width,height=height,sha256=hashlib.sha256(payload).hexdigest(),
                       rgbaSha256=hashlib.sha256(pixels).hexdigest()))
    raw = data.read(r"INTERFACE\COMMON\MINIMAP.INI")
    mm = ini(raw)
    ck.require(rect(mm["MiniMap"]["RectWH"]) == [0,0,273,292], "Unexpected minimap frame")
    palette, cache = {}, {}
    for season in terrain.SEASONS:
        rows = []
        for layer in terrain.read_layers(assets,season):
            path = layer["entry"]
            if path not in cache:
                payload = assets.read(path)
                width,height,pixels = ck.decode_vq(payload)
                cache[path] = dict(entry=path,width=width,height=height,rgb=mean_rgb(pixels),
                                   sha256=hashlib.sha256(payload).hexdigest())
            rows.append(dict(layer=layer["z"],minimap=layer["attributes"]["minimap"],**cache[path]))
        palette[season] = rows
    return dict(schema=1,classes=classes,layouts=layouts,frames=frames,
                minimap=dict(frame=rect(mm["MiniMap"]["RectWH"]), clientExpression=mm["Area"]["RectWH"],
                             sha256=hashlib.sha256(raw).hexdigest(), nativeMinimapDecoded=False,
                             palettePolicy="Mean decoded VQ terrain texels; not the source minimap BMP palette",
                             palette=palette))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    args.output.write_text(json.dumps(inspect(args.source),indent=2)+"\n", encoding="utf-8")
