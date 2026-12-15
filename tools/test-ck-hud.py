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

    def test_ruin_portrait_uses_source_oracul(self):
        self.assertEqual(hud.PORTRAITS["ruin"], "ORACUL")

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

    def test_aaf_bottom_up_glyphs_and_metrics(self):
        # Synthetic 95-glyph ASCII strip with 2x2 cells and BMP row padding.
        h,w,count=2,2,95
        header=bytearray(562)
        struct.pack_into("<HH",header,32,h,w)
        struct.pack_into("<H",header,48,count)
        for c in range(32,127):
            header[50+c]=1; header[306+c]=c-32
        pixels=bytearray(4*h*count)
        idx=ord("A")-32
        pixels[(h*count-1-idx*h)*4]=7
        pixels[(h*count-2-idx*h)*4+1]=3
        raw=bytes(header)+bmp(w,h*count,8,[bytes(pixels[i:i+2]) for i in range(0,len(pixels),4)])
        aw,ah,rgba,metrics=hud.decode_aaf(raw)
        self.assertEqual((aw,ah),(64,6))
        self.assertEqual(metrics["mapping"][65],33)
        x,y=idx%32*w,idx//32*h
        self.assertEqual(rgba[(y*aw+x)*4+3],255)
        self.assertEqual(rgba[((y+1)*aw+x+1)*4+3],109)
        for bad in (raw[:-1],raw[:50]+bytes([3])+raw[51:],raw[:306]+bytes([95])+raw[307:]):
            with self.assertRaises(ValueError): hud.decode_aaf(bad)

    def test_cursor_hotspot_and_mask(self):
        palette=bytearray(1024); palette[4:8]=bytes((0,0,255,0))
        xor=bytearray(1024); xor[31*32]=1
        mask=bytearray([255]*128); mask[31*4]=127
        dib=struct.pack("<IiiHHIIiiII",40,32,64,1,8,0,0,0,0,256,0)+palette+xor+mask
        raw=struct.pack("<HHH",0,2,1)+struct.pack("<BBBBHHII",32,32,0,0,3,7,len(dib),22)+dib
        w,h,pixels,hotspot=hud.decode_cursor(raw)
        self.assertEqual((w,h,hotspot),(32,32,(3,7)))
        self.assertEqual(pixels[:8],bytes((255,0,0,255,0,0,0,0)))
        with self.assertRaises(ValueError): hud.decode_cursor(raw[:-1])
        bad=bytearray(raw); bad[22+2088+31*4]=255
        with self.assertRaises(ValueError): hud.decode_cursor(bad)

if __name__ == "__main__":
    unittest.main()
