#!/usr/bin/env python3
"""Source-independent regression coverage for native animation inspection."""
import importlib
import unittest
import xml.etree.ElementTree as ET

animation = importlib.import_module("inspect-ck-native-animation")


def tree():
    root = ET.fromstring("""<entity><images>
      <image idx="1" file="tree" drawmode="normal" remaping="pingpong" rows="11" columns="1"/>
      </images><layers><layer idx="1" image="1" offsetx="-10" offsety="-20"/></layers>
      <anims><anim frames="13" duration="6200" startstate="1" endstate="1">
      <replace layer="1" image="1" offsetx="-10" offsety="-20"/>
      </anim></anims></entity>""")
    for t in (140,200,300,140,400,500,200,140,200,500,300,140,300):
        ET.SubElement(root.find("./anims/anim"),"frame",duration=str(t))
    return root


class NativeAnimationTests(unittest.TestCase):
    def test_vegetation_retains_contradictory_timing(self):
        _, image, durations, declared = animation.vegetation_timeline(tree())
        self.assertEqual(image.get("rows"),"11")
        self.assertEqual(sum(durations),3460)
        self.assertEqual(declared,6200)
        self.assertEqual(len(durations),13)

    def test_vegetation_rejects_replaced_origin(self):
        root = tree()
        root.find("./anims/anim/replace").set("offsetx","-9")
        with self.assertRaises(ValueError):
            animation.vegetation_timeline(root)

    def test_vegetation_rejects_wrong_direction_count(self):
        root = tree()
        root.find("./images/image").set("columns","8")
        with self.assertRaises(ValueError):
            animation.vegetation_timeline(root)

    def test_non_pingpong_decoration_is_ignored(self):
        root = tree()
        root.find("./images/image").set("remaping","none")
        self.assertIsNone(animation.vegetation_timeline(root))

    def test_vegetation_preview_clock_keeps_explicit_source_conflict(self):
        self.assertEqual(tuple(animation.vegetation_timeline(tree())[2]),
                         animation.decor.VEGETATION_PREVIEW_DURATIONS)
        self.assertEqual(sum(animation.decor.VEGETATION_PREVIEW_DURATIONS),3460)

    def test_vegetation_alias_count_requires_complete_season(self):
        from unittest.mock import patch
        with patch.object(animation.decor,"candidates",return_value=[]):
            with self.assertRaises(ValueError):
                animation.decor.vegetation_frames(None,None,None,"spring")

    def test_manager_requires_vegetation_manifest(self):
        manager = importlib.import_module("manage-ck-local-art")
        for season in animation.decor.SEASONS:
            self.assertIn("vegetation.json",manager.PACKS["native-decor-"+season].required)

    def test_mist_intro_then_loop(self):
        script = """// .PlayAnim(2, .pos);
        .PlayAnim(1, .pos);
        while (life > 0) { .PlayAnim(2, .pos);
        life = .Consume(price, .GetAnimTime(2), false); }
        .Erase();"""
        self.assertEqual(animation.mist_sequence(script),["fog1_once","fog2_repeat_until_removed"])

    def test_mist_rejects_comment_only_or_swapped_phase(self):
        with self.assertRaises(ValueError):
            animation.mist_sequence("// .PlayAnim(1, .pos);\n.PlayAnim(2, .pos);")
        with self.assertRaises(ValueError):
            animation.mist_sequence(".PlayAnim(2,.pos); while(life>0){.PlayAnim(1,.pos);"
                                    "life=.Consume(price,.GetAnimTime(2),false);}.Erase();")


if __name__ == "__main__":
    unittest.main()
