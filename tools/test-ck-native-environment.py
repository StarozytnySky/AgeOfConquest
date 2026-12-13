#!/usr/bin/env python3
"""Regression coverage for authored environment source audits."""
import importlib
import unittest

environment = importlib.import_module("inspect-ck-native-environment")


class NativeEnvironmentTests(unittest.TestCase):
    def test_nibbles_keep_source_order_and_drop_padding(self):
        self.assertEqual(environment.nibbles(bytes([0xC3,0xF9]),3),bytearray([3,12,9]))

    def test_nibbles_reject_truncation(self):
        with self.assertRaises(ValueError):
            environment.nibbles(bytes([0xC3]),3)

    def test_shore_counts_distinguish_shallow_deep_and_land(self):
        self.assertEqual(environment.shore_counts([9,12,13,12],2,2),
                         dict(shallow_land=1,deep_land=1,shallow_deep=1,all_three=1))
        self.assertEqual(environment.shore_counts([12,13,12,13],2,2),
                         dict(shallow_deep=1))
        self.assertEqual(environment.shore_counts([9,13,13,9],2,2),dict(deep_land=1))

    def test_roman_road_is_land_and_invalid_is_not_a_shore(self):
        self.assertEqual(environment.shore_counts([14,12,12,14],2,2),dict(shallow_land=1))
        self.assertEqual(environment.shore_counts([15,12,12,14],2,2),{})

    def test_shore_counts_do_not_invent_outer_border(self):
        self.assertEqual(environment.shore_counts([12],1,1),{})
        with self.assertRaises(ValueError):
            environment.shore_counts([12],2,2)


if __name__ == "__main__":
    unittest.main()
