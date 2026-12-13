#!/usr/bin/env python3
"""Regression tests for conservative source scenario admission."""
import importlib.util
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location(
    "native_admission_tests", Path(__file__).with_name("inspect-ck-native-admission.py"))
admission = importlib.util.module_from_spec(spec)
spec.loader.exec_module(admission)


class NativeAdmissionTests(unittest.TestCase):
    def setUp(self):
        self.properties = dict(victory_condition="1 Elimination", victory_threshold="0",
                               season="spring", start_map="1", single_only="0",
                               user_interface="0", start_player="1")
        self.players = []
        self.objects = ET.Element("mapobject")
        for i, race in enumerate(("Roman", "Gaul")):
            self.players.append(ET.Element("playerdata", id=str(i), race=race, control="Both",
                                           AI="", allied="0", bonus="-1", difficulty="3",
                                           startx="100", starty="100",
                                           relations="0"*(i*8+6)+"35"+"0"*(120-i*8)))
            cls = {"Roman": "RTownhall", "Gaul": "GTownhall"}[race]
            site = ET.SubElement(self.objects, "settlement", id=str(i), player=str(i+1),
                                 classoffirstbuilding=cls)
            ET.SubElement(site, "scriptobj", **{"class": cls, "num": str(i+10)})

    def review(self):
        return admission.review(self.properties, self.players, self.objects, 8192, 8192)

    def test_exact_metadata_is_candidate_only(self):
        self.assertTrue(self.review()["compatible_metadata"])
        self.assertEqual(self.review()["slots"], 2)

    def test_non_default_relations_and_ai_are_rejected(self):
        self.players[1].set("relations", "0015")
        self.players[1].set("AI", "DEFENSIVE")
        self.assertEqual(self.review()["blockers"], ["player:AI", "player:relations"])

    def test_human_only_and_noncontiguous_slots_are_rejected(self):
        self.players[1].set("control", "Human")
        self.assertIn("player:control_or_slot", self.review()["blockers"])
        self.players[1].set("id", "3")
        self.assertIn("home:missing_ambiguous_or_race", self.review()["blockers"])

    def test_non_default_rules_unmapped_owner_and_ambiguous_home_are_rejected(self):
        self.properties["victory_condition"] = "4 Time limit (score)"
        ET.SubElement(self.objects, "scriptobj", player="8")
        ET.SubElement(self.objects, "settlement", player="1", classoffirstbuilding="GTownhall")
        self.assertEqual(self.review()["blockers"], ["game:victory_condition",
            "home:missing_ambiguous_or_race", "owner:unmapped", "settlement:anchor"])

    def test_negative_inventory_and_missing_anchor_are_rejected(self):
        site = self.objects.find("settlement")
        site.set("gold", "-1")
        site.remove(site.find("scriptobj"))
        self.assertEqual(self.review()["blockers"], ["settlement:anchor", "settlement:negative_inventory"])


if __name__ == "__main__":
    unittest.main()
