#!/usr/bin/env python3
"""Quantify aligned original/candidate PNGs; not a visual-fidelity acceptance score.
Requires Pillow (pip install Pillow). Both images remain local.
"""
import argparse
import hashlib
import json
from pathlib import Path
import math
try:
    from PIL import Image, ImageChops, ImageStat
except ModuleNotFoundError as exc:
    if exc.name != "PIL":
        raise
    raise SystemExit("Missing Pillow. Install dependencies with: python -m pip install -r requirements.txt (Windows: py -3 -m pip install -r requirements.txt)") from None

MAX_PIXELS = 16_777_216
MAX_BYTES = 64 * 1024 * 1024


def load_png(path):
    """Reject non-PNGs and oversized or transparent inputs before comparison."""
    if path.stat().st_size > MAX_BYTES:
        raise ValueError('Image exceeds 64 MiB')
    with Image.open(path) as image:
        if image.format != 'PNG' or image.width > 8192 or image.height > 8192 or image.width * image.height > MAX_PIXELS:
            raise ValueError('Expected bounded PNG')
        rgba = image.convert('RGBA')
        if rgba.getchannel('A').getextrema() != (255, 255):
            raise ValueError('Comparison requires opaque screenshot pixels')
        return rgba.convert('RGB')


def validate_roi(size, roi):
    """Require a nonempty common ROI in native screenshot coordinates (top-left origin)."""
    if roi is None:
        return (0, 0, *size)
    x, y, w, h = roi
    if x < 0 or y < 0 or w <= 0 or h <= 0 or x+w > size[0] or y+h > size[1]:
        raise ValueError('ROI is outside the screenshot')
    return x, y, x+w, y+h


def compare(reference, candidate, roi=None):
    """Measure channel differences without resizing, alignment guesses or color correction."""
    if reference.mode != 'RGB' or candidate.mode != 'RGB' or reference.size != candidate.size:
        raise ValueError('Use opaque RGB images of identical resolution')
    bounds = validate_roi(reference.size, roi)
    a, b = reference.crop(bounds), candidate.crop(bounds)
    diff = ImageChops.difference(a, b)
    stats = ImageStat.Stat(diff)
    pixel_count = a.width*a.height
    # Count a pixel once even if multiple channels differ.
    maximum = ImageChops.lighter(ImageChops.lighter(diff.getchannel('R'), diff.getchannel('G')), diff.getchannel('B'))
    histogram = maximum.histogram()
    return dict(roi=dict(x=bounds[0], y=bounds[1], width=a.width, height=a.height),
                pixels=pixel_count, meanAbsoluteRgbError=sum(stats.mean)/3,
                rmsRgbError=math.sqrt(sum(v*v for v in stats.rms)/3),
                meanReferenceRgb=ImageStat.Stat(a).mean, meanCandidateRgb=ImageStat.Stat(b).mean,
                exactPixelFraction=histogram[0]/pixel_count,
                within8RgbFraction=sum(histogram[:9])/pixel_count), diff


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('reference', type=Path)
    parser.add_argument('candidate', type=Path)
    parser.add_argument('--roi', nargs=4, type=int, metavar=('X','Y','WIDTH','HEIGHT'))
    parser.add_argument('--output', type=Path, required=True, help='Fresh output directory')
    args = parser.parse_args()
    a, b = load_png(args.reference), load_png(args.candidate)
    result, diff = compare(a,b,args.roi)
    result.update(schema=1, resolution=list(a.size),
                  referenceSha256=hashlib.sha256(args.reference.read_bytes()).hexdigest(),
                  candidateSha256=hashlib.sha256(args.candidate.read_bytes()).hexdigest(),
                  interpretation='Aligned screenshot/ROI pixel differences only; not a CK parity or perceptual score.')
    args.output.mkdir(parents=True, exist_ok=False)
    diff.save(args.output/'difference.png')
    (args.output/'report.json').write_text(json.dumps(result, indent=2)+'\n', encoding='utf-8')
    print(json.dumps(result,indent=2))


if __name__ == '__main__':
    main()
