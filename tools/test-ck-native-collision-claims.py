#!/usr/bin/env python3
"""Regression tests for conservative static mask evidence and color conversion."""
import importlib.util
from pathlib import Path
import sys
import unittest

spec=importlib.util.spec_from_file_location('claims_test',Path(__file__).with_name('inspect-ck-native-collision-claims.py'))
mod=importlib.util.module_from_spec(spec)
sys.modules[spec.name]=mod
spec.loader.exec_module(mod)


class ClaimsTests(unittest.TestCase):
    def test_overlap_with_other_fortification_and_other_object(self):
        result=mod.summarize_claims([[1,2,3],[2,4]],[[3]],lambda x:x!=4)
        self.assertEqual(result,dict(fortification_claims=5,unique_cells=4,blocked_single_claim_cells=1,blocked_overlapping_cells=2,unblocked_cells=1))

    def test_duplicate_in_one_mask_is_one_claim(self):
        result=mod.summarize_claims([[3,3]],[],lambda x:True)
        self.assertEqual(result['fortification_claims'],1)
        self.assertEqual(result['blocked_single_claim_cells'],1)

    def test_default_player_colors(self):
        self.assertEqual(mod.packed_color((255,23,23)),31810)
        self.assertEqual(mod.packed_color((255,255,0)),32736)
        self.assertEqual(mod.packed_color((0,255,0)),992)
        self.assertEqual(mod.packed_color((0,232,232)),957)
        with self.assertRaises(ValueError):
            mod.packed_color((256,0,0))


if __name__=='__main__':
    unittest.main()
