#!/usr/bin/env python3
"""Check the rectangular-mask audit and the experimental shared-edge model."""
import importlib
import itertools
import math
import struct
import unittest
from pathlib import Path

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

    def test_generated_water_nested_coverage(self):
        # Independent mathematical model: the outer wet/dry blend must not
        # attenuate the absolute deep-water and rock-shore masks a second time.
        shader = (Path(__file__).resolve().parents[1] /
                  "Assets/Game/Prototype/Resources/AocLocalClassicTerrain.shader").read_text(encoding="utf-8")
        self.assertIn("ConditionalCoverage(Coverage(c,13,family,local),waterCoverage)", shader)
        self.assertIn("ConditionalCoverage(Coverage(c,11,family,local),1-waterCoverage)", shader)
        for wet, deep, rock in itertools.product(range(17), repeat=3):
            wet, deep, rock = wet/16, deep/16, rock/16
            deep_fraction = min(1, deep/wet) if wet > .0001 else 0
            dry = 1-wet
            rock_fraction = min(1, rock/dry) if dry > .0001 else 0
            weights = (wet*(1-deep_fraction), wet*deep_fraction,
                       dry*(1-rock_fraction), dry*rock_fraction)
            self.assertAlmostEqual(sum(weights), 1)
            self.assertTrue(all(0 <= v <= 1 for v in weights))
            self.assertAlmostEqual(weights[1], min(deep, wet))
            self.assertAlmostEqual(weights[3], min(rock, dry))

    def test_large_lattice_clamps_index_and_keeps_outer_edge(self):
        shader = (Path(__file__).resolve().parents[1] /
                  "Assets/Game/Prototype/Resources/AocLocalClassicTerrain.shader").read_text(encoding="utf-8")
        self.assertIn("cell = min(floor(grid), _GridSize.xy-1)", shader)
        self.assertIn("local = saturate(grid-cell)", shader)

        def f32(value):
            return struct.unpack("f", struct.pack("f", value))[0]

        for size in (1, 257, 513, 1025, 2049, 4097, 8193, 16385):
            for value in (-100, 0, .5, size/2, size-1, size-.5, size, size+100):
                grid = max(0, min(f32(value), size))
                cell = min(math.floor(grid), size-1)
                local = grid-cell
                self.assertTrue(0 <= cell < size)
                self.assertTrue(0 <= local <= 1)
                if value >= size:
                    self.assertEqual((cell,local),(size-1,1))
        self.assertEqual(f32(4097-.0001),4097)  # Old epsilon can disappear in float32.

    def test_weights_normalized_with_duplicate_corners(self):
        for x,y in itertools.product((0,.125,.5,.875,1),repeat=2):
            weights = audit.shared_weights((0,3,3,12),x,y)
            self.assertAlmostEqual(sum(weights.values()),1)
            self.assertTrue(all(v>0 for v in weights.values()))


if __name__ == "__main__":
    unittest.main()
