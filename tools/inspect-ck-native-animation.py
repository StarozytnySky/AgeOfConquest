#!/usr/bin/env python3
"""Verify native vegetation source rows and atmosphere timelines; optionally export local diagnostic atlases."""
import argparse
from collections import defaultdict
import hashlib
import importlib
import json
from pathlib import Path
import tempfile
import xml.etree.ElementTree as ET

decor = importlib.import_module("prepare-ck-native-decor")
fidelity = importlib.import_module("prepare-ck-fidelity-art")
ck = decor.ck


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
    _, digest, layers = decor.arch.load_entity_key(assets, stream, key)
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
        crops.append(decor.arch.compose([updated if l is layer else l for l in layers]))
    ck.require(crops[0] == decor.arch.compose(layers), "Vegetation row zero differs from static body")
    return dict(entity=key, entitySha256=digest, source=source,
                sourceSha256=hashlib.sha256(payload).hexdigest(), remap=image.attrib["remaping"],
                declaredDuration=declared, frameDurations=durations, durationSum=sum(durations),
                logicalRows=int(image.attrib["rows"]), storedRows=sprite.rows,
                candidatePingPongRows=list(range(sprite.rows))+list(range(sprite.rows-2,-1,-1)),
                rows=[dict(row=i,left=c[0],top=c[1],width=c[2],height=c[3],
                           rgbaSha256=hashlib.sha256(c[4]).hexdigest()) for i,c in enumerate(crops)],
                playbackEstablished=False), crops


def exact_effect(assets, stream, key, alias, rows, directions, duration, mode):
    """Validate the source timeline and all raw directional frame crops."""
    raw = assets.read(key)
    root = ET.fromstring(raw)
    anim = next(a for a in root.findall("./anims/anim") if a.get("name") == alias)
    replace = anim.find("replace")
    image = root.find(f"./images/image[@idx='{replace.get('image')}']")
    ck.require(image.get("drawmode") == mode and image.get("remaping") == "none"
               and int(image.get("rows")) == rows and int(image.get("columns")) == directions
               and int(anim.get("duration")) == duration and duration % rows == 0
               and [int(f.get("duration")) for f in anim.findall("frame")] ==
               [0]+[duration//rows]*rows+[0], "Unexpected effect timeline")
    path = key.rsplit("\\",1)[0]+"\\"+image.attrib["file"].upper()+".RLE.MMP"
    payload = assets.read(path)
    sprite, boundaries = fidelity.effect_sprite(payload,rows,directions)
    samples = []
    for i, frame in enumerate(sprite.frames):
        pixels = sprite.decode(stream,i)
        samples.append(dict(row=i//directions,direction=i%directions,
                            left=int(replace.attrib["offsetx"])+frame.x,
                            top=int(replace.attrib["offsety"])+frame.y,
                            width=frame.width,height=frame.height,
                            rgbaSha256=hashlib.sha256(pixels).hexdigest()))
    return dict(entity=key,entitySha256=hashlib.sha256(raw).hexdigest(),source=path,
                sourceSha256=hashlib.sha256(payload).hexdigest(),drawMode=mode,
                duration=duration,rows=rows,directions=directions,emptyBoundaries=boundaries,samples=samples)


def mist_sequence(script):
    """Require the observed intro before the life loop and the repeated second animation."""
    compact = "".join(line.split("//",1)[0] for line in script.splitlines())
    compact = "".join(compact.split())
    intro = compact.find(".PlayAnim(1,.pos);")
    loop = compact.find("while(life>0){")
    repeat = compact.find(".PlayAnim(2,.pos);")
    consume = compact.find(".Consume(price,.GetAnimTime(2),false);")
    erase = compact.find(".Erase();")
    ck.require(0 <= intro < loop < repeat < consume < erase, "Unexpected Mist script sequence")
    return ["fog1_once","fog2_repeat_until_removed"]


def inspect(source, atlas_dir=None):
    """Audit every seasonal alias, deduplicating original entities; no playback is inferred."""
    assets, data = ck.Pack(source/"assets.pak"), ck.Pack(source/"data.pak")
    aliases = defaultdict(list)
    for season in decor.SEASONS:
        for name, entity, _ in decor.candidates(data, assets, season):
            if not entity:
                continue
            key = ck.canonical(entity[7:])
            if vegetation_timeline(ET.fromstring(assets.read(key))) is not None:
                aliases[key].append(dict(season=season,id=name))
    records = []
    with (source/"rle.mmp").open("rb") as stream:
        for index, key in enumerate(sorted(aliases)):
            record, crops = vegetation_rows(assets,stream,key)
            record["aliases"] = aliases[key]
            if atlas_dir is not None:
                descriptor,png = decor.make_atlas({f"row-{i:02d}":c for i,c in enumerate(crops)},"diagnostic",13)
                name = f"vegetation-{index:03d}"
                (atlas_dir/(name+".png")).write_bytes(png)
                (atlas_dir/(name+".json")).write_text(json.dumps(descriptor,indent=2)+"\n",encoding="utf-8")
                record["localAtlas"] = name
                record["atlasSha256"] = descriptor["sha256"]
            records.append(record)
        fog = r"ENTITIES\VISUALS\FOGS\FOGS.ENT.XML"
        water = r"ENTITIES\VISUALS\WATERSTEPS\WATERSTEPS.ENT.XML"
        effects = {alias:exact_effect(assets,stream,fog,alias,15,1,1500,"clouds") for alias in ("fog1","fog2")}
        effects["watersteps"] = exact_effect(assets,stream,water,"watersteps",4,8,800,"normal")
    script = data.read(r"SUBAI\MIST_IDLE.VS")
    mist = data.read(r"CLASSES\MIST.SC.XML")
    ck.require(ET.fromstring(mist).get("entity","").lower() == "assets/entities/visuals/fogs/fogs.ent.xml",
               "Unexpected Mist entity")
    refs = []
    for key in sorted(data.entries):
        if key.endswith(".VS") and b"watersteps" in data.read(key).lower():
            refs.append(key)
    return dict(schema=1,vegetation=records,seasonalAliases=sum(len(r["aliases"]) for r in records),
                uniqueEntities=len(records),uniqueRows=sum(len(r["rows"]) for r in records),
                effects=effects,mistSequence=mist_sequence(script.decode("latin-1")),
                mistScriptSha256=hashlib.sha256(script).hexdigest(),mistClassSha256=hashlib.sha256(mist).hexdigest(),
                waterstepsScriptReferences=refs,
                limitations=["Vegetation row order is storage order, not a validated playback mapping.",
                             "Clouds blend and Watersteps engine trigger are not established.",
                             "This is spell atmosphere, not native fog-of-war."])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source",type=Path,required=True)
    parser.add_argument("--output",type=Path,required=True,help="New local diagnostic directory")
    parser.add_argument("--atlases",action="store_true",help="Include local vegetation row atlas PNG files")
    args = parser.parse_args()
    ck.require(not args.output.exists(),"Output directory already exists")
    args.output.parent.mkdir(parents=True,exist_ok=True)
    with tempfile.TemporaryDirectory(prefix=".ck-animation-",dir=args.output.parent) as temp:
        stage = Path(temp)/"report"; stage.mkdir()
        report = inspect(args.source,stage if args.atlases else None)
        (stage/"evidence.json").write_text(json.dumps(report,indent=2)+"\n",encoding="utf-8")
        stage.rename(args.output)
    print(f"Audited {report['seasonalAliases']} seasonal aliases, {report['uniqueRows']} unique rows and 62 effect crops.")


if __name__ == "__main__":
    main()
