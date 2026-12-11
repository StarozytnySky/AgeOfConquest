#!/usr/bin/env python3
"""Verify the strategic reference values against the locally owned original data pack."""
import argparse
import hashlib
import importlib
import json
from pathlib import Path
import re
import xml.etree.ElementTree as ET

ck = importlib.import_module('audit-ck-gameplay').ck
EXPECTED = dict(OutpostRefresh=2000, GOutpostFoodSales=20, GOutpostGoldReturn=10,
                ROutpostRequiredGold=2000, ROutpostGoldReturn=8, ScoutAreaDuration=30000,
                RepairInterval=2000, PopulationRepairBase=2, StonehengeStarvation=3,
                StonehengeGoldenRain=5, StonehengeFinalSacrifice=6, StonehengeBloodlust=8,
                StonehengeTeutonDisaster=10, StonehengeDurationWindOfWisdom=0,
                StonehengeDurationStarvation=300, StonehengeDurationGoldenRain=120,
                StonehengeDurationFinalSacrifice=60, StonehengeDurationBloodlust=360,
                StonehengeDurationTeutonDisaster=300, WindOfWisdomLimit=20)


def verify(source):
    pack = ck.Pack(source / 'data.pak')
    values = dict(re.findall(r'^\s*(\w+)\s*=\s*(\d+)\b', pack.read('VXCONST.INI').decode('latin1'), re.M))
    actual = {key: int(values[key]) for key in EXPECTED}
    if actual != EXPECTED:
        raise ValueError(f'Unexpected constants: {actual}')
    commands = list(ET.fromstring(pack.read('COMMANDS.XML')))
    selected = {}
    for i, expected in {51: {'costgold': '500', 'execdelay': '60000'},
                        105: {'costgold': '500', 'execdelay': '60000'},
                        114: {'costgold': '200', 'param': 'Free Wine'},
                        62: {'param': 'yes'}, 63: {'param': 'no'}}.items():
        node = commands[i]
        if any(node.get(k) != v for k, v in expected.items()):
            raise ValueError(f'Unexpected command {i}')
        selected[str(i)] = dict(name=node.get('name'), **expected)
    if commands[4].get('name') != 'bloodlust' or 'maximum damage for 6 minutes' not in commands[4].get('description', ''):
        raise ValueError('Unexpected Bloodlust command')
    keys = ['COMMANDS.XML', 'VXCONST.INI', 'INTERFACE\\MENU\\DIPLOMACY.INI']
    keys += [k for k in pack.entries if k.startswith('CLASSES\\') and ('OUTPOST' in k or 'STONEHENGE' in k)]
    keys += [k for k in pack.entries if k.startswith('SUBAI\\') and ('STONEHENGE' in k or 'OUTPOST' in k or 'BUILDING_REPAIR' in k)]
    return dict(reference='Celtic Kings: Rage of War', constants=actual, commands=selected,
                bloodlust=dict(mages=8, seconds=360, effect='maximum damage'),
                sha256={k: hashlib.sha256(pack.read(k)).hexdigest() for k in sorted(set(keys))},
                limitations=['Native global spell effects are not exposed by the scripts.',
                             'Scout radius and native repair processing remain unverified.',
                             'Starvation command description and duration constant disagree.'])


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source', required=True, type=Path)
    parser.add_argument('--output', required=True, type=Path)
    args = parser.parse_args()
    args.output.write_text(json.dumps(verify(args.source), indent=2) + '\n', encoding='utf-8')
