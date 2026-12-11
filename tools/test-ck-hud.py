#!/usr/bin/env python3
"""Regression tests for the local original HUD exporter."""
import importlib.util
import struct
import tempfile
from pathlib import Path
import unittest
from unittest.mock import patch
import sys

spec=importlib.util.spec_from_file_location("test_hud",Path(__file__).with_name("prepare-ck-hud.py"))
hud=importlib.util.module_from_spec(spec)
sys.modules[spec.name]=hud
spec.loader.exec_module(hud)

def bmp(w,h,bits,rows):
    """Build a minimal uncompressed BMP from storage-order rows."""
    data=b"".join(row+b"\x00"*((-len(row))%4) for row in rows)
    return b"BM"+struct.pack("<IHHI",54+len(data),0,0,54)+struct.pack(
        "<IiiHHIIiiII",40,w,h,1,bits,0,len(data),0,0,0,0)+data

class HudTests(unittest.TestCase):
    def test_rgb555_and_key(self):
        image=bmp(3,1,16,[struct.pack("<3H",0x7c00,0x03e0,0x001f)])
        self.assertEqual(hud.decode_bmp(image,(0,255,0)),(3,1,bytes([255,0,0,255,0,255,0,0,0,0,255,255])))

    def test_bottom_up_bgr24_and_padding(self):
        image=bmp(1,2,24,[b"\xff\x00\x00",b"\x00\x00\xff"])
        self.assertEqual(hud.decode_bmp(image)[2],bytes([255,0,0,255,0,0,255,255]))

    def test_top_down_bgr24(self):
        image=bmp(1,-2,24,[b"\x00\x00\xff",b"\xff\x00\x00"])
        self.assertEqual(hud.decode_bmp(image)[2],bytes([255,0,0,255,0,0,255,255]))

    def test_invalid_bmp_rejected(self):
        image=bmp(1,1,16,[b"\x00\x00"])
        with self.assertRaises(ValueError): hud.decode_bmp(image[:-1])
        with self.assertRaises(ValueError): hud.decode_bmp(b"no")
        with self.assertRaises(ValueError): hud.decode_bmp(bmp(1,1,8,[b"\x00"]))

    def test_crop_exact_state(self):
        pixels=bytes(range(24))
        self.assertEqual(hud.crop(3,2,pixels,1,0,1,2),pixels[4:8]+pixels[16:20])
        with self.assertRaises(ValueError): hud.crop(3,2,pixels,3,0,1,1)

    def test_hero_commands_use_original_directories(self):
        self.assertEqual(hud.HERO_COMMANDS["attach"], ("SPECIALS", "ATTACH"))
        self.assertEqual(hud.HERO_COMMANDS["detach"], ("SPECIALS", "LEAVE ARMY"))
        self.assertEqual(hud.HERO_COMMANDS["form-horse-wings"], ("STATES", "HORSE WING FORM"))
        self.assertEqual(len(hud.HERO_COMMANDS), 6)

    def test_refuse_existing_output(self):
        with tempfile.TemporaryDirectory() as d:
            with self.assertRaises(ValueError): hud.export(Path(d),Path(d))

    def test_failed_export_is_atomic(self):
        with tempfile.TemporaryDirectory() as d:
            class Broken:
                def __init__(self,path): pass
                def read(self,name): raise ValueError("Invalid source")
            target=Path(d)/"hud"
            with patch.object(hud.ck,"Pack",Broken):
                with self.assertRaises(ValueError): hud.export(Path(d),target)
            self.assertFalse(target.exists())

if __name__ == "__main__":
    unittest.main()
