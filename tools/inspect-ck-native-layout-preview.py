#!/usr/bin/env python3
"""Audit narrow experimental layout/victory previews against the original strategic maps.

This is metadata evidence, not execution of a native scenario or a claim of owner semantics.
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

spec = importlib.util.spec_from_file_location('layout_backlog', Path(__file__).with_name('inspect-ck-native-backlog.py'))
backlog = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = backlog
spec.loader.exec_module(backlog)


def preview_victory(properties, experimental=False):
    name, raw = properties.get('victory_condition'), properties.get('victory_threshold')
    if name == '1 Elimination':
        return name, 0 if raw == '0' else 0 if experimental and raw == '' else None
    if not experimental or name not in ('2 Score limit', '3 Time limit (military rating)', '4 Time limit (score)'):
        return name, None
    return name, int(raw) if raw is not None and re.fullmatch(r'[0-9]{1,10}', raw) and 0 < int(raw) <= 1000000 else None


def review_layout(properties, players, objects, width, height, teams=False, layout=False, victory=False):
    """Keep every independent blocker except a narrowly reviewed opt-in exception."""
    baseline = backlog.admission.review(properties, players, objects, width, height)
    blockers = set(baseline['blockers'])
    slots = [p for p in players if int(p.get('id')) < 8 and p.get('control') in ('Both', 'Human')]
    owners = {str(int(p.get('id')) + 1) for p in slots}
    groups = backlog.preview_teams([p.get('relations') for p in slots], teams)
    if groups is not None:
        blockers.discard('player:relations')
    name, limit = preview_victory(properties, victory)
    if limit is not None:
        blockers.discard('game:victory_condition')
        blockers.discard('game:victory_threshold')
    sites = objects.findall('settlement')
    mixed = []
    home_counts_valid = True
    for p in slots:
        homes = [s for s in sites if s.get('player') == str(int(p.get('id'))+1) and s.get('classoffirstbuilding','').lower() in ('gtownhall','rtownhall')]
        if len(homes) != 1:
            home_counts_valid = False
            continue
        expected = {'Roman':'rtownhall','Gaul':'gtownhall'}.get(p.get('race'))
        if homes[0].get('classoffirstbuilding','').lower() != expected:
            mixed.append(dict(slot=int(p.get('id')), declared=p.get('race'), hall=homes[0].get('classoffirstbuilding')))
    if layout and home_counts_valid:
        blockers.discard('home:missing_ambiguous_or_race')
    landmark_ids, permitted_sites = [], set()
    known = owners | {'15','16',None}
    if layout:
        for site in sites:
            owner = site.get('player')
            if owner in known or not owner.isdigit() or not 9 <= int(owner) <= 14:
                continue
            if players[int(owner)-1].get('control') != 'Computer':
                continue
            if any(site.get(k) != '0' for k in ('population','gold','food','maxpopulation','maxgold','maxfood')):
                continue
            members = list(site.iter('scriptobj'))
            if len(members) != 1:
                continue
            obj = members[0]
            cls = obj.get('class','').lower()
            if cls not in ('stonehenge1','stonehenge2') or site.get('classoffirstbuilding','').lower() != cls or obj.get('player') != owner or obj.get('healthperc') != '100' or obj.get('inventorysize') != '0':
                continue
            permitted_sites.add(site.get('id'))
            landmark_ids.append(obj.get('num'))
        if all(s.get('player') in known or s.get('id') in permitted_sites for s in sites) and all(o.get('player') in known or o.get('num') in landmark_ids for o in objects.iter('scriptobj')):
            blockers.discard('owner:unmapped')
    return dict(blockers=sorted(blockers), compatible=not blockers, mixed_homes=mixed,
                owner_independent_landmarks=landmark_ids, victory=name, threshold=limit)


def inspect(root):
    src = backlog.admission.source
    data = src.footprints.ck.Pack(root / 'data.pak')
    constants = data.read('VXCONST.INI').decode('latin1')
    names = ('GiveDistance','BoarToothUseRadius','EliminationTimeout','SuddenDeathTimeout','NearScorePercent','ScoreDelta')
    values = {name:int(re.search(r'(?mi)^'+name+r'\s*=\s*(\d+)',constants).group(1)) for name in names}
    scripts = {k:hashlib.sha256(data.read(k)).hexdigest() for k in sorted(data.entries) if k.startswith('GAMESCRIPTS\\') and k.endswith('.VS') or k in ('SUBAI\\HERO_GETITEMS.VS','SUBAI\\HERO_GIVEITEM.VS','SUBAI\\UNIT_GETITEM.VS','ITEMSCRIPTS\\BOAR TOOTH.VS')}
    rows = []
    for path in sorted((root / 'Scenarios').iterdir()):
        if path.suffix.lower() != '.bfhp':
            continue
        info, payloads, objects = src.footprints.maps.read_map(path)
        properties = ET.fromstring(payloads['game.xml']).find('properties').attrib
        players = [ET.fromstring(payloads[f'player{i}.xml']) for i in range(16)]
        args = (properties, players, objects, info['width'], info['height'])
        strict = review_layout(*args)
        team = review_layout(*args, teams=True)
        full = review_layout(*args, teams=True, layout=True, victory=True)
        slots = [p for p in players if int(p.get('id')) < 8 and p.get('control') in ('Both','Human')]
        rows.append(dict(file=path.name,name=info['name'],source_sha256=info['sourceSha256'],strict=strict,team=team,experimental=full,
                         start_map=properties.get('start_map'),start_player=properties.get('start_player'),
                         declared_ai=dict(Counter(p.get('AI','') for p in slots)),declared_difficulty=dict(Counter(p.get('difficulty','') for p in slots))))
    return dict(schema=1,map_count=len(rows),strict_count=sum(r['strict']['compatible'] for r in rows),team_count=sum(r['team']['compatible'] for r in rows),
                all_opt_in_count=sum(r['experimental']['compatible'] for r in rows),constants=values,script_hashes=scripts,maps=rows,
                limitations=['Owner-independent Stonehenge and mixed-home behavior are preview policies, not original owner/race semantics.',
                             'Score formulas, initial armies and named AI scripts are opaque. No unsupported player types are admitted.',
                             'No source pass bits are removed; the independent collision-mask union API requires separate proof of ownership.',
                             'No C# compilation, Unity runtime or native visual acceptance implied.'])


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source',required=True,type=Path)
    parser.add_argument('--output',required=True,type=Path)
    args=parser.parse_args()
    with args.output.open('x',encoding='utf-8') as stream:
        json.dump(inspect(args.source),stream,indent=2); stream.write('\n')


if __name__=='__main__':
    main()
