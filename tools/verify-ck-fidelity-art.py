#!/usr/bin/env python3
"""Verify the additional local visual pack without opening or distributing original game files."""
import argparse
import importlib.util
import json
from pathlib import Path
import re
import sys

spec = importlib.util.spec_from_file_location('ck_fidelity_png',Path(__file__).with_name('verify-ck-atlas-streaming.py'))
png = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = png
spec.loader.exec_module(png)

def verify(pack):
    """Check all declared textures and their manifest dimensions, hashes and frame bounds."""
    evidence=json.loads((pack/'fidelity.json').read_text(encoding='utf-8'))
    require=png.require
    require(evidence['schema']==1,'Unsupported pack schema')
    counts=dict(bodyAtlases=0,bodyFrames=0,shadowAtlases=0,shadowFrames=0,hudTextures=0,
                bodyBytes=0,shadowR8Bytes=0,hudBytes=0)
    expected=set()
    def check(file,d,shadow):
        require(file not in expected,'Duplicate texture')
        expected.add(file)
        return png.verify_png(file.read_bytes(),d['width'],d['height'],d['sha256'],shadow)
    def frame_bounds(d):
        w,h=d['width'],d['height']
        require(64<=w<=4096 and 64<=h<=4096 and w&(w-1)==0 and h&(h-1)==0,'Invalid atlas bounds')
        for i,e in enumerate(d['entries']):
            require(0<e['width']<=1024 and 0<e['height']<=1024 and
                    2<=e['x']<=w-e['width']-2 and 2<=e['y']<=h-e['height']-2 and
                    abs(e['left'])<=1024 and abs(e['top'])<=1024,'Invalid crop')
            for other in d['entries'][:i]:
                require(not(e['x']<other['x']+other['width']+2 and e['x']+e['width']+2>other['x'] and
                            e['y']<other['y']+other['height']+2 and e['y']+e['height']+2>other['y']),'Overlapping crops')
    projectile_ids = {'Arrow1', 'Arrow2', 'Arrow3', 'FireArrow'}
    body_frames = {}
    shadow_frames = {}
    for record in evidence['bodies']:
        for clip in record['clips']:
            f=pack/record['id']/(clip['pose']+'.json')
            d=json.loads(f.read_text(encoding='utf-8')); frame_bounds(d)
            require(d['schema']==1 and d['pose']==clip['pose'] and 1<=d['rows']<=64 and d['directions'] in ((32,) if record['id'] in projectile_ids else (1,8,12)) and
                    len(d['entries'])==d['rows']*d['directions']==clip['frames'] and
                    0<d['duration']<=60000 and sum(d['durations'])==d['duration'] and
                    len(d['durations'])==len(d['timelineRows']) and
                    all(0<=row<d['rows'] for row in d['timelineRows']) and all(t>0 for t in d['durations']),
                    'Invalid animation timeline')
            counts['bodyBytes']+=check(f.with_suffix('.png'),d,False)['rgba_bytes']
            counts['bodyAtlases']+=1; counts['bodyFrames']+=clip['frames']
            body_frames[(record['id'], clip['pose'])] = len(d['entries'])
    for record in evidence['shadows']:
        f=pack/'shadows'/record['id']/(record['pose']+'.json')
        d=json.loads(f.read_text(encoding='utf-8')); frame_bounds(d)
        require(d['schema']==1 and len(d['entries'])==record['frames'],'Shadow frame count mismatch')
        counts['shadowR8Bytes']+=check(f.with_suffix('.png'),d,True)['resident_bytes']
        counts['shadowAtlases']+=1; counts['shadowFrames']+=record['frames']
        shadow_frames[(record['id'], record['pose'])] = len(d['entries'])
    for id in projectile_ids:
        key = (id, 'idle')
        if key in body_frames or key in shadow_frames:
            require(body_frames.get(key) == shadow_frames.get(key) == 512,
                    f'Incomplete projectile body/shadow grid: {id}')
    if ('SiegeStone','idle') in shadow_frames:
        require(body_frames.get(('SiegeStone','idle')) == shadow_frames[('SiegeStone','idle')] == 6,
                'Incomplete siege stone body/shadow grid')
    for pose in ('idle', 'walk', 'death'):
        key = ('Trader', pose)
        if any(id == 'Trader' for id, _ in body_frames) or any(id == 'Trader' for id, _ in shadow_frames):
            require(body_frames.get(key) == shadow_frames.get(key) == {'idle':84,'walk':180,'death':240}[pose],
                    f'Incomplete Trader body/shadow grid: {pose}')
    if any(id=='Catapult' for id,_ in body_frames) or any(id=='Catapult' for id,_ in shadow_frames):
        for pose,frame_count in (('idle',8),('walk',7),('attack',112)):
            key=('Catapult',pose)
            require(body_frames.get(key)==shadow_frames.get(key)==frame_count,
                    f'Incomplete catapult body/shadow grid: {pose}')
    key = ('CatapultDestroy','idle')
    if key in body_frames or key in shadow_frames:
        require(body_frames.get(key) == shadow_frames.get(key) == 80,
                'Incomplete catapult destruction body/shadow grid')
        d=json.loads((pack/'CatapultDestroy'/'idle.json').read_text(encoding='utf-8'))
        require(d['directions']==8 and d['rows']==10 and d['duration']==550 and d['durations']==[55]*10 and
                d['timelineRows']==list(range(10)), 'Invalid catapult destruction timeline')
    turn = ('CatapultTurn','idle')
    if turn in body_frames or turn in shadow_frames:
        require(body_frames.get(turn) == shadow_frames.get(turn) == 56,
                'Incomplete catapult turn body/shadow grid')
        d = json.loads((pack/'CatapultTurn'/'idle.json').read_text(encoding='utf-8'))
        require(d['directions'] == 8 and d['rows'] == 7 and d['duration'] == 504 and
                d['durations'] == [72]*7 and d['timelineRows'] == list(range(7)),
                'Invalid catapult turn timeline')
    hero_ids = ('GHero02','GHero03','GHeroWoman','NHero01','NHero02','RHero08','RHero09','RHero10','RHero11','Keltill','Larax')
    if any(id in hero_ids for id,_ in body_frames) or any(id in hero_ids for id,_ in shadow_frames):
        for id in hero_ids:
            for pose in ('idle','walk','attack','death'):
                key = (id,pose)
                require(key in body_frames and body_frames[key] == shadow_frames.get(key),
                        f'Incomplete hero variant body/shadow pair: {id}/{pose}')
                d = json.loads((pack/id/(pose+'.json')).read_text(encoding='utf-8'))
                require(d['directions'] == 12 and d['duration'] == {'idle':1361,'walk':695,'attack':892,'death':14234}[pose],
                        f'Invalid hero variant timeline: {id}/{pose}')
    for landmark in ('Stonehenge', 'Stonehenge2', 'Ruins1'):
        key = (landmark, 'idle')
        if key in body_frames or key in shadow_frames:
            require(body_frames.get(key) == shadow_frames.get(key) == 1,
                    f'Incomplete landmark body/shadow pair: {landmark}')
    hud=json.loads((pack/'hud'/'hud.json').read_text(encoding='utf-8'))
    require(hud['schema']==1 and hud['entries']==evidence['hud'],'HUD manifest mismatch')
    for d in hud['entries']:
        counts['hudBytes']+=check(pack/'hud'/(d['id']+'.png'),d,False)['rgba_bytes']
        counts['hudTextures']+=1
    # Standalone legacy fidelity exports remain verifiable. The manager requires
    # this extension and includes every file in its receipt before installation.
    extension = pack / 'building-hud'
    if extension.exists():
        manifest = json.loads((extension / 'hud.json').read_text(encoding='utf-8'))
        entries = manifest.get('entries')
        require(manifest.get('schema') == 1 and isinstance(entries, list) and
                0 < len(entries) <= 512 and len(entries)*51*51 <= 2_000_000,
                'Invalid building HUD manifest')
        groups = {}
        counts['buildingHudTextures'] = 0
        counts['buildingHudBytes'] = 0
        for d in entries:
            match = re.fullmatch(r'(gaul|rome)-cmd-building-([a-z0-9-]+)-([012])', d['id'])
            require(match is not None and d['width'] == d['height'] == 51 and
                    d['state'] == int(match[3]), 'Invalid building HUD entry')
            groups.setdefault((match[1], match[2]), set()).add(d['state'])
            counts['buildingHudBytes'] += check(extension / (d['id'] + '.png'), d, False)['rgba_bytes']
            counts['buildingHudTextures'] += 1
        require(all(states == {0, 1, 2} for states in groups.values()), 'Incomplete building HUD state group')
    require(expected==set(pack.rglob('*.png')),'Undeclared PNG')
    return counts

if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--pack',type=Path,required=True)
    pack = parser.parse_args().pack
    print(json.dumps(verify(pack),indent=2))
    evidence = json.loads((pack/'fidelity.json').read_text(encoding='utf-8'))
    for item in evidence.get('unsupported', []):
        print(f"Unmatched shadow: {item['id']}/{item['pose']}: {item['reason']}", file=sys.stderr)
