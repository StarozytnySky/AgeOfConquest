#!/usr/bin/env python3
"""Independently verify canonical local atlas pixels and nominal R8 memory savings.

This is an offline source-data check, not execution of the Unity C# decoder.
Requires Pillow, already used by compare-ck-images.py. No original art is exported.
"""
import argparse
import hashlib
import io
import json
from pathlib import Path
import struct
import zlib
try:
    from PIL import Image
except ModuleNotFoundError as exc:
    if exc.name != "PIL":
        raise
    raise SystemExit("Missing Pillow. Install dependencies with: python -m pip install -r requirements.txt (Windows: py -3 -m pip install -r requirements.txt)") from None


def require(condition, message):
    """Reject data that is not a bounded canonical local export."""
    if not condition:
        raise ValueError(message)


def verify_png(png, width, height, digest, alpha_only):
    """Check exact exporter structure, independent decoder pixels and bottom-up output."""
    require(0 < width <= 4096 and 0 < height <= 4096 and len(png) <= 16 * 1024 * 1024, 'Invalid bounds')
    require(hashlib.sha256(png).hexdigest() == digest.lower(), 'SHA-256 mismatch')
    require(png[:8] == b'\x89PNG\r\n\x1a\n', 'Invalid PNG signature')
    pos = 8
    chunks = []
    while pos < len(png):
        require(pos + 12 <= len(png), 'Truncated chunk')
        length, tag = struct.unpack_from('>I4s', png, pos)
        end = pos + 8 + length
        require(end + 4 <= len(png), 'Truncated chunk payload')
        payload = png[pos+8:end]
        require(zlib.crc32(tag+payload) & 0xffffffff == struct.unpack_from('>I', png, end)[0], 'CRC mismatch')
        chunks.append((tag, payload))
        pos = end + 4
    require([tag for tag, _ in chunks] == [b'IHDR', b'IDAT', b'IEND'], 'Not a canonical export')
    require(chunks[0][1] == struct.pack('>2I5B',width,height,8,6,0,0,0) and not chunks[2][1], 'Unsupported image layout')
    stride = width*4+1
    expected = stride*height
    decoder = zlib.decompressobj()
    scan = decoder.decompress(chunks[1][1],expected+1)
    require(len(scan) == expected and decoder.eof and not decoder.unused_data and not decoder.unconsumed_tail, 'Unexpected decompression size')
    require(scan[::stride] == bytes(height), 'Unsupported PNG filter')
    rgba = b''.join(scan[i+1:i+stride] for i in range((height-1)*stride,-1,-stride))
    with Image.open(io.BytesIO(png)) as image:
        require(image.size == (width,height) and image.mode == 'RGBA', 'Independent image layout mismatch')
        actual = image.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
        require(actual.tobytes() == rgba, 'Independent RGBA decoder mismatch')
        if alpha_only:
            require(actual.getchannel('A').tobytes() == rgba[3::4], 'Independent alpha mismatch')
    return dict(pixels=width*height, rgba_bytes=width*height*4, resident_bytes=width*height*(1 if alpha_only else 4),
                alpha_254=rgba[3::4].count(254) if not alpha_only else 0)


def check_folder(folder, alpha_only):
    """Verify all known PNGs with same-name manifests; reject missing descriptors."""
    files = sorted(folder.rglob('*.png'))
    require(files, 'No atlases in '+str(folder))
    result = dict(atlases=0,pixels=0,rgba_bytes=0,resident_bytes=0,alpha_254=0)
    for png in files:
        manifest = json.loads(png.with_suffix('.json').read_text(encoding='utf-8'))
        stats = verify_png(png.read_bytes(),manifest['width'],manifest['height'],manifest['sha256'],alpha_only)
        result['atlases'] += 1
        for key, value in stats.items():
            result[key] += value
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--units',type=Path,required=True)
    parser.add_argument('--shadows',type=Path,required=True)
    args = parser.parse_args()
    report = dict(units=check_folder(args.units,False), unit_shadows=check_folder(args.shadows/'units',True),
                  architecture_as=check_folder(args.shadows/'architecture-as',True),
                  architecture_w=check_folder(args.shadows/'architecture-w',True))
    print(json.dumps(report,indent=2))


if __name__ == '__main__':
    main()
