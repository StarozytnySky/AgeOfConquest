#!/usr/bin/env python3
"""Export additional original visual layers without replacing existing local packs."""
import argparse
import hashlib
import json
from pathlib import Path
import tempfile

import importlib.util
import sys
spec = importlib.util.spec_from_file_location('ck_extra_fidelity', Path(__file__).with_name('prepare-ck-extra-art.py'))
extra = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = extra
spec.loader.exec_module(extra)
shadows = extra.load('prepare-ck-shadows')
hud = extra.load('prepare-ck-hud')
ck = extra.ck
VILLAGERS = ('GVillager', 'GWVillager', 'RVillager', 'RWVillager')
TEUTONS = ('TeutonArcher', 'TeutonMetal')
TEUTON_POSES = (('idle', ('idle',)), ('walk', ('walk',)), ('attack', ('attack',)), ('death', ('die',)))
POSES = (('idle', ('idle',)), ('walk', ('walk',)), ('death', ('die',)))
PROJECTILES = (
    ('Arrow1', r'ENTITIES\VISUALS\ARROW\ARROW.ENT.XML', 'anim1'),
    ('Arrow2', r'ENTITIES\VISUALS\ARROW\ARROW.ENT.XML', 'anim2'),
    ('Arrow3', r'ENTITIES\VISUALS\ARROW\ARROW.ENT.XML', 'anim3'),
    ('FireArrow', r'ENTITIES\VISUALS\ARROW\FIRE_ARROW.ENT.XML', 'anim'),
)
EFFECTS = (
    ('Feedback', r'ENTITIES\VISUALS\FEEDBACK\FEEDBACK.ENT.XML', 'anim'),
    ('SiegeStone', r'ENTITIES\VISUALS\GULE\GULE.ENT.XML', 'gule'),
)

def static_layers(assets, stream, key):
    """Retain original crop offsets and sort keys, including separate shadow layers."""
    raw = assets.read(key)
    entity = extra.ET.fromstring(raw)
    layers = []
    for node in entity.findall('layers/layer'):
        image = entity.find(f"images/image[@idx='{node.attrib['image']}']")
        source = key.rsplit('\\', 1)[0] + '\\' + image.attrib['file'].upper() + '.RLE.MMP'
        payload = assets.read(source)
        sprite = ck.Sprite(payload)
        frame = sprite.frames[0]
        layers.append(dict(index=int(node.attrib['idx']), mode=image.attrib['drawmode'],
            z=int(node.attrib['z']), sortY=int(node.get('sortoffsety', '0')),
            x=int(node.attrib['offsetx'])+frame.x, y=int(node.attrib['offsety'])+frame.y,
            width=frame.width, height=frame.height,
            pixels=sprite.decode(stream, 0, player_color=image.get('drawmode')=='player_color'),
            source=source, sha256=hashlib.sha256(payload).hexdigest()))
    return raw, layers


def export_hud(assets, data, folder):
    """Export exact item icons and selected native command strips into a separate manifest."""
    folder.mkdir()
    entries=[]
    def write(id, source, w, h, pixels, raw):
        png=ck.png_bytes(w,h,pixels)
        (folder/(id+'.png')).write_bytes(png)
        entries.append(dict(id=id,width=w,height=h,sha256=hashlib.sha256(png).hexdigest(),
                            source=source,sourceSha256=hashlib.sha256(raw).hexdigest()))
    items=extra.ET.fromstring(data.read('ITEMS.XML')).findall('item')
    ck.require(len(items)==23,'Unexpected item catalogue size')
    for index,item in enumerate(items,1):
        source=ck.canonical(item.attrib['image'][7:])
        raw=assets.read(source)
        w,h,px=hud.decode_bmp(raw,(0,255,0))
        write('item-'+str(index),source,w,h,px,raw)
    portraits={'gvillager':'GMAN','gwvillager':'GWOMAN','rvillager':'RMAN','rwvillager':'RWOMAN',
               'wolf':'WOLF','deer':'DEER','eagle':'EAGLE','crow':'CROW','gghost':'GHOST',
               'shipl':'SHIP','ships':'SHIP','gallicoutpost':'GOUTPOST','romanoutpost':'ROUTPOST',
               'gaul-shipyard':'GSHIPYARD','rome-shipyard':'RSHIPYARD','stonehenge':'STONEHENGE'}
    for id,name in portraits.items():
        source='INTERFACE\\ICONS\\'+name+'.BMP'
        raw=assets.read(source); w,h,px=hud.decode_bmp(raw,(0,255,0))
        write('portrait-'+id,source,w,h,px,raw)
    commands={'learn':('ACTIONS','LEARN'),'explore':('ACTIONS','EXPLORE'),
        'bloodlust':('ACTIONS','BLOODLUST'),'scout-area':('ACTIONS','SCOUTS'),
        'build-catapult':('ACTIONS','BUILD CATAPULT'),'build-ship':('ACTIONS','SHIP'),
        'food-mule':('ACTIONS','CREATE MULE FOOD'),'gold-mule':('ACTIONS','CREATE MULE GOLD'),
        'food-boat':('ACTIONS','BOAT FOOD'),'gold-boat':('ACTIONS','BOAT GOLD'),
        'sell-food':('STATES','SELL FOOD'),'tribute':('STATES','TRIBUTE')}
    for nation,base in (('gaul','CMDBAR'),('rome','CMDBARROME')):
        for id,(directory,name) in commands.items():
            source=f'INTERFACE\\{base}\\{directory}\\{name}.BMP'
            if source not in assets.entries: continue
            raw=assets.read(source); w,h,px=hud.decode_bmp(raw,(0,255,0))
            ck.require((w,h)==(153,51),'Unexpected command strip size')
            for state in range(3):
                write(f'{nation}-cmd-{id}-{state}',source,51,51,hud.crop(w,h,px,state*51,0,51,51),raw)
    (folder/'hud.json').write_text(json.dumps(dict(schema=1,entries=entries),indent=2),encoding='utf-8')
    return entries

def export_teutons(assets, data, stream, stage, evidence):
    """Export original directional Teuton bodies and matching native shadows."""
    for id in TEUTONS:
        key, entity, record = extra.entity_for(data, assets, id)
        record.update(id=id, clips=[])
        for pose, aliases in TEUTON_POSES:
            record['clips'].append(extra.body_clip(assets, stream, key, entity, pose, aliases, stage/id))
            try:
                desc = shadows.unit_clip(assets, stream, key, entity, aliases, stage/'shadows'/id, pose)
                evidence['shadows'].append(dict(id=id, pose=pose, frames=len(desc['entries'])))
            except (ValueError, StopIteration, KeyError) as ex:
                evidence['unsupported'].append(dict(id=id, pose=pose, reason=str(ex)))
        evidence['bodies'].append(record)


def export_trader(assets, data, stream, stage, evidence):
    """Export the original Mule (Trader inherits Wagon) and its three matched shadows."""
    key, entity, record = extra.entity_for(data, assets, 'Trader')
    record.update(id='Trader', clips=[])
    for pose, aliases in POSES:
        clip = extra.body_clip(assets, stream, key, entity, pose, aliases, stage/'Trader')
        shadow = shadows.unit_clip(assets, stream, key, entity, aliases, stage/'shadows'/'Trader', pose)
        ck.require(len(shadow['entries']) == clip['frames'], 'Trader shadow/body mismatch')
        record['clips'].append(clip)
        evidence['shadows'].append(dict(id='Trader', pose=pose, frames=len(shadow['entries'])))
    evidence['bodies'].append(record)


def export_projectiles(assets, stream, stage, evidence):
    """Export native projectile poses and matched shadows for later trajectory calibration."""
    for id, key, alias in PROJECTILES:
        raw = assets.read(key)
        entity = extra.ET.fromstring(raw)
        clip = extra.body_clip(assets, stream, key, entity, 'idle', (alias,), stage/id,
                               allowed_directions=(32,))
        shadow = shadows.unit_clip(assets, stream, key, entity, (alias,), stage/'shadows'/id, 'idle')
        ck.require(len(shadow['entries']) == clip['frames'], 'Projectile shadow/body mismatch')
        evidence['bodies'].append(dict(id=id, entity=key, entitySha256=hashlib.sha256(raw).hexdigest(),
                                      clips=[clip]))
        evidence['shadows'].append(dict(id=id, pose='idle', frames=len(shadow['entries'])))


def export_mage_actions(assets, data, stream, stage, evidence):
    """Export the exact Heal/Teach body and shadow timelines for both mages."""
    for id in ('GDruid', 'RPriest'):
        key, entity, source = extra.entity_for(data, assets, id)
        for action in ('heal', 'teach'):
            visual_id = id + action.capitalize()
            folder = stage / visual_id
            folder.mkdir()
            clip = extra.units.export_clip(assets, stream, key, entity, 'idle', (action,), folder)
            shadow = shadows.unit_clip(assets, stream, key, entity, (action,),
                                       stage / 'shadows' / visual_id, 'idle')
            ck.require(len(shadow['entries']) == clip['frames'], 'Mage action shadow/body mismatch')
            evidence['bodies'].append(dict(source, id=visual_id, clips=[clip]))
            evidence['shadows'].append(dict(id=visual_id, pose='idle', frames=len(shadow['entries'])))


def export(source, output):
    """Publish a complete local pack; unsupported shadow clips are explicitly recorded."""
    ck.require(not output.exists(), 'Output directory already exists')
    assets, data = ck.Pack(source/'assets.pak'), ck.Pack(source/'data.pak')
    output.parent.mkdir(parents=True, exist_ok=True)
    evidence = dict(schema=1, bodies=[], shadows=[], unsupported=[])
    with tempfile.TemporaryDirectory(prefix='.ck-fidelity-', dir=output.parent) as temp:
        stage = Path(temp)/'fidelity'
        stage.mkdir()
        with (source/'rle.mmp').open('rb') as stream:
            export_teutons(assets, data, stream, stage, evidence)
            export_mage_actions(assets, data, stream, stage, evidence)
            export_projectiles(assets, stream, stage, evidence)
            export_trader(assets, data, stream, stage, evidence)
            for id in VILLAGERS:
                key, entity, record = extra.entity_for(data, assets, id)
                record.update(id=id, clips=[extra.body_clip(assets,stream,key,entity,pose,aliases,stage/id)
                                          for pose,aliases in POSES])
                evidence['bodies'].append(record)
            for id in (*VILLAGERS, 'Wolf','Deer','Eagle','Crow','GGhost'):
                key, entity, _ = extra.entity_for(data,assets,id)
                poses = POSES if id in VILLAGERS else extra.ANIMALS[id].items()
                for pose, aliases in poses:
                    try:
                        desc = shadows.unit_clip(assets,stream,key,entity,aliases,stage/'shadows'/id,pose)
                        evidence['shadows'].append(dict(id=id,pose=pose,frames=len(desc['entries'])))
                    except (ValueError, StopIteration, KeyError) as ex:
                        evidence['unsupported'].append(dict(id=id,pose=pose,reason=str(ex)))
            for id in ('ShipL','ShipS'):
                key, entity, record = extra.entity_for(data,assets,id)
                record.update(id=id+'Reflection', clips=[extra.body_clip(assets,stream,key,entity,pose,aliases,
                    stage/(id+'Reflection'),layer=2) for pose,aliases in POSES])
                evidence['bodies'].append(record)
            for id, key, alias in EFFECTS:
                raw = assets.read(key)
                entity = extra.ET.fromstring(raw)
                evidence['bodies'].append(dict(id=id,entity=key,entitySha256=hashlib.sha256(raw).hexdigest(),
                    clips=[extra.body_clip(assets,stream,key,entity,'idle',(alias,),stage/id)]))
            key = r'ENTITIES\MAPOBJECTS\STONEHENGE\STONEHENGE.ENT.XML'
            raw,layers = static_layers(assets,stream,key)
            desc=extra.write_clip(stage/'Stonehenge','idle',[extra.arch.compose(layers)],1,1,[1000],[0])
            evidence['bodies'].append(dict(id='Stonehenge',entity=key,entitySha256=hashlib.sha256(raw).hexdigest(),
                clips=[dict(pose='idle',frames=1,width=desc['width'],height=desc['height'])],
                layers=[{k:v for k,v in l.items() if k!='pixels'} for l in layers]))
            left,top,w,h,pixels=shadows.compose_shadow(layers)
            aw,ah,positions=extra.units.layout([extra.SimpleNamespace(width=w,height=h)])
            aw,ah=max(64,aw),max(64,ah)
            x,y=positions[0]; rgba=bytearray(aw*ah*4)
            for row in range(h):
                dst=((y+row)*aw+x)*4
                rgba[dst:dst+w*4]=pixels[row*w*4:(row+1)*w*4]
            shadows.write_atlas(stage/'shadows'/'Stonehenge','idle',aw,ah,rgba,
                [dict(x=x,y=y,width=w,height=h,left=left,top=top)])
            evidence['shadows'].append(dict(id='Stonehenge',pose='idle',frames=1))
        evidence['hud']=export_hud(assets,data,stage/'hud')
        (stage/'fidelity.json').write_text(json.dumps(evidence,indent=2),encoding='utf-8')
        stage.rename(output)
    return evidence

if __name__ == '__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source',type=Path,required=True)
    parser.add_argument('--output',type=Path,required=True)
    args=parser.parse_args()
    result=export(args.source,args.output)
    print(f"Exported {len(result['bodies'])} body IDs and {len(result['shadows'])} shadow clips; "
          f"{len(result['unsupported'])} unmatched shadow clips.")
    for item in result['unsupported']:
        print(f"  Unmatched shadow: {item['id']}/{item['pose']}: {item['reason']}")
