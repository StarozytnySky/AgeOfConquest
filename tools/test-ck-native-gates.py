#!/usr/bin/env python3
"""Regression tests for the opt-in gate candidate geometry."""
import importlib.util
from pathlib import Path
import unittest

spec=importlib.util.spec_from_file_location("native_gate_candidates",Path(__file__).with_name("inspect-ck-native-gates.py"))
gates=importlib.util.module_from_spec(spec)
spec.loader.exec_module(gates)


class GateCandidateTests(unittest.TestCase):
    def setUp(self):
        self.mask=[(-3,0),(-3,1),(3,0),(3,1)]
        self.points=[(-32,0),(0,0),(32,0)]
        self.anchor=(160,160)
        self.static={(7,10),(7,9),(13,10),(13,9)}

    def panel(self, blocked=None, land=None, anchor=None):
        return gates.panel_candidate(self.mask,self.points,anchor or self.anchor,
            blocked or (lambda p:p in self.static),land or (lambda p:True),32,32)

    def test_components_and_cardinal_line(self):
        self.assertEqual([len(c) for c in gates.components(self.mask)],[2,2])
        points=gates.line((0,0),(3,-2))
        self.assertEqual((points[0],points[-1]),((0,0),(3,-2)))
        self.assertTrue(all(abs(a[0]-b[0])+abs(a[1]-b[1])==1 for a,b in zip(points,points[1:])))

    def test_only_new_free_cells_are_dynamic(self):
        self.assertEqual(self.panel(),[21*32+x for x in range(8,13)])
        self.assertEqual(self.panel(),self.panel())

    def test_static_overlap_preserved(self):
        self.static.add((10,10))
        self.assertEqual(self.panel(),[21*32+x for x in (8,9,11,12)])

    def test_missing_contact_rejected(self):
        self.assertIsNone(self.panel(blocked=lambda p:p[0]==7 and p in self.static))

    def test_water_and_out_of_bounds_rejected(self):
        self.assertIsNone(self.panel(land=lambda p:p!=(10,10)))
        self.assertIsNone(self.panel(anchor=(0,0)))

    def test_unrecognized_geometry_rejected(self):
        self.mask.append((0,7))
        self.assertIsNone(self.panel())


if __name__=="__main__":
    unittest.main()
