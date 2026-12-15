#!/usr/bin/env python3
"""Regression tests for the conservative source access-point exporter."""
import importlib.util
from pathlib import Path
import sys
import unittest

spec = importlib.util.spec_from_file_location("ck_access_test", Path(__file__).with_name("inspect-ck-native-access.py"))
access = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = access
spec.loader.exec_module(access)


class NativeAccessTests(unittest.TestCase):
    def test_exact_points_and_deduplication(self):
        points = [(2, 3), (2, 3), (-1, 0)]
        result = access.project_points(points, 10, 10, 20, 20, lambda x, y: False, lambda x, y: True)
        self.assertEqual([(9, 10), (12, 13)], result)

    def test_reject_out_of_bounds_blocked_and_water(self):
        points = [(-11, 0), (1, 0), (2, 0), (3, 0), (10, 0)]
        result = access.project_points(points, 10, 10, 20, 20, lambda x, y: x == 11, lambda x, y: x != 12)
        self.assertEqual([(13, 10)], result)

    def test_orientation_is_explicit(self):
        points = [(2, 3)]
        self.assertEqual([(12, 7)], access.project_points(points, 10, 10, 20, 20,
                         lambda x, y: False, lambda x, y: True, -1))

    def test_gallic_recruitment_door_projection(self):
        for cls, point, expected in (
                ("garena1", (-158, 113), (-158, 160)),
                ("garena2", (115, 148), (115, 209)),
                ("gbarracks", (98, 102), (98, 144))):
            self.assertEqual([expected], access.ground_access_points(cls, [point]))
        self.assertEqual([(2, 3)], access.ground_access_points("rbarracks", [(2, 3)]))

    def test_no_invented_exit(self):
        self.assertEqual([], access.project_points([(1, 2)], 10, 10, 20, 20,
                         lambda x, y: True, lambda x, y: True))


if __name__ == "__main__":
    unittest.main()
