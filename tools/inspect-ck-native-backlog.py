#!/usr/bin/env python3
"""Audit the separate team preview policy and source item-holder/transport declarations."""
import argparse
from collections import Counter
import hashlib
import importlib.util
import json
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location('backlog_admission', Path(__file__).with_name('inspect-ck-native-admission.py'))
admission = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = admission
spec.loader.exec_module(admission)


def preview_teams(rows, experimental=False):
    """Mirror the conservative preview group predicate; do not decode native flag meanings."""
    count = len(rows)
    if not 2 <= count <= 8:
        return None
    linked = []
    for i, row in enumerate(rows):
        if row is None or len(row) != 128:
            return None
        group = set()
        for j in range(16):
            value = row[j*8:j*8+8]
            if i == j:
                if value != '00000035':
                    return None
                group.add(j)
            elif experimental and j < count and value == '00000015':
                group.add(j)
            elif value != '00000000':
                return None
        linked.append(group)
    if any(linked[i] != linked[j] for i in range(count) for j in linked[i]):
        return None
    teams = [min(group) for group in linked]
    return teams if len(set(teams)) >= 2 else None


def inspect(root):
    """Record all source cases without treating metadata review as a launched match."""
    data = admission.source.footprints.ck.Pack(root / 'data.pak')
    declarations = {}
    for name in ('WITCH HUT', 'CHEST', 'ITEMHOLDER', 'DEFITEMHOLDER'):
        key = f'CLASSES\\{name}.SC.XML'
        raw = data.read(key)
        xml = ET.fromstring(raw)
        properties = {k: v for node in xml.findall('properties') for k, v in node.attrib.items()}
        declarations[name] = dict(sha256=hashlib.sha256(raw).hexdigest(), properties=properties)
    assert declarations['WITCH HUT']['properties']['respawn_time'] == '300000'
    assert declarations['WITCH HUT']['properties']['respawn_item'] == 'Rye spikes'
    assert declarations['ITEMHOLDER']['properties']['inventory_size'] == '16'
    scripts = {}
    for name in ('CREATE_FOOD_BOAT_BIG', 'CREATE_FOOD_BOAT_SMALL', 'CREATE_GOLD_BOAT_BIG', 'CREATE_GOLD_BOAT_SMALL',
                 'CREATE_FOOD_BOAT_VERIFY', 'CREATE_GOLD_BOAT_VERIFY', 'SHIPYARD_BUILD_SHIP'):
        raw = data.read(f'SUBAI\\{name}.VS')
        scripts[name] = dict(sha256=hashlib.sha256(raw).hexdigest(),
                             calls_create_boat=b'CreateBoat' in raw,
                             uses_minimum=b'MinResQtyToTransport' in raw,
                             calls_create_ship=b'CreateShip()' in raw)
    rows = []
    for path in sorted((root / 'Scenarios').iterdir()):
        if path.suffix.lower() != '.bfhp':
            continue
        info, payloads, objects = admission.source.footprints.maps.read_map(path)
        props = ET.fromstring(payloads['game.xml']).find('properties').attrib
        players = [ET.fromstring(payloads[f'player{i}.xml']) for i in range(16)]
        slots = [p for p in players if int(p.get('id')) < 8 and p.get('control') in ('Both','Human')]
        baseline = admission.review(props, players, objects, info['width'], info['height'])
        groups = preview_teams([p.get('relations') for p in slots], True)
        experimental = groups is not None and not (set(baseline['blockers']) - {'player:relations'})
        active_codes = {str(int(p.get('id'))+1) for p in slots}
        source = list(objects.iter('scriptobj'))
        level_records = [o for o in source if 'Level' in o.attrib]
        rows.append(dict(file=path.name, name=info['name'], strict=baseline['compatible_metadata'],
                         candidate_with_experimental_groups=experimental, team_groups=groups,
                         blockers=baseline['blockers'], source_sha256=info['sourceSha256'],
                         levels=dict(sorted(Counter(o.get('Level') for o in level_records).items())),
                         explicitly_owned_level_records=sum(o.get('player') in active_codes for o in level_records),
                         witch_huts=sum(o.get('class')=='Witch hut' for o in source),
                         neutral_empty_huts=sum(o.get('class')=='Witch hut' and o.get('player') in ('15','16',None) and o.get('inventorysize')=='0' for o in source),
                         chests=sum(o.get('class')=='Chest' for o in source),
                         ships=sum(o.get('class') in ('ShipL','ShipS') for o in source)))
    return dict(schema=1, map_count=len(rows), strict_count=sum(r['strict'] for r in rows),
                experimental_count=sum(r['candidate_with_experimental_groups'] for r in rows),
                declarations=declarations, naval_scripts=scripts, maps=rows,
                limitations=['0x15 is only a provisional team grouping; flag meanings and native allied victory are unverified.',
                             'No native starter army generation or inactive-owner semantics inferred.',
                             'Level zero maps to baseline and positive levels to the current minimum XP threshold; original indexing unverified.',
                             'Hut first-delay, collection, and chest access are provisional; source graphics and respawn declaration are explicit.',
                             'No Unity or .NET runtime acceptance is implied.'])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source', required=True, type=Path)
    parser.add_argument('--output', required=True, type=Path)
    args = parser.parse_args()
    with args.output.open('x', encoding='utf-8') as file:
        json.dump(inspect(args.source), file, indent=2)
        file.write('\n')


if __name__ == '__main__':
    main()
