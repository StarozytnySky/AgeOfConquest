#!/usr/bin/env python3
"""Audit overlapping fortification pass-mask hypotheses and native player/ship declarations.

Evidence only: a single claim is not proof of exclusive static collision ownership.
"""
import argparse
from collections import Counter
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location('collision_scenarios', Path(__file__).with_name('inspect-ck-native-scenarios.py'))
source = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = source
spec.loader.exec_module(source)


def packed_color(rgb):
    """Quantize the declared 8-bit RGB palette using RGB555."""
    r, g, b = rgb
    if not all(0 <= c <= 255 for c in rgb):
        raise ValueError('Invalid RGB channel')
    return ((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3)


def summarize_claims(fortifications, others, blocked):
    """Distinguish overlapping claims from exclusively observed hypotheses, not actual owners."""
    fort = Counter(cell for cells in fortifications for cell in set(cells))
    other = {cell for cells in others for cell in cells}
    result = Counter(fortification_claims=sum(fort.values()), unique_cells=len(fort))
    for cell, count in fort.items():
        if not blocked(cell):
            result['unblocked_cells'] += 1
        elif count > 1 or cell in other:
            result['blocked_overlapping_cells'] += 1
        else:
            result['blocked_single_claim_cells'] += 1
    return dict(result)


def inspect(root):
    """Read source archives and maps without modifying them."""
    ck = source.footprints.ck
    data, assets = ck.Pack(root / 'data.pak'), ck.Pack(root / 'assets.pak')
    classes = {}
    for entry in sorted(data.entries):
        if entry.startswith('CLASSES\\') and entry.endswith('.SC.XML'):
            node = ET.fromstring(data.read(entry))
            classes[node.get('id', '').lower()] = node
            if node.get('altid'):
                classes[node.get('altid').lower()] = node
    masks, unavailable = {}, {}
    def mask(cls, season):
        key = (cls, season)
        if key in masks:
            return masks[key]
        node, seen, entity = classes.get(cls), set(), None
        while node is not None and node.get('id') not in seen:
            seen.add(node.get('id'))
            entity = node.get('entity_' + season) or node.get('entity')
            if entity:
                break
            node = classes.get(node.get('parent','').lower())
        result = []
        if entity and entity.lower().startswith('assets/'):
            path = ck.canonical(entity[7:])
            try:
                definition = ET.fromstring(assets.read(path))
                name = definition.get('pass_file')
                if name:
                    raw = assets.read(path.rsplit('\\',1)[0] + '\\' + name.upper())
                    result, _ = source.footprints.mask_summary(raw)
            except (ValueError, KeyError, ET.ParseError) as error:
                unavailable[cls + ':' + season] = str(error)
        masks[key] = result
        return result
    constants = data.read('VXCONST.INI').decode('latin1')
    palette = {k: list(map(int,v.split(','))) for k,v in re.findall(r'(?mi)^(id\d+)\s*=\s*(\d+\s*,\s*\d+\s*,\s*\d+)',constants.split('[zoommap]')[0])}
    palette_values = {packed_color(rgb) for rgb in palette.values()}
    command = next(n for n in ET.fromstring(data.read('COMMANDS.XML')).iter('cmd') if n.get('name')=='buildship')
    scripts = {name: hashlib.sha256(data.read('SUBAI\\'+name+'.VS')).hexdigest() for name in ('SHIPYARD_BUILD_SHIP','SHIP_BOARD','SHIP_BOARD_VERIFY','SHIP_UNBOARD_ALL','SHIP_UNBOARD_ALL_VERIFY')}
    totals, colors, rows = Counter(), Counter(), []
    for path in sorted((root / 'Scenarios').iterdir()):
        if path.suffix.lower() != '.bfhp':
            continue
        info, payloads, objects = source.footprints.maps.read_map(path)
        season = ET.fromstring(payloads['game.xml']).find('properties').get('season','spring')
        w,h = info['width'],info['height']
        raw = payloads['Terrain.pass.grid'][20:]
        fort, other, missing = [], [], Counter()
        for obj in objects.iter('scriptobj'):
            cls = obj.get('class','').lower()
            points = mask(cls,season)
            if not points:
                missing[cls] += 1
                continue
            cells = source.fixed_cells(points,w,h,int(obj.get('x')),int(obj.get('y')))
            (fort if source.footprints.CLASS_PATTERN.fullmatch(cls) else other).append(cells)
        summary = summarize_claims(fort,other,lambda cell: bool(raw[cell>>3] & (1<<(cell&7))))
        summary.update(fortifications=len(fort),other_mask_objects=len(other),unresolved_or_no_mask_objects=sum(missing.values()))
        totals.update(summary)
        slots=[]
        for i in range(8):
            player = ET.fromstring(payloads[f'player{i}.xml'])
            if player.get('control') not in ('Human','Both'):
                continue
            color=int(player.get('color'))
            colors[color]+=1
            slots.append(dict(slot=i,color=color,palette_match=color in palette_values))
        rows.append(dict(name=info['name'],sourceSha256=info['sourceSha256'],season=season,counts=summary,player_colors=slots))
    return dict(schema=1,map_count=len(rows),totals=dict(totals),palette=palette,packed_color_counts=dict(colors),
                matched_slot_colors=sum(n for v,n in colors.items() if v in palette_values),total_slot_colors=sum(colors.values()),
                build_ship={k:command.get(k) for k in ('costgold','costfood','execdelay','traincommand')},ship_scripts=scripts,
                unavailable_mask_classes=unavailable,maps=rows,
                limitations=['The Y-flipped mask transform is a measured hypothesis.',
                             'A blocked single-claim cell does not establish exclusive ownership: terrain, decoration and implicit obstacles are unresolved.',
                             'No original pass bits are removed. Native team palette ramp and shore routing remain experimental.'])


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source',required=True,type=Path)
    parser.add_argument('--output',required=True,type=Path)
    args=parser.parse_args()
    result=inspect(args.source)
    with args.output.open('x',encoding='utf-8') as stream:
        json.dump(result,stream,indent=2); stream.write('\n')
    print(result['totals'])


if __name__=='__main__':
    main()
