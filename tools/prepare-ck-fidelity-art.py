#!/usr/bin/env python3
"""Export additional original visual layers without replacing existing local packs."""
import argparse
import hashlib
import json
import struct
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

WORLD_EFFECTS = (
    ('HealEffect', 'HEAL', 'HEAL', 'heal'),
    ('TeachEffect', 'TEACH', 'TEACH', 'teach'),
    ('SiegeExplosion', 'GULE', 'GULE_EXPLOSION', 'gule_explosion'),
    ('SiegeFire', 'GULE', 'GULE_FIRE', 'gule_fire'),
    ('SiegeSmoke', 'GULE', 'GULE_SMOKE', 'gule_smoke'),
    ('ChimneySmoke', 'CHIMNEYSMOKE', 'CHIMNEYSMOKE', 'anim'),
    ('Fire0', 'FIRE', 'FIRE', 'fire0'),
    ('Fire1', 'FIRE', 'FIRE', 'fire1'),
    ('Fire2', 'FIRE', 'FIRE', 'fire2'),
    ('WaterSteps', 'WATERSTEPS', 'WATERSTEPS', 'watersteps'),
    ('Damage1', 'DAMAGE', 'DAMAGE1', 'damage1'),
    ('Damage2', 'DAMAGE', 'DAMAGE2', 'damage2'),
    ('DeathMagic', 'DEATH_MAGIC', 'DEATH_MAGIC', 'lightning'),
    ('DeathMagic2', 'DEATH_MAGIC', 'DEATH_MAGIC2', 'lightning'),
    ('Lightning', 'LIGHTNING', 'LIGHTNING', 'lightning'),
    ('Lightning2', 'LIGHTNING2', 'LIGHTNING2', 'lightning2'),
    ('Lightning3', 'LIGHTNING3', 'LIGHTNING3', 'lightning3'),
    ('Smoke1', 'SMOKE', 'SMOKE', 'anim1'),
    ('Smoke2', 'SMOKE', 'SMOKE', 'anim2'),
    ('Smoke3', 'SMOKE', 'SMOKE', 'anim3'),
    ('Fog1', 'FOGS', 'FOGS', 'fog1'),
    ('Fog2', 'FOGS', 'FOGS', 'fog2'),
)

def effect_sprite(payload, rows, directions):
    """Validate RGB555 type 5 and discard only observed empty boundary records."""
    ck.require(len(payload)>=26 and payload[:6]==b'IMGRLE' and 1<=rows<=64
               and directions in (1,8), 'Invalid effect header')
    kind, u1, u2, columns, stored_rows = struct.unpack_from('<5I', payload, 6)
    ck.require(kind in (1,5) and u1==u2==0 and columns==directions
               and rows<=stored_rows<=rows+2, 'Unexpected effect grid')
    if kind==1:
        ck.require(stored_rows==rows, 'Unexpected indexed effect rows')
        return ck.Sprite(payload),0
    # Kind 5 has RGB555 samples; compositing remains unverified.
    # Damage effects additionally store empty boundary records omitted by XML.
    offset, records, empty_indices = 26, [], []
    for index in range(columns*stored_rows):
        ck.require(offset+16<=len(payload), 'Truncated effect record')
        x,y,x2,y2 = struct.unpack_from('<4i',payload,offset)
        if x>x2 and y>y2 and x2==y2==0:
            empty_indices.append(index)
            offset += 16
        else:
            ck.require(offset+54<=len(payload), 'Truncated effect frame')
            records.append(payload[offset:offset+54])
            offset += 54
    ck.require(len(records)==rows*directions and payload[offset:]==bytes(4)
               and (not empty_indices or directions==1)
               and all(i in (0,columns*stored_rows-1) for i in empty_indices),
               'Unexpected effect boundary records')
    normalized = payload[:6]+bytes(4)+payload[10:22]+struct.pack('<I',rows)+b''.join(records)+payload[offset:]
    return ck.Sprite(normalized),len(empty_indices)


def export_world_effects(assets, stream, stage, evidence):
    """Export direct RGB555 effect samples; blending remains a runtime reconstruction."""
    for id, folder, name, alias in WORLD_EFFECTS:
        key = '/'.join(('ENTITIES','VISUALS',folder,name+'.ENT.XML'))
        raw = assets.read(key)
        entity = extra.ET.fromstring(raw)
        anim = next(x for x in entity.findall('anims/anim') if x.get('name','').lower() == alias)
        replace = anim.find("replace[@layer='1']")
        image = entity.find(f"images/image[@idx='{replace.attrib['image']}']")
        source = key.rsplit('/',1)[0] + '/' + image.attrib['file'].upper() + '.RLE.MMP'
        payload = assets.read(source)
        kind = int.from_bytes(payload[6:10], 'little')
        ck.require(kind in (1, 5), 'Unexpected effect encoding')
        directions = int(image.attrib['columns'])
        rows = int(image.attrib['rows'])
        sprite, empty_boundaries = effect_sprite(payload,rows,directions)
        durations = [int(x.attrib['duration']) for x in anim.findall('frame')]
        ck.require(len(durations) == int(anim.attrib['frames']) and all(0 <= x <= 60000 for x in durations),
                   'Invalid effect timeline')
        positive = [x for x in durations if x > 0]
        ck.require(directions in (1, 8) and sprite.columns == directions and sprite.rows == rows
                   and len(positive) == rows and durations[0] == durations[-1] == 0
                   and all(x > 0 for x in durations[1:-1]), 'Unexpected effect row mapping')
        crops = [(int(replace.attrib['offsetx'])+fr.x, int(replace.attrib['offsety'])+fr.y,
                  fr.width, fr.height, sprite.decode(stream,i)) for i,fr in enumerate(sprite.frames)]
        desc = extra.write_clip(stage/id,'idle',crops,rows,directions,positive,list(range(rows)))
        clip = dict(pose='idle',source=source,sha256=hashlib.sha256(payload).hexdigest(),
                    frames=len(crops),width=desc['width'],height=desc['height'],
                    declaredDuration=int(anim.attrib['duration']), frameDuration=desc['duration'],
                    encoding=kind, drawMode=image.attrib['drawmode'], emptyBoundaries=empty_boundaries)
        evidence['bodies'].append(dict(id=id,entity=key,entitySha256=hashlib.sha256(raw).hexdigest(),clips=[clip]))

def export_siege_shadow(assets, stream, stage, evidence):
    """Match the independent Gule shadow entity to the stone's source timeline."""
    key = 'ENTITIES/VISUALS/GULE/GULE_SHADOW.ENT.XML'
    entity = extra.ET.fromstring(assets.read(key))
    anim = entity.find('anims/anim')
    replace = anim.find("replace[@layer='1']")
    image = entity.find(f"images/image[@idx='{replace.attrib['image']}']")
    source = key.rsplit('/',1)[0] + '/' + image.attrib['file'].upper() + '.RLE.MMP'
    payload = assets.read(source)
    sprite = ck.Sprite(payload)
    body = json.loads((stage/'SiegeStone'/'idle.json').read_text(encoding='utf-8'))
    durations, timeline, exact = extra.units.timeline(anim,sprite.rows)
    ck.require(sprite.kind==4 and image.get('drawmode')=='shadow'
               and sprite.columns==body['directions'] and sprite.rows==body['rows']
               and durations==body['durations'] and timeline==body['timelineRows'] and exact,
               'Siege shadow timeline mismatch')
    width,height,positions = extra.units.layout(sprite.frames)
    width,height = max(64,width),max(64,height)
    rgba = bytearray(width*height*4)
    entries = []
    for i,(fr,(x,y)) in enumerate(zip(sprite.frames,positions)):
        pixels = sprite.decode(stream,i)
        for row in range(fr.height):
            dst = ((y+row)*width+x)*4
            rgba[dst:dst+fr.width*4] = pixels[row*fr.width*4:(row+1)*fr.width*4]
        entries.append(dict(x=x,y=y,width=fr.width,height=fr.height,
                            left=int(replace.attrib['offsetx'])+fr.x,top=int(replace.attrib['offsety'])+fr.y))
    shadows.write_atlas(stage/'shadows'/'SiegeStone','idle',width,height,rgba,entries)
    evidence['shadows'].append(dict(id='SiegeStone',pose='idle',frames=len(entries),
                                    source=source,sourceSha256=hashlib.sha256(payload).hexdigest()))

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


def hero_icon_source(entity, id):
    """Validate a concrete class icon and resolve it to the original archive's interface namespace."""
    icons = [node.attrib['icon'] for node in entity.findall('properties') if 'icon' in node.attrib]
    prefix = 'gameres/icons/'
    ck.require(entity.get('id', '').lower() == id.lower() and len(icons) == 1
               and icons[0].lower().startswith(prefix), 'Invalid hero icon declaration')
    filename = icons[0][len(prefix):]
    ck.require(filename.lower().endswith('.bmp') and filename[:-4].isascii()
               and filename[:-4].isalnum(), 'Invalid hero icon filename')
    return 'INTERFACE\\ICONS\\' + filename.upper()


def hero_portraits(assets, data):
    """Resolve the icon directly from each concrete source hero class, never from its faction."""
    for id in ('GHero01', 'RHero6') + HERO_VARIANTS:
        key = 'CLASSES\\' + id.upper() + '.SC.XML'
        raw = data.read(key)
        entity = extra.ET.fromstring(raw)
        source = hero_icon_source(entity, id)
        image = assets.read(source)
        width, height, pixels = hud.decode_bmp(image, (0,255,0))
        ck.require((width,height) == (65,76), 'Unexpected hero portrait geometry')
        yield 'portrait-hero-' + id.lower(), source, width, height, pixels, image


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
    for args in hero_portraits(assets, data):
        write(*args)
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


SPECIAL_CLIPS = (
    ("GDruidBeforeSacrifice", "GDruid", "beforesacrifice"),
    ("RPriestSacrifice", "RPriest", "sacrifice"),
    ("VikingTaunt", "GVikingLord", "taunt"),
    ("CrowIdle2", "Crow", "crow_idle_02"),
    ("CrowFlightOut", "Crow", "crow_flightout"),
    ("CrowAlighting", "Crow", "crow_alighting"),
    ("CrowToAlighting", "Crow", "crow_transition_to_alighting"),
    ("CrowToFlightOut", "Crow", "crow_transition_to_flightout"),
    ("EagleTurnLeft", "Eagle", "eagle_turn_left"),
    ("EagleTurnRight", "Eagle", "eagle_turn_righ"),
)


def export_special_clips(assets, data, stream, stage, evidence):
    """Export only exact source body/shadow pairs; these are gallery clips, not inferred orders."""
    for id, cls, animation in SPECIAL_CLIPS:
        key, entity, source = extra.entity_for(data, assets, cls)
        folder = stage / id
        folder.mkdir()
        body = extra.units.export_clip(assets, stream, key, entity, 'idle', (animation,), folder)
        shadow = shadows.unit_clip(assets, stream, key, entity, (animation,), stage/'shadows'/id, 'idle')
        ck.require(body['exactTimeline'] and len(shadow['entries']) == body['frames'], 'Special clip timeline mismatch')
        evidence['bodies'].append(dict(source,id=id,clips=[body]))
        evidence['shadows'].append(dict(id=id,pose='idle',frames=body['frames']))


HERO_VARIANTS = ('GHero02', 'GHero03', 'GHeroWoman', 'NHero01', 'NHero02',
                 'RHero08', 'RHero09', 'RHero10', 'RHero11', 'Keltill', 'Larax')


def export_hero_variants(assets, data, stream, stage, evidence):
    """Export all distinct source hero identities not covered by the two base hero atlases."""
    for id in HERO_VARIANTS:
        key, entity, source = extra.entity_for(data, assets, id)
        folder = stage / id
        folder.mkdir()
        clips = []
        for pose, aliases in extra.units.POSES:
            body = extra.units.export_clip(assets, stream, key, entity, pose, aliases, folder)
            shadow = shadows.unit_clip(assets, stream, key, entity, aliases, stage/'shadows'/id, pose)
            ck.require(body['exactTimeline'] and len(shadow['entries']) == body['frames'],
                       'Hero variant body/shadow timeline mismatch')
            clips.append(body)
            evidence['shadows'].append(dict(id=id, pose=pose, frames=body['frames']))
        evidence['bodies'].append(dict(source, id=id, clips=clips))


def catapult_turn_timeline(entity):
    """Validate shared physical rows and the exact source reverse remap; no engine turn scheduling."""
    animations = [next(a for a in entity.findall('anims/anim') if a.get('name') == name)
                  for name in ('ToLeft', 'ToRight')]
    for anim in animations:
        ck.require(int(anim.attrib['duration']) == 504 and int(anim.attrib['action_time']) == 0
                   and [int(x.attrib['duration']) for x in anim.findall('frame')] == [0]+[72]*7+[0],
                   'Unexpected catapult rotation timing')
    for layer, mode in ((1, 'index'), (2, 'shadow')):
        replacements = [anim.find(f"replace[@layer='{layer}']") for anim in animations]
        images = [entity.find(f"images/image[@idx='{rep.attrib['image']}']") for rep in replacements]
        ck.require(all(img.get('drawmode') == mode and img.get('rows') == '7' and
                       img.get('columns') == '8' for img in images)
                   and images[0].get('remaping') == 'none' and images[1].get('remaping') == 'reverse'
                   and images[0].get('file') == images[1].get('file')
                   and all(replacements[0].get(k) == replacements[1].get(k) for k in ('offsetx', 'offsety')),
                   'Unexpected catapult reverse remap')
    return dict(duration=504, rows=7, directions=8, leftRows=list(range(7)),
                rightRows=list(range(6,-1,-1)))


def export_catapult_turn(assets, data, stream, stage, evidence):
    """Store one body/shadow pair; right-turn playback reverses row order without duplicate textures."""
    key, entity, source = extra.entity_for(data, assets, 'Catapult')
    timeline = catapult_turn_timeline(entity)
    body = extra.body_clip(assets, stream, key, entity, 'idle', ('toleft',), stage/'CatapultTurn')
    shadow = shadows.unit_clip(assets, stream, key, entity, ('toleft',), stage/'shadows'/'CatapultTurn', 'idle')
    ck.require(body['exactTimeline'] and body['frames'] == len(shadow['entries']) == 56,
               'Catapult rotation body/shadow grid mismatch')
    body.update(turnTimeline=timeline)
    evidence['bodies'].append(dict(source, id='CatapultTurn', clips=[body]))
    evidence['shadows'].append(dict(id='CatapultTurn', pose='idle', frames=56))


def export_catapult_layers(assets, data, stream, stage, evidence):
    """Preserve existing catapult body clips and supply matched original ground shadows."""
    key, entity, source = extra.entity_for(data, assets, 'Catapult')
    clips = []
    for pose, alias, static, expected in (('idle','attack',True,8),('walk','build',False,7),
                                          ('attack','attack',False,112)):
        body = extra.body_clip(assets,stream,key,entity,pose,(alias,),stage/'Catapult',static)
        ck.require(body['frames']==expected,'Unexpected catapult body grid')
        if static:
            # The idle body uses the first directional row of the attack image.
            anim = next(a for a in entity.findall('anims/anim') if a.get('name')==alias)
            rep = anim.find("replace[@layer='2']")
            img = entity.find(f"images/image[@idx='{rep.attrib['image']}']")
            path = key.rsplit('\\',1)[0]+'\\'+img.attrib['file'].upper()+'.RLE.MMP'
            sprite = ck.Sprite(assets.read(path))
            ck.require(sprite.kind==4 and sprite.columns==8 and sprite.rows==14,'Unexpected idle shadow grid')
            frames = sprite.frames[:expected]
            width,height,positions = extra.units.layout(frames)
            width,height = max(64,width),max(64,height)
            rgba = bytearray(width*height*4)
            entries = []
            for i,(fr,(x,y)) in enumerate(zip(frames,positions)):
                pixels = sprite.decode(stream,i)
                for r in range(fr.height):
                    offset=((y+r)*width+x)*4
                    rgba[offset:offset+fr.width*4]=pixels[r*fr.width*4:(r+1)*fr.width*4]
                entries.append(dict(x=x,y=y,width=fr.width,height=fr.height,
                                    left=int(rep.attrib['offsetx'])+fr.x,top=int(rep.attrib['offsety'])+fr.y))
            shadow=shadows.write_atlas(stage/'shadows'/'Catapult',pose,width,height,rgba,entries)
        else:
            shadow=shadows.unit_clip(assets,stream,key,entity,(alias,),stage/'shadows'/'Catapult',pose)
        ck.require(len(shadow['entries'])==expected,'Unexpected catapult shadow grid')
        clips.append(body)
        evidence['shadows'].append(dict(id='Catapult',pose=pose,frames=expected))
    evidence['bodies'].append(dict(source,id='Catapult',clips=clips))


def export_catapult_destruction(assets, data, stream, stage, evidence):
    """Export physical destruction rows; XML grid conflicts, so playback is a diagnostic only."""
    key, entity, source = extra.entity_for(data, assets, 'Catapult')
    anim = next(a for a in entity.findall('anims/anim') if a.get('name') == 'destroy')
    declared = [int(x.attrib['duration']) for x in anim.findall('frame')]
    ck.require(int(anim.attrib['duration']) == 385 and declared == [0]+[55]*7+[0],
               'Unexpected catapult destruction timeline')
    def layer(index):
        replace = anim.find(f"replace[@layer='{index}']")
        image = entity.find(f"images/image[@idx='{replace.attrib['image']}']")
        path = key.rsplit('\\',1)[0]+'\\'+image.attrib['file'].upper()+'.RLE.MMP'
        payload = assets.read(path)
        sprite = ck.Sprite(payload)
        ck.require(image.get('rows')=='7' and image.get('columns')=='1' and
                   sprite.rows==10 and sprite.columns==8 and len(sprite.frames)==80,
                   'Unexpected physical catapult destruction grid')
        return replace,image,path,payload,sprite
    replace,image,path,payload,sprite = layer(1)
    _,shadow_image,shadow_path,shadow_payload,shadow_sprite = layer(2)
    ck.require(image.get('drawmode')=='index' and sprite.kind==2 and
               shadow_image.get('drawmode')=='shadow' and shadow_sprite.kind==4,
               'Unexpected catapult destruction encoding')
    crops = [(int(replace.attrib['offsetx'])+fr.x,int(replace.attrib['offsety'])+fr.y,
              fr.width,fr.height,sprite.decode(stream,i)) for i,fr in enumerate(sprite.frames)]
    desc = extra.write_clip(stage/'CatapultDestroy','idle',crops,10,8,[55]*10,list(range(10)))
    shadow = shadows.unit_clip(assets,stream,key,entity,('destroy',),stage/'shadows'/'CatapultDestroy','idle')
    ck.require(len(shadow['entries'])==80,'Catapult destruction shadow grid mismatch')
    body = dict(pose='idle',source=path,sha256=hashlib.sha256(payload).hexdigest(),
                frames=80,width=desc['width'],height=desc['height'],exactTimeline=False,
                declaredRows=7,declaredDirections=1,declaredDuration=385,frameDuration=550,
                storedRows=10,storedDirections=8,playbackEstablished=False)
    evidence['bodies'].append(dict(source,id='CatapultDestroy',clips=[body]))
    evidence['shadows'].append(dict(id='CatapultDestroy',pose='idle',frames=80,
                                    source=shadow_path,sha256=hashlib.sha256(shadow_payload).hexdigest()))


def export_item_bag(assets, data, stream, stage, evidence):
    """Keep the source closed-to-open rows; the world renderer uses the closed pose only."""
    key, entity, source = extra.entity_for(data, assets, 'DefItemHolder')
    clip = extra.body_clip(assets, stream, key, entity, 'idle', ('bag_open',), stage/'ItemBag')
    ck.require(clip['frames'] == 7, 'Unexpected leather bag timeline')
    evidence['bodies'].append(dict(source,id='ItemBag',clips=[clip]))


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
            export_special_clips(assets, data, stream, stage, evidence)
            export_item_bag(assets, data, stream, stage, evidence)
            export_catapult_layers(assets, data, stream, stage, evidence)
            export_catapult_destruction(assets, data, stream, stage, evidence)
            export_catapult_turn(assets, data, stream, stage, evidence)
            export_hero_variants(assets, data, stream, stage, evidence)
            export_projectiles(assets, stream, stage, evidence)
            export_world_effects(assets, stream, stage, evidence)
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
            export_siege_shadow(assets,stream,stage,evidence)
            for id, key in (("Stonehenge", r"ENTITIES\MAPOBJECTS\STONEHENGE\STONEHENGE.ENT.XML"),
                            ("Stonehenge2", r"ENTITIES\MAPOBJECTS\STONEHENGE2\STONEHENGE2.ENT.XML"),
                            ("Ruins1", r"ENTITIES\MAPOBJECTS\ORACUL\ORACUL.ENT.XML")):
                raw,layers = static_layers(assets,stream,key)
                desc=extra.write_clip(stage/id,'idle',[extra.arch.compose(layers)],1,1,[1000],[0])
                evidence['bodies'].append(dict(id=id,entity=key,entitySha256=hashlib.sha256(raw).hexdigest(),
                    clips=[dict(pose='idle',frames=1,width=desc['width'],height=desc['height'])],
                    layers=[{k:v for k,v in l.items() if k!='pixels'} for l in layers]))
                left,top,w,h,pixels=shadows.compose_shadow(layers)
                aw,ah,positions=extra.units.layout([extra.SimpleNamespace(width=w,height=h)])
                aw,ah=max(64,aw),max(64,ah)
                x,y=positions[0]; rgba=bytearray(aw*ah*4)
                for row in range(h):
                    dst=((y+row)*aw+x)*4
                    rgba[dst:dst+w*4]=pixels[row*w*4:(row+1)*w*4]
                shadows.write_atlas(stage/'shadows'/id,'idle',aw,ah,rgba,
                    [dict(x=x,y=y,width=w,height=h,left=left,top=top)])
                evidence['shadows'].append(dict(id=id,pose='idle',frames=1))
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
