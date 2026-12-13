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

    def test_ordered_empty_menu_resolves_only_source_rule(self):
        text = "[Empty Objects]\nFirst\nSecond\n[Empty Params]\nDist=20\n[First]\nRectWH=0,1,51,51\n[Second]\nRectWH=#right(First)+%dist%#,1,51,51"
        self.assertEqual([x["rect"] for x in audit.ordered_empty_menu(text)], [[0,1,51,51],[71,1,51,51]])
        with self.assertRaises(ValueError):
            audit.ordered_empty_menu(text.replace("right(First)","right(Other)"))
        with self.assertRaises(ValueError):
            audit.ordered_empty_menu(text.replace("#right(First)+%dist%#","#anything()#"))

    def test_class_contexts_keep_explicit_overrides(self):
        class Fixture:
            entries = [r"CLASSES\UNIT.SC.XML", r"CLASSES\HERO.SC.XML",r"CLASSES\BAD.SC.XML"]
            def read(self,path):
                if "BAD" in path: return b"<broken>"
                if "HERO" in path:
                    return b'<class id="Hero" parent="Unit"><properties interface="items, holder"/><value3 script="return SelAvgFood();"/><nodefcmdinherit/><defaultcmd target="ShipL"><cmd name="board"/></defaultcmd></class>'
                return b'<class id="Unit"><value3 script="return food;"/></class>'
        rows,errors = audit.class_contexts(Fixture())
        self.assertEqual(rows["Hero"]["parent"],"Unit")
        self.assertEqual(rows["Hero"]["values"]["value3"]["script"],"return SelAvgFood();")
        self.assertTrue(rows["Hero"]["noDefaultInheritance"])
        self.assertEqual(rows["Hero"]["defaults"][0]["commands"][0]["name"],"board")
        self.assertEqual(errors,[r"CLASSES\BAD.SC.XML"])

    def test_command_details_preserve_order_and_explicit_exclusions(self):
        rows = audit.command_details(b'<commands><cmd name="move" priority="0"><src obj="Unit" sticky="yes"/><nsrc obj="Hero"/><cmdtext target="" default-text="Right click"/></cmd><cmd name="move" priority="2"/></commands>')
        self.assertEqual([x["attributes"]["priority"] for x in rows], ["0", "2"])
        self.assertEqual([x["tag"] for x in rows[0]["rules"]], ["src", "nsrc", "cmdtext"])
        self.assertEqual(rows[0]["rules"][2]["attributes"]["target"], "")
        self.assertEqual(rows[0]["rules"][1]["attributes"]["obj"], "Hero")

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
