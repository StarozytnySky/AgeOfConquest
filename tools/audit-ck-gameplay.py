#!/usr/bin/env python3
"""Inventory every original command and record conservative implementation coverage.

The classification is a manual source-review ledger, not an automated parity test.
The pinned command hash prevents applying ordinal classifications to another edition.
"""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parent.parent
spec = importlib.util.spec_from_file_location('audit_ck', ROOT / 'tools/import-ck-art.py')
ck = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = ck
spec.loader.exec_module(ck)
COMMAND_HASH = 'ed62dd6faea1d3d3a45297122a6d6992f936caf3828193f57d043412cc1eebbd'
# Each ordinal is classified exactly once. Partial means an analogous source implementation exists,
# not that its behavior or complete command surface is confirmed.
GROUPS = (
    ('partial', 'movement', 'Match.TacticalOrders.cs', [7,8,18,21,23]),
    ('partial', 'combat', 'Match.cs', [10]),
    ('partial', 'capture', 'Match.Conquest.cs', [13]),
    ('partial', 'exploration', 'Match.Exploration.cs', [14]),
    ('partial', 'hero squads', 'Match.HeroSquads.cs', [15,25,26,27,28,44]),
    ('partial', 'garrisons', 'Match.Garrisons.cs', [17,106]),
    ('partial', 'training', 'Match.Progression.cs', [19]),
    ('partial', 'inventory', 'Match.Inventory.cs', [20]),
    ('partial', 'naval', 'Match.Naval.cs', [24,45,141,147,148]),
    ('partial', 'siege', 'Match.Catapults.cs', [22,46,47,48,49,50]),
    ('partial', 'religion', 'Match.Rituals.cs', list(range(32,39))),
    ('partial', 'cargo', 'Match.cs', list(range(39,44))+list(range(58,62))+list(range(142,146))),
    ('partial', 'tribute', 'Match.Tribute.cs', [52,53,54]),
    ('partial', 'town services', 'Match.TownActions.cs', [55,107,108,115,120,121]),
    ('partial', 'research', 'ClassicResearch.cs', [66,67,68,69,70,73,74,75,77,78,79,80,81,83,84,85,86,87,89,90,91,92,109,110,111,113,116,117,118,119,123,124,125,126,127,128,129,133,135,136,137]),
    ('partial', 'recruitment', 'Match.Recruitment.cs', [65,72]+list(range(93,105))+[130,131,132,134]),
    ('partial', 'structures', 'Match.Structures.cs', [64,71,76,82,88,112,122,138,139,140,146]),
    ('partial', 'flight', 'Match.Wildlife.cs', [149]),
    ('partial', 'Stonehenge Teuton Uprising (provisional neutral raids)', 'Match.TeutonCamps.cs', [5]),
    ('partial', 'Stonehenge Starvation (provisional food drain)', 'Match.Stonehenge.cs', [1]),
    ('partial', 'Stonehenge manual-backed rituals', 'Match.Stonehenge.cs', [0,2,3]),
    ('partial', 'Stonehenge Bloodlust', 'Match.Stonehenge.cs', [4]),
    ('partial', 'mage learning', 'Match.Religion.cs', [31]),
    ('partial', 'settlement repair', 'Match.Structures.cs', [51,105]),
    ('partial', 'peasant recruitment', 'Match.Recruitment.cs', [56,57]),
    ('partial', 'outpost services', 'Match.StrategicServices.cs', [62,63]),
    ('partial', 'temporary scouting service', 'Match.StrategicServices.cs', [114]),
    ('partial', 'typed attack and visible moving-unit approach', 'Match.TacticalOrders.cs', [11,12]),
    ('partial', 'hero combat reposition', 'Match.TacticalOrders.cs', [29]),
    ('partial', 'ritual joining (explicit native research gate)', 'Match.Rituals.cs', [30]),
    ('partial', 'authored cave travel', 'Match.Caves.cs', [16]),
    ('scenario', 'adventure party transport', None, [6,9]),
)


def audit(source):
    pack = ck.Pack(source / 'data.pak')
    raw = pack.read('COMMANDS.XML')
    if hashlib.sha256(raw).hexdigest() != COMMAND_HASH:
        raise ValueError('Unsupported COMMANDS.XML revision; review classifications before using this ledger')
    commands = list(ET.fromstring(raw))
    coverage = {}
    for status, area, filename, indices in GROUPS:
        path = 'Assets/Game/Simulation/' + filename if filename else None
        if path and not (ROOT / path).is_file():
            raise ValueError(f'Missing implementation path: {path}')
        for index in indices:
            if index in coverage:
                raise ValueError(f'Duplicate classification: {index}')
            coverage[index] = (status, area, path)
    if set(coverage) != set(range(len(commands))):
        raise ValueError(f'Unclassified or invalid indices: {set(coverage) ^ set(range(len(commands)))}')
    entries = []
    scripts = {}
    for index, node in enumerate(commands):
        status, area, path = coverage[index]
        refs = []
        for value in node.attrib.values():
            if value.lower().endswith('.vs'):
                key = value.replace('/', '\\').upper()
                if key.startswith('DATA\\'):
                    key = key[5:]
                refs.append(key)
                if key in pack.entries:
                    scripts[key] = hashlib.sha256(pack.read(key)).hexdigest()
        # These native script dispatches are declared in UNIT/HERO class methods, not COMMANDS.XML attributes.
        extra_methods = {
            9: ('UNIT_TRANSPORT', 'UNIT_TRANSPORT_VERIFY', 'HERO_TRANSPORT'),
            11: ('UNIT_ATTACK_UNIT_TYPE', 'HERO_ATTACK_UNIT_TYPE', 'UNIT_ENGAGE_UNIT_TYPE', 'HERO_ENGAGE_UNIT_TYPE', 'UNIT_ATTACK_VERIFY'),
            12: ('UNIT_APPROACH', 'HERO_APPROACH'),
            16: ('UNIT_TELEPORT', 'HERO_TELEPORT'),
            29: ('HERO_MOVEINFIGHT', 'HERO_MOVEINFIGHT_VERIFY'),
            30: ('DRUID_HELP_SACRIFICE', 'DRUID_HELP_VERIFY'),
        }
        for method in extra_methods.get(index, ()):
            key = 'SUBAI\\' + method + '.VS'
            if key not in pack.entries:
                raise ValueError(f'Missing original method script: {key}')
            refs.append(key)
            scripts[key] = hashlib.sha256(pack.read(key)).hexdigest()
        if index == 5:
            for key in ('SUBAI\\STONEHENGE_WAIT_FOR_FINISH_SACRIFICE.VS',
                        'SUBAI\\TTENT_BEHAVIOR.VS', 'VXCONST.INI'):
                if key not in pack.entries:
                    raise ValueError(f'Missing original uprising evidence: {key}')
                refs.append(key)
                scripts[key] = hashlib.sha256(pack.read(key)).hexdigest()
        if index in (6, 9):
            key = 'SUBAI\\INN_TRANSPORT_REQUEST.VS'
            refs.append(key)
            scripts[key] = hashlib.sha256(pack.read(key)).hexdigest()
        if index == 16:
            for key in ('CLASSES\\TELEPORT.SC.XML', 'CLASSES\\TELEPORT_1.SC.XML', 'CLASSES\\TELEPORT_2.SC.XML', 'VXCONST.INI'):
                refs.append(key)
                scripts[key] = hashlib.sha256(pack.read(key)).hexdigest()
        entries.append(dict(index=index, name=node.attrib['name'], objects=[obj.get('obj') for obj in node if obj.get('obj')],
                            status=status, area=area, representative_source=path, script_references=sorted(set(refs))))
    for key in ('COMMANDS.XML','VXCONST.INI','FORMATIONS.XML','ITEMS.XML'):
        scripts[key] = hashlib.sha256(pack.read(key)).hexdigest()
    for key in pack.entries:
        if key.startswith('GAMESCRIPTS\\') and key.endswith('.VS'):
            scripts[key] = hashlib.sha256(pack.read(key)).hexdigest()
    return dict(reference='Celtic Kings: Rage of War', command_sha256=COMMAND_HASH,
                counts={status:sum(e['status']==status for e in entries) for status in ('partial','missing','unresolved','scenario')},
                source_inventory=dict(commands=len(commands), class_xml=sum(k.startswith('CLASSES\\') and k.endswith('.XML') for k in pack.entries),
                                      subai_scripts=sum(k.startswith('SUBAI\\') and k.endswith('.VS') for k in pack.entries),
                                      victory_scripts=sum(k.startswith('GAMESCRIPTS\\') and k.endswith('.VS') for k in pack.entries)),
                note='Manual command-level classification, not a feature completion percentage or runtime verification. Script hashes attest identity, not analysis of every script.',
                commands=entries, reference_hashes=dict(sorted(scripts.items())))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source', required=True, type=Path)
    parser.add_argument('--output', type=Path)
    args = parser.parse_args()
    result = json.dumps(audit(args.source), indent=2, ensure_ascii=False) + '\n'
    if args.output:
        args.output.write_text(result, encoding='utf-8')
    else:
        print(result, end='')
