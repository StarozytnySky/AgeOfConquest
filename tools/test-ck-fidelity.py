"""Regression tests for native-pixel foliage export and objective screenshot measurements."""
import importlib.util
import math
from pathlib import Path
import sys
import unittest
from PIL import Image


def load(name, file):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(file))
    module = importlib.util.module_from_spec(spec)
    sys.modules[name] = module
    spec.loader.exec_module(module)
    return module


foliage = load('foliage_test', 'prepare-ck-foliage.py')
compare = load('fidelity_test', 'compare-ck-images.py')
geometry = load('fidelity_geometry_test', 'compare-ck-capture.py')


class FoliageTests(unittest.TestCase):
    def test_native_anchor(self):
        atlas = bytearray(foliage.WIDTH * foliage.HEIGHT * 4)
        entry = dict(left=-1, top=-2, width=2, height=2)
        pixels = bytes([255,0,0,255]*4)
        foliage.blit(atlas, 2, 1, entry, pixels)
        offset = ((2*512+384-2)*2048+512+256-1)*4
        self.assertEqual(atlas[offset:offset+8], pixels[:8])
        self.assertEqual(atlas[offset-4:offset], bytes(4))
        self.assertEqual(atlas[offset+2048*4:offset+2048*4+8], pixels[8:])

    def test_overflow_rejected(self):
        atlas = bytearray(foliage.WIDTH * foliage.HEIGHT * 4)
        for left, top in [(-256, 0),(0,-384),(255,0),(0,127)]:
            with self.assertRaises(ValueError):
                foliage.blit(atlas, 0, 0, dict(left=left,top=top,width=1,height=1), bytes(4))

    def test_season_alias(self):
        pack = type('Pack', (), {'entries': {r'DECORS\BOR1\BOR1_AS.ENT.XML':0, r'DECORS\BOR1\BOR1_W.ENT.XML':0}})()
        self.assertTrue(foliage.entity_key(pack,'BOR1','S').endswith('_AS.ENT.XML'))
        self.assertTrue(foliage.entity_key(pack,'BOR1','A').endswith('_AS.ENT.XML'))
        self.assertTrue(foliage.entity_key(pack,'BOR1','W').endswith('_W.ENT.XML'))

    def test_missing_and_ambiguous(self):
        pack = type('Pack', (), {'entries': {}})()
        with self.assertRaises(ValueError):
            foliage.entity_key(pack,'TR1','S')
        pack.entries = {r'DECORS\TR1\TR1_S.ENT.XML':0, r'DECORS\TR1\TR1_AS.ENT.XML':0}
        with self.assertRaises(ValueError):
            foliage.entity_key(pack,'TR1','S')


class ImageTests(unittest.TestCase):
    def test_identity(self):
        a = Image.new('RGB',(3,3),(20,30,40))
        data, diff = compare.compare(a,a)
        self.assertEqual(data['exactPixelFraction'],1)
        self.assertEqual(data['rmsRgbError'],0)
        self.assertEqual(diff.getbbox(),None)

    def test_counts_and_channel_metrics(self):
        a = Image.new('RGB',(2,1))
        b = a.copy(); b.putpixel((0,0),(6,9,12))
        data,_ = compare.compare(a,b)
        self.assertEqual(data['exactPixelFraction'],.5)
        self.assertEqual(data['within8RgbFraction'],.5)
        self.assertAlmostEqual(data['meanAbsoluteRgbError'],4.5)
        self.assertAlmostEqual(data['rmsRgbError'],math.sqrt((36+81+144)/6))

    def test_roi(self):
        a = Image.new('RGB',(4,4)); b = a.copy(); b.putpixel((1,1),(255,255,255))
        data,_ = compare.compare(a,b,[2,2,2,2]); self.assertEqual(data['exactPixelFraction'],1)
        with self.assertRaises(ValueError): compare.compare(a,b,[3,3,2,2])
        with self.assertRaises(ValueError): compare.compare(a,b,[0,0,0,2])

    def test_no_resizing(self):
        with self.assertRaises(ValueError): compare.compare(Image.new('RGB',(4,4)),Image.new('RGB',(5,4)))


class GeometryTests(unittest.TestCase):
    def sample(self, size, label='fortress'):
        return dict(width=1024, height=768, axisX=dict(x=20,y=14), axisZ=dict(x=-20,y=14),
                    topBarPixels=80, bottomBarPixels=60, hasObjectMeasurement=True,
                    objectLabel=label, objectSizePixels=dict(x=size,y=size))

    def test_normalized_object(self):
        result = geometry.compare(self.sample(100), self.sample(120))
        self.assertAlmostEqual(result['object_height_fraction']['candidate_reference_ratio'],1.2)

    def test_mismatched_labels(self):
        with self.assertRaises(ValueError): geometry.compare(self.sample(100), self.sample(120,'unit'))

    def test_camera_scale_with_explicit_world_spans(self):
        ref = self.sample(100)
        candidate = self.sample(100)
        ref["groundAxisWorldDistance"] = 2
        candidate["groundAxisWorldDistance"] = 1
        key = "ground_horizontal_span_per_world_unit_fraction"
        result = geometry.compare(ref, candidate)
        self.assertAlmostEqual(result[key]["prototype"], result[key]["reference"] * 2)
        del ref["groundAxisWorldDistance"]
        self.assertNotIn(key, geometry.compare(ref, candidate))
        self.assertNotIn(key, geometry.compare(candidate, ref))

    def test_invalid_camera_span_rejected(self):
        for span in (0, -1, float("nan"), float("inf")):
            data = self.sample(100)
            data["groundAxisWorldDistance"] = span
            with self.assertRaises(ValueError):
                geometry.metrics(data)

    def test_hud_rectangles_are_optional_and_normalized(self):
        ref = self.sample(100)
        candidate = self.sample(100)
        ref["portraitImage"] = dict(x=18, y=2, width=70, height=76)
        candidate["portraitImage"] = dict(x=20, y=2, width=70, height=76)
        result = geometry.compare(ref, candidate)
        self.assertAlmostEqual(result["portraitImage_x_fraction"]["difference"], 2 / 1024)
        candidate["portraitImage"]["width"] = 2000
        with self.assertRaises(ValueError):
            geometry.compare(ref, candidate)

    def camera_batch(self):
        return {"reference": "Celtic Kings: Rage of War", "referenceHeight": 1080,
                "samples": [{"id": f"span-{i}", "groundAxisWorldDistance": span,
                             "axisX": {"x": 64 * span, "y": 0},
                             "axisZ": {"x": 0, "y": 64 * span / math.sqrt(2)}}
                            for i, span in enumerate((1, 2, 5))]}

    def test_batch_calibration_matches_distinct_world_spans(self):
        profile = geometry.camera_profile_batch(self.camera_batch(), authored=True)
        self.assertAlmostEqual(profile["zoom"], 8.4375)
        self.assertAlmostEqual(profile["pitch"], 45)
        self.assertAlmostEqual(profile["yaw"], 0)
        self.assertLess(profile["relativeResidual"], 1e-10)
        self.assertEqual(profile["sampleCount"], 3)
        self.assertEqual(profile["status"], "open")

    def test_batch_calibration_rejects_disagreement(self):
        data = self.camera_batch()
        data["samples"][2]["axisX"]["x"] *= 1.1
        data["samples"][2]["axisZ"]["y"] *= 1.1
        with self.assertRaises(ValueError):
            geometry.camera_profile_batch(data, authored=True)

    def test_batch_calibration_accepts_small_annotation_noise(self):
        data = self.camera_batch()
        data["samples"][1]["axisX"]["y"] += .5
        profile = geometry.camera_profile_batch(data, authored=True)
        self.assertGreater(profile["relativeResidual"], 0)
        self.assertLess(profile["relativeResidual"], .025)

    def test_batch_calibration_rejects_duplicate_and_missing_spans(self):
        data = self.camera_batch()
        data["samples"][1]["id"] = data["samples"][0]["id"]
        with self.assertRaises(ValueError):
            geometry.camera_profile_batch(data, authored=True)
        data["samples"] = data["samples"][:2]
        with self.assertRaises(ValueError):
            geometry.camera_profile_batch(data, authored=True)

    def test_batch_calibration_rejects_mirrored_and_nonfinite_sample(self):
        for value in (-64, float("nan"), float("inf")):
            data = self.camera_batch()
            data["samples"][0]["axisX"]["x"] = value
            with self.assertRaises(ValueError):
                geometry.camera_profile_batch(data, authored=True)

    def test_legacy_capture(self):
        candidate = self.sample(120); candidate.pop('hasObjectMeasurement')
        result = geometry.compare(self.sample(100), candidate)
        self.assertNotIn('object_height_fraction',result)


if __name__ == '__main__':
    unittest.main()
