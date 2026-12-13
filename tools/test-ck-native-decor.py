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


    def test_wreck_layout_and_opacity(self):
        from unittest.mock import patch
        from types import SimpleNamespace
        import xml.etree.ElementTree as ET
        keys = {}
        entities = []
        for name, layout in mod.WRECK_LAYOUT.items():
            key = "WRECKS\\" + name.upper() + ".ENT.XML"
            entities.append((name, "assets/" + key, "fixture"))
            root = ET.Element("entity")
            images, layers, anims = [ET.SubElement(root, tag) for tag in ("images","layers","anims")]
            anim = ET.SubElement(anims,"anim",duration="1000",startstate="1",endstate="1")
            for i,(rows,opacity,mode) in enumerate(layout):
                idx = str(i+1)
                file = name.upper()+"_"+idx
                ET.SubElement(images,"image",idx=idx,file=file,drawmode=mode,remaping="none",rows=str(rows),columns="1")
                ET.SubElement(layers,"layer",idx=idx,image=idx,percent=str(opacity),
                              z=str(950 if i==len(layout)-1 else 800 if mode=="shadow" else 1000+i),
                              offsetx="-2",offsety="-3")
                if rows==5:
                    ET.SubElement(anim,"replace",layer=idx,image=idx,offsetx="-2",offsety="-3")
                keys["WRECKS\\"+file+".RLE.MMP"] = bytes([rows,4 if mode=="shadow" else 1])
            for duration in [0]+[200]*5+[0]:
                ET.SubElement(anim,"frame",duration=str(duration))
            keys[key] = ET.tostring(root)

        class Sprite:
            def __init__(self, payload):
                self.rows, self.kind = payload
                self.columns = 1
                self.frames = [SimpleNamespace(x=j,y=0,width=1,height=1) for j in range(self.rows)]
            def decode(self, stream, i, player_color=False):
                return bytes([20+i,30,40,255])

        with patch.object(mod,"candidates",return_value=entities), patch.object(mod.ck,"Sprite",Sprite):
            crops,evidence = mod.wreck_frames(None,Pack(keys),None,"spring")
            self.assertEqual(len(crops),45)
            self.assertEqual(len(evidence),3)
            self.assertEqual(crops["boat_wreck-reflection-04"],(2,-3,1,1,bytes([24,30,40,128])))
            self.assertEqual(crops["ship_wreck2-reflection-04"][-1][-1],255)
            self.assertEqual(crops["ship_wreck-shadow-00"],crops["ship_wreck-shadow-04"])
            self.assertNotEqual(crops["boat_wreck-shadow-00"][:2],crops["boat_wreck-shadow-04"][:2])
            # Wrong duration must fail before decoding or publishing.
            key = "WRECKS\\BOAT_WRECK.ENT.XML"
            keys[key] = keys[key].replace(b'duration="1000"',b'duration="999"')
            with self.assertRaises(ValueError):
                mod.wreck_frames(None,Pack(keys),None,"spring")


if __name__ == "__main__":
    unittest.main()
