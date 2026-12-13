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


def sections(text):
    """Keep the explicit order of INI object lists, without evaluating engine expressions."""
    result = {}
    current = None
    for line in text.splitlines():
        line = line.strip()
        if line.startswith("[") and line.endswith("]"):
            current = line[1:-1].lower()
            result[current] = []
        elif current is not None and line and not line.startswith(";"):
            result[current].append(line)
    return result


def ordered_empty_menu(text):
    """Resolve only the observed right(previous)+dist layout rule; reject other expressions."""
    source = sections(text)
    root = next(k[:-8] for k in source if k.endswith(" objects"))
    params = dict(line.split("=",1) for line in source[root+" params"] if "=" in line)
    distance = int(next(v.strip() for k,v in params.items() if k.strip().lower()=="dist"))
    result = []
    for name in source[root+" objects"]:
        fields = {k.strip().lower(): v.strip() for k,v in (line.split("=",1) for line in source[name.lower()] if "=" in line)}
        parts = [v.strip() for v in fields["rectwh"].split(",")]
        if len(parts)!=4: raise ValueError("Invalid empty-menu rectangle")
        if re.fullmatch(r"-?\d+",parts[0]):
            x = int(parts[0])
        else:
            expr = re.fullmatch(r"#right\(([^()]+)\)\+%dist%#",parts[0],re.I)
            if not expr or not result or expr[1].lower()!=result[-1]["object"].lower():
                raise ValueError("Unresolved empty-menu expression")
            x = result[-1]["rect"][0] + result[-1]["rect"][2] + distance
        y,w,h = map(int,parts[1:])
        if x<0 or y<0 or w<=0 or h<=0: raise ValueError("Invalid empty-menu bounds")
        result.append(dict(object=name,rect=[x,y,w,h],help=fields.get("helptext",""),
                           id=fields.get("id",""),image=fields.get("image",""),imageType=fields.get("imagetype","")))
    return result


def class_contexts(data):
    """Inventory declared values, interface flags and default target commands without inferring engine ordering."""
    result, errors = {}, []
    for path in sorted(data.entries):
        if not path.startswith("CLASSES\\") or not path.endswith(".SC.XML"): continue
        raw = data.read(path)
        try: root = ET.fromstring(raw)
        except ET.ParseError:
            errors.append(path)
            continue
        props = {k:v for node in root.findall("properties") for k,v in node.attrib.items()}
        values = {node.tag:dict(node.attrib) for node in root if node.tag in ("value0","value1","value2","value3")}
        defaults = [dict(target=node.get("target",""),commands=[dict(c.attrib) for c in node.findall("cmd")]) for node in root.findall("defaultcmd")]
        result[root.get("id",path)] = dict(source=path,sha256=hashlib.sha256(raw).hexdigest(),
            parent=root.get("parent",""),interface=props.get("interface"),values=values,defaults=defaults,
            noDefaultInheritance=root.find("nodefcmdinherit") is not None,
            minimap=props.get("minimap_icon_type"),alwaysVisibleOnMinimap=props.get("always_visible_on_minimap"))
    return result, errors


def command_details(raw):
    """Preserve declaration order, repeated commands and ordered source/target rules."""
    result = []
    for node in ET.fromstring(raw).findall("cmd"):
        result.append(dict(attributes=dict(node.attrib),
                           rules=[dict(tag=child.tag, attributes=dict(child.attrib),
                                       text=(child.text or "").strip()) for child in node]))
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
    menus = {nation: ordered_empty_menu(data.read(f"INTERFACE\\CMDBAR\\EMPTY_{nation.upper()}.INI").decode("cp1252"))
             for nation in ("gaul","rome")}
    contexts, parse_errors = class_contexts(data)
    const = data.read("VXCONST.INI").decode("cp1252")
    empty = re.search(r"^MinimapEmptyColor\s*=\s*(\d+)\s*$",const,re.M)
    return dict(layouts=layouts, cursors=cursors, textures=len(manifest["entries"]),
                emptyMenuSlots=menus,classContexts=contexts,unparsedClasses=parse_errors,
                sourceCommands=[dict(c.attrib) for c in commands],
                commandDetails=command_details(commands_raw),
                minimapEmptyColor=None if not empty else dict(packed=int(empty[1]),rgb555=list(ck.rgb555(int(empty[1]))),
                    interpretation="Source constant; exact runtime role unresolved"),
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
