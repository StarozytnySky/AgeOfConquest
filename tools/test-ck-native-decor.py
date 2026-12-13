#!/usr/bin/env python3
"""Regression checks for the native decoration pack, independent of original art."""
import importlib.util
import pathlib
import sys
import unittest

spec = importlib.util.spec_from_file_location("native_decor_test", pathlib.Path(__file__).with_name("prepare-ck-native-decor.py"))
mod = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = mod
spec.loader.exec_module(mod)


class Pack:
    def __init__(self, entries):
        self.entries = entries

    def read(self, key):
        return self.entries[key]


class NativeDecorTests(unittest.TestCase):
    def test_class_alias_and_season(self):
        data = Pack({"CLASSES\\TOWER02.SC.XML": b'<class id="GTower02" altid="Tower02" entity="assets/base" entity_winter="assets/winter"/>'})
        assets = Pack({"DECORS\\DECORS.INI": b"[tree]\ntype=2\nentity=assets/tree\nentity_spring=assets/spring\n"})
        spring = {name: entity for name, entity, _ in mod.candidates(data, assets, "spring")}
        winter = {name: entity for name, entity, _ in mod.candidates(data, assets, "winter")}
        self.assertEqual(spring["gtower02"], "assets/base")
        self.assertEqual(winter["gtower02"], "assets/winter")
        self.assertEqual(spring["decor-002"], "assets/spring")
        self.assertEqual(winter["decor-002"], "assets/tree")
        self.assertIsNone(spring["rtower02"])

    def test_atlas_sorted_metadata_and_pixels(self):
        items = {"statue1": (-1, -2, 2, 3, bytes((15, 20, 25, 255))*6),
                 "decor-002": (-3, -4, 3, 5, bytes((30, 40, 50, 255))*15)}
        descriptor, png = mod.make_atlas(items, "spring", 7)
        self.assertEqual([x["id"] for x in descriptor["entries"]], ["decor-002", "statue1"])
        self.assertEqual(descriptor["schema"], 7)
        self.assertEqual(descriptor["pixelsPerWorldUnit"], 44)
        self.assertEqual(mod.hashlib.sha256(png).hexdigest(), descriptor["sha256"])
        self.assertEqual(descriptor["entries"][0]["left"], -3)

    def test_duplicate_type_rejected(self):
        data = Pack({})
        assets = Pack({"DECORS\\DECORS.INI": b"[a]\ntype=2\nentity=assets/a\n[b]\ntype=2\nentity=assets/b\n"})
        with self.assertRaises(ValueError):
            list(mod.candidates(data, assets, "spring"))


if __name__ == "__main__":
    unittest.main()
