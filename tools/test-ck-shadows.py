"""Regression tests for local shadow composition and reserved palette indices."""
import importlib.util
from pathlib import Path
import struct
import sys
import unittest

spec = importlib.util.spec_from_file_location("shadow_test", Path(__file__).with_name("prepare-ck-shadows.py"))
shadows = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = shadows
spec.loader.exec_module(shadows)


def palette_sprite():
    sprite = object.__new__(shadows.ck.Sprite)
    sprite.kind = 2
    sprite.palette = [(i,i,i,255) for i in range(64)] * 2 + [(i,i,i,255) for i in range(128)]
    sprite.team_data = struct.pack("<256H", *([0x6666]*64 + [0]*192)).hex()
    return sprite


class ShadowTests(unittest.TestCase):
    def test_compact_empty_shadow_frames(self):
        import io
        header = b"IMGRLE" + struct.pack("<5I",4,0,0,2,1)
        empty = struct.pack("<4i",181,181,0,0)
        sprite = shadows.ck.Sprite(header + empty*2 + bytes(4))
        self.assertEqual(len(sprite.frames),2)
        self.assertEqual(sprite.decode(io.BytesIO(),1),bytes(4))

    def test_truncated_empty_shadow(self):
        header = b"IMGRLE" + struct.pack("<5I",4,0,0,2,1)
        empty = struct.pack("<4i",181,181,0,0)
        with self.assertRaises(ValueError):
            shadows.ck.Sprite(header + empty + bytes(4))

    def test_empty_nonshadow_rejected(self):
        header = b"IMGRLE" + struct.pack("<5I",2,0,0,1,1)
        with self.assertRaises(ValueError):
            shadows.ck.Sprite(header + struct.pack("<4i",181,181,0,0) + bytes(4))

    def test_reserved_index_marker(self):
        sprite = palette_sprite()
        marked = sprite.player_palette()
        self.assertEqual([p[3] for p in marked], [254]*64+[255]*192)
        self.assertEqual([p[:3] for p in marked], [p[:3] for p in sprite.palette])
        self.assertTrue(all(p[3] == 255 for p in sprite.palette))

    def test_unknown_table_unchanged(self):
        sprite = palette_sprite()
        sprite.team_data = bytes(512).hex()
        self.assertEqual(sprite.player_palette(), sprite.palette)

    def test_no_duplicate_palette_unchanged(self):
        sprite = palette_sprite()
        sprite.palette[64] = (1,2,3,255)
        self.assertEqual(sprite.player_palette(), sprite.palette)

    def test_decode_literal_indices_preserves_mask(self):
        sprite = palette_sprite()
        frame = shadows.ck.Frame(0,0,2,1,1,6,0,2)
        pixels = shadows.ck.decode_rows(bytes([2,0,0,2,0,64]),frame,sprite.player_palette())
        self.assertEqual(pixels,bytes([0,0,0,254,0,0,0,255]))

    def test_shadow_union(self):
        a = dict(mode="shadow",x=-1,y=2,width=2,height=1,pixels=bytes([0,0,0,128])*2)
        b = dict(mode="shadow",x=0,y=2,width=2,height=1,pixels=bytes([0,0,0,64])*2)
        self.assertEqual(shadows.compose_shadow([a,b]),(-1,2,3,1,bytes([0,0,0,128])*2+bytes([0,0,0,64])))

    def test_missing_shadow_rejected(self):
        with self.assertRaises(ValueError):
            shadows.compose_shadow([])

    def test_composition_preserves_reserved_index(self):
        a = dict(mode="player_color",x=0,y=0,width=1,height=1,pixels=bytes([1,2,3,254]),z=0,sortY=0,index=0)
        self.assertEqual(shadows.arch.compose([a])[-1],a["pixels"])


if __name__ == "__main__":
    unittest.main()
