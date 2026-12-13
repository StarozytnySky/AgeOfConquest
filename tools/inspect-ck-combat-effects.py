#!/usr/bin/env python3
"""Compare original combat effect and catapult crops with a locally generated Fidelity pack."""
import argparse
import hashlib
import importlib
import json
from pathlib import Path
import re
import xml.etree.ElementTree as ET

from PIL import Image

fidelity = importlib.import_module("prepare-ck-fidelity-art")
ck = fidelity.ck


def compare_clip(pack, id, pose, sprite, stream, replace, count, shadow=False):
    """Check all stored RGBA crops and signed anchors against the source, not just the atlas hash."""
    folder = pack / "shadows" / id if shadow else pack / id
    desc = json.loads((folder / (pose+".json")).read_text(encoding="utf-8"))
    ck.require(len(desc["entries"]) == count, "Unexpected crop count")
    rgba = Image.open(folder / (pose+".png")).convert("RGBA")
    ox,oy = int(replace["offsetx"]),int(replace["offsety"])
    for i,entry in enumerate(desc["entries"]):
        fr = sprite.frames[i]
        ck.require((entry["left"],entry["top"],entry["width"],entry["height"]) ==
                   (ox+fr.x,oy+fr.y,fr.width,fr.height), "Crop origin mismatch")
        x,y = entry["x"],entry["y"]
        ck.require(rgba.crop((x,y,x+fr.width,y+fr.height)).tobytes() == sprite.decode(stream,i),
                   "Source pixels differ from atlas")
    return dict(frames=count,atlasSha256=desc["sha256"],
                dimensions=[desc["width"],desc["height"]])


def source_timeline(anim, image, sprite):
    """Report source declaration and physical storage separately; never infer a native trigger."""
    positive = [int(f.attrib["duration"]) for f in anim.findall("frame") if int(f.attrib["duration"])>0]
    return dict(declaredRows=int(image.attrib["rows"]),declaredDirections=int(image.attrib["columns"]),
                storedRows=sprite.rows,storedDirections=sprite.columns,
                declaredDuration=int(anim.attrib["duration"]),positiveDurationSum=sum(positive),
                positiveFrameCount=len(positive),actionTime=int(anim.attrib["action_time"]),
                drawMode=image.attrib["drawmode"],
                gridMatches=(int(image.attrib["rows"])==sprite.rows and int(image.attrib["columns"])==sprite.columns),
                durationMatches=sum(positive)==int(anim.attrib["duration"]))


def inspect(source, pack):
    """Audit the original effect set and all supported catapult poses; include unresolved metadata."""
    assets,data=ck.Pack(source/"assets.pak"),ck.Pack(source/"data.pak")
    effects,catapult,feedback = [],[],[]
    with (source/"rle.mmp").open("rb") as stream:
        for id,folder,name,alias in fidelity.WORLD_EFFECTS:
            key=f"ENTITIES\\VISUALS\\{folder}\\{name}.ENT.XML"
            root=ET.fromstring(assets.read(key))
            anim=next(a for a in root.findall("./anims/anim") if a.get("name","").lower()==alias)
            rep=anim.find("replace[@layer='1']")
            image=root.find(f"./images/image[@idx='{rep.attrib['image']}']")
            path=key.rsplit("\\",1)[0]+"\\"+image.attrib["file"].upper()+".RLE.MMP"
            payload=assets.read(path)
            sprite,boundaries=fidelity.effect_sprite(payload,int(image.attrib["rows"]),int(image.attrib["columns"]))
            audit=compare_clip(pack,id,"idle",sprite,stream,rep.attrib,len(sprite.frames))
            effects.append(dict(id=id,source=path,sourceSha256=hashlib.sha256(payload).hexdigest(),
                                emptyBoundaries=boundaries,**source_timeline(anim,image,sprite),**audit))
        key,root,_=fidelity.extra.entity_for(data,assets,"Catapult")
        for pose,alias,count in (("idle","attack",8),("walk","build",7),("attack","attack",112),
                                 ("destroy","destroy",80),("turn-left","ToLeft",56),("turn-right","ToRight",56)):
            anim=next(a for a in root.findall("./anims/anim") if a.get("name")==alias)
            for layer in (1,2):
                rep=anim.find(f"replace[@layer='{layer}']")
                image=root.find(f"./images/image[@idx='{rep.attrib['image']}']")
                path=key.rsplit("\\",1)[0]+"\\"+image.attrib["file"].upper()+".RLE.MMP"
                payload=assets.read(path)
                sprite=ck.Sprite(payload)
                audit = None
                if not pose.startswith("turn-"):
                    audit=compare_clip(pack,"CatapultDestroy" if pose=="destroy" else "Catapult",
                                       "idle" if pose=="destroy" else pose,sprite,stream,rep.attrib,count,layer==2)
                catapult.append(dict(pose=pose,layer=layer,source=path,sourceSha256=hashlib.sha256(payload).hexdigest(),
                                     remap=image.attrib["remaping"],**source_timeline(anim,image,sprite),audit=audit))
    for key in sorted(data.entries):
        if not key.endswith(".VS"): continue
        raw=data.read(key)
        script=raw.decode("latin-1")
        # Strip line comments so intentionally disabled feedback is not treated as active.
        lines="\n".join(line.split("//",1)[0] for line in script.splitlines())
        names=re.findall(r'CreateFeedback\s*\(\s*"([^"]+)"',lines,re.I)
        if names:
            feedback.append(dict(script=key,sha256=hashlib.sha256(raw).hexdigest(),effects=names))
    priest=next(x for x in feedback if x["script"]==r"SUBAI\PRIEST_ONDIE.VS")
    ck.require("Lightning3" in priest["effects"],"Original Wrath effect not found")
    return dict(schema=1,effects=effects,catapult=catapult,feedbackScripts=feedback,
                effectCrops=sum(x["frames"] for x in effects),
                catapultCrops=sum(x["audit"]["frames"] for x in catapult if x["audit"] is not None),
                limitations=["Physical destruction grid 10x8 conflicts with XML 7x1; 550 ms preview is not native timing.",
                             "Turning grids are audited, not scheduled by the simulation.",
                             "Source normal/clouds draw modes are known, exact blend equations are not.",
                             "No source script establishes native fire/smoke impact or building-health triggers."])


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source",type=Path,required=True)
    parser.add_argument("--pack",type=Path,required=True)
    parser.add_argument("--output",type=Path,required=True)
    args=parser.parse_args()
    report=inspect(args.source,args.pack)
    args.output.write_text(json.dumps(report,indent=2)+"\n",encoding="utf-8")
    print(f"Verified {report['effectCrops']} effect crops and {report['catapultCrops']} catapult body/shadow crops.")


if __name__=="__main__":
    main()
