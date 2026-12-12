#!/usr/bin/env python3
"""Export local original shadow silhouettes matched to body clip indices."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import sys
import tempfile
import xml.etree.ElementTree as ET


def load(name, file):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(file))
    module = importlib.util.module_from_spec(spec)
    sys.modules[name] = module
    spec.loader.exec_module(module)
    return module


units = load("shadow_units", "prepare-ck-units.py")
arch = load("shadow_arch", "prepare-ck-architecture.py")
ck = units.ck


def write_atlas(folder, name, width, height, rgba, entries):
    """Write bounded local atlas with indexed crop metadata and provenance digest."""
    folder.mkdir(parents=True, exist_ok=True)
    png = ck.png_bytes(width, height, rgba)
    (folder / (name + ".png")).write_bytes(png)
    result = dict(schema=1, width=width, height=height, sha256=hashlib.sha256(png).hexdigest(),
                  entries=entries, pixelsPerWorldUnit=44.0)
    (folder / (name + ".json")).write_text(json.dumps(result, separators=(",", ":")), encoding="utf-8")
    return result


def unit_clip(pack, stream, key, entity, aliases, folder, pose):
    """Require one shadow frame per actual body frame; never guess missing data."""
    anim = next(a for name in aliases for a in entity.findall("anims/anim") if a.get("name","").lower() == name)
    def image_for(layer):
        replace = anim.find(f"replace[@layer='{layer}']")
        ck.require(replace is not None, "Missing replacement")
        image = entity.find(f"images/image[@idx='{replace.attrib['image']}']")
        ck.require(image is not None, "Missing image")
        source = key.rsplit("\\", 1)[0] + "\\" + image.attrib["file"].upper() + ".RLE.MMP"
        return replace, image, ck.Sprite(pack.read(source))
    _, body_image, body = image_for(1)
    replace, image, sprite = image_for(2)
    ck.require(image.get("drawmode") == "shadow" and sprite.kind == 4 and
               len(sprite.frames) == len(body.frames) and
               image.get("columns") == body_image.get("columns"), "Shadow/body mismatch")
    ck.require(all(0 < f.width <= 512 and 0 < f.height <= 512 for f in sprite.frames), "Invalid shadow crop")
    width, height, placements = units.layout(sprite.frames)
    rgba = bytearray(width * height * 4)
    entries = []
    ox, oy = int(replace.attrib["offsetx"]), int(replace.attrib["offsety"])
    for i, (f, (x, y)) in enumerate(zip(sprite.frames, placements)):
        pixels = sprite.decode(stream, i)
        for row in range(f.height):
            dst = ((y+row)*width+x)*4
            rgba[dst:dst+f.width*4] = pixels[row*f.width*4:(row+1)*f.width*4]
        entries.append(dict(x=x,y=y,width=f.width,height=f.height,left=ox+f.x,top=oy+f.y))
    return write_atlas(folder, pose, width, height, rgba, entries)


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


def export(source, output):
    """Publish complete supported shadow set atomically, recording unsupported clips."""
    ck.require(not output.exists(), "Output directory already exists")
    assets, data = ck.Pack(source/"assets.pak"), ck.Pack(source/"data.pak")
    output.parent.mkdir(parents=True, exist_ok=True)
    report = dict(units=[], architecture=[], unsupported=[])
    with tempfile.TemporaryDirectory(prefix=".ck-shadows-", dir=output.parent) as tmp:
        stage = Path(tmp)/"shadows"
        stage.mkdir()
        with (source/"rle.mmp").open("rb") as stream:
            for id, cls in units.CLASSES:
                key = ck.canonical(ET.fromstring(data.read("CLASSES\\"+cls+".SC.XML")).attrib["entity"][7:])
                entity = ET.fromstring(assets.read(key))
                for pose, aliases in units.POSES:
                    try:
                        d = unit_clip(assets, stream, key, entity, aliases, stage/"units"/id, pose)
                        report["units"].append(dict(id=id, pose=pose, frames=len(d["entries"]), bytes=d["width"]*d["height"]*4))
                    except ValueError as ex:
                        report["unsupported"].append(dict(id=id, pose=pose, reason=str(ex)))
            for season in ("AS","W"):
                items = []
                for id, stem in arch.ENTITIES:
                    _, _, layers = arch.load_entity(assets, stream, stem, season)
                    items.append(compose_shadow(layers))
                # The two original cave definitions have no shadow layers. Append only the camp,
                # preserving every legacy slot and avoiding invented silhouettes.
                camp_id, camp_key = arch.EXTRA_ENTITIES[0]
                ck.require(camp_id == "teuton-camp", "Unexpected architecture slot")
                _, _, layers = arch.load_entity_key(assets, stream, camp_key.format(season=season))
                items.append(compose_shadow(layers))
                height, positions, rgba = arch.build_atlas(items)
                entries = [dict(x=x,y=y,width=w,height=h,left=left,top=top)
                           for (x,y),(left,top,w,h,_) in zip(positions,items)]
                d = write_atlas(stage/("architecture-"+season.lower()), "shadows", arch.ATLAS_WIDTH,height,rgba,entries)
                report["architecture"].append(dict(season=season, frames=len(entries), bytes=d["width"]*d["height"]*4))
        (stage/"report.json").write_text(json.dumps(report,indent=2),encoding="utf-8")
        stage.rename(output)
    return report


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    result = export(args.source, args.output)
    print(f"Exported {len(result['units'])} unit clips, {len(result['architecture'])} building atlases; {len(result['unsupported'])} unsupported clips.")
