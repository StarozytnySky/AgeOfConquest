#!/usr/bin/env python3
"""Regression tests for the conservative native map closeout audit."""
import importlib
import unittest

closeout = importlib.import_module("inspect-ck-native-closeout")


class NativeCloseoutTests(unittest.TestCase):
    def test_packed_source_samples(self):
        raw = bytes(20) + bytes([0xD2])
        self.assertEqual(closeout.sample(raw, 0, 0, 128, 64, 4), 2)
        self.assertEqual(closeout.sample(raw, 64, 0, 128, 64, 4), 13)
        self.assertEqual(closeout.sample(raw, 16, 0, 128, 16, 1), 1)

    def test_port_pair_uses_exact_nearest_points(self):
        points = [(0, 0), (10, 0), (30, 0), (40, 0)]
        self.assertEqual(closeout.candidate_pair(points, 100, 100, 1000, 1000,
                                               lambda x, y: False, lambda x, y: x >= 130),
                         [110, 100, 130, 100])

    def test_port_pair_rejects_blocked_and_outside_points(self):
        self.assertEqual(closeout.candidate_pair([(0, 0), (10, 0), (600, 0)], 100, 100, 1000, 1000,
                                               lambda x, y: x == 110, lambda x, y: x > 100), [])

    def test_template_anchor_validation(self):
        class Data:
            def read(self, name):
                if name == "RANDOM_MAP.OBJ.XML":
                    return b"<mapobject><settlement id='1' classoffirstbuilding='Town'><scriptobj class='Town' x='10' y='20'/><scriptobj class='Wall' x='15' y='10'/></settlement></mapobject>"
                return b"<placeobjects><PlaceGameObjects mapsize='8192'><ifdef><GameObj/></ifdef></PlaceGameObjects></placeobjects>"
        result = closeout.inspect_templates(Data())
        self.assertEqual(result["count"], 1)
        self.assertEqual(result["members"], 2)
        self.assertEqual(result["templates"][0]["max_offset"], 10)
        self.assertEqual(result["placement_groups"], [{"size": 8192, "declarations": 1}])


if __name__ == "__main__":
    unittest.main()
