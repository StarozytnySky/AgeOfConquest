#!/usr/bin/env python3
"""Export supplemental original CK artwork locally; no source art is distributed."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import sys
import tempfile
from types import SimpleNamespace
import xml.etree.ElementTree as ET


def load(name):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(name + '.py'))
    module = importlib.util.module_from_spec(spec)
    sys.modules[spec.name] = module
    spec.loader.exec_module(module)
    return module


units = load('prepare-ck-units')
arch = load('prepare-ck-architecture')
ck = units.ck
ANIMALS = {
    'Wolf': {'idle': ('idle',), 'walk': ('walk',), 'attack': ('attack',), 'death': ('die',)},
    'Deer': {'idle': ('idle',), 'walk': ('walk',), 'death': ('die',)},
    'Eagle': {'idle': ('eagle_glide',), 'walk': ('eagle_flight',), 'death': ('eagle_death',)},
    'Crow': {'idle': ('crow_idle_01',), 'walk': ('crow_flight',), 'death': ('death',)},
    'GGhost': {'idle': ('idle',), 'walk': ('walk',), 'death': ('die',)},
    'ShipL': {'idle': ('idle',), 'walk': ('walk',), 'death': ('die',)},
    'ShipS': {'idle': ('idle',), 'walk': ('walk',), 'death': ('die',)},
}
BUILDINGS = (
    ('Barracks', r'GBARRACKS\GBARRACKS', r'RBARRACKS\RBARRACKS'),
    ('Blacksmith', r'BLACKSMITH\BLACKSMITH', r'RBLACKSMITH\RBLACKSMITH'),
    ('Tavern', r'TAVERN\TAVERN', r'RHOUSE01\RHOUSE01'),
    ('Arena', r'ARENA 1\ARENA 1', r'RARENA\RARENA'),
    ('Religion', r'DRUIDHOUSE\DRUIDHOUSE', r'RTEMPLE\RTEMPLE'),
    ('Shipyard', r'SHIPYARD 1\SHIPYARD 1', r'RSHIPYARD1\RSHIPYARD1'),
)


def entity_for(data, assets, cls):
    """Resolve exact class entity and retain source provenance."""
    class_key = 'CLASSES\\' + cls.upper() + '.SC.XML'
    raw = data.read(class_key)
    key = ck.canonical(ET.fromstring(raw).attrib['entity'][7:])
    payload = assets.read(key)
    return key, ET.fromstring(payload), dict(classEntry=class_key,classSha256=hashlib.sha256(raw).hexdigest(),entity=key,entitySha256=hashlib.sha256(payload).hexdigest())


def write_clip(folder, pose, crops, rows, directions, durations, timeline, action=0):
    """Write bounded RGBA crops using the existing runtime clip schema."""
    ck.require(len(crops) == rows * directions, 'Incomplete directional grid')
    w,h,positions = units.layout([SimpleNamespace(width=cw,height=ch) for _,_,cw,ch,_ in crops])
    w,h = max(64,w),max(64,h)
    rgba = bytearray(w*h*4)
    entries=[]
    for (left,top,cw,ch,pixels),(x,y) in zip(crops,positions):
        for r in range(ch):
            at=((y+r)*w+x)*4
            rgba[at:at+cw*4]=pixels[r*cw*4:(r+1)*cw*4]
        entries.append(dict(x=x,y=y,width=cw,height=ch,left=left,top=top))
    png=ck.png_bytes(w,h,rgba)
    folder.mkdir(parents=True,exist_ok=True)
    (folder/(pose+'.png')).write_bytes(png)
    desc=dict(schema=1,pose=pose,width=w,height=h,sha256=hashlib.sha256(png).hexdigest(),rows=rows,directions=directions,durations=durations,timelineRows=timeline,duration=sum(durations),actionTime=min(action,sum(durations)),pixelsPerWorldUnit=44.0,entries=entries)
    (folder/(pose+'.json')).write_text(json.dumps(desc,separators=(',',':')),encoding='utf-8')
    return desc


def body_clip(assets,stream,key,entity,pose,aliases,folder,static=False,layer=1,allowed_directions=(1,8,12)):
    """Read body layer; native shadows/reflections remain separate."""
    anim=next(a for name in aliases for a in entity.findall('anims/anim') if a.get('name','').lower()==name)
    replace=anim.find(f"replace[@layer='{layer}']")
    image=entity.find(f"images/image[@idx='{replace.attrib['image']}']")
    ck.require(image.get('drawmode') in ('index','normal','player_color') and image.get('remaping','none')=='none','Unsupported mapping')
    source=key.rsplit('\\',1)[0]+'\\'+image.attrib['file'].upper()+'.RLE.MMP'
    payload=assets.read(source); sprite=ck.Sprite(payload); directions=int(image.attrib['columns'])
    ck.require(directions in allowed_directions and len(sprite.frames)%directions==0,'Invalid directional grid')
    source_rows=len(sprite.frames)//directions
    durations,timeline,exact=units.timeline(anim,source_rows)
    rows=1 if static else source_rows
    ck.require(rows<=64,'Too many animation rows')
    if static: durations,timeline=[1000],[0]
    crops=[]
    for i,f in enumerate(sprite.frames[:rows*directions]):
        ck.require(0<f.width<=1024 and 0<f.height<=1024,'Invalid crop')
        crops.append((int(replace.attrib['offsetx'])+f.x,int(replace.attrib['offsety'])+f.y,f.width,f.height,sprite.decode(stream,i,player_color=image.get('drawmode')=='player_color')))
    desc=write_clip(folder,pose,crops,rows,directions,durations,timeline,int(anim.attrib['action_time']) if not static else 0)
    return dict(pose=pose,source=source,sha256=hashlib.sha256(payload).hexdigest(),frames=len(crops),width=desc['width'],height=desc['height'],exactTimeline=exact and int(image.attrib['rows'])==source_rows and not static,staticSample=static)


def export(source,output):
    """Publish the local supplement atomically, recording every source entity."""
    ck.require(not output.exists(),'Output directory already exists')
    assets,data=ck.Pack(source/'assets.pak'),ck.Pack(source/'data.pak')
    output.parent.mkdir(parents=True,exist_ok=True); evidence=[]
    with tempfile.TemporaryDirectory(prefix='.ck-extra-',dir=output.parent) as tmp:
        staging=Path(tmp)/'supplement'; staging.mkdir()
        with (source/'rle.mmp').open('rb') as stream:
            for id,poses in ANIMALS.items():
                key,entity,record=entity_for(data,assets,id)
                record.update(id=id,clips=[body_clip(assets,stream,key,entity,pose,aliases,staging/id) for pose,aliases in poses.items()])
                evidence.append(record)
            key,entity,record=entity_for(data,assets,'CATAPULT')
            record.update(id='Catapult',clips=[body_clip(assets,stream,key,entity,pose,aliases,staging/'Catapult',static) for pose,aliases,static in (('idle',('attack',),True),('walk',('build',),False),('attack',('attack',),False))]); evidence.append(record)
            for kind,gaul,roman in BUILDINGS:
                for nation,stem in (('G',gaul),('R',roman)):
                    for season in ('AS','W'):
                        id=kind+nation+season; key,digest,layers=arch.load_entity(assets,stream,stem,season)
                        desc=write_clip(staging/id,'idle',[arch.compose(layers)],1,1,[1000],[0])
                        evidence.append(dict(id=id,entity=key,entitySha256=digest,clips=[dict(pose='idle',frames=1,width=desc['width'],height=desc['height'])],layers=[{k:v for k,v in l.items() if k!='pixels'} for l in layers]))
            for season in ('S','A','W'):
                id='Ruin'+season; key=r'ENTITIES\MAPOBJECTS\RUINS\RUINS_'+season+'.ENT.XML'
                raw=assets.read(key); entity=ET.fromstring(raw); layer=entity.find("layers/layer[@idx='1']"); image=entity.find(f"images/image[@idx='{layer.attrib['image']}']")
                entry=key.rsplit('\\',1)[0]+'\\'+image.attrib['file'].upper()+'.RLE.MMP'; payload=assets.read(entry); sprite=ck.Sprite(payload); f=sprite.frames[0]
                crop=(int(layer.attrib['offsetx'])+f.x,int(layer.attrib['offsety'])+f.y,f.width,f.height,sprite.decode(stream,0,player_color=image.get('drawmode')=='player_color'))
                desc=write_clip(staging/id,'idle',[crop],1,1,[1000],[0])
                evidence.append(dict(id=id,entity=key,entitySha256=hashlib.sha256(raw).hexdigest(),clips=[dict(pose='idle',source=entry,sha256=hashlib.sha256(payload).hexdigest(),frames=1,width=desc['width'],height=desc['height'])]))
        (staging/'supplement.json').write_text(json.dumps(dict(schema=1,classes=evidence),indent=2),encoding='utf-8'); staging.rename(output)
    return evidence


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__); parser.add_argument('--source',type=Path,required=True); parser.add_argument('--output',type=Path,required=True)
    args=parser.parse_args(); result=export(args.source,args.output)
    print(f'Exported {len(result)} visual IDs and {sum(len(x["clips"]) for x in result)} clips.')
