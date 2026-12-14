#!/usr/bin/env python3
"""Read the original CK HPFS skirmish containers into a local, non-playable map catalog.

The archive layer is decoded; grid payloads are preserved losslessly. Grid projection,
terrain semantics, scripted rules and authoritative world loading are not inferred.
"""
import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path
import re
import shutil
import struct
import tempfile
import xml.etree.ElementTree as ET

SECTOR = 512
MAX_FILE = 64 * 1024 * 1024
MAX_MAPS = 256
GRID_LAYOUT = {
    "Terrain.decor.grid": (64, 16), "Terrain.height.grid": (32, 8),
    "Terrain.light.grid": (32, 8), "Terrain.pass.grid": (16, 1),
    "Terrain.terrain.grid": (64, 4), "Terrain.trans.grid": (64, 4),
}


def require(condition, message):
    if not condition:
        raise ValueError(message)


def digest(payload):
    return hashlib.sha256(payload).hexdigest()


class Hpfs:
    """Bounded reader of the observed CK HPFS sector/inode layout, depths 0 and 1."""

    def __init__(self, raw):
        require(512 <= len(raw) <= MAX_FILE, "Invalid HPFS size")
        magic, sector, count = struct.unpack_from("<4sII", raw)
        require(magic == b"HPFS" and sector == SECTOR, "Unsupported HPFS header")
        require(count == (len(raw) + SECTOR - 1) // SECTOR, "Invalid sector count")
        self.raw, self.count = raw, count

    def block(self, index, length=SECTOR):
        require(0 < index < self.count and 0 <= length <= SECTOR, "Invalid sector reference")
        start = index * SECTOR
        require(start + length <= len(self.raw), "Truncated sector")
        return self.raw[start:start + length]

    def read(self, index):
        node = self.block(index)
        length, depth = struct.unpack_from("<II", node)
        require(length <= len(self.raw), "Invalid inode length")
        count = (length + SECTOR - 1) // SECTOR
        pointers = struct.unpack_from("<126I", node, 8)
        used = {index}
        if depth == 0:
            require(count <= 126, "Invalid direct inode")
            blocks = pointers[:count]
        elif depth == 1:
            tables = pointers[:(count + 127) // 128]
            require(len(tables) == (count + 127) // 128, "Indirect inode exceeds supported depth")
            require(len(set(tables)) == len(tables) and index not in tables, "Repeated indirect table")
            used.update(tables)
            blocks = tuple(b for table in tables for b in struct.unpack("<128I", self.block(table)))[:count]
        else:
            raise ValueError(f"Unsupported inode depth {depth}")
        require(len(blocks) == count and len(set(blocks)) == count and not used.intersection(blocks),
                "Repeated or overlapping payload sector")
        return b"".join(self.block(b, min(SECTOR, length - i * SECTOR)) for i, b in enumerate(blocks))

    def directory(self, index):
        raw = self.read(index)
        offset, result = 0, {}
        while offset < len(raw):
            require(offset + 8 <= len(raw), "Truncated directory entry")
            inode, kind, size = struct.unpack_from("<IHH", raw, offset)
            offset += 8
            require(0 < size <= 255 and offset + size <= len(raw), "Invalid entry name length")
            name = raw[offset:offset + size].decode("ascii")
            offset += size
            require(name not in result and name not in (".", "..") and "/" not in name
                    and "\\" not in name and 0 < inode < self.count and kind in (0, 1),
                    "Invalid directory entry")
            result[name] = (inode, kind)
        return result

    def entry(self, directory, name, kind=0):
        require(name in directory and directory[name][1] == kind, "Missing HPFS entry: " + name)
        return self.read(directory[name][0]) if kind == 0 else self.directory(directory[name][0])


def xml(raw, tag):
    require(b"<!DOCTYPE" not in raw.upper() and b"<!ENTITY" not in raw.upper(), "Unsupported XML declaration")
    node = ET.fromstring(raw)
    require(node.tag == tag, "Unexpected XML root: " + node.tag)
    return node


def grid_header(raw, name, width, height):
    require(len(raw) >= 20, "Truncated grid")
    magic, step, bits, w, h = struct.unpack_from("<4s4I", raw)
    require(magic == b"DIRG" and (step, bits) == GRID_LAYOUT[name] and (w, h) == (width, height),
            "Unsupported grid header: " + name)
    require(w % step == 0 and h % step == 0, "Invalid grid dimensions")
    require(len(raw) == 20 + ((w // step) * (h // step) * bits + 7) // 8,
            "Invalid grid payload length: " + name)
    return dict(name=name, step=step, bits=bits, columns=w // step, rows=h // step)


def grid_samples(raw, name, width, height):
    """Yield source-space unsigned samples; low bits first, little-endian 16-bit."""
    info = grid_header(raw, name, width, height)
    count = info["columns"] * info["rows"]
    bits = info["bits"]
    payload = memoryview(raw)[20:]
    if bits == 16:
        yield from (value[0] for value in struct.iter_unpack("<H", payload))
    elif bits == 8:
        yield from payload
    else:
        mask = (1 << bits) - 1
        for index in range(count):
            bit = index * bits
            yield (payload[bit // 8] >> (bit % 8)) & mask


def validate_object_index(root, width, height):
    """Match the runtime's structural object-index checks before exporting a local pack."""
    def integer(node, key):
        value = node.get(key)
        require(value is not None and re.fullmatch(r"[+-]?[0-9]+", value.strip()),
                "Missing or invalid native attribute: " + key)
        number = int(value)
        require(-2147483648 <= number <= 2147483647, "Native integer out of range: " + key)
        return number

    def optional(node, keys):
        for key in keys:
            if key in node.attrib:
                integer(node, key)

    settlements = root.findall("settlement")
    objects = root.findall(".//scriptobj")
    require(len(settlements) <= 100000 and len(objects) <= 100000, "Native object index exceeds limit")
    ids = set()
    for node in settlements:
        identity = integer(node, "id")
        require(identity >= 0 and identity not in ids, "Invalid native settlement identity")
        ids.add(identity)
        optional(node, ("player", "population", "gold", "food", "maxpopulation", "maxgold", "maxfood"))

    parents = {child: parent for parent in root.iter() for child in parent}
    ids = set()
    for node in objects:
        identity, x, y = (integer(node, key) for key in ("num", "x", "y"))
        name = node.get("class", "")
        require(identity >= 0 and identity not in ids and bool(name.strip()) and
                len(name.encode("utf-16-le")) // 2 <= 512 and 0 <= x <= width and 0 <= y <= height,
                "Invalid native object record")
        ids.add(identity)
        optional(node, ("player", "dir.x", "dir.y", "healthperc", "destination_set"))
        parent = parents.get(node)
        seen_settlement = False
        while parent is not None:
            if parent.tag == "settlement":
                require(not seen_settlement and parents.get(parent) is root,
                        "Unsupported native settlement hierarchy")
                seen_settlement = True
            parent = parents.get(parent)
    return len(objects), len(settlements)


def read_map(path):
    require(path.stat().st_size <= MAX_FILE, "Map exceeds size limit")
    raw = path.read_bytes()
    hp = Hpfs(raw)
    root = hp.directory(1)
    game = hp.entry(root, "game.xml")
    props = xml(game, "game").find("properties")
    require(props is not None and props.get("adventure") == "0", "Not a strategic scenario")
    maps = hp.entry(root, "Maps", 1)
    map_id = props.get("start_map")
    require(len(maps) == 1 and map_id in maps, "Unsupported multi-map scenario")
    files = hp.entry(maps, map_id, 1)
    map_xml = hp.entry(files, "map.xml")
    map_node = xml(map_xml, "map")
    size = map_node.find("size")
    require(size is not None, "Missing map dimensions")
    width, height = int(size.get("x")), int(size.get("y"))
    require(0 < width <= 65536 and 0 < height <= 65536, "Unsupported map dimensions")
    objects = hp.entry(files, "map.obj.xml")
    require(0 < len(objects) <= 16 * 1024 * 1024, "Invalid native object XML size")
    obj_node = xml(objects, "mapobject")
    object_count, settlement_count = validate_object_index(obj_node, width, height)
    payloads = {"game.xml": game, "map.xml": map_xml, "map.obj.xml": objects}
    grids = []
    for name in GRID_LAYOUT:
        data = hp.entry(files, name)
        grids.append(grid_header(data, name, width, height))
        payloads[name] = data
    players = []
    for name in sorted(root):
        if not re.fullmatch(r"player(?:[0-9]|1[0-5])\.xml", name):
            continue
        data = hp.entry(root, name)
        node = xml(data, "playerdata")
        pid = int(node.get("id"))
        require(name == f"player{pid}.xml", "Player ID does not match file")
        players.append(dict(id=pid, name=node.get("name", ""), race=node.get("race", ""),
                            control=node.get("control", ""), x=int(node.get("startx", "0")),
                            y=int(node.get("starty", "0"))))
        payloads[name] = data
    require(len(players) == 16, "Incomplete native player definitions")
    players.sort(key=lambda p: p["id"])
    slots = [p for p in players if p["id"] < 8 and p["control"] in ("Human", "Both")]
    # Preserve native objects and all attributes in XML rather than guessing class mappings.
    meta = dict(id=digest(raw)[:24], file=path.name, sourceSha256=digest(raw),
                name=props.get("name") or path.stem, description=props.get("description", "").replace("\\n", "\n"),
                season=props.get("season", ""), mapId=map_id, width=width, height=height,
                objectCount=object_count, settlementCount=settlement_count,
                humanSlots=len(slots), aiSlots=sum(p["control"] == "Both" for p in slots),
                players=players, grids=grids, playable=False,
                files=[dict(name=n, bytes=len(b), sha256=digest(b)) for n, b in sorted(payloads.items())])
    return meta, payloads, obj_node


def preview(meta, objects, path):
    """Schematic native XY position preview; not the original terrain or projection."""
    try:
        from PIL import Image, ImageDraw
    except ImportError as ex:
        raise SystemExit("Install dependencies: py -3 -m pip install -r requirements.txt") from ex
    im = Image.new("RGB", (320, 320), "#242c2b")
    draw = ImageDraw.Draw(im)
    def xy(x, y):
        return 12 + round(x * 295 / meta["width"]), 12 + round(y * 295 / meta["height"])
    draw.rectangle((12, 12, 307, 307), outline="#84918a")
    for obj in objects.findall(".//scriptobj"):
        if obj.get("x") is None or obj.get("y") is None:
            continue
        x, y = int(obj.get("x")), int(obj.get("y"))
        if 0 <= x <= meta["width"] and 0 <= y <= meta["height"]:
            px, py = xy(x, y)
            draw.point((px, py), fill="#a8a99a")
    for p in meta["players"]:
        if p["id"] >= 8 or p["control"] not in ("Human", "Both"):
            continue
        if not (0 <= p["x"] <= meta["width"] and 0 <= p["y"] <= meta["height"]):
            continue
        px, py = xy(p["x"], p["y"])
        draw.ellipse((px-5, py-5, px+5, py+5), fill="#d0a45f", outline="#fff0bc")
        draw.text((px+6, py-5), str(p["id"]+1), fill="#fff0bc")
    im.save(path)


def prepare(source, output):
    scenarios = source / "Scenarios"
    paths = sorted((p for p in scenarios.iterdir() if p.is_file() and p.suffix.lower() == ".bfhp"),
                   key=lambda p: (p.name.casefold(), p.name))
    require(0 < len(paths) <= MAX_MAPS, "No maps or too many maps")
    require(not output.exists(), "Output already exists; choose a fresh directory")
    output.parent.mkdir(parents=True, exist_ok=True)
    stage = Path(tempfile.mkdtemp(prefix=".ck-maps-", dir=output.parent))
    try:
        catalog = []
        seen = set()
        for path in paths:
            meta, payloads, objects = read_map(path)
            require(meta["id"] not in seen, "Duplicate native source map")
            seen.add(meta["id"])
            folder = stage / meta["id"]
            folder.mkdir()
            for name, data in payloads.items():
                (folder / name).write_bytes(data)
            preview(meta, objects, folder / "preview.png")
            meta["previewSha256"] = digest((folder / "preview.png").read_bytes())
            catalog.append(meta)
        (stage / "catalog.json").write_text(json.dumps(dict(schema=1, maps=catalog), indent=2), encoding="utf-8")
        verify(stage)
        stage.rename(output)
        return catalog
    finally:
        if stage.exists():
            shutil.rmtree(stage)


def verify(pack):
    manifest = pack / "catalog.json"
    require(manifest.stat().st_size <= 4 * 1024 * 1024, "Catalog exceeds limit")
    data = json.loads(manifest.read_text(encoding="utf-8"))
    require(data["schema"] == 1 and 0 < len(data["maps"]) <= MAX_MAPS, "Unsupported map catalog")
    seen = set()
    for m in data["maps"]:
        mid = m["id"]
        require(re.fullmatch(r"[0-9a-f]{24}", mid) and mid not in seen, "Invalid or duplicate map ID")
        seen.add(mid)
        require(m["playable"] is False, "Unverified map cannot be marked playable")
        require(re.fullmatch(r"[0-9a-f]{64}", m["sourceSha256"]) and m["sourceSha256"].startswith(mid),
                "Invalid source map fingerprint")
        require(0 < m["width"] <= 65536 and 0 < m["height"] <= 65536, "Invalid map dimensions")
        folder = pack / mid
        names = {f["name"] for f in m["files"]}
        expected = {"game.xml", "map.xml", "map.obj.xml", *GRID_LAYOUT,
                    *(f"player{i}.xml" for i in range(16))}
        require(names == expected and len(m["files"]) == len(expected), "Invalid payload inventory")
        grid_info, player_info = [], []
        for f in m["files"]:
            p = folder / f["name"]
            require(0 <= f["bytes"] <= MAX_FILE and p.stat().st_size == f["bytes"], "Payload size mismatch")
            b = p.read_bytes()
            require(digest(b) == f["sha256"], "Payload checksum mismatch: " + f["name"])
            if f["name"] in GRID_LAYOUT:
                grid_info.append(grid_header(b, f["name"], m["width"], m["height"]))
            elif f["name"] == "map.obj.xml":
                require(0 < len(b) <= 16 * 1024 * 1024, "Invalid native object XML size")
                obj = xml(b, "mapobject")
                require(validate_object_index(obj, m["width"], m["height"]) ==
                        (m["objectCount"], m["settlementCount"]), "Object counts mismatch")
            elif f["name"] == "map.xml":
                size = xml(b, "map").find("size")
                require(size is not None and (int(size.get("x")), int(size.get("y"))) ==
                        (m["width"], m["height"]), "Map dimensions mismatch")
            elif f["name"] == "game.xml":
                props = xml(b, "game").find("properties")
                require(props is not None and props.get("adventure") == "0" and
                        props.get("start_map") == m["mapId"] and
                        (props.get("name") or Path(m["file"]).stem) == m["name"] and
                        props.get("season", "") == m["season"] and
                        props.get("description", "").replace("\\n", "\n") == m["description"], "Map metadata mismatch")
            else:
                node = xml(b, "playerdata")
                pid = int(node.get("id"))
                require(f["name"] == f"player{pid}.xml", "Player ID mismatch")
                player_info.append(dict(id=pid, name=node.get("name", ""), race=node.get("race", ""),
                                        control=node.get("control", ""), x=int(node.get("startx", "0")),
                                        y=int(node.get("starty", "0"))))
        player_info.sort(key=lambda p: p["id"])
        slots = [p for p in player_info if p["id"] < 8 and p["control"] in ("Human", "Both")]
        require(player_info == m["players"] and len(slots) == m["humanSlots"] and
                sum(p["control"] == "Both" for p in slots) == m["aiSlots"], "Player metadata mismatch")
        require(sorted(grid_info, key=lambda g: g["name"]) == sorted(m["grids"], key=lambda g: g["name"]),
                "Grid metadata mismatch")
        p = folder / "preview.png"
        require(p.stat().st_size <= 1024 * 1024 and digest(p.read_bytes()) == m["previewSha256"],
                "Preview checksum mismatch")
    return data["maps"]


def inspect_grids(pack):
    """Report source samples and coordinate correlations, never infer playable navigation."""
    catalog = verify(pack)
    total = Counter()
    terrain_counts, transition_counts, owners = Counter(), Counter(), Counter()
    classes = {name: {"terrain": Counter(), "passBits": Counter()}
               for name in ("Fish", "Crow", "Wolf", "Deer", "ROutpost", "GOutpost")}
    reports = []
    for m in catalog:
        folder = pack / m["id"]
        width, height = m["width"], m["height"]
        names = {g["name"]: g for g in m["grids"]}
        stats = {}
        raw = {}
        for name, info in names.items():
            raw[name] = (folder / name).read_bytes()
            counts = Counter(grid_samples(raw[name], name, width, height))
            count = info["columns"] * info["rows"]
            require(sum(counts.values()) == count, "Decoded grid sample count mismatch")
            total[name] += count
            stats[name] = dict(samples=count, minimum=min(counts), maximum=max(counts))
            if name == "Terrain.terrain.grid":
                terrain_counts.update(counts)
            elif name == "Terrain.trans.grid":
                transition_counts.update(counts)
        terrain_name = "Terrain.terrain.grid"
        t = bytes(grid_samples(raw[terrain_name], terrain_name, width, height))
        tc = width // 64
        # Compare adjacent samples without crossing row boundaries. High-nibble-first
        # is the competing packing; this is evidence, not an engine disassembly.
        alternative = bytes(v for b in raw[terrain_name][20:] for v in (b >> 4, b & 15))
        edges = (tc - 1) * (height // 64)
        def disagreements(values):
            return sum(values[i] != values[i-1] for i in range(1, len(values)) if i % tc)
        low_edges = disagreements(t)
        high_edges = disagreements(alternative[:len(t)])
        pass_data = raw["Terrain.pass.grid"][20:]
        obj = xml((folder / "map.obj.xml").read_bytes(), "mapobject")
        ids = set()
        settlements = obj.findall("settlement")
        settle_ids = [int(e.get("id")) for e in settlements]
        require(len(set(settle_ids)) == len(settle_ids) and all(i >= 0 for i in settle_ids),
                "Invalid settlement IDs")
        for record in obj.findall(".//scriptobj"):
            oid, x, y = (int(record.get(a)) for a in ("num", "x", "y"))
            require(oid >= 0 and oid not in ids and 0 <= x <= width and 0 <= y <= height
                    and bool(record.get("class")), "Invalid native object index")
            ids.add(oid)
            owners[record.get("player", "absent")] += 1
            name = record.get("class")
            if name not in classes or x == width or y == height:
                continue
            classes[name]["terrain"][t[(y // 64) * tc + x // 64]] += 1
            bit = (y // 16) * (width // 16) + x // 16
            classes[name]["passBits"][(pass_data[bit // 8] >> (bit % 8)) & 1] += 1
        require(len(ids) == m["objectCount"] and len(settle_ids) == m["settlementCount"],
                "Source index count mismatch")
        reports.append(dict(id=m["id"], name=m["name"], sourceSha256=m["sourceSha256"],
                            objects=len(ids), settlements=len(settle_ids), grids=stats,
                            horizontalEdges=edges, lowNibbleDisagreements=low_edges,
                            highNibbleDisagreements=high_edges))
    return dict(schema=1, mapCount=len(reports), maps=reports, sampleTotals=dict(total),
                terrainCounts=dict(terrain_counts), transitionCounts=dict(transition_counts),
                objectOwnerCodes=dict(owners), objectSampleCorrelations=classes,
                limitations=["Source-space only; not a native engine projection.",
                             "Pass-bit polarity, height units, light and decoration semantics are not runtime-validated.",
                             "No playable world or scenario rules are assembled."])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, help="Local CK installation with Scenarios directory")
    parser.add_argument("--output", type=Path, help="Fresh local catalog directory")
    parser.add_argument("--verify", type=Path, help="Verify an existing local catalog")
    parser.add_argument("--inspect-grids", type=Path, help="Inspect a verified native catalog")
    parser.add_argument("--report", type=Path, help="New JSON report for --inspect-grids")
    args = parser.parse_args()
    if args.inspect_grids and args.report and not args.verify and not args.source and not args.output:
        report = inspect_grids(args.inspect_grids)
        with args.report.open("x", encoding="utf-8") as stream:
            json.dump(report, stream, indent=2)
            stream.write("\n")
        print(f"Inspected {report['mapCount']} maps; source-space diagnostics only.")
    elif args.verify and not args.source and not args.output and not args.inspect_grids and not args.report:
        maps = verify(args.verify)
        print(f"Verified {len(maps)} local maps.")
    elif args.source and args.output and not args.verify and not args.inspect_grids and not args.report:
        maps = prepare(args.source, args.output)
        print(f"Imported {len(maps)} native maps; preview/catalog only, gameplay loading is not enabled.")
    else:
        parser.error("Use --source and --output, --verify alone, or --inspect-grids and --report.")


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, KeyError, TypeError, ET.ParseError, struct.error) as error:
        raise SystemExit(f"Map import failed: {error}")
