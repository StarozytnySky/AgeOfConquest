#!/usr/bin/env python3
"""Audit the local original HUD declarations and exported texture manifest."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import struct
import sys
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location("hud_audit_ck", Path(__file__).with_name("import-ck-art.py"))
ck = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = ck
spec.loader.exec_module(ck)


def rects(text):
    """Record numeric RectWH/Rect declarations, leaving engine expressions unresolved."""
    section = ""
    result = {}
    for line in text.splitlines():
        line = line.strip()
        if line.startswith("[") and line.endswith("]"):
            section = line[1:-1]
        match = re.fullmatch(r"(RectWH|Rect)\s*=\s*(-?\d+)\s*,\s*(-?\d+)\s*,\s*(-?\d+)\s*,\s*(-?\d+)", line, re.I)
        if match:
            result[section] = dict(kind=match[1], values=[int(match[i]) for i in range(2, 6)])
    return result


def cursor_header(raw):
    """Read Windows cursor directory entries without guessing their runtime role."""
    if len(raw) < 6:
        raise ValueError("Unsupported cursor directory")
    reserved, kind, count = struct.unpack_from("<HHH", raw)
    if reserved or kind != 2 or not 1 <= count <= 32 or len(raw) < 6 + count * 16:
        raise ValueError("Unsupported cursor directory")
    images = []
    for i in range(count):
        w, h, _, _, x, y, size, offset = struct.unpack_from("<BBBBHHII", raw, 6 + i * 16)
        w, h = w or 256, h or 256
        if offset < 6 + count * 16 or size <= 0 or offset + size > len(raw) or x >= w or y >= h:
            raise ValueError("Invalid cursor payload")
        images.append(dict(width=w, height=h, hotspot=[x, y]))
    return dict(images=images, sha256=hashlib.sha256(raw).hexdigest())


def audit(source, hud):
    """Audit source layouts, cursor headers and every exported texture hash."""
    assets = ck.Pack(source / "assets.pak")
    data = ck.Pack(source / "data.pak")
    layouts = {}
    for name in sorted(data.entries):
        if name.startswith(("INTERFACE\\CMDBAR\\", "INTERFACE\\INFOBAR\\")) and name.endswith(".INI"):
            raw = data.read(name)
            layouts[name] = dict(sha256=hashlib.sha256(raw).hexdigest(), rects=rects(raw.decode("cp1252")))
    cursors = {name: cursor_header(assets.read(name)) for name in sorted(assets.entries)
               if name.startswith("CURSORS\\") and name.endswith(".CUR")}
    manifest = json.loads((hud / "hud.json").read_text(encoding="utf-8"))
    for entry in manifest["entries"]:
        raw = assets.read(entry["source"])
        if hashlib.sha256(raw).hexdigest() != entry["sourceSha256"]:
            raise ValueError("Source hash mismatch")
        if hashlib.sha256((hud / (entry["id"] + ".png")).read_bytes()).hexdigest() != entry["sha256"]:
            raise ValueError("PNG hash mismatch")
    commands_raw = data.read("COMMANDS.XML")
    commands = ET.fromstring(commands_raw).findall("cmd")
    mini_raw = data.read("INTERFACE\\COMMON\\MINIMAP.INI")
    return dict(layouts=layouts, cursors=cursors, textures=len(manifest["entries"]),
                commandDeclarations=dict(count=len(commands), buttons=sum(bool(c.get("button")) for c in commands),
                    cursors=sum(bool(c.get("cursor")) for c in commands),
                    sha256=hashlib.sha256(commands_raw).hexdigest()),
                commonMinimap=dict(rects=rects(mini_raw.decode("cp1252")), sha256=hashlib.sha256(mini_raw).hexdigest()),
                missing=manifest["missing"], cursorRuntimeMapping="unverified",
                fonts=[name for name in sorted(assets.entries) if name.startswith("FONTS\\")])


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--hud", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    args.output.write_text(json.dumps(audit(args.source, args.hud), indent=2), encoding="utf-8")
