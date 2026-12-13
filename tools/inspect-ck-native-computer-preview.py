#!/usr/bin/env python3
"""Audit the optional computer-fortress preview, preserving source slots and blocked owners."""
import argparse
from collections import Counter
import hashlib
import importlib.util
import json
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location("computer_preview_gameplay", Path(__file__).with_name("inspect-ck-native-gameplay.py"))
gameplay = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = gameplay
spec.loader.exec_module(gameplay)
HALLS = {"gtownhall", "rtownhall"}


def sparse_teams(players, experimental=True):
    """Interpret only the existing symmetric equivalence-group preview pattern."""
    slots = [int(p.get("id")) for p in players]
    if not 2 <= len(slots) <= 8 or len(set(slots)) != len(slots) or any(not 0 <= i < 8 for i in slots):
        return None
    groups = []
    for player, slot in zip(players, slots):
        row = player.get("relations", "")
        if len(row) != 128:
            return None
        group = set()
        for i in range(16):
            val = row[i*8:i*8+8]
            if i == slot:
                if val != "00000035":
                    return None
                group.add(i)
            elif experimental and i in slots and val == "00000015":
                group.add(i)
            elif val != "00000000":
                return None
        groups.append(group)
    if any(groups[slots.index(member)] != group for group in groups for member in group):
        return None
    teams = [min(group) for group in groups]
    return teams if len(set(teams)) >= 2 else None


def review(properties, players, objects, width, height):
    """Evaluate every independent blocker with all explicit preview switches enabled."""
    blockers = set()
    required = {"season": "spring", "start_map": "1", "single_only": "0", "user_interface": "0"}
    for key, value in required.items():
        if properties.get(key) != value:
            blockers.add("game:" + key)
    if properties.get("start_player") not in ("0", "1"):
        blockers.add("game:start_player")
    name, limit = gameplay.layout.preview_victory(properties, True)
    if limit is None:
        blockers.add("game:victory")
    sites = objects.findall("settlement")
    homes = {}
    for site in sites:
        if site.get("classoffirstbuilding", "").lower() in HALLS:
            homes.setdefault(site.get("player"), []).append(site)
    humans = [p for p in players if int(p.get("id")) < 8 and p.get("control") in ("Human", "Both")]
    computers = [p for p in players if int(p.get("id")) < 8 and p.get("control") == "Computer"
                 and str(int(p.get("id"))+1) in homes]
    participants = sorted(humans+computers, key=lambda p: int(p.get("id")))
    if len(humans) < 2:
        blockers.add("player:count")
    mixed = []
    computer_nation_overrides = []
    for index, player in enumerate(participants):
        slot = int(player.get("id"))
        if not computers and slot != index:
            blockers.add("player:control_or_slot")
        if player.get("control") == "Human":
            blockers.add("player:human_only")
        if player.get("race") not in ("Roman", "Gaul"):
            blockers.add("player:race")
        if player.get("allied") not in (("0", "1") if computers else ("0",)):
            blockers.add("player:allied")
        for key, value in (("bonus", "-1"), ("AI", ""), ("difficulty", "3")):
            if player.get(key) != value:
                blockers.add("player:" + key)
        if not (0 <= int(player.get("startx")) < width and 0 <= int(player.get("starty")) < height):
            blockers.add("player:start")
        halls = homes.get(str(slot+1), [])
        if len(halls) != 1:
            blockers.add("home:missing_or_ambiguous")
        elif halls[0].get("classoffirstbuilding", "").lower() != {"Roman":"rtownhall","Gaul":"gtownhall"}.get(player.get("race")):
            mixed.append(slot)
            if player in computers:
                computer_nation_overrides.append(dict(slot=slot,declared=player.get("race"),
                    fortress=halls[0].get("classoffirstbuilding"),preview_nation="Roman" if halls[0].get("classoffirstbuilding","").lower()=="rtownhall" else "Gaul"))
    teams = sparse_teams(participants)
    if teams is None:
        blockers.add("player:relations")
    known = {str(int(p.get("id"))+1) for p in participants} | {None, "15", "16"}
    # Use the previously audited narrow Stonehenge exception, not a general neutral-owner conversion.
    old = gameplay.layout.review_layout(properties, players, objects, width, height, teams=True, layout=True, victory=True)
    permitted = set(old["owner_independent_landmarks"])
    unknown = Counter()
    for site in sites:
        cls = site.get("classoffirstbuilding", "").lower()
        members = list(site.iter("scriptobj"))
        if site.get("player") not in known and not (len(members)==1 and members[0].get("num") in permitted):
            blockers.add("owner:unmapped_settlement")
        if cls in gameplay.ECONOMIC:
            if sum(o.get("class", "").lower()==cls for o in members)!=1:
                blockers.add("settlement:anchor")
            try:
                gameplay.inventory(site)
            except ValueError:
                blockers.add("settlement:inventory")
    for obj in objects.iter("scriptobj"):
        owner = obj.get("player")
        if owner not in known and obj.get("num") not in permitted:
            unknown[owner] += 1
            blockers.add("owner:unmapped_object")
    computer_owners = {str(int(p.get("id"))+1) for p in computers}
    return dict(compatible=not blockers, blockers=sorted(blockers), local_slots=[int(p.get("id")) for p in humans],
                computer_slots=[int(p.get("id")) for p in computers], teams=teams, mixed_home_slots=mixed,
                computer_nation_overrides=computer_nation_overrides,
                computer_owned_objects=sum(o.get("player") in computer_owners for o in objects.iter("scriptobj")),
                unmapped_object_counts=dict(sorted(unknown.items())), previous_candidate=old["compatible"])



def connectivity(info, payloads, objects, players):
    """Independently label source-grid four-neighbour regions (optional NumPy/SciPy diagnostic)."""
    import numpy as np
    from scipy import ndimage
    width, height = info["width"], info["height"]
    pass_raw, terrain_raw = payloads["Terrain.pass.grid"], payloads["Terrain.terrain.grid"]
    ph = gameplay.maps.grid_header(pass_raw,"Terrain.pass.grid",width,height)
    th = gameplay.maps.grid_header(terrain_raw,"Terrain.terrain.grid",width,height)
    if ph["step"] != 16 or ph["bits"] != 1 or th["step"] != 64 or th["bits"] != 4:
        raise ValueError("Unexpected source grid layout")
    cols, rows = ph["columns"], ph["rows"]
    blocked = np.unpackbits(np.frombuffer(pass_raw[20:],dtype=np.uint8),bitorder="little")[:cols*rows].reshape(rows,cols)
    packed = np.frombuffer(terrain_raw[20:],dtype=np.uint8)
    terrain = np.empty(packed.size*2,dtype=np.uint8)
    terrain[::2] = packed & 15
    terrain[1::2] = packed >> 4
    terrain = terrain[:th["rows"]*th["columns"]].reshape(th["rows"],th["columns"])
    water = (terrain==12)|(terrain==13)
    land = (blocked==0)&~water.repeat(4,axis=0).repeat(4,axis=1)
    labels, count = ndimage.label(land)
    metrics = Counter(static_regions=int(count), free_cells=int(land.sum()))
    start_regions = set()
    for player in players:
        if int(player.get("id"))>=8 or player.get("control") not in ("Human","Both"):
            continue
        x,y = int(player.get("startx")),int(player.get("starty"))
        metrics["declared_local_starts"] += 1
        if not (0<=x<width and 0<=y<height) or labels[y//16,x//16]==0:
            metrics["blocked_local_starts"] += 1
        else:
            start_regions.add(int(labels[y//16,x//16]))
    metrics["free_local_start_regions"] = len(start_regions)
    for site in objects.findall("settlement"):
        cls = site.get("classoffirstbuilding","").lower()
        if cls not in gameplay.ECONOMIC:
            continue
        anchors = [o for o in site.iter("scriptobj") if o.get("class","").lower()==cls]
        if len(anchors)!=1:
            continue
        x,y = int(anchors[0].get("x")),int(anchors[0].get("y"))
        if not (0<=x<width and 0<=y<height):
            continue
        metrics["economic_anchors"] += 1
        candidates = set()
        # The exact center can be used if it is free.
        anchor_region = int(labels[y//16,x//16])
        if anchor_region:
            candidates.add(anchor_region)
        for cy in range(max(0,(y-250)//16),min(rows,(y+250)//16+1)):
            for cx in range(max(0,(x-250)//16),min(cols,(x+250)//16+1)):
                if (cx*16+8-x)**2+(cy*16+8-y)**2<=250**2:
                    region = int(labels[cy,cx])
                    if region:
                        candidates.add(region)
        if not candidates:
            metrics["anchors_without_approach"] += 1
        elif len(candidates)>1:
            metrics["anchors_with_multiple_approach_regions"] += 1
        if candidates and candidates & start_regions:
            metrics["anchors_connected_to_free_local_start"] += 1
    return dict(metrics)


def inspect(root, include_connectivity=False):
    data = gameplay.layout.backlog.admission.source.footprints.ck.Pack(root / "data.pak")
    rules = {name: hashlib.sha256(data.read(name)).hexdigest() for name in sorted(data.entries)
             if name.startswith(("AI\\DEFENSIVE\\","AI\\CHAOTIC\\")) and name.endswith((".VS",".INI",".TXT"))}
    rows = []
    for path in sorted((root / "Scenarios").iterdir()):
        if path.suffix.lower() != ".bfhp":
            continue
        info, payloads, objects = gameplay.maps.read_map(path)
        props = ET.fromstring(payloads["game.xml"]).find("properties").attrib
        players = [ET.fromstring(payloads[f"player{i}.xml"]) for i in range(16)]
        result = review(props,players,objects,info["width"],info["height"])
        result.update(name=info["name"],filename=path.name,sha256=info["sourceSha256"])
        if include_connectivity:
            result["static_connectivity"] = connectivity(info,payloads,objects,players)
        rows.append(result)
    totals = Counter()
    for row in rows:
        totals.update(row.get("static_connectivity",{}))
    return dict(schema=1,map_count=len(rows),static_connectivity_totals=dict(totals),previous_candidates=sum(r["previous_candidate"] for r in rows),
                opt_in_candidates=sum(r["compatible"] for r in rows),ai_rule_hashes=rules,maps=rows,
                limitations=["Computer owners require a source slot below eight and one unique authored fortress.",
                             "The source relation pattern is only a provisional team grouping; allied flags are not independently interpreted.",
                             "Selectable race is retained; the computer-only preview uses the fortress nation when they differ.",
                             "No named AI interpreter, disabled-owner garrisons, human-only multiplayer, or Unity runtime acceptance."])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source",type=Path,required=True)
    parser.add_argument("--output",type=Path,required=True)
    parser.add_argument("--connectivity",action="store_true",help="Optional independent four-neighbour audit (requires NumPy and SciPy)")
    args = parser.parse_args()
    with args.output.open("x",encoding="utf-8") as output:
        json.dump(inspect(args.source,args.connectivity),output,indent=2)
        output.write("\n")


if __name__ == "__main__":
    main()
