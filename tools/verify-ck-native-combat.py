#!/usr/bin/env python3
"""Verify source catapult timing, command ordering and directional rotation endpoints.

The endpoint test ranks aligned RGBA pixel differences, not exact image identity.
The native engine's RotateTo scheduler and projectile physics are not recovered.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re
import runpy
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parent.parent


def compact_script(script):
    """Remove line and block comments, then whitespace, before checking ordering."""
    script = re.sub(r"/\*.*?\*/|//[^\n]*", "", script, flags=re.S)
    return re.sub(r"\s+", "", script)


def rotation_order(script, automatic):
    """Check that the first RotateTo lies before Attack, with the original scatter ordering."""
    text = compact_script(script)
    rotate = text.find(".RotateTo(")
    scatter = text.find("GetCatapultAttackPoint(")
    attack = text.find(".Attack(")
    if min(rotate, scatter, attack) < 0 or max(rotate, scatter) >= attack:
        raise ValueError("Missing or reordered catapult action")
    if (scatter < rotate) != automatic or "bRotated=false;" not in text or "bRotated=true;" not in text:
        raise ValueError("Unexpected source first-turn or scatter order")
    return "scatter_then_rotate" if automatic else "rotate_then_scatter"


def best_column(scores, expected):
    """Reject ambiguous endpoint rankings rather than guessing a direction column."""
    order = sorted(range(len(scores)), key=lambda index: scores[index])
    if len(scores) != 8 or order[0] != expected or scores[order[0]] >= scores[order[1]]:
        raise ValueError("Ambiguous or unexpected rotation endpoint")
    return dict(column=expected, difference=scores[order[0]], runner_up=scores[order[1]])


def endpoints(ck, assets, source):
    from PIL import Image, ImageChops
    prefix = "ENTITIES\\CATAPULT\\"
    idle_key, turn_key = prefix+"CATAPULT_FIRE.RLE.MMP", prefix+"CATAPULT_ROTATION.RLE.MMP"
    idle = ck.Sprite(assets.read(idle_key))
    turn = ck.Sprite(assets.read(turn_key))
    if (idle.columns,idle.rows,turn.columns,turn.rows) != (8,14,8,7):
        raise ValueError("Unexpected physical catapult grids")
    frames = idle.frames[:8] + turn.frames
    x0 = min(f.x for f in frames)
    y0 = min(f.y for f in frames)
    size = (max(f.x+f.width for f in frames)-x0,max(f.y+f.height for f in frames)-y0)

    def image(sprite, i, stream):
        f = sprite.frames[i]
        rgba = sprite.decode(stream,i,player_color=True)
        result = Image.new("RGBA",size)
        result.paste(Image.frombytes("RGBA",(f.width,f.height),rgba),(f.x-x0,f.y-y0))
        return result

    def distance(a,b):
        histogram = ImageChops.difference(a,b).histogram()
        return sum((i%256)*count for i,count in enumerate(histogram))

    records = []
    with (source/"rle.mmp").open("rb") as stream:
        idle_images = [image(idle,i,stream) for i in range(8)]
        for row in (0,6):
            for column in range(8):
                frame = image(turn,row*8+column,stream)
                scores = [distance(frame,reference) for reference in idle_images]
                records.append(dict(row=row,source_column=column,
                    **best_column(scores,(column+(row==6))%8)))
    return dict(method="sum absolute aligned RGBA differences, unique nearest idle column",
                source_entries={k:hashlib.sha256(assets.read(k)).hexdigest() for k in (idle_key,turn_key)},
                records=records)


def verify(source):
    exporter = runpy.run_path(str(ROOT/"tools/prepare-ck-units.py"))
    ck = exporter["ck"]
    data,assets = ck.Pack(source/"data.pak"),ck.Pack(source/"assets.pak")
    key = "ENTITIES\\CATAPULT\\CATAPULT.ENT.XML"
    raw = assets.read(key)
    entity = ET.fromstring(raw)
    clips = {}
    for name in ("attack","ToLeft","ToRight"):
        clip = next(a for a in entity.findall("anims/anim") if a.get("name")==name)
        durations = [int(f.get("duration")) for f in clip.findall("frame")]
        expected = (2234,300) if name=="attack" else (504,0)
        observed = (int(clip.get("duration")),int(clip.get("action_time")))
        if observed != expected or sum(durations)!=observed[0]:
            raise ValueError(f"{name}: unexpected timing")
        clips[name] = dict(duration_ms=observed[0],action_ms=observed[1],frame_durations=durations)
    for layer in (1,2):
        names = [next(a for a in entity.findall("anims/anim") if a.get("name")==name)
                 for name in ("ToLeft","ToRight")]
        replacements = [next(r for r in a.findall("replace") if r.get("layer")==str(layer)) for a in names]
        images = [next(i for i in entity.findall("images/image") if i.get("idx")==r.get("image"))
                  for r in replacements]
        if images[0].get("file")!=images[1].get("file") or [i.get("remaping") for i in images]!=["none","reverse"]:
            raise ValueError("Rotation layer remap changed")
    implementation = (ROOT/"Assets/Game/Simulation/Match.SiegeProjectiles.cs").read_text()
    for name,value in (("CatapultAttackDurationMs",2234),("CatapultAttackActionMs",300),("CatapultTurnDurationMs",504)):
        match = re.search(rf"\b{name}\s*=\s*(\d+)",implementation)
        if not match or int(match[1])!=value:
            raise ValueError(f"Implementation timing mismatch: {name}")
    scripts = {}
    for name in ("CATAPULT_ATTACK","CATAPULT_ATTACK_GROUND","CATAPULT_AUTOFIRE"):
        entry = "SUBAI\\"+name+".VS"
        script = data.read(entry)
        scripts[name] = dict(sha256=hashlib.sha256(script).hexdigest(),
            order=rotation_order(script.decode("latin1"),name=="CATAPULT_AUTOFIRE"))
    entry = "SUBAI\\UNIT_BUILD_CATAPULT.VS"
    crew_script = data.read(entry)
    if ".GetEnterPoint(" not in crew_script.decode("latin1") or ".GotoEnter(" not in crew_script.decode("latin1"):
        raise ValueError("Source crew entry procedure changed")
    constants = data.read("VXCONST.INI").decode("latin1")
    rates = {name:int(re.search(rf"(?m)^{name}\s*=\s*(\d+)",constants)[1])
             for name in ("CatapultBaseFireRate","CatapultAddFireRate","CatapultMaxUnits")}
    if list(rates.values()) != [40,28,10]:
        raise ValueError("Crew fire rates changed")
    baseline = runpy.run_path(str(ROOT/"tools/verify-ck-combat-timing.py"))["verify"](source)
    heroes = []
    for name in ("GHERO01","GHERO02","GHERO03","GHEROWOMAN","NHERO01","NHERO02",
                 "RHERO6","RHERO08","RHERO09","RHERO10","RHERO11","KELTILL","LARAX"):
        cls = ET.fromstring(data.read("CLASSES\\"+name+".SC.XML"))
        source_entity = ck.canonical(cls.get("entity")[7:])
        anim = next(a for a in ET.fromstring(assets.read(source_entity)).findall("anims/anim") if a.get("name")=="attack")
        duration,action = int(anim.get("duration")),int(anim.get("action_time"))
        if (duration,action)!=(892,375):
            raise ValueError(f"Unexpected hero timing: {name}")
        heroes.append(dict(name=name,entity=source_entity,duration_ms=duration,action_ms=action))
    return dict(reference="Celtic Kings: Rage of War",catapult_entity=key,
                catapult_entity_sha256=hashlib.sha256(raw).hexdigest(),clips=clips,scripts=scripts,
                crew_entry_sha256=hashlib.sha256(crew_script).hexdigest(),crew_rates=rates,
                endpoints=endpoints(ck,assets,source),class_timing_records=baseline["records"],hero_timing_records=heroes,
                limitations=["Shortest 45-degree world turns are an implementation policy, not recovered engine logic.",
                    "Aligned endpoint ranking is similarity evidence, not pixel identity or a live capture.",
                    "Native scatter distribution, launch trajectory, AttackWait semantics and GetEnterPoint remain unknown."])


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source",required=True,type=Path)
    parser.add_argument("--output",required=True,type=Path)
    args=parser.parse_args()
    result=verify(args.source)
    args.output.write_text(json.dumps(result,indent=2)+"\n",encoding="utf-8")
    print(f"Verified {len(result['endpoints']['records'])} turn endpoints, {len(result['class_timing_records'])} class records and {len(result['hero_timing_records'])} hero records")
