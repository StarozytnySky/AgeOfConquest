"""Synthetic regression tests for the local Celtic Kings importer."""
import importlib.util
import io
import json
from pathlib import Path
import struct
import sys
import tempfile
import unittest
import zlib

spec = importlib.util.spec_from_file_location(
    "ck_art", Path(__file__).with_name("import-ck-art.py"))
ck = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = ck
spec.loader.exec_module(ck)


def pack_bytes(records):
    """Build a minimal pack with prefix-compressed names."""
    size = 0
    previous = b""
    directory = []
    for name, data in records:
        name = name.encode("ascii")
        prefix = 0
        while prefix < min(len(name), len(previous)) and name[prefix] == previous[prefix]:
            prefix += 1
        entry = bytes((len(name), prefix)) + name[prefix:]
        directory.append((entry, data))
        size += len(entry) + 8
        previous = name
    header = ck.MAGIC.ljust(32, b"\0") + struct.pack("<II", len(records), size)
    offset = 40 + size
    result = bytearray(header)
    for entry, data in directory:
        result.extend(entry + struct.pack("<II", offset, len(data)))
        offset += len(data)
    for _, data in directory:
        result.extend(data)
    return bytes(result)


def vq(mode=0, index=0):
    """One horizontal vector with red, green, blue and black."""
    index_bytes = mode + 1
    return (b"mbqv" + struct.pack("<10I", mode, 1, index_bytes, 2, 4, 1,
                                   4, 1, 1, 1)
            + struct.pack("<4H", 0x7c00, 0x03e0, 0x001f, 0)
            + index.to_bytes(index_bytes, "little"))


def sprite(kind=1):
    """One external frame, cropped to 4 pixels at an explicit origin."""
    raw = struct.pack("<H", 2) + (b"\x01\x02\x01\x02\x01\x00"
                                 if kind != 4 else b"\x01\x02\x01\x00")
    header = b"IMGRLE" + struct.pack("<5I", kind, 0, 0, 1, 1)
    frame = (struct.pack("<4i", 2, 3, 5, 3) + b"RLE2" +
             struct.pack("<2IHI", 4, 1, 7 if kind == 4 else 1, len(raw)) +
             bytes(12) + b"pamm" + struct.pack("<I", 0))
    assert len(frame) == 54
    palette = bytearray(1024)
    palette[4:8] = bytes((0, 0, 255, 0))
    palette[8:12] = bytes((255, 0, 0, 0))
    tail = (bytes(4) if kind == 4 else struct.pack("<I", 256) + palette)
    if kind == 2:
        tail += bytes(512)
    return header + frame + tail, raw


class ImportTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.root = Path(self.temp.name)

    def tearDown(self):
        self.temp.cleanup()

    def make_pack(self, records):
        path = self.root / "assets.pak"
        path.write_bytes(pack_bytes(records))
        return path

    def test_prefix_and_case_insensitive_read(self):
        pack = ck.Pack(self.make_pack([("A\\ONE.VQ", b"one"), ("A\\TWO.VQ", b"two")]))
        self.assertEqual(pack.read("a/two.vq"), b"two")

    def test_traversal_rejected(self):
        with self.assertRaises(ValueError):
            ck.Pack(self.make_pack([("..\\ONE.VQ", b"x")]))

    def test_case_collision_rejected(self):
        with self.assertRaises(ValueError):
            ck.Pack(self.make_pack([("A.VQ", b"x"), ("a.vq", b"y")]))

    def test_outside_payload_rejected(self):
        path = self.make_pack([("A.VQ", b"x")])
        path.write_bytes(path.read_bytes()[:-1])
        with self.assertRaises(ValueError):
            ck.Pack(path)

    def test_vq_both_index_widths(self):
        for mode in (0, 1):
            with self.subTest(mode=mode):
                w, h, rgba = ck.decode_vq(vq(mode))
                self.assertEqual((w, h), (4, 1))
                self.assertEqual(rgba, bytes((255,0,0,255,0,255,0,255,0,0,255,255,0,0,0,255)))

    def test_vq_bad_index(self):
        with self.assertRaises(ValueError):
            ck.decode_vq(vq(index=1))

    def test_vq_truncated(self):
        with self.assertRaises(ValueError):
            ck.decode_vq(vq()[:-1])

    def test_palette_sprite(self):
        data, raw = sprite()
        asset = ck.Sprite(data)
        self.assertEqual((asset.frames[0].x, asset.frames[0].y), (2, 3))
        self.assertEqual(asset.decode(io.BytesIO(raw), 0),
                         bytes((0,0,0,0,255,0,0,255,0,0,255,255,0,0,0,0)))

    def test_compact_palette(self):
        data, raw = sprite()
        compact = data[:80] + struct.pack("<I", 3) + data[84:96]
        self.assertEqual(len(ck.Sprite(compact).palette), 3)
        self.assertEqual(ck.Sprite(compact).decode(io.BytesIO(raw), 0),
                         ck.Sprite(data).decode(io.BytesIO(raw), 0))

    def test_compact_palette_rejects_missing_index(self):
        data, raw = sprite()
        compact = data[:80] + struct.pack("<I", 2) + data[84:92]
        with self.assertRaises(ValueError):
            ck.Sprite(compact).decode(io.BytesIO(raw), 0)

    def direct_sprite(self, wide=False, value=0x7c00):
        """Construct an external kind-zero frame with two opaque RGB555 pixels."""
        table = struct.pack("<I" if wide else "<H", 4 if wide else 2)
        raw = table + bytes((1, 2)) + struct.pack("<2H", value, 0x001f) + bytes((1, 0))
        data = (b"IMGRLE" + struct.pack("<5I", 0, 0, 0, 1, 1) +
                struct.pack("<4i", 2, 3, 5, 3) + b"RLE2" +
                struct.pack("<2IHI", 4, 1, 3, len(raw)) +
                struct.pack("<3I", 0, int(wide), 0x7c1f) + b"pamm" +
                struct.pack("<I", 0) + bytes(4))
        return data, raw

    def test_direct_color_narrow_and_wide_rows(self):
        for wide in (False, True):
            with self.subTest(wide=wide):
                data, raw = self.direct_sprite(wide)
                asset = ck.Sprite(data)
                self.assertEqual(asset.palette, [])
                self.assertEqual(asset.frames[0].encoding, 3)
                self.assertEqual(asset.decode(io.BytesIO(raw), 0),
                                 bytes((0,0,0,0,255,0,0,255,0,0,255,255,0,0,0,0)))

    def test_direct_color_high_bit_is_rejected(self):
        data, raw = self.direct_sprite(value=0x8000)
        with self.assertRaisesRegex(ValueError, "high bit"):
            ck.Sprite(data).decode(io.BytesIO(raw), 0)

    def test_direct_color_truncated_run(self):
        data, raw = self.direct_sprite()
        frame = ck.Sprite(data).frames[0]
        with self.assertRaisesRegex(ValueError, "Truncated direct-color run"):
            ck.decode_rows(raw[:5], frame, [])

    def test_direct_color_rejects_palette_and_wrong_encoding(self):
        data, _ = self.direct_sprite()
        for malformed in (data[:-4] + struct.pack("<I", 1), data[:54] + bytes((1, 0)) + data[56:]):
            with self.subTest(malformed=malformed):
                with self.assertRaises(ValueError):
                    ck.Sprite(malformed)

    def test_team_data_retained(self):
        data, raw = sprite(2)
        asset = ck.Sprite(data)
        self.assertEqual(len(asset.team_data), 1024)
        self.assertEqual(len(asset.decode(io.BytesIO(raw), 0)), 16)

    def test_shadow(self):
        data, raw = sprite(4)
        self.assertEqual(ck.Sprite(data).decode(io.BytesIO(raw), 0),
                         bytes((0,0,0,0,0,0,0,128,0,0,0,128,0,0,0,0)))

    def test_truncated_external_frame(self):
        data, raw = sprite()
        with self.assertRaises(ValueError):
            ck.Sprite(data).decode(io.BytesIO(raw[:-1]), 0)

    def test_invalid_run(self):
        data, raw = sprite()
        raw = raw[:2] + bytes((255, 0)) + raw[4:]
        with self.assertRaises(ValueError):
            ck.Sprite(data).decode(io.BytesIO(raw), 0)

    def test_unsupported_sprite_type(self):
        data, _ = sprite()
        with self.assertRaises(ValueError):
            ck.Sprite(data[:6] + struct.pack("<I", 99) + data[10:])

    def test_png_pixels_and_crc(self):
        rgba = bytes((255, 0, 0, 255))
        png = ck.png_bytes(1, 1, rgba)
        self.assertEqual(png[:8], b"\x89PNG\r\n\x1a\n")
        pos = 8
        while pos < len(png):
            length = struct.unpack_from(">I", png, pos)[0]
            tag = png[pos+4:pos+8]
            data = png[pos+8:pos+8+length]
            crc = struct.unpack_from(">I", png, pos+8+length)[0]
            self.assertEqual(crc, zlib.crc32(tag+data) & 0xffffffff)
            if tag == b"IDAT":
                self.assertEqual(zlib.decompress(data), b"\0" + rgba)
            pos += 12 + length

    def test_export_and_no_overwrite(self):
        self.make_pack([("A.VQ", vq())])
        out = self.root / "output"
        ck.export_entry(self.root, "assets.pak", "A.VQ", out)
        self.assertEqual(json.loads((out / "asset.json").read_text())["width"], 4)
        self.assertTrue((out / "texture.png").is_file())
        with self.assertRaises(ValueError):
            ck.export_entry(self.root, "assets.pak", "A.VQ", out)

    def test_bad_export_leaves_no_output(self):
        self.make_pack([("A.VQ", vq(index=1))])
        out = self.root / "output"
        with self.assertRaises(ValueError):
            ck.export_entry(self.root, "assets.pak", "A.VQ", out)
        self.assertFalse(out.exists())

    def test_sprite_export(self):
        data, raw = sprite()
        self.make_pack([("A.MMP", data)])
        (self.root / "rle.mmp").write_bytes(raw)
        out = self.root / "output"
        metadata = ck.export_entry(self.root, "assets.pak", "A.MMP", out, 0)
        self.assertEqual(metadata["frames"][0]["x"], 2)
        self.assertTrue((out / "frame-0000.png").is_file())


if __name__ == "__main__":
    unittest.main()
