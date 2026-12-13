"""Local-only Celtic Kings asset reader. Python 3.10+, standard library.

Reads the observed HMMSYS, mbqv and external IMGRLE/RLE2 layouts.
No original assets are included; do not distribute generated output.
"""
import argparse
import collections
import dataclasses
import hashlib
import json
import re
import struct
import zlib
from pathlib import Path

MAGIC = b"HMMSYS PackFile\n\x1a"
MAX_ENTRY = 64 * 1024 * 1024
MAX_PIXELS = 16_777_216
MAX_FRAMES = 8192
PACKS = ("assets.pak", "data.pak", "local.pak", "outlines.pak",
         "PATCH1.PAK", "update.pak")


def require(condition, message):
    if not condition:
        raise ValueError(message)


def canonical(name):
    """Reject unsafe or ambiguous names, even though no raw paths are extracted."""
    parts = name.replace("/", "\\").split("\\")
    require(all(p not in ("", ".", "..") and not any(
        c in p for c in ':<>|"*?') and not p.endswith((" ", "."))
        and all(32 <= ord(c) < 127 for c in p) for p in parts),
        "Unsafe pack entry name")
    return "\\".join(parts).upper()


@dataclasses.dataclass(frozen=True)
class Entry:
    name: str
    offset: int
    size: int


class Pack:
    """Bounded, case-insensitive directory and random-access payload reader."""
    def __init__(self, path):
        self.path = Path(path)
        self.size = self.path.stat().st_size
        with self.path.open("rb") as stream:
            header = stream.read(40)
            require(len(header) == 40 and header.startswith(MAGIC),
                    "Unsupported pack signature")
            count, size = struct.unpack_from("<II", header, 32)
            require(count <= 2_000_000 and size <= MAX_ENTRY
                    and count * 10 <= size <= self.size - 40,
                    "Invalid pack directory")
            directory = stream.read(size)
        require(len(directory) == size, "Truncated directory")
        pos, previous = 0, b""
        self.entries = {}
        for _ in range(count):
            require(pos + 2 <= size, "Truncated name")
            length, prefix = directory[pos:pos + 2]
            pos += 2
            require(0 < length and prefix <= min(length, len(previous)),
                    "Invalid name prefix")
            suffix = length - prefix
            require(pos + suffix + 8 <= size, "Truncated entry")
            name = previous[:prefix] + directory[pos:pos + suffix]
            pos += suffix
            offset, length = struct.unpack_from("<II", directory, pos)
            pos += 8
            key = canonical(name.decode("ascii"))
            require(key not in self.entries, "Duplicate entry")
            require(offset >= 40 + size and offset + length <= self.size,
                    "Payload outside pack")
            self.entries[key] = Entry(key, offset, length)
            previous = name
        require(pos == size, "Directory length mismatch")

    def read(self, name):
        key = canonical(name)
        require(key in self.entries, f"Entry not found: {key}")
        entry = self.entries[key]
        require(entry.size <= MAX_ENTRY, "Entry exceeds safety limit")
        with self.path.open("rb") as stream:
            stream.seek(entry.offset)
            data = stream.read(entry.size)
        require(len(data) == entry.size, "Truncated payload")
        return data


def rgb555(value):
    """Expand observed 15-bit terrain colors; channel layout is provisional."""
    return tuple(((value >> shift) & 31) * 255 // 31 for shift in (10, 5, 0))


def decode_vq(data):
    """Decode the observed horizontal four-pixel vector layout."""
    require(len(data) >= 44 and data[:4] == b"mbqv", "Not mbqv")
    mode, count, index_bytes, color_bytes, bw, bh, w, h, iw, ih = (
        struct.unpack_from("<10I", data, 4))
    require((mode, index_bytes) in ((0, 1), (1, 2)) and
            color_bytes == 2 and (bw, bh) == (4, 1) and
            0 < count <= 65536 and 0 < w * h <= MAX_PIXELS and
            w == iw * bw and h == ih, "Unsupported VQ layout")
    start = 44 + count * 8
    require(len(data) == start + iw * ih * index_bytes, "Invalid VQ size")
    colors = struct.unpack_from(f"<{count * 4}H", data, 44)
    codebook = [b"".join(bytes((*rgb555(v), 255)) for v in colors[i:i+4])
                for i in range(0, len(colors), 4)]
    indices = memoryview(data)[start:]
    if index_bytes == 2:
        ids = (v[0] for v in struct.iter_unpack("<H", indices))
    else:
        ids = iter(indices)
    output = bytearray()
    for index in ids:
        require(index < count, "VQ index outside codebook")
        output.extend(codebook[index])
    return w, h, bytes(output)


@dataclasses.dataclass(frozen=True)
class Frame:
    x: int
    y: int
    width: int
    height: int
    encoding: int
    size: int
    offset: int
    row_bytes: int = 2


class Sprite:
    """Decode external RLE2 tables for RGB555, indexed color and shadows."""
    def __init__(self, data):
        require(len(data) >= 26 and data[:6] == b"IMGRLE", "Not IMGRLE")
        kind, u1, u2, self.columns, self.rows = struct.unpack_from("<5I", data, 6)
        self.kind = kind
        require(kind in (0, 1, 2, 4) and u1 == u2 == 0,
                "Unsupported IMGRLE header")
        n = self.columns * self.rows
        require(0 < n <= MAX_FRAMES, "Invalid frame count")
        # Empty shadow frames retain only the 16-byte inverted bounds record.
        # Locate every entry sequentially; do not infer missing rows from file size.
        positions = []
        end = 26
        for _ in range(n):
            require(end + 16 <= len(data), "Truncated frame bounds")
            x, y, x2, y2 = struct.unpack_from("<4i", data, end)
            empty = kind == 4 and x > x2 and y > y2 and x2 == y2 == 0
            positions.append((end, empty))
            end += 16 if empty else 54
            require(end <= len(data), "Truncated frame record")
        tail = data[end:]
        # Kind 1 also uses compact palettes (e.g. Tavern canopy and Roman temple door).
        require(len(tail) >= 4, "Missing palette header")
        palette_count = struct.unpack_from("<I", tail)[0]
        if kind == 0:
            require(palette_count == 0 and len(tail) == 4, "Unexpected direct-color palette")
        elif kind == 1:
            require(1 <= palette_count <= 256 and len(tail) == 4 + palette_count * 4,
                    "Unsupported compact palette layout")
        else:
            require(len(tail) == {2: 1540, 4: 4}[kind], "Unsupported palette layout")
        self.palette = []
        self.team_data = None
        if kind in (1, 2):
            require(kind == 1 or palette_count == 256, "Unsupported palette count")
            self.palette = [(r, g, b, 255) for b, g, r, _ in
                            struct.iter_unpack("4B", tail[4:4 + palette_count * 4])]
            if kind == 2:
                self.team_data = tail[1028:].hex()
        self.frames = []
        for pos, empty in positions:
            x, y, x2, y2 = struct.unpack_from("<4i", data, pos)
            if empty:
                # A transparent pixel is the atlas representation of an empty crop.
                self.frames.append(Frame(0, 0, 1, 1, 7, 0, 0))
                continue
            require(data[pos+16:pos+20] == b"RLE2" and
                    data[pos+46:pos+50] == b"pamm", "Unsupported frame layout")
            w, h = struct.unpack_from("<2I", data, pos+20)
            enc, size = struct.unpack_from("<HI", data, pos+28)
            offset = struct.unpack_from("<I", data, pos+50)[0]
            wide = struct.unpack_from("<I", data, pos+38)[0]
            require(wide in (0, 1), "Unsupported row offset flag")
            row_bytes = 4 if wide else 2
            require(0 < w * h <= MAX_PIXELS and h <= 32767 and
                    x2-x+1 == w and y2-y+1 == h and
                    enc == {0: 3, 1: 1, 2: 1, 4: 7}[kind] and
                    row_bytes*h <= size <= (MAX_ENTRY if wide else 65535), "Unsupported frame dimensions or encoding")
            self.frames.append(Frame(x, y, w, h, enc, size, offset, row_bytes))

    def player_palette(self):
        """Mark observed reserved indices only when the duplicated RGB palette and table agree.

        Alpha 254 encodes a team pixel, not translucency. The local sprite shader
        interprets it explicitly; ordinary decode remains unchanged.
        """
        palette = list(self.palette)
        if self.kind != 2 or not self.team_data:
            return palette
        table = struct.unpack("<256H", bytes.fromhex(self.team_data))
        if table[:64] != (0x6666,) * 64 or palette[:64] != palette[64:128]:
            return palette
        for i in range(64):
            palette[i] = (*palette[i][:3], 254)
        return palette

    def decode(self, stream, index, shadow_alpha=128, player_color=False):
        """Decode transparent runs and RGB555, indexed or monochrome shadow runs."""
        require(0 <= index < len(self.frames), "Frame index out of bounds")
        frame = self.frames[index]
        if self.kind == 4 and frame.size == 0:
            return bytes(4)
        stream.seek(frame.offset)
        raw = stream.read(frame.size)
        require(len(raw) == frame.size, "Truncated external frame")
        return decode_rows(raw, frame, self.player_palette() if player_color else self.palette, shadow_alpha)


def decode_rows(raw, frame, palette, shadow_alpha=128):
    w, h = frame.width, frame.height
    require(frame.encoding in (1, 3, 7), "Unsupported run encoding")
    require(frame.row_bytes in (2, 4), "Unsupported row offset width")
    table_size = h * frame.row_bytes
    require(len(raw) >= table_size, "Truncated row table")
    offsets = struct.unpack_from(f"<{h}" + ("I" if frame.row_bytes == 4 else "H"), raw)
    require(offsets[0] == table_size and all(a <= b for a,b in
            zip(offsets, offsets[1:])) and offsets[-1] <= len(raw),
            "Unsupported or corrupt row offsets")
    output = bytearray(w*h*4)
    for y, (pos, end) in enumerate(zip(offsets, offsets[1:] + (len(raw),))):
        x = 0
        while pos < end:
            require(pos + 2 <= end, "Truncated run")
            skip, count = raw[pos:pos+2]
            pos += 2
            x += skip
            require(x + count <= w, "Run outside row")
            if frame.encoding == 1:
                require(pos + count <= end, "Truncated palette run")
                for i, value in enumerate(raw[pos:pos+count]):
                    require(value < len(palette), "Palette index outside declared count")
                    at = (y*w+x+i)*4
                    output[at:at+4] = bytes(palette[value])
                pos += count
            elif frame.encoding == 3:
                require(pos + count*2 <= end, "Truncated direct-color run")
                for i, (value,) in enumerate(struct.iter_unpack("<H", raw[pos:pos+count*2])):
                    require(value < 0x8000, "Unsupported direct-color high bit")
                    at = (y*w+x+i)*4
                    output[at:at+4] = bytes((*rgb555(value), 255))
                pos += count*2
            else:
                at = (y*w+x)*4
                output[at:at+count*4] = bytes((0,0,0,shadow_alpha))*count
            x += count
        require(x == w, "Incomplete row")
    return bytes(output)


def png_bytes(w, h, rgba):
    """Encode lossless RGBA PNG without external Python packages."""
    require(0 < w*h <= MAX_PIXELS and len(rgba) == w*h*4, "Invalid image")
    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(
            ">I", zlib.crc32(tag+data) & 0xffffffff)
    rows = b"".join(b"\x00" + rgba[i*w*4:(i+1)*w*4] for i in range(h))
    return (b"\x89PNG\r\n\x1a\n" +
            chunk(b"IHDR", struct.pack(">2I5B", w,h,8,6,0,0,0)) +
            chunk(b"IDAT", zlib.compress(rows, 6)) + chunk(b"IEND", b""))


def export_entry(source, pack_name, entry, output, frame_index=None):
    """Export a selected asset into a fresh local directory, never overwrite."""
    require(pack_name in PACKS, "Select a known HMMSYS pack")
    pack = Pack(source / pack_name)
    key = canonical(entry)
    data = pack.read(key)
    metadata = {"pack": pack_name, "entry": key,
                "sha256": hashlib.sha256(data).hexdigest(),
                "interpretation": "experimental; visual calibration pending"}
    # A generated directory is committed only after all images decode.
    require(not output.exists(), "Output directory already exists")
    import tempfile
    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix=".ck-import-", dir=output.parent) as temp:
        staging = Path(temp) / "asset"
        staging.mkdir()
        if data.startswith(b"mbqv"):
            require(frame_index is None, "--frame is only for sprites")
            w,h,rgba = decode_vq(data)
            (staging / "texture.png").write_bytes(png_bytes(w,h,rgba))
            metadata.update(format="VQ", width=w, height=h)
        elif data.startswith(b"IMGRLE"):
            sprite = Sprite(data)
            indices = range(len(sprite.frames)) if frame_index is None else [frame_index]
            metadata.update(format="IMGRLE", kind=sprite.kind,
                            columns=sprite.columns, rows=sprite.rows,
                            team_data_hex=sprite.team_data, frames=[])
            # Limit a single import to avoid accidental huge batches.
            require(all(0 <= i < len(sprite.frames) for i in indices), "Invalid frame")
            require(sum(sprite.frames[i].width * sprite.frames[i].height for i in indices)
                    <= 64 * 1024 * 1024, "Use --frame for a large sprite")
            with (source / "rle.mmp").open("rb") as stream:
                for i in indices:
                    frame = sprite.frames[i]
                    rgba = sprite.decode(stream, i)
                    filename = f"frame-{i:04d}.png"
                    (staging / filename).write_bytes(png_bytes(frame.width, frame.height, rgba))
                    metadata["frames"].append(dict(dataclasses.asdict(frame), index=i,
                        column=i % sprite.columns, row=i // sprite.columns, file=filename))
        elif data.startswith(b"BM") and key.endswith(".BMP"):
            require(frame_index is None, "--frame is only for sprites")
            require(len(data) >= 54 and struct.unpack_from("<I", data, 2)[0] == len(data),
                    "Invalid BMP header")
            (staging / "texture.bmp").write_bytes(data)
            metadata.update(format="BMP", note="original bitmap; no pixel conversion")
        else:
            raise ValueError("Unsupported asset format; no files exported")
        (staging / "asset.json").write_text(json.dumps(metadata, indent=2)+"\n",
                                           encoding="utf-8")
        staging.rename(output)
    return metadata


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True,
                        help="Directory of legally obtained original unpacked files")
    sub = parser.add_subparsers(dest="command", required=True)
    listing = sub.add_parser("list")
    listing.add_argument("--pack", choices=PACKS, default="assets.pak")
    listing.add_argument("--contains", default="")
    export = sub.add_parser("export")
    export.add_argument("--pack", choices=PACKS, default="assets.pak")
    export.add_argument("--entry", required=True)
    export.add_argument("--output", required=True, type=Path)
    export.add_argument("--frame", type=int)
    args = parser.parse_args()
    try:
        if args.command == "list":
            pack = Pack(args.source / args.pack)
            for entry in pack.entries.values():
                if args.contains.upper() in entry.name:
                    print(f"{entry.name}\t{entry.size}")
        else:
            metadata = export_entry(args.source, args.pack, args.entry, args.output, args.frame)
            print(f"Imported {metadata['entry']} into {args.output}")
    except (OSError, ValueError, struct.error) as error:
        parser.exit(1, f"Import failed: {error}\n")


if __name__ == "__main__":
    main()
