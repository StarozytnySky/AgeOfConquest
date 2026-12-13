#!/usr/bin/env python3
"""Derive opt-in gate panel hypotheses from original static mask components and type-10 points.

The result is not a native dynamic mask. Never remove any original map pass bit.
"""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location("ck_gate_scenarios", Path(__file__).with_name("inspect-ck-native-scenarios.py"))
source = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = source
spec.loader.exec_module(source)


def components(cells):
    """Find stable eight-connected static mask components."""
    remaining = set(cells)
    result = []
    while remaining:
        queue = [min(remaining)]
        remaining.remove(queue[0])
        for x, y in queue:
            for dx in (-1, 0, 1):
                for dy in (-1, 0, 1):
                    cell = (x + dx, y + dy)
                    if cell in remaining:
                        remaining.remove(cell)
                        queue.append(cell)
        result.append(set(queue))
    return sorted(result, key=lambda group: (-len(group), min(group)))


def distance(a, b):
    """Squared distance on the source lattice."""
    return (a[0]-b[0])**2 + (a[1]-b[1])**2


def line(a, b):
    """Return a deterministic four-connected integer line, including endpoints."""
    x, y = a
    tx, ty = b
    dx, dy = abs(tx-x), abs(ty-y)
    sx, sy = (1 if tx > x else -1), (1 if ty > y else -1)
    ix = iy = 0
    cells = [(x, y)]
    while ix < dx or iy < dy:
        if ix < dx and (iy == dy or (2*ix+1)*dy <= (2*iy+1)*dx):
            x += sx
            ix += 1
        else:
            y += sy
            iy += 1
        cells.append((x, y))
    return cells


def panel_candidate(mask, points, anchor, blocked, land, width, height):
    """Connect type-10 points to distinct static components within four cells.

    Use only map-backed mask endpoints; reject out-of-bounds, water and missing
    contacts rather than modifying static bits or inventing a replacement.
    """
    if len(points) != 3:
        return None
    cx, cy = ((v+7)//16 for v in anchor)
    groups = components({(cx+x, cy-y) for x,y in mask})
    if len(groups) != 2:
        return None
    pts = [(cx+(x+7)//16, cy+(y+7)//16) for x,y in points]
    first, last = max(((i,j) for i in range(3) for j in range(i+1,3)),
                      key=lambda pair: (distance(pts[pair[0]],pts[pair[1]]),pair))
    middle = 3-first-last
    a, b = pts[first], pts[last]
    available = [{p for p in group if 0 <= p[0] < width and 0 <= p[1] < height and blocked(p)} for group in groups]
    if not all(available):
        return None
    ends = []
    for left,right in (available,available[::-1]):
        p = min(left,key=lambda cell:(distance(a,cell),cell))
        q = min(right,key=lambda cell:(distance(b,cell),cell))
        if max(distance(a,p),distance(b,q)) <= 16:
            ends.append((distance(a,p)+distance(b,q),p,q))
    if not ends:
        return None
    _, p, q = min(ends)
    path = set()
    chain = [p,a,pts[middle],b,q]
    for start,end in zip(chain,chain[1:]):
        path.update(line(start,end))
    if any(not (0 <= x < width and 0 <= y < height) or not land((x,y)) for x,y in path):
        return None
    dynamic = sorted((height-1-y)*width+x for x,y in path if not blocked((x,y)))
    if not dynamic:
        return None
    return dynamic


def inspect(root):
    """Audit every gate and export only accepted geometric candidates, not original assets."""
    data = source.footprints.ck.Pack(root / "data.pak")
    assets = source.footprints.ck.Pack(root / "assets.pak")
    classes = {}
    evidence = {}
    for entry in sorted(data.entries):
        if not entry.startswith("CLASSES\\") or not entry.endswith(".SC.XML"):
            continue
        node = ET.fromstring(data.read(entry))
        cls = node.get("id","").lower()
        if not re.fullmatch(r"ggate[0-7]|rwalll0[0-7]",cls):
            continue
        seasonal = []
        for season in source.footprints.SEASONS:
            key = source.footprints.ck.canonical((node.get("entity_"+season) or node.get("entity"))[7:])
            definition = ET.fromstring(assets.read(key))
            raw = assets.read(key.rsplit("\\",1)[0]+"\\"+definition.get("pass_file").upper())
            mask, summary = source.footprints.mask_summary(raw)
            pts = [(int(p.get("x")),int(p.get("y"))) for p in definition.findall("./points/point") if p.get("type")=="10"]
            seasonal.append((mask,pts,summary["sha256"]))
        if any(row[1:] != seasonal[0][1:] for row in seasonal[1:]):
            raise ValueError("Season-specific gate geometry: "+cls)
        mask,pts,digest = seasonal[0]
        classes[cls] = (mask,pts)
        evidence[cls] = dict(maskSha256=digest,components=[len(group) for group in components(mask)],pointCount=len(pts))
    if len(classes)!=16:
        raise ValueError("Expected 16 gate classes")
    maps, review = [], []
    for path in sorted((root/"Scenarios").iterdir()):
        if path.suffix.lower()!=".bfhp":
            continue
        info,payloads,objects = source.footprints.maps.read_map(path)
        width,height = info["width"]//16,info["height"]//16
        raw, terrain = payloads["Terrain.pass.grid"][20:],payloads["Terrain.terrain.grid"][20:]
        def blocked(p):
            x,y=p
            i=y*width+x
            return bool((raw[i//8]>>(i%8))&1)
        def land(p):
            x,y=p
            i=(y//4)*(width//4)+x//4
            return ((terrain[i//2]>>(4*(i%2)))&15) not in (12,13)
        rows, rejected = [], []
        for obj in objects.iter("scriptobj"):
            cls=obj.get("class","").lower()
            if cls not in classes:
                continue
            oid=int(obj.get("num"))
            x,y=int(obj.get("x")),int(obj.get("y"))
            mask,points=classes[cls]
            cells=panel_candidate(mask,points,(x,y),blocked,land,width,height)
            if cells is None:
                rejected.append(oid)
                continue
            rows.append(dict(sourceId=oid,className=cls,cells=cells))
        rows.sort(key=lambda row:row["sourceId"])
        maps.append(dict(mapId=info["id"],width=info["width"],height=info["height"],
                         passSha256=hashlib.sha256(payloads["Terrain.pass.grid"]).hexdigest(),
                         objectSha256=hashlib.sha256(payloads["map.obj.xml"]).hexdigest(),panels=rows))
        review.append(dict(name=info["name"],mapId=info["id"],accepted=len(rows),rejected=len(rejected),rejectedIds=rejected,
                           dynamicSamples=sum(len(row["cells"]) for row in rows)))
    point_scripts = {
        "SUBAI\\BARRACK_TRAIN.VS": "GetExitPoint receives the settlement center as destination",
        "SUBAI\\VILLAGE_TRAINPEASANT.VS": "GetExitPoint receives the requested destination",
        "SUBAI\\UNIT_ENTER.VS": "GetEnterPoint receives the entering unit",
        "SUBAI\\SETTLEMENT_BEHAVIOR_AMBIENT.VS": "GetEnterExit is used by ambient settlement movement",
    }
    script_evidence = {name:dict(sha256=hashlib.sha256(data.read(name)).hexdigest(), finding=finding)
                       for name,finding in point_scripts.items()}
    return dict(schema=1,maps=maps),dict(schema=1,classes=evidence,maps=review,entryExitScripts=script_evidence,
        totals=dict(maps=len(maps),accepted=sum(row["accepted"] for row in review),rejected=sum(row["rejected"] for row in review),
                    dynamicSamples=sum(row["dynamicSamples"] for row in review)),
        limitations=["Four-connected interpolation and endpoint search are hypotheses, not native panel geometry.",
                     "Original static pass bits are never removed. Complete gate admission is required for the opt-in Riverside preview.",
                     "No native or Unity runtime validation."])


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source",type=Path,required=True)
    parser.add_argument("--output",type=Path,required=True,help="Local experimental gate candidate pack")
    parser.add_argument("--report",type=Path,required=True,help="Geometry audit report")
    args=parser.parse_args()
    pack,report=inspect(args.source)
    for path,value in ((args.output,pack),(args.report,report)):
        with path.open("x",encoding="utf-8") as stream:
            json.dump(value,stream,indent=2)
            stream.write("\n")
    print(report["totals"])


if __name__=="__main__":
    main()
