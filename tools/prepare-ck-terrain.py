#!/usr/bin/env python3
"""Prepare a local classic terrain pack from the CK-12.3 importer.

No original art is shipped. Run against your authorized local game files.
"""
import argparse
import hashlib
import importlib.util
import json
import math
from pathlib import Path
import sys
import struct
import tempfile
import xml.etree.ElementTree as ET

SEASONS = ("SPRING", "AUTUMN", "WINTER")
CORNERS = ("top_left", "top_right", "bottom_right", "bottom_left")
VARIANTS = "ABCD"


def load_importer():
    path = Path(__file__).with_name("import-ck-art.py")
    spec = importlib.util.spec_from_file_location("ck_art_importer", path)
    if spec is None or spec.loader is None:
        raise RuntimeError("The 0.4.0 importer is required.")
    module = importlib.util.module_from_spec(spec)
    sys.modules[spec.name] = module
    spec.loader.exec_module(module)
    return module


def terrain_entry(image, season):
    """Resolve the observed XML asset path to a pack entry."""
    normalized = image.replace("%Season%", season).replace("/", "\\").upper()
    if not normalized.startswith("ASSETS\\TERRAIN\\"):
        raise ValueError(f"Unexpected terrain path: {image}")
    result = normalized[len("ASSETS\\"):]
    if any(part in ("", ".", "..") for part in result.split("\\")):
        raise ValueError(f"Unsafe terrain path: {image}")
    return result


def read_layers(pack, season):
    """Read the actual ordered layer definitions; preserve engine hints."""
    root = ET.fromstring(pack.read(r"TERRAIN\TERRAINS.XML"))
    if root.tag != "terrain":
        raise ValueError("Unexpected terrain definition root")
    layers = []
    for element in root.findall("layer"):
        attr = dict(element.attrib)
        layer = {"z": int(attr.pop("z")), "type": int(attr.pop("type")),
                 "entry": terrain_entry(attr.pop("image"), season),
                 "attributes": attr}
        layers.append(layer)
    layers.sort(key=lambda layer: layer["z"])
    if [layer["z"] for layer in layers] != list(range(16)):
        raise ValueError("Unexpected terrain layer identifiers")
    return layers


def transition_key(corners, variant="A"):
    """Map TL, TR, BR, BL occupancy to the observed mask naming convention."""
    if len(corners) != 4 or any(type(c) is not bool for c in corners):
        raise ValueError("Four boolean corners required")
    if variant not in VARIANTS or len(variant) != 1:
        raise ValueError("Unknown transition variant")
    bits = "".join("1" if c else "0" for c in corners)
    return None if bits in ("0000", "1111") else variant + bits


def comparison_map():
    """Deterministic abstract corner-grid, not a decoded original scenario."""
    # Each patch is independent, separated by a one-cell margin in a 4 x 4 grid.
    # All 16 masks, including empty and full coverage, are represented.
    patches = []
    for value in range(16):
        bits = f"{value:04b}"
        corners = [bit == "1" for bit in bits]
        patches.append({"column": value % 4, "row": value // 4,
                        "corners": corners, "base_layer": 0, "upper_layer": 3,
                        "mask": transition_key(corners)})
    return {"schema": 1, "id": "ck-terrain-comparison",
            "coordinate_system": "logical grid; world scale pending",
            "corner_order": CORNERS, "mask_coverage": "1 means black corner",
            "patches": patches,
            "additional_pairs": [[0, 7], [3, 6], [3, 9], [9, 12], [12, 13],
                                 [3, 14]],
            "season_options": SEASONS,
            "notes": "Synthetic test layout; not a Unity scene or CK map."}



def read_mask(raw):
    """Read the observed uncompressed grayscale 8-bit BMP layout, top-down."""
    if len(raw) < 54 or raw[:2] != b"BM":
        raise ValueError("Invalid BMP")
    offset, = struct.unpack_from("<I", raw, 10)
    dib, w, h, planes, bpp, compression = struct.unpack_from("<IiiHHI", raw, 14)
    if (dib, w, abs(h), planes, bpp, compression) != (40, 64, 46, 1, 8, 0):
        raise ValueError("Unsupported mask layout")
    stride = (w + 3) & ~3
    if offset < 54 + 1024 or offset + stride * abs(h) > len(raw):
        raise ValueError("Truncated mask")
    palette = raw[54:54 + 1024]
    if any(palette[i] != palette[i+1] or palette[i] != palette[i+2]
           for i in range(0, 1024, 4)):
        raise ValueError("Non-grayscale palette")
    rows = range(abs(h) - 1, -1, -1) if h > 0 else range(abs(h))
    return bytes(palette[raw[offset + row * stride + col] * 4]
                 for row in rows for col in range(w))


def comparison_preview(importer, base, upper, masks):
    """Render a local 4x4 preview of every corner combination.

    Black is treated as upper-layer coverage as an explicit preview hypothesis.
    This is not a reproduction of the original engine's blend equation.
    """
    w, h = 64, 46
    pitch_x, pitch_y = w + 4, h + 4
    width, height = pitch_x * 4, pitch_y * 4
    output = bytearray(b"\x20\x20\x20\xff" * (width * height))
    bw, bh, bp = base
    uw, uh, up = upper
    for patch in comparison_map()["patches"]:
        col, row = patch["column"], patch["row"]
        key = patch["mask"]
        mask = masks[key] if key else bytes([0 if all(patch["corners"]) else 255]) * (w * h)
        for y in range(h):
            for x in range(w):
                coverage = 255 - mask[y * w + x]
                sx, sy = col * w + x, row * h + y
                base_i = ((sy % bh) * bw + sx % bw) * 4
                upper_i = ((sy % uh) * uw + sx % uw) * 4
                i = ((row * pitch_y + y) * width + col * pitch_x + x) * 4
                for c in range(3):
                    output[i+c] = (bp[base_i+c] * (255-coverage)
                                   + up[upper_i+c] * coverage + 127) // 255
    return importer.png_bytes(width, height, bytes(output))



def runtime_atlas(importer, masks):
    """Build a 16-by-4 mask atlas with explicit black-to-coverage conversion.

    Rows are A-D top-to-bottom, columns are bit patterns 0000-1111.
    Empty and solid columns are synthetic constants; all other pixels are
    the original grayscale bitmaps. Unity samples only inside texel centers.
    """
    width, height = 16 * 64, 4 * 46
    rgba = bytearray(width * height * 4)
    for row, variant in enumerate(VARIANTS):
        for value in range(16):
            pixels = (bytes([255 if value == 0 else 0]) * (64 * 46)
                      if value in (0, 15) else masks[variant + f"{value:04b}"])
            for y in range(46):
                for x in range(64):
                    coverage = 255 - pixels[y * 64 + x]
                    offset = ((row * 46 + y) * width + value * 64 + x) * 4
                    rgba[offset:offset+4] = bytes((coverage, coverage, coverage, 255))
    return importer.png_bytes(width, height, rgba)


def water_frame_pixels(width, height, rgba):
    """Split the ten top-down square frames without resampling or changing source pixels."""
    if not 0 < width <= 1024 or height != width * 10 or len(rgba) != width * height * 4:
        raise ValueError("Invalid water strip dimensions or data")
    stride = width * width * 4
    return [rgba[i * stride:(i + 1) * stride] for i in range(10)]


def write_runtime_pack(importer, staging, layers, textures, decoded_water, masks, season):
    """Publish a bounded, flat JSON descriptor consumable by Unity JsonUtility."""
    entries = []
    water_frames = []
    for layer in layers:
        z = layer["z"]
        item = textures[layer["entry"]]
        path = item["path"]
        width, height = item["width"], item["height"]
        digest = item["png_sha256"]
        if z in (12, 13):
            w, h, rgba = decoded_water[layer["entry"]]
            if h != w * 10:
                raise ValueError("Unexpected water strip layout")
            if layer["attributes"].get("frames") != "10":
                raise ValueError("Unexpected water frame declaration")
            frames = water_frame_pixels(w, h, rgba)
            for index, pixels in enumerate(frames):
                data = importer.png_bytes(w, w, pixels)
                rel = (f"textures/runtime-water-{z}.png" if index == 0 else
                       f"textures/runtime-water-{z}-{index}.png")
                (staging / rel).write_bytes(data)
                sha = hashlib.sha256(data).hexdigest()
                water_frames.append({"layer": z, "width": w, "height": w,
                                     "path": rel, "sha256": sha})
                if index == 0:
                    path, width, height, digest = rel, w, w, sha
        entries.append({"layer": z, "path": path, "width": width,
                        "height": height, "sha256": digest})
    atlas = runtime_atlas(importer, masks)
    (staging / "transition-atlas.png").write_bytes(atlas)
    descriptor = {"schema": 2, "id": "classic-local-" + season.lower(),
                  "layers": entries, "waterFrames": water_frames,
                  "maskSha256": hashlib.sha256(atlas).hexdigest()}
    (staging / "runtime.json").write_text(json.dumps(descriptor, indent=2) + "\n",
                                           encoding="utf-8")


def export_pack(importer, source, output, season):
    """Export a complete local season with metadata and transition bitmaps."""
    if season not in SEASONS:
        raise ValueError("Unsupported season")
    source, output = Path(source), Path(output)
    if output.exists():
        raise FileExistsError(output)
    # The source pack reader is the existing 0.4.0 implementation.
    pack = importer.Pack(source / "assets.pak")
    layers = read_layers(pack, season)
    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix=".ck-terrain-", dir=output.parent) as temp:
        staging = Path(temp) / "pack"
        (staging / "textures").mkdir(parents=True)
        (staging / "transitions").mkdir()
        textures = {}
        preview_textures = {}
        decoded_water = {}
        all_masks = {}
        preview_entries = {layers[0]["entry"], layers[3]["entry"]}
        # Include the additional GRASS512 texture even though no z layer uses it.
        entries = {layer["entry"] for layer in layers}
        entries.add(r"TERRAIN\{}\GRASS512.VQ".format(season))
        for entry in sorted(entries):
            raw = pack.read(entry)
            w, h, rgba = importer.decode_vq(raw)
            if entry in preview_entries:
                preview_textures[entry] = (w, h, rgba)
            if entry in {layers[12]["entry"], layers[13]["entry"]}:
                decoded_water[entry] = (w, h, rgba)
            filename = entry.split("\\")[-1].lower().replace(".vq", ".png")
            rel = "textures/" + filename
            if (staging / rel).exists():
                raise ValueError("Texture output collision")
            png = importer.png_bytes(w, h, rgba)
            (staging / rel).write_bytes(png)
            textures[entry] = {"path": rel, "width": w, "height": h,
                               "sha256": hashlib.sha256(raw).hexdigest(),
                               "png_sha256": hashlib.sha256(png).hexdigest()}
        masks = {}
        preview_masks = {}
        for variant in VARIANTS:
            for value in range(1, 15):
                key = variant + f"{value:04b}"
                entry = r"TERRAIN\TRANSITIONS\{}.BMP".format(key)
                raw = pack.read(entry)
                if len(raw) < 54 or raw[:2] != b"BM":
                    raise ValueError(f"Invalid mask bitmap: {entry}")
                w = int.from_bytes(raw[18:22], "little", signed=True)
                h = int.from_bytes(raw[22:26], "little", signed=True)
                if (w, abs(h)) != (64, 46):
                    raise ValueError(f"Unexpected mask dimensions: {entry}")
                pixels = read_mask(raw)
                all_masks[key] = pixels
                if variant == "A":
                    preview_masks[key] = pixels
                rel = "transitions/" + key + ".bmp"
                (staging / rel).write_bytes(raw)
                masks[key] = {"path": rel, "width": w, "height": abs(h),
                              "sha256": hashlib.sha256(raw).hexdigest()}
        manifest = {"schema": 1, "id": "classic-local-" + season.lower(),
                    "source": "Celtic Kings: Rage of War / assets.pak",
                    "season": season, "layers": layers, "textures": textures,
                    "masks": masks, "corner_order": CORNERS,
                    "mask_polarity": "black at named 1 corners; blend polarity unverified",
                    "color_layout": "RGB555 provisional; orientation unverified",
                    "water": {"frames": 10, "layout": "vertical strip", "animated": True,
                              "playback": "provisional top-down order, 5 fps in Unity; native cadence unverified"}}
        (staging / "pack.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
        (staging / "comparison-map.json").write_text(json.dumps(comparison_map(), indent=2) + "\n",
                                                     encoding="utf-8")
        preview = comparison_preview(importer, preview_textures[layers[0]["entry"]],
                                     preview_textures[layers[3]["entry"]], preview_masks)
        (staging / "comparison-preview.png").write_bytes(preview)
        write_runtime_pack(importer, staging, layers, textures, decoded_water, all_masks, season)
        # Never publish an incomplete pack. Existing destinations are refused.
        if output.exists():
            raise FileExistsError(output)
        staging.rename(output)
    return manifest


def camera_from_measurements(horizontal_pixels, depth_pixels, world_distance, viewport_height):
    """Estimate orthographic pitch and size from equal X/Z ground spans.

    Assumptions: yaw aligned to measured ground axes, level ground, square pixels,
    same world distance on both axes, no perspective or nonuniform image scaling.
    """
    values = (horizontal_pixels, depth_pixels, world_distance, viewport_height)
    if any(not math.isfinite(v) or v <= 0 for v in values):
        raise ValueError("Measurements must be finite and positive")
    ratio = depth_pixels / horizontal_pixels
    if ratio > 1:
        raise ValueError("Depth span cannot exceed horizontal span under this model")
    return {"pitch_degrees": math.degrees(math.asin(ratio)),
            "orthographic_size": viewport_height * world_distance / (2 * horizontal_pixels),
            "pixels_per_world_unit": horizontal_pixels / world_distance,
            "assumptions": "axis-aligned orthographic model; not a measured CK default"}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)
    export = sub.add_parser("export")
    export.add_argument("--source", type=Path, required=True)
    export.add_argument("--output", type=Path, required=True)
    export.add_argument("--season", choices=SEASONS, default="SPRING")
    camera = sub.add_parser("camera")
    camera.add_argument("--horizontal-pixels", type=float, required=True)
    camera.add_argument("--depth-pixels", type=float, required=True)
    camera.add_argument("--world-distance", type=float, required=True)
    camera.add_argument("--viewport-height", type=float, required=True)
    args = parser.parse_args()
    if args.command == "camera":
        print(json.dumps(camera_from_measurements(args.horizontal_pixels, args.depth_pixels,
                                                   args.world_distance, args.viewport_height),
                         indent=2))
    else:
        result = export_pack(load_importer(), args.source, args.output, args.season)
        print(f"Exported {len(result['textures'])} textures, {len(result['masks'])} masks, "
              f"{len(result['layers'])} layers to {args.output}")


if __name__ == "__main__":
    main()
