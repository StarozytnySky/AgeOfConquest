#!/usr/bin/env python3
"""Source-independent validation for individual hero portraits."""
import importlib
import unittest
import xml.etree.ElementTree as ET

fidelity = importlib.import_module("prepare-ck-fidelity-art")


def source_class(id="RHero6", icon="gameres/icons/RHero7.bmp"):
    root = ET.Element("class", id=id)
    ET.SubElement(root, "properties", icon=icon)
    return root


class HeroPortraitTests(unittest.TestCase):
    def test_icon_uses_concrete_source_not_faction(self):
        self.assertEqual(fidelity.hero_icon_source(source_class(), "RHero6"),
                         r"INTERFACE\ICONS\RHERO7.BMP")

    def test_mixed_case_extension_and_name(self):
        self.assertEqual(fidelity.hero_icon_source(source_class(icon="GameRes/Icons/rHero10.BMP"), "rhero6"),
                         r"INTERFACE\ICONS\RHERO10.BMP")

    def test_wrong_class_is_rejected(self):
        with self.assertRaises(ValueError):
            fidelity.hero_icon_source(source_class(), "RHero08")

    def test_ambiguous_icon_is_rejected(self):
        root = source_class()
        ET.SubElement(root, "properties", icon="gameres/icons/RHero8.bmp")
        with self.assertRaises(ValueError):
            fidelity.hero_icon_source(root, "RHero6")

    def test_invalid_filenames_rejected(self):
        for icon in ("gameres/icons/../RHero7.bmp", "gameres/icons/RHero7.png",
                     r"gameres/icons/sub\RHero7.bmp", "assets/icons/RHero7.bmp",
                     "gameres/icons/.bmp"):
            with self.subTest(icon=icon), self.assertRaises(ValueError):
                fidelity.hero_icon_source(source_class(icon=icon), "RHero6")


if __name__ == "__main__":
    unittest.main()
