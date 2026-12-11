#!/usr/bin/env python3
"""Record source evidence and check item catalog numbers without copying original scripts."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parent.parent
spec = importlib.util.spec_from_file_location('conquest_ck', ROOT / 'tools/import-ck-art.py')
ck = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = ck
spec.loader.exec_module(ck)


def verify(source):
    pack = ck.Pack(source / 'data.pak')
    raw = pack.read('ITEMS.XML')
    entries = ET.fromstring(raw).findall('item')
    catalog = (ROOT / 'Assets/Game/Simulation/ClassicItems.cs').read_text(encoding='utf-8')
    definitions = re.findall(r'new ClassicItemSpec\("([^"\n]+)"([^\n)]*)\)', catalog)[1:]
    if len(entries) != len(definitions):
        raise ValueError('Item count mismatch')
    fields = {'health': 'health', 'attack': 'attack', 'maxattack': 'maxAttack', 'defense_slash': 'slash', 'defense_pierce': 'pierce', 'level': 'level', 'experience': 'experience'}
    records = []
    for node, (name, args) in zip(entries, definitions):
        if node.attrib['id'].lower() != name.lower():
            raise ValueError(f'Item mismatch: {node.attrib["id"]} / {name}')
        data = dict(re.findall(r'(\w+):\s*(\w+)', args))
        bonus = {key: int(node.find('bonus').attrib[key]) for key in fields}
        for key, code in fields.items():
            if int(data.get(code, '0')) != bonus[key]:
                raise ValueError(f'Item bonus mismatch: {name} {key}')
        uses = int(node.get('usecount') or '0')
        script = node.get('vs_file') or ''
        if int(data.get('uses', '0')) != uses or (data.get('active') == 'true') != bool(script) or (data.get('targeted') == 'true') != (node.get('scripttarget') == 'Object') or (data.get('cursed') == 'true') != (node.get('cursed') == '1'):
            raise ValueError(f'Item metadata mismatch: {name}')
        records.append({'item': name, 'uses': uses, 'bonus': bonus, 'active': bool(script), 'targeted': node.get('scripttarget') == 'Object', 'cursed': node.get('cursed') == '1'})
    constants = {}
    wanted = {'LoyaltyInterval', 'LoyaltyCapInterval', 'LoyaltyChangeCap', 'LoyaltyIncreasePerUnit', 'LoyaltyUnitsOutTreshold', 'BoarToothUseRadius'}
    for line in pack.read('VXCONST.INI').decode('cp1252').splitlines():
        line = line.split(';', 1)[0].strip()
        if '=' not in line: continue
        key, val = (s.strip() for s in line.split('=', 1))
        if key in wanted: constants[key] = int(val)
    if set(constants) != wanted: raise ValueError('Missing reference constants')
    scripts = {key: hashlib.sha256(pack.read(key)).hexdigest() for key in pack.entries if (key.startswith('ITEMSCRIPTS\\') and key.endswith('.VS')) or key in ('SUBAI\\UNIT_CAPTURE.VS', 'SUBAI\\UNIT_CAPTURE_VERIFY.VS', 'SUBAI\\HERO_CAPTURE.VS', 'SUBAI\\UNIT_EXPLORE.VS')}
    return {'source': 'Celtic Kings: Rage of War data.pak', 'items_xml_sha256': hashlib.sha256(raw).hexdigest(), 'items': records, 'constants': constants, 'script_sha256': scripts}

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source', required=True, type=Path)
    print(json.dumps(verify(parser.parse_args().source), indent=2))
