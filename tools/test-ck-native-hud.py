#!/usr/bin/env python3
"""Regression tests for the original HUD source audit."""
import importlib.util
from pathlib import Path
import struct
import sys
import unittest

spec = importlib.util.spec_from_file_location("test_native_hud_audit", Path(__file__).with_name("inspect-ck-native-hud.py"))
audit = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = audit
spec.loader.exec_module(audit)


class NativeHudAuditTests(unittest.TestCase):
    def test_numeric_rects_and_engine_expressions(self):
        text = "[Name]\nRectWH = 114, 12, 225, 20\n[Button]\nRectWH = #right(Name)#,1,51,51\n[Queue]\nRect = 504,2,1010,78"
        self.assertEqual(audit.rects(text), {"Name": {"kind": "RectWH", "values": [114,12,225,20]},
                                             "Queue": {"kind": "Rect", "values": [504,2,1010,78]}})

    def test_cursor_directory_multiple_images(self):
        raw = struct.pack("<HHH", 0, 2, 2) + struct.pack("<BBBBHHII", 32,32,0,0,2,3,1,38) + struct.pack("<BBBBHHII", 0,0,0,0,10,20,1,39) + b"ab"
        self.assertEqual(audit.cursor_header(raw)["images"], [
            {"width":32,"height":32,"hotspot":[2,3]}, {"width":256,"height":256,"hotspot":[10,20]}])

    def test_cursor_rejects_bad_offset_and_hotspot(self):
        for x, offset in ((32,22),(0,21),(0,24)):
            raw = struct.pack("<HHHBBBBHHII",0,2,1,32,32,0,0,x,0,1,offset) + b"x"
            with self.assertRaises(ValueError):
                audit.cursor_header(raw)

    def test_source_geometry_matches_reference(self):
        self.assertEqual(audit.rects("[Health]\nRectWH=137,39,124,4")["Health"]["values"], [137,39,124,4])


if __name__ == "__main__":
    unittest.main()
