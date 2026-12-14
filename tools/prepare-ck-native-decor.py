#!/usr/bin/env python3
"""Export local authored-map static objects and original decoration types.

Supported indexed and RGB555 RLE crops are published. Unsupported encodings and absent
entities are recorded explicitly; frame zero is a static preview, not animation.
"""
import argparse
import configparser
import hashlib
import importlib.util
import json
from pathlib import Path
import sys
import tempfile
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location("ck_native_decor_arch", Path(__file__).with_name("prepare-ck-architecture.py"))
arch = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = arch
spec.loader.exec_module(arch)
ck = arch.ck

STATIC_CLASSES = ('gtower01', 'gtower02', 'rtower01', 'rtower02', 'gvillage', 'rvillage', 'ghouse1', 'ghouse2', 'ghouse3', 'ghouse4', 'ghouse5', 'ghouse6', 'rhouse03', 'rhouse05', 'rhouse06', 'rarch', 'swamp', 'swamp1', 'swamp2', 'sanctuary', 'crops1', 'crops2', 'cropsfield', 'field3', 'field4', 'well1', 'well2', 'boulder', 'deadtree', 'oakstump', 'stonepile', 'treetrunk', 'sculltree', 'tent01', 'tent02', 'tent03', 'teleportrocks_3', 'teleportrocks_4', 'teleportrocks_5', 'cliffdirt', 'cliffs1', 'cliffs2', 'cliffs3', 'cliffs7', 'waterrocks01', 'waterrocks02', 'waterrocks03', 'waterrocks04', 'boat_wreck', 'ship_wreck', 'ship_wreck2', 'ruin_door01', 'ruin_door02', 'dolmen1', 'dolmen2', 'dolmen3', 'dolmen4', 'kolona1', 'kolona2', 'fountain', 'statue1', 'tombstone', 'lionthrone', 'grobj01', 'grobj02', 'sed2', 'ruins', 'fish', 'witch hut', 'chest')
SEASONS = ("spring", "autumn", "winter")


def candidates(data, assets, season):
    """Resolve class IDs and aliases from original declarations, and grid IDs from DECORS.INI."""
    ck.require(season in SEASONS, "Invalid native decor season")
    key = "entity_" + season
    classes = {}
    for entry in sorted(data.entries):
        if not entry.startswith("CLASSES\\") or not entry.endswith(".SC.XML"):
            continue
        node = ET.fromstring(data.read(entry))
        for name in (node.get("id"), node.get("altid")):
            if name:
                classes[name.lower()] = (entry, node)
    for name in STATIC_CLASSES:
        if name not in classes:
            yield name, None, "Missing class declaration"
            continue
        entry, node = classes[name]
        yield name, node.get(key) or node.get("entity"), entry
    ini = "DECORS\\DECORS.INI"
    parser = configparser.ConfigParser(interpolation=None, strict=False)
    parser.read_string(assets.read(ini).decode("latin-1"))
    seen = set()
    for section in parser.sections():
        node = parser[section]
        if "type" not in node:
            continue
        kind = int(node["type"])
        ck.require(0 < kind < 256 and kind not in seen, "Duplicate or invalid decoration type")
        seen.add(kind)
        yield f"decor-{kind:03d}", node.get(key) or node.get("entity"), ini


def make_atlas(items, season, schema):
    """Pack largest crops first for bounded memory, then sort metadata by stable ID."""
    order = sorted(items, key=lambda k: (-items[k][3], -items[k][2], k))
    ck.require(bool(order), "No supported native decor crops")
    height, positions, pixels = arch.build_atlas([items[k] for k in order])
    entries = []
    for name, (x, y) in zip(order, positions):
        left, top, width, h, _ = items[name]
        entries.append(dict(id=name, x=x, y=y, left=left, top=top, width=width, height=h))
    png = ck.png_bytes(arch.ATLAS_WIDTH, height, pixels)
    return dict(schema=schema, season=season, width=arch.ATLAS_WIDTH, height=height,
                sha256=hashlib.sha256(png).hexdigest(), pixelsPerWorldUnit=44.0,
                entries=sorted(entries, key=lambda e: e["id"])), png


def vegetation_timeline(root):
    """Recognize the observed ambiguous tree/crop declaration without assigning playback rows."""
    animations = root.findall("./anims/anim")
    if len(animations) != 1:
        return None
    anim = animations[0]
    replacements = anim.findall("replace")
    if len(replacements) != 1:
        return None
    replace = replacements[0]
    image = root.find(f"./images/image[@idx='{replace.get('image')}']")
    if image is None or image.get("remaping") != "pingpong":
        return None
    layer = root.find(f"./layers/layer[@idx='{replace.get('layer')}']")
    durations = [int(f.attrib["duration"]) for f in anim.findall("frame")]
    ck.require(layer is not None and layer.get("image") == image.get("idx")
               and image.get("drawmode") == "normal" and image.get("columns") == "1"
               and image.get("rows") == "11" and anim.get("frames") == "13"
               and len(durations) == 13 and all(0 < t <= 60000 for t in durations)
               and anim.get("startstate") == anim.get("endstate"), "Unexpected vegetation declaration")
    ck.require(all(replace.get(k) == layer.get(k) for k in ("offsetx", "offsety")),
               "Vegetation replacement origin differs from idle origin")
    return replace, image, durations, int(anim.attrib["duration"])


def vegetation_rows(assets, stream, key):
    """Compose the six stored source rows with unchanged static layers and preserve anchors."""
    raw = assets.read(key)
    root = ET.fromstring(raw)
    timeline = vegetation_timeline(root)
    if timeline is None:
        return None
    replace, image, durations, declared = timeline
    _, digest, layers = arch.load_entity_key(assets, stream, key)
    layer = next(l for l in layers if l["index"] == int(replace.attrib["layer"]))
    ck.require(all(l["frameCount"] == 1 for l in layers if l is not layer),
               "Multiple animated vegetation layers are not supported")
    source = layer["entry"]
    payload = assets.read(source)
    sprite = ck.Sprite(payload)
    ck.require(sprite.rows == 6 and sprite.columns == 1 and sprite.kind in (0, 1),
               "Unexpected vegetation sprite grid")
    crops = []
    for row, frame in enumerate(sprite.frames):
        updated = dict(layer, x=int(replace.attrib["offsetx"])+frame.x,
                       y=int(replace.attrib["offsety"])+frame.y, width=frame.width,
                       height=frame.height, pixels=sprite.decode(stream,row,player_color=False))
        crops.append(arch.compose([updated if l is layer else l for l in layers]))
    ck.require(crops[0] == arch.compose(layers), "Vegetation row zero differs from static body")
    return dict(entity=key, entitySha256=digest, source=source,
                sourceSha256=hashlib.sha256(payload).hexdigest(), remap=image.attrib["remaping"],
                declaredDuration=declared, frameDurations=durations, durationSum=sum(durations),
                logicalRows=int(image.attrib["rows"]), storedRows=sprite.rows,
                candidatePingPongRows=list(range(sprite.rows))+list(range(sprite.rows-2,-1,-1)),
                rows=[dict(row=i,left=c[0],top=c[1],width=c[2],height=c[3],
                           rgbaSha256=hashlib.sha256(c[4]).hexdigest()) for i,c in enumerate(crops)],
                playbackEstablished=False), crops


# The stored frames are verified; the original playback semantics are not.
VEGETATION_PREVIEW_DURATIONS = (140, 200, 300, 140, 400, 500, 200, 140, 200, 500, 300, 140, 300)


def vegetation_frames(data, assets, stream, season):
    """Export all seasonal aliases for optional in-game comparison, retaining independent shadows."""
    crops, evidence, cached = {}, [], {}
    for name, entity, _ in candidates(data, assets, season):
        if not entity:
            continue
        key = ck.canonical(entity[7:])
        if key not in cached:
            cached[key] = vegetation_rows(assets, stream, key)
        result = cached[key]
        if result is None:
            continue
        record, rows = result
        ck.require(tuple(record["frameDurations"]) == VEGETATION_PREVIEW_DURATIONS
                   and record["declaredDuration"] == 6200, "Unexpected vegetation preview clock")
        for i, crop in enumerate(rows):
            crops[f"{name}-vegetation-{i:02d}"] = crop
        evidence.append(dict(record, id=name))
    ck.require(len(evidence) == {"spring": 18, "autumn": 19, "winter": 6}[season],
               "Incomplete vegetation alias set")
    return crops, evidence


def fish_frames(assets, stream):
    """Decode all authored swimming crops, validating the observed timeline and opacity."""
    key = r"ENTITIES\UNITS\FISH\FISH.ENT.XML"
    raw = assets.read(key)
    root = ET.fromstring(raw)
    anim = root.find("./anims/anim")
    layer = root.find("./layers/layer")
    replace = anim.find("replace")
    image = root.find("./images/image")
    durations = [int(f.attrib["duration"]) for f in anim.findall("frame")]
    ck.require(anim.get("name") == "Fish_Swimming" and durations == [0] + [72]*10 + [0]
               and int(anim.get("duration")) == 720 and layer.get("percent") == "50"
               and image.get("remaping") == "none" and image.get("columns") == "8"
               and image.get("rows") == "10", "Unexpected fish animation definition")
    source = key.rsplit("\\", 1)[0] + "\\" + image.attrib["file"].upper() + ".RLE.MMP"
    payload = assets.read(source)
    sprite = ck.Sprite(payload)
    ck.require(sprite.rows == 10 and sprite.columns == 8 and sprite.kind == 1,
               "Unexpected fish sprite layout")
    crops = {}
    for i, frame in enumerate(sprite.frames):
        crops[f"fish-swim-{i:02d}"] = (
            int(replace.attrib["offsetx"]) + frame.x, int(replace.attrib["offsety"]) + frame.y,
            frame.width, frame.height, sprite.decode(stream, i, player_color=False))
    return crops, dict(entity=key, entitySha256=hashlib.sha256(raw).hexdigest(),
                       source=source, sourceSha256=hashlib.sha256(payload).hexdigest(),
                       rows=10, directions=8, frameDuration=72, duration=720, opacityPercent=50)


MOTION_ROWS = {"fountain": 5, "oakstump": 7, "well1": 5, "well2": 14}


def motion_frames(data, assets, stream, season):
    """Decode only exact one-layer looping motions with unchanged static shadows."""
    crops, evidence = {}, []
    for name, entity, _ in candidates(data, assets, season):
        if name not in MOTION_ROWS:
            continue
        key = ck.canonical(entity[7:])
        raw = assets.read(key)
        root = ET.fromstring(raw)
        anim = root.find("./anims/anim")
        rows = MOTION_ROWS[name]
        durations = [int(f.attrib["duration"]) for f in anim.findall("frame")]
        replaces = anim.findall("replace")
        ck.require(len(root.findall("./anims/anim")) == 1 and len(replaces) == 1
                   and durations == [0] + [200]*rows + [0]
                   and int(anim.get("duration")) == rows*200
                   and anim.get("startstate") == anim.get("endstate"), "Unexpected decor timeline")
        replace = replaces[0]
        layer = root.find(f"./layers/layer[@idx='{replace.attrib['layer']}']")
        image = root.find(f"./images/image[@idx='{replace.attrib['image']}']")
        ck.require(layer is not None and image is not None and layer.get("image") == image.get("idx")
                   and image.get("drawmode") == "normal" and image.get("remaping") == "none"
                   and image.get("columns") == "1" and int(image.get("rows")) == rows
                   and len(root.findall("./layers/layer")) == (1 if name == "oakstump" else 2), "Unexpected decor layer mapping")
        if name != "oakstump":
            shadow = next(n for n in root.findall("./layers/layer") if n != layer)
            shadow_image = root.find(f"./images/image[@idx='{shadow.attrib['image']}']")
            ck.require(shadow_image.get("drawmode") == "shadow" and shadow_image.get("rows") == "1"
                       and shadow_image.get("columns") == "1", "Nonstatic decor shadow")
        source = key.rsplit("\\",1)[0] + "\\" + image.attrib["file"].upper() + ".RLE.MMP"
        payload = assets.read(source)
        sprite = ck.Sprite(payload)
        ck.require(sprite.rows == rows and sprite.columns == 1 and sprite.kind in (0,1), "Unexpected decor sprite")
        for i, frame in enumerate(sprite.frames):
            crops[f"{name}-motion-{i:02d}"] = (int(replace.attrib["offsetx"])+frame.x,
                int(replace.attrib["offsety"])+frame.y,frame.width,frame.height,sprite.decode(stream,i))
        evidence.append(dict(id=name,entity=key,entitySha256=hashlib.sha256(raw).hexdigest(),
            source=source,sourceSha256=hashlib.sha256(payload).hexdigest(),rows=rows,frameDuration=200,duration=rows*200))
    ck.require(len(crops) == sum(MOTION_ROWS.values()), "Incomplete decor motion set")
    return crops, evidence



WRECKS = ("boat_wreck", "ship_wreck", "ship_wreck2")
WRECK_LAYOUT = {
    # (image rows, layer opacity, draw mode), in XML layer order
    "boat_wreck": ((5, 100, "normal"), (5, 100, "shadow"), (5, 50, "normal")),
    "ship_wreck": ((1, 100, "normal"), (1, 100, "shadow"), (5, 100, "normal"), (5, 50, "normal")),
    "ship_wreck2": ((5, 100, "normal"), (5, 100, "shadow"), (5, 100, "normal")),
}


def wreck_frames(data, assets, stream, season):
    """Decode synchronized wreck hull/sail, reflection and shadow crops independently."""
    crops, evidence = {}, []
    for name, entity, _ in candidates(data, assets, season):
        if name not in WRECKS:
            continue
        key = ck.canonical(entity[7:])
        raw = assets.read(key)
        root = ET.fromstring(raw)
        anims = root.findall("./anims/anim")
        ck.require(len(anims) == 1, "Unexpected wreck animation count")
        anim = anims[0]
        ck.require([int(f.attrib["duration"]) for f in anim.findall("frame")] == [0] + [200]*5 + [0]
                   and anim.get("duration") == "1000" and anim.get("startstate") == anim.get("endstate"),
                   "Unexpected wreck timeline")
        images = {i.attrib["idx"]: i for i in root.findall("./images/image")}
        replacements = {i.attrib["layer"]: i for i in anim.findall("replace")}
        nodes = root.findall("./layers/layer")
        layout = WRECK_LAYOUT[name]
        ck.require(len(nodes) == len(layout) and set(replacements) ==
                   {n.attrib["idx"] for n, (rows, _, _) in zip(nodes, layout) if rows == 5},
                   "Unexpected wreck layer mapping")
        decoded, sources = [], []
        for i, (node, (rows, opacity, mode)) in enumerate(zip(nodes, layout)):
            image = images[node.attrib["image"]]
            r = replacements.get(node.attrib["idx"], node)
            ck.require(r.get("image") == image.get("idx") and image.get("drawmode") == mode
                       and image.get("remaping") == "none" and image.get("rows") == str(rows)
                       and image.get("columns") == "1" and int(node.get("percent", "100")) == opacity,
                       "Unexpected wreck image definition")
            path = key.rsplit("\\", 1)[0] + "\\" + image.attrib["file"].upper() + ".RLE.MMP"
            payload = assets.read(path)
            sprite = ck.Sprite(payload)
            ck.require(sprite.rows == rows and sprite.columns == 1 and
                       (sprite.kind == 4 if mode == "shadow" else sprite.kind in (0, 1)),
                       "Unexpected wreck sprite encoding")
            frames = []
            for j, frame in enumerate(sprite.frames):
                pixels = sprite.decode(stream, j, player_color=False)
                if opacity != 100:
                    pixels = bytearray(pixels)
                    for a in range(3, len(pixels), 4):
                        pixels[a] = (pixels[a]*opacity + 50)//100
                    pixels = bytes(pixels)
                frames.append(dict(index=int(node.attrib["idx"]), mode=mode,
                    z=int(node.attrib["z"]), sortY=int(node.get("sortoffsety", "0")),
                    x=int(r.attrib["offsetx"])+frame.x, y=int(r.attrib["offsety"])+frame.y,
                    width=frame.width, height=frame.height, pixels=pixels))
            decoded.append(frames)
            sources.append(dict(source=path, sha256=hashlib.sha256(payload).hexdigest(),
                                rows=rows, opacity=opacity, mode=mode))
        for row in range(5):
            layers = [frames[row if len(frames) == 5 else 0] for frames in decoded]
            reflection = layers[-1]
            ck.require(reflection["mode"] == "normal" and reflection["z"] == 950 and
                       all(l["z"] > 950 for l in layers[:-1] if l["mode"] != "shadow"),
                       "Unexpected wreck draw order")
            body = arch.compose(layers[:-1])
            shadow = arch.compose_shadow(layers[:-1])
            reflect = tuple(reflection[k] for k in ("x", "y", "width", "height", "pixels"))
            for part, crop in (("body", body), ("reflection", reflect), ("shadow", shadow)):
                crops[f"{name}-{part}-{row:02d}"] = crop
        evidence.append(dict(id=name, entity=key, entitySha256=hashlib.sha256(raw).hexdigest(),
                             rows=5, frameDuration=200, duration=1000, layers=sources))
    ck.require(len(crops) == 45, "Incomplete wreck animation set")
    return crops, evidence


def export(source, output, season):
    """Publish a local pack atomically, recording each unsupported source separately."""
    ck.require(not output.exists(), "Output directory already exists")
    data, assets = ck.Pack(source/"data.pak"), ck.Pack(source/"assets.pak")
    bodies, shadows, evidence, failures = {}, {}, [], []
    with (source/"rle.mmp").open("rb") as stream:
        for name, entity, source_entry in candidates(data, assets, season):
            try:
                ck.require(entity and entity.lower().startswith("assets/"), "Missing source entity")
                key = ck.canonical(entity[7:])
                _, digest, layers = arch.load_entity_key(assets, stream, key)
                body = arch.compose(layers)
                shadow = arch.compose_shadow(layers) if any(l["mode"] == "shadow" for l in layers) else None
                bodies[name] = body
                if shadow is not None:
                    shadows[name] = shadow
                evidence.append(dict(id=name, declaration=source_entry, entity=key, entitySha256=digest,
                                     animated=any(l["frameCount"] > 1 for l in layers), hasShadow=shadow is not None))
            except (ValueError, KeyError, ET.ParseError) as ex:
                failures.append(dict(id=name, entity=entity, error=str(ex)))
        swimming, fish_evidence = fish_frames(assets, stream)
        motions, motion_evidence = motion_frames(data, assets, stream, season)
        wrecks, wreck_evidence = wreck_frames(data, assets, stream, season)
        vegetation, vegetation_evidence = vegetation_frames(data, assets, stream, season)
    vegetation_atlas, vegetation_png = make_atlas(vegetation, season, 14)
    motion, motion_png = make_atlas(motions, season, 11)
    wreck, wreck_png = make_atlas(wrecks, season, 12)
    fish, fish_png = make_atlas(swimming, season, 9)
    body, body_png = make_atlas(bodies, season, 7)
    shadow, shadow_png = make_atlas(shadows, season, 8)
    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix=".ck-native-decor-", dir=output.parent) as temp:
        stage = Path(temp)/"pack"
        stage.mkdir()
        for name, descriptor, png in (("architecture",body,body_png),("shadows",shadow,shadow_png),("fish",fish,fish_png),("motion",motion,motion_png),("wreck",wreck,wreck_png),("vegetation",vegetation_atlas,vegetation_png)):
            (stage/(name+".json")).write_text(json.dumps(descriptor, indent=2), encoding="utf-8")
            (stage/(name+".png")).write_bytes(png)
        (stage/"evidence.json").write_text(json.dumps(dict(season=season, exported=evidence, unsupported=failures, fishAnimation=fish_evidence, motionAnimations=motion_evidence, wreckAnimations=wreck_evidence, vegetationAnimations=vegetation_evidence), indent=2), encoding="utf-8")
        stage.rename(output)
    return len(bodies), len(shadows), len(failures)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--season", choices=SEASONS, required=True)
    args = parser.parse_args()
    body, shadow, failed = export(args.source, args.output, args.season)
    print(f"Exported {body} static body variants, 80 fish animation frames and {shadow} shadows; {failed} unsupported (see evidence.json).")
