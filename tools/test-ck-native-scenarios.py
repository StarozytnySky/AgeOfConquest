#!/usr/bin/env python3
"""Regression tests for source-only start and fortification diagnostics."""
import importlib.util
from pathlib import Path
import struct
import unittest
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location(
    "native_scenarios", Path(__file__).with_name("inspect-ck-native-scenarios.py"))
scenarios = importlib.util.module_from_spec(spec)
spec.loader.exec_module(scenarios)


class NativeScenarioTests(unittest.TestCase):
    def test_candidate_flips_local_y_and_rounds_ties_down(self):
        points = [(0, 0), (1, 1)]
        self.assertEqual(scenarios.fixed_cells(points, 128, 128, 40, 40), [18, 11])
        self.assertEqual(scenarios.fixed_cells(points, 128, 128, 41, 41), [27, 20])

    def test_candidate_clips_map_edges(self):
        self.assertEqual(scenarios.fixed_cells([(-1, 0), (0, 0), (0, 1)], 128, 128, 0, 0), [0])

    def test_fixed_overlap_preserves_little_endian_bits(self):
        bits = bytearray(8)
        bits[18 >> 3] |= 1 << (18 & 7)
        raw = struct.pack("<4s4I", b"DIRG", 16, 1, 128, 128) + bits
        self.assertEqual(scenarios.fixed_overlap([(0, 0), (1, 1)], raw, 128, 128, 40, 40), (2, 1))

    def test_hypotheses_never_imply_ownership(self):
        raw = struct.pack("<4s4I", b"DIRG", 16, 1, 128, 128) + b"\x00"*8
        report = scenarios.best_overlap([(0, 0)], raw, 128, 128, 40, 40)
        self.assertEqual(report["hypotheses"], 72)
        self.assertEqual(report["ties"], 72)
        self.assertEqual(report["best"]["overlap"], 0)

    def test_slot_owner_candidate_is_not_implicit_assignment(self):
        objects = ET.fromstring('<mapobject><settlement id="5" player="1" classoffirstbuilding="GTownhall"/>'
                                '<settlement id="6" player="1" classoffirstbuilding="RTownhall"/>'
                                '<settlement id="9" player="8" classoffirstbuilding="RTownhall"/></mapobject>')
        players = [ET.fromstring('<playerdata id="0" race="Roman" control="Both" startx="10" starty="20"/>'),
                   ET.fromstring('<playerdata id="1" race="Gaul" control="Human" startx="30" starty="40"/>'),
                   ET.fromstring('<playerdata id="2" control="Computer"/>')]
        report = scenarios.scenario_starts(ET.fromstring('<properties victory_condition="1 Elimination"/>'), players, objects)
        self.assertEqual(report["slots"][0]["home_candidates"], [5, 6])
        self.assertEqual(report["slots"][0]["matching_race_candidates"], [6])
        self.assertEqual(report["slots"][1]["home_candidates"], [])
        self.assertEqual(report["other_hall_owners"], [8])
        self.assertEqual(len(report["slots"]), 2)


if __name__ == "__main__":
    unittest.main()
