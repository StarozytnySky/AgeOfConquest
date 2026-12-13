#!/usr/bin/env python3
"""Check the rectangular-mask audit and the experimental shared-edge model."""
import importlib
import itertools
import unittest

audit = importlib.import_module("inspect-ck-terrain-boundaries")


class TerrainBoundaryTests(unittest.TestCase):
    def test_corner_order_and_size(self):
        mask = bytearray(audit.WIDTH*audit.HEIGHT)
        for index, value in zip((0,audit.WIDTH-1,-1,-audit.WIDTH),(10,20,30,40)):
            mask[index] = value
        self.assertEqual(audit.mask_corners(mask),[10,20,30,40])
        with self.assertRaises(ValueError):
            audit.mask_corners(b"")

    def test_edge_metrics_detect_mismatches(self):
        result = audit.edge_metrics({i:bytes([i])*64*46 for i in range(1,15)})
        self.assertEqual(result["horizontal"]["pairs"],64)
        self.assertEqual(result["vertical"]["samples"],64*64)
        self.assertGreater(result["vertical"]["changed"],0)
        with self.assertRaises(ValueError):
            audit.edge_metrics({})

    def test_shared_edges_ignore_unshared_layers(self):
        for a,b,c,d,e,f in itertools.product((0,3,12),repeat=6):
            for t in (0,.125,.5,.875,1):
                self.assertEqual(audit.shared_weights((a,b,c,d),1,t),
                                 audit.shared_weights((b,e,f,c),0,t))
                self.assertEqual(audit.shared_weights((a,b,c,d),t,1),
                                 audit.shared_weights((e,f,b,a),t,0))

    def test_weights_normalized_with_duplicate_corners(self):
        for x,y in itertools.product((0,.125,.5,.875,1),repeat=2):
            weights = audit.shared_weights((0,3,3,12),x,y)
            self.assertAlmostEqual(sum(weights.values()),1)
            self.assertTrue(all(v>0 for v in weights.values()))


if __name__ == "__main__":
    unittest.main()
