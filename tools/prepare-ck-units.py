#!/usr/bin/env python3
"""Export local CK unit animation atlases; never redistribute generated assets."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import sys
import tempfile
import xml.etree.ElementTree as ET

SPEC = importlib.util.spec_from_file_location("ck_units_importer", Path(__file__).with_name("import-ck-art.py"))
ck = importlib.util.module_from_spec(SPEC)
sys.modules[SPEC.name] = ck
SPEC.loader.exec_module(ck)

# Stable simulation class IDs; hero visual variants are deliberately explicit.
CLASSES = (
    ("GSwordsman", "GSWORDSMAN"), ("GArcher", "GARCHER"), ("GAxeman", "GAXEMAN"),
    ("GSpearman", "GSPEARMAN"), ("GHorseman", "GHORSEMAN"), ("GWFighter", "GWFIGHTER"),
    ("GVikingLord", "GVIKINGLORD"), ("GDruid", "GDRUID"), ("RHastatus", "RSWORDSMAN"),
    ("RArcher", "RARCHER"), ("RGladiator", "RGLADIATOR"), ("RPrinciple", "RSPEARMAN"),
    ("RScout", "RHORSEMAN"), ("RPraetorian", "RPRETORIAN"), ("RLiberatus", "RLIBERATUS"),
    ("RPriest", "RPRIEST"), ("HeroGaul", "GHERO01"), ("HeroRoman", "RHERO6"),
)
POSES = (("idle", ("idle",)), ("walk", ("walk",)), ("attack", ("attack", "defence")), ("death", ("die",)))
PAD = 2


def timeline(anim, rows, remap="none"):
    """Retain positive XML durations and explicitly flag ambiguous row mappings."""
    durations = [int(f.attrib["duration"]) for f in anim.findall("frame")]
    ck.require(len(durations) == int(anim.attrib["frames"]) and all(0 <= d <= 60000 for d in durations),
               "Invalid animation frame durations")
    positive = [(i-1, d) for i, d in enumerate(durations) if d > 0]
    ck.require(positive and sum(d for _, d in positive) == int(anim.attrib["duration"]),
               "XML animation duration mismatch")
    # Standard clips have zero-duration sentinels. Some files have fewer art rows
    # than positive-duration entries. Preserve all timing and mark the approximation.
    if remap == "pingpong" and len(positive) == 2*rows-1:
        return [d for _, d in positive], list(range(rows))+list(range(rows-2,-1,-1)), True
    exact = all(0 <= row < rows for row, _ in positive)
    if exact:
        mapping = [row for row, _ in positive]
    else:
        mapping = [min(rows-1, i*rows//len(positive)) for i in range(len(positive))]
    return [d for _, d in positive], mapping, exact


def layout(frames):
    """Choose a compact power-of-two shelf atlas with transparent two-pixel gutters."""
    best = None
    for width in (256, 512, 1024, 2048, 4096):
        x = y = PAD
        shelf = 0
        positions = []
        for f in frames:
            w, h = f.width, f.height
            if w + 2*PAD > width:
                break
            if x + w + PAD > width:
                x, y, shelf = PAD, y+shelf+2*PAD, 0
            if y+h+PAD > 4096:
                break
            positions.append((x, y))
            x += w+2*PAD
            shelf = max(shelf, h)
        if len(positions) != len(frames):
            continue
        height = max(64, 1 << (y+shelf+PAD-1).bit_length())
        candidate = (width*height, max(width,height), width, height, positions)
        if best is None or candidate[:3] < best[:3]:
            best = candidate
    ck.require(best is not None, "Animation exceeds atlas budget")
    return best[2:]


def export_clip(pack, stream, key, entity, pose, aliases, output):
    """Resolve the original animation body image and preserve its crop, XML offsets and timing."""
    anim = next(a for name in aliases for a in entity.findall("anims/anim") if a.get("name", "").lower() == name)
    replace = anim.find("replace[@layer='1']")
    ck.require(replace is not None, "Missing animation body replacement")
    image = entity.find(f"images/image[@idx='{replace.attrib['image']}']")
    ck.require(image is not None and image.get("drawmode") in ("index", "player_color", "normal")
               and image.get("remaping", "none") in ("none","pingpong"), "Unsupported body mapping")
    rows, directions = int(image.attrib["rows"]), int(image.attrib["columns"])
    ck.require(1 <= rows <= 64 and directions in (8,12), "Unsupported animation dimensions")
    entry = key.rsplit("\\",1)[0] + "\\" + image.attrib["file"].upper() + ".RLE.MMP"
    payload = pack.read(entry)
    sprite = ck.Sprite(payload)
    ck.require(sprite.kind in (1,2) and len(sprite.frames) % directions == 0, "Body frame count mismatch")
    declared_rows = rows
    rows = len(sprite.frames)//directions
    ck.require(1 <= rows <= 64, "Invalid decoded row count")
    ck.require(all(0 < f.width <= 512 and 0 < f.height <= 512 for f in sprite.frames), "Invalid body crop")
    durations, mapping, exact = timeline(anim, rows, image.get("remaping","none"))
    row_mapping_exact = exact
    exact = exact and declared_rows == rows
    width, height, positions = layout(sprite.frames)
    rgba = bytearray(width*height*4)
    entries = []
    ox, oy = int(replace.attrib["offsetx"]), int(replace.attrib["offsety"])
    for i, (f, (x,y)) in enumerate(zip(sprite.frames,positions)):
        pixels = sprite.decode(stream, i, player_color=image.get("drawmode") == "player_color")
        for row in range(f.height):
            dst = ((y+row)*width+x)*4
            rgba[dst:dst+f.width*4] = pixels[row*f.width*4:(row+1)*f.width*4]
        entries.append(dict(x=x,y=y,width=f.width,height=f.height,left=ox+f.x,top=oy+f.y))
    png = ck.png_bytes(width,height,rgba)
    (output/(pose+".png")).write_bytes(png)
    result = dict(schema=1, pose=pose, width=width,height=height,sha256=hashlib.sha256(png).hexdigest(),
                  rows=rows,directions=directions,durations=durations,timelineRows=mapping,
                  duration=sum(durations), actionTime=int(anim.attrib["action_time"]),
                  exactTimeline=exact, exactRowMapping=row_mapping_exact, declaredRows=declared_rows, entries=entries, pixelsPerWorldUnit=44.0)
    (output/(pose+".json")).write_text(json.dumps(result,separators=(",",":")),encoding="utf-8")
    return dict(pose=pose, source=entry, sha256=hashlib.sha256(payload).hexdigest(),
                animation=anim.attrib, image=image.attrib, exactTimeline=exact, exactRowMapping=row_mapping_exact,
                frames=len(entries), width=width,height=height)


def export(source, output, only=None):
    """Export a complete selected class set atomically; source art remains local."""
    ck.require(not output.exists(), "Output directory already exists")
    chosen = [(id, cl) for id, cl in CLASSES if only is None or id in only]
    ck.require(chosen and (only is None or set(only)=={id for id,_ in chosen}), "Unknown unit class")
    assets, data = ck.Pack(source/"assets.pak"), ck.Pack(source/"data.pak")
    output.parent.mkdir(parents=True,exist_ok=True)
    results = []
    with tempfile.TemporaryDirectory(prefix=".ck-units-",dir=output.parent) as tmp:
        staging=Path(tmp)/"units"
        staging.mkdir()
        with (source/"rle.mmp").open("rb") as stream:
            for id, cls in chosen:
                classkey="CLASSES\\"+cls+".SC.XML"
                raw=data.read(classkey)
                sourcepath=ET.fromstring(raw).attrib["entity"]
                ck.require(sourcepath.lower().startswith("assets/"), "Missing class entity")
                key=ck.canonical(sourcepath[7:])
                entityraw=assets.read(key)
                entity=ET.fromstring(entityraw)
                folder=staging/id
                folder.mkdir()
                clips=[export_clip(assets,stream,key,entity,pose,aliases,folder) for pose,aliases in POSES]
                results.append(dict(id=id, classEntry=classkey,classSha256=hashlib.sha256(raw).hexdigest(),
                                    entity=key,entitySha256=hashlib.sha256(entityraw).hexdigest(),clips=clips))
        (staging/"units.json").write_text(json.dumps(dict(schema=1,classes=results),indent=2),encoding="utf-8")
        staging.rename(output)
    return results


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source",type=Path,required=True)
    parser.add_argument("--output",type=Path,required=True)
    parser.add_argument("--class",dest="classes",action="append",choices=[id for id,_ in CLASSES])
    args=parser.parse_args()
    result=export(args.source,args.output,args.classes)
    print(f"Exported {len(result)} unit visual classes and {sum(len(c['clips']) for c in result)} clips.")


if __name__=="__main__":
    main()
