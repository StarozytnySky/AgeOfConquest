#!/usr/bin/env python3
"""Export original local static foliage cards without resampling or distributing CK pixels."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import sys
import tempfile
import xml.etree.ElementTree as ET

SPEC = importlib.util.spec_from_file_location('ck_foliage_importer', Path(__file__).with_name('import-ck-art.py'))
ck = importlib.util.module_from_spec(SPEC)
sys.modules[SPEC.name] = ck
SPEC.loader.exec_module(ck)

# Visual analogues, not verified botanical identities. Grass remains independent fallback.
GROUPS = (('TR1', 'TR3', 'TR4'), ('BOR1', 'BOR3', 'TR8'), ('TR2', 'TR5', 'TR6'),
          tuple(f'GROUNDOBJECTS\\BUSHES\\BUSH{i:02}' for i in range(1, 4)))
TILE = 512
WIDTH = HEIGHT = TILE * 4
ORIGIN_X, ORIGIN_Y = 256, 384


def entity_key(pack, stem, season):
    """Resolve the observed seasonal path, including shared AS conifers and renamed XML files."""
    prefix = 'DECORS\\' + stem + '\\'
    keys = [k for k in pack.entries if k.startswith(prefix) and
            (k.endswith('_' + season + '.ENT.XML') or season != 'W' and k.endswith('_AS.ENT.XML'))]
    ck.require(len(keys) == 1, f'Ambiguous or missing foliage definition: {stem} {season}')
    return keys[0]


def body(pack, stream, key):
    """Decode the first static body sample using its original crop and XML origin."""
    root = ET.fromstring(pack.read(key))
    ck.require(root.tag == 'entity' and root.get('type') == 'tree', 'Unexpected foliage definition')
    images = {i.attrib['idx']: i.attrib for i in root.findall('./images/image')}
    layers = [l.attrib for l in root.findall('./layers/layer') if images[l.attrib['image']]['drawmode'] != 'shadow']
    ck.require(len(layers) == 1, 'Expected one static foliage body layer')
    layer = layers[0]
    image = images[layer['image']]
    ck.require(image['drawmode'] == 'normal', 'Unsupported foliage draw mode')
    name = key.rsplit('\\', 1)[0] + '\\' + image['file'].upper() + '.RLE.MMP'
    raw = pack.read(name)
    sprite = ck.Sprite(raw)
    frame = sprite.frames[0]
    pixels = sprite.decode(stream, 0)
    left = int(layer['offsetx']) + frame.x
    top = int(layer['offsety']) + frame.y
    return dict(entity=key, source=name, sourceSha256=hashlib.sha256(raw).hexdigest(),
                left=left, top=top, width=frame.width, height=frame.height,
                sourceFrames=len(sprite.frames)), pixels


def blit(atlas, row, column, entry, pixels):
    """Preserve native source dimensions and anchor; reject any tile overflow."""
    w, h = entry['width'], entry['height']
    left, top = ORIGIN_X + entry['left'], ORIGIN_Y + entry['top']
    ck.require(0 <= row < 4 and 0 <= column < 3 and w > 0 and h > 0 and
               1 <= left and left+w < TILE and 1 <= top and top+h < TILE and len(pixels) == w*h*4,
               'Foliage crop exceeds anchored tile')
    for y in range(h):
        start = ((row*TILE+top+y)*WIDTH+column*TILE+left)*4
        atlas[start:start+w*4] = pixels[y*w*4:(y+1)*w*4]


def export(source, output, season):
    """Export one season atomically, retaining provenance and checksum."""
    ck.require(season in ('S','A','W') and not output.exists(), 'Invalid season or output already exists')
    pack = ck.Pack(source/'assets.pak')
    atlas = bytearray(WIDTH*HEIGHT*4)
    entries = []
    with (source/'rle.mmp').open('rb') as stream:
        for row, stems in enumerate(GROUPS):
            for col, stem in enumerate(stems):
                entry, pixels = body(pack, stream, entity_key(pack, stem, season))
                blit(atlas, row, col, entry, pixels)
                entries.append(dict(kind=row, variant=col, **entry))
    png = ck.png_bytes(WIDTH, HEIGHT, atlas)
    desc = dict(schema=1, season=season, width=WIDTH, height=HEIGHT, tile=TILE,
                originX=ORIGIN_X, originY=ORIGIN_Y, sha256=hashlib.sha256(png).hexdigest(), entries=entries)
    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix='.ck-foliage-', dir=output.parent) as temp:
        staging = Path(temp)/'pack'; staging.mkdir()
        (staging/'foliage.png').write_bytes(png)
        (staging/'foliage.json').write_text(json.dumps(desc, indent=2)+'\n', encoding='utf-8')
        staging.rename(output)
    return desc


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source', required=True, type=Path)
    parser.add_argument('--output', required=True, type=Path)
    parser.add_argument('--season', choices=('S','A','W'), required=True)
    args = parser.parse_args()
    result = export(args.source, args.output, args.season)
    print(f"Exported {len(result['entries'])} static foliage cards: {result['width']} x {result['height']}")


if __name__ == '__main__':
    main()
