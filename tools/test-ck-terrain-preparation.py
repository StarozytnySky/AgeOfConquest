#!/usr/bin/env python3
"""Regression tests for the standalone CK terrain preparation helper."""
import importlib.util
import math
import json
import tempfile
from pathlib import Path
import struct
import unittest

spec = importlib.util.spec_from_file_location("prepare_ck_terrain",
                                              Path(__file__).with_name("prepare-ck-terrain.py"))
terrain = importlib.util.module_from_spec(spec)
spec.loader.exec_module(terrain)
camera_spec = importlib.util.spec_from_file_location("compare_ck_capture",
                                                     Path(__file__).with_name("compare-ck-capture.py"))
camera = importlib.util.module_from_spec(camera_spec)
camera_spec.loader.exec_module(camera)


def mask_fixture(top_down=False):
    """Build a grayscale BMP whose first visual row is black, others white."""
    w, h = 64, 46
    rows = [bytes(w)] + [bytes([255])*w] * (h-1)
    if not top_down:
        rows.reverse()
    palette = b"".join(bytes((v,v,v,0)) for v in range(256))
    offset = 54 + len(palette)
    return (struct.pack("<2sIHHI", b"BM", offset+w*h, 0, 0, offset)
            + struct.pack("<IiiHHIIiiII", 40,w,-h if top_down else h,1,8,0,w*h,0,0,0,0)
            + palette + b"".join(rows))


class TerrainTests(unittest.TestCase):
    def test_mask_keys(self):
        for variant in "ABCD":
            for value in range(16):
                bits = f"{value:04b}"
                expected = None if value in (0,15) else variant+bits
                self.assertEqual(expected, terrain.transition_key([x=="1" for x in bits], variant))

    def test_bad_mask_key(self):
        for corners, variant in [([True]*3,"A"), ([1]*4,"A"), ([True]*4,"Z")]:
            with self.assertRaises(ValueError):
                terrain.transition_key(corners, variant)

    def test_mask_orientation(self):
        for top_down in (True, False):
            result = terrain.read_mask(mask_fixture(top_down))
            self.assertEqual(result[:64], bytes(64))
            self.assertEqual(result[64:], bytes([255])*(64*45))

    def test_mask_truncated(self):
        with self.assertRaises(ValueError):
            terrain.read_mask(mask_fixture()[:-1])

    def test_mask_layout(self):
        raw = bytearray(mask_fixture())
        struct.pack_into("<H",raw,28,24)
        with self.assertRaises(ValueError):
            terrain.read_mask(raw)

    def test_season_path(self):
        self.assertEqual(terrain.terrain_entry("assets/terrain/%Season%/grass1024.vq","WINTER"),
                         r"TERRAIN\WINTER\GRASS1024.VQ")

    def test_unsafe_path(self):
        with self.assertRaises(ValueError):
            terrain.terrain_entry("assets/terrain/../test.vq","SPRING")

    def test_map_coverage(self):
        patches = terrain.comparison_map()["patches"]
        self.assertEqual(len(patches),16)
        self.assertEqual(len({(p["column"],p["row"]) for p in patches}),16)
        self.assertEqual(sum(p["mask"] is not None for p in patches),14)

    def test_camera(self):
        result = terrain.camera_from_measurements(100,50,10,800)
        self.assertAlmostEqual(result["pitch_degrees"],30)
        self.assertAlmostEqual(result["orthographic_size"],40)

    def test_bad_camera(self):
        for args in [(0,1,1,1),(1,2,1,1),(1,1,math.inf,1),(1,1,1,math.nan)]:
            with self.assertRaises(ValueError):
                terrain.camera_from_measurements(*args)


    def test_water_strip_preserves_all_frames(self):
        frames = [bytes([index]) * 16 for index in range(10)]
        self.assertEqual(terrain.water_frame_pixels(2, 20, b"".join(frames)), frames)

    def test_water_strip_rejects_bad_dimensions_and_length(self):
        for args in [(2, 18, bytes(144)), (2, 20, bytes(159)), (0, 0, b"")]:
            with self.assertRaises(ValueError):
                terrain.water_frame_pixels(*args)

    def test_runtime_atlas(self):
        class FakeImporter:
            @staticmethod
            def png_bytes(w, h, rgba):
                return w, h, rgba
        masks = {variant + f"{value:04b}": bytes([value + 16 * index]) * (64 * 46)
                 for index, variant in enumerate("ABCD") for value in range(1, 15)}
        w, h, pixels = terrain.runtime_atlas(FakeImporter(), masks)
        self.assertEqual((w, h), (1024, 184))
        for row in range(4):
            for value in range(16):
                offset = ((row*46+23)*w+value*64+32)*4
                expected = 0 if value == 0 else 255 if value == 15 else 255-value-row*16
                self.assertEqual(pixels[offset:offset+4], bytes((expected,expected,expected,255)))

    def test_measured_camera_profile(self):
        for pitch, yaw, size in [(45,45,18), (60,-30,12), (30,0,24), (70,180,30)]:
            distance, height = 8, 1080
            scale = height*distance/(2*size)
            p, y = math.radians(pitch), math.radians(yaw)
            result = camera.camera_profile((scale*math.cos(y),scale*math.sin(y)*math.sin(p)),
                                           (-scale*math.sin(y),scale*math.cos(y)*math.sin(p)),
                                           distance,height)
            self.assertAlmostEqual(result["pitch"],pitch)
            self.assertAlmostEqual(result["yaw"],yaw)
            self.assertAlmostEqual(result["zoom"],size)
            self.assertAlmostEqual(result["relativeResidual"],0)

    def test_camera_profile_json_output(self):
        with tempfile.TemporaryDirectory() as folder:
            target = Path(folder) / "camera.json"
            camera.profile_cli(["--axis-x", "100", "0", "--axis-z", "0", "70",
                                "--distance", "4", "--height", "900", "--output", str(target)])
            self.assertEqual(json.loads(target.read_text())["zoom"], 18)
            with self.assertRaises(FileExistsError):
                camera.profile_cli(["--axis-x", "100", "0", "--axis-z", "0", "70",
                                    "--distance", "4", "--height", "900", "--output", str(target)])

    def test_measured_camera_rejects_mirror_and_shear(self):
        for axis_x, axis_z in [((100,0),(0,-70)), ((100,60),(50,70)), ((0,0),(0,0))]:
            with self.assertRaises(ValueError):
                camera.camera_profile(axis_x,axis_z,4,900)


if __name__ == "__main__":
    unittest.main()
