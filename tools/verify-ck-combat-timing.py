#!/usr/bin/env python3
"""Verify original attack/heal/teach animation timing against the simulation catalog."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import runpy
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parent.parent


def verify(source):
    exporter = runpy.run_path(str(ROOT / 'tools/prepare-ck-units.py'))
    ck = exporter['ck']
    data = ck.Pack(source / 'data.pak')
    assets = ck.Pack(source / 'assets.pak')
    text = (ROOT / 'Assets/Game/Simulation/ClassicUnitCatalog.cs').read_text()
    table = text.split(' AttackTiming(ClassicUnitClass id)', 1)[1].split('default:', 1)[0]
    timings, pending = {}, []
    for match in re.finditer(r'case ClassicUnitClass\.(\w+):|return \((\d+), (\d+)\);', table):
        if match[1]:
            pending.append(match[1])
        else:
            timings.update({key: (int(match[2]), int(match[3])) for key in pending})
            pending.clear()
    records = []
    classes = exporter['CLASSES'] + (('TeutonWolf', 'TEUTONWOLF'), ('TeutonMetal', 'TEUTONMETAL'), ('TeutonArcher', 'TEUTONARCHER'), ('Wolf', 'WOLFUNIT'))
    for id, cls in classes:
        class_key = 'CLASSES\\' + cls + '.SC.XML'
        raw = data.read(class_key)
        entity_key = ck.canonical(ET.fromstring(raw).attrib['entity'][7:])
        entity = assets.read(entity_key)
        mage = id in ('GDruid', 'RPriest')
        for name in ('heal', 'teach') if mage else ('attack',):
            anim = next(a for a in ET.fromstring(entity).findall('anims/anim') if a.get('name', '').lower() == name)
            actual = (int(anim.get('duration')), int(anim.get('action_time')))
            expected = ((2184, 728) if name == 'heal' else (1330, 560) if id == 'GDruid' else (630, 280)) if mage else timings['Hero' if id.startswith('Hero') else id]
            if actual != expected:
                raise ValueError(f'{id}/{name}: source {actual} != implementation {expected}')
            records.append(dict(id=id, animation=name, class_entry=class_key, class_sha256=hashlib.sha256(raw).hexdigest(), entity=entity_key, entity_sha256=hashlib.sha256(entity).hexdigest(), duration_ms=actual[0], action_ms=actual[1], period_ticks=(actual[0]*20+999)//1000, action_ticks=(actual[1]*20+999)//1000))
    scripts = {key: hashlib.sha256(data.read(key)).hexdigest() for key in ('SUBAI\\DRUID_LEARN.VS','SUBAI\\VILLAGE_TRAINPEASANT.VS','SUBAI\\UNIT_STAND_POSITION.VS','SUBAI\\BASEMAGE_STAND_POSITION.VS','COMMANDS.XML','FORMATIONS.XML','VXCONST.INI')}
    return dict(reference='Celtic Kings: Rage of War', tick_hz=20, rounding='ceil each duration and action separately', records=records, script_hashes=scripts, exclusions=['ShipL: no attack clip; previous fallback retained', 'Native attack rate modifiers, projectile timing and combat formula not verified', 'Mage timings checked against documented constants, not runtime'])


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source', required=True, type=Path)
    parser.add_argument('--output', required=True, type=Path)
    args = parser.parse_args()
    result = verify(args.source)
    args.output.write_text(json.dumps(result, indent=2) + '\n', encoding='utf-8')
    print(f"Verified {len(result['records'])} original animation timing records")
