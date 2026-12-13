#!/usr/bin/env python3
"""Regression tests for the explicit experimental team policy."""
import importlib.util
from pathlib import Path
import sys
import unittest

spec = importlib.util.spec_from_file_location('native_backlog_tests', Path(__file__).with_name('inspect-ck-native-backlog.py'))
mod = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = mod
spec.loader.exec_module(mod)


def rows(groups):
    return [''.join('00000035' if i == j else '00000015' if j < len(groups) and g == groups[j] else '00000000'
                    for j in range(16)) for i, g in enumerate(groups)]


def change(row, index, value):
    return row[:index*8] + value + row[(index+1)*8:]


class TeamPolicyTests(unittest.TestCase):
    def test_self_only_strict(self):
        self.assertEqual(mod.preview_teams(rows([0,1])), [0,1])

    def test_opt_in_required(self):
        source = rows([0,0,1,1])
        self.assertIsNone(mod.preview_teams(source))
        self.assertEqual(mod.preview_teams(source, True), [0,0,2,2])

    def test_asymmetric_and_transitive_gap(self):
        source = rows([0,0,1,1])
        source[0] = change(source[0],1,'00000000')
        self.assertIsNone(mod.preview_teams(source, True))
        source = rows([0,0,1,1])
        source[1] = change(source[1],2,'00000015')
        source[2] = change(source[2],1,'00000015')
        self.assertIsNone(mod.preview_teams(source, True))

    def test_inactive_slot_and_unknown_flags(self):
        source = rows([0,0,1,1])
        for idx, value in [(8,'00000015'),(1,'00000005')]:
            modified = source.copy()
            modified[0] = change(modified[0],idx,value)
            self.assertIsNone(mod.preview_teams(modified, True))

    def test_single_group_is_rejected(self):
        self.assertIsNone(mod.preview_teams(rows([0,0]), True))

    def test_bad_size(self):
        self.assertIsNone(mod.preview_teams(['0015']*2, True))
        self.assertIsNone(mod.preview_teams(rows([0]), True))


if __name__ == '__main__':
    unittest.main()
