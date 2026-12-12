"""Regression tests for the wide RLE2 decoder and architecture exporter."""
import importlib.util
import io
from pathlib import Path
import struct
import sys
import unittest

def load(name, file):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(file))
    module = importlib.util.module_from_spec(spec)
    sys.modules[name] = module
    spec.loader.exec_module(module)
    return module

arch = load("arch_test", "prepare-ck-architecture.py")
fixture = load("ck_fixture", "test-ck-art-import.py")
ck = arch.ck

def wide_sprite():
    data, raw = fixture.sprite()
    raw = struct.pack("<I", 4) + raw[2:]
    data = bytearray(data)
    struct.pack_into("<I", data, 26 + 30, len(raw))
    struct.pack_into("<I", data, 26 + 38, 1)
    return bytes(data), raw

def layer(index, x, y, rgba, z=1000, sort=0, mode="normal"):
    return dict(index=index, x=x, y=y, width=1, height=1,
                pixels=bytes(rgba), z=z, sortY=sort, mode=mode)

class ArchitectureTests(unittest.TestCase):
    def test_wide_header_and_pixels(self):
        data, raw = wide_sprite()
        sprite = ck.Sprite(data)
        self.assertEqual(sprite.frames[0].row_bytes, 4)
        self.assertEqual(sprite.decode(io.BytesIO(raw), 0),
                         fixture.ck.Sprite(fixture.sprite()[0]).decode(io.BytesIO(fixture.sprite()[1]), 0))

    def test_wide_offset_corruption(self):
        data, raw = wide_sprite()
        with self.assertRaises(ValueError):
            ck.Sprite(data).decode(io.BytesIO(b"\x05" + raw[1:]), 0)

    def test_unknown_flag(self):
        data, _ = wide_sprite()
        data = bytearray(data)
        struct.pack_into("<I", data, 26+38, 2)
        with self.assertRaises(ValueError):
            ck.Sprite(data)

    def test_wide_offsets_above_64k(self):
        # 300 rows of 250 literal pixels: offsets exceed 16 bits.
        w,h = 250,300
        row = bytes([0,w]) + bytes([1])*w
        raw = struct.pack(f"<{h}I", *(h*4+i*len(row) for i in range(h))) + row*h
        frame = ck.Frame(0,0,w,h,1,len(raw),0,4)
        result = ck.decode_rows(raw, frame, [(0,0,0,0),(1,2,3,255)])
        self.assertEqual(result, bytes([1,2,3,255])*w*h)

    def test_crop_and_layer_order(self):
        a = layer(1,-2,-3,[255,0,0,255],sort=4)
        b = layer(2,-2,-3,[0,255,0,255],sort=1)
        c = layer(3,-1,-3,[0,0,255,255])
        self.assertEqual(arch.compose([a,b,c]),(-2,-3,2,1,bytes([255,0,0,255,0,0,255,255])))

    def test_shadow_excluded_and_transparency_preserved(self):
        a = layer(1,0,0,[255,0,0,255])
        b = layer(2,0,0,[0,0,0,0],sort=5)
        c = layer(3,99,99,[0,0,0,128],mode="shadow")
        self.assertEqual(arch.compose([a,b,c]),(0,0,1,1,bytes([255,0,0,255])))

    def test_partial_body_alpha_rejected(self):
        with self.assertRaises(ValueError):
            arch.compose([layer(1,0,0,[1,2,3,128])])

    def test_directional_wall_source_keys(self):
        variants = arch.FORTIFICATIONS
        self.assertEqual(len(variants), 32)
        self.assertEqual(len(set(name for name, _ in variants)), 32)
        self.assertEqual(variants[0], ("gaul-short-wall-0", r"GWALLS\GWALLS0\GWALLS0"))
        self.assertEqual(variants[15], ("gaul-long-wall-7", r"GWALLS\GWALLL07\GWALLL07"))
        self.assertEqual(variants[31], ("roman-long-wall-7", r"RWALLS\RWALLL07\RWALLL07"))

    def test_shadow_union_preserves_strongest_alpha(self):
        layers = [layer(1, -3, 5, [0,0,0,80], mode="shadow"),
                  layer(2, -3, 5, [0,0,0,140], mode="shadow"),
                  layer(3, 99, 99, [255,255,255,255])]
        self.assertEqual(arch.compose_shadow(layers), (-3,5,1,1,bytes([0,0,0,140])))
        with self.assertRaises(ValueError):
            arch.compose_shadow([layers[2]])

    def test_body_layers_keep_independent_sort_and_crops(self):
        a = layer(3, -5, 6, [1,2,3,255], sort=-40)
        b = layer(1, 4, -7, [4,5,6,255], sort=80)
        shadow = layer(2, 0, 0, [0,0,0,128], mode="shadow")
        descriptor, png = arch.build_body_layers([("wall", ("key", "hash", [a, shadow, b]))], "AS")
        self.assertEqual(descriptor["schema"], 4)
        self.assertEqual([e["id"] for e in descriptor["entries"]], ["wall-layer-1", "wall-layer-3"])
        self.assertEqual([e["sortY"] for e in descriptor["entries"]], [80, -40])
        self.assertEqual([(e["left"],e["top"]) for e in descriptor["entries"]], [(4,-7),(-5,6)])
        self.assertEqual(descriptor["sha256"], arch.hashlib.sha256(png).hexdigest())

    def test_atlas_padding_and_determinism(self):
        item=(0,0,1,1,bytes([255,0,0,255]))
        h, positions, pixels=arch.build_atlas([item,item])
        self.assertEqual(positions,[(2,2),(7,2)])
        self.assertEqual((h,positions,pixels), arch.build_atlas([item,item]))
        for x,y in positions:
            off=(y*arch.ATLAS_WIDTH+x)*4
            self.assertEqual(pixels[off:off+4],item[-1])
            self.assertEqual(pixels[off-4:off],bytes(4))

if __name__ == "__main__":
    unittest.main()
