#!/usr/bin/env python3
"""Regression tests for the local art manager; no original game assets required."""
import importlib.util
import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

spec = importlib.util.spec_from_file_location("local_art_manager", Path(__file__).with_name("manage-ck-local-art.py"))
manager = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = manager
spec.loader.exec_module(manager)
camera_spec = importlib.util.spec_from_file_location("camera_fit", Path(__file__).with_name("compare-ck-capture.py"))
camera = importlib.util.module_from_spec(camera_spec)
camera_spec.loader.exec_module(camera)


class PipelineTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name) / "local"
        self.root.mkdir()
        (self.root / manager.CONTROL).mkdir()
        self.source = Path(self.temp.name) / "source"
        self.source.mkdir()
        self.name = "hud"
        self.signature = {"assets.pak": {"size": 1, "sha256": "test"}}

    @staticmethod
    def export(script, args):
        target = Path(args[args.index("--output") + 1])
        target.mkdir()
        (target / "hud.json").write_text('{"schema":1,"entries":[]}')
        (target / "icon.png").write_bytes(b"fixture")

    def build(self):
        with patch.object(manager, "run_tool", side_effect=self.export):
            manager.build(self.root, self.name, self.source, self.signature)

    def test_catalog_covers_runtime_packs(self):
        self.assertEqual(len(manager.PACKS), 25)
        self.assertEqual(sum(p.optional for p in manager.PACKS.values()), 4)
        for pack in manager.PACKS.values():
            manager.exporter_signature(pack)

    def test_missing_and_unmanaged(self):
        self.assertEqual(manager.inspect(self.root, self.name)[0], "missing")
        self.export("", ["--output", self.root / self.name])
        self.assertEqual(manager.inspect(self.root, self.name)[0], "unmanaged")

    def test_managed_inventory_and_extra_file(self):
        self.build()
        self.assertEqual(manager.inspect(self.root, self.name, self.signature)[0], "current")
        (self.root / self.name / "extra").write_bytes(b"extra")
        self.assertEqual(manager.inspect(self.root, self.name)[0], "modified")

    def test_changed_and_removed_files(self):
        self.build()
        f = self.root / self.name / "icon.png"
        f.write_bytes(b"corrupt")
        self.assertEqual(manager.inspect(self.root, self.name)[0], "modified")
        f.unlink()
        self.assertEqual(manager.inspect(self.root, self.name)[0], "modified")

    def test_stale_source_or_exporter(self):
        self.build()
        self.assertEqual(manager.inspect(self.root, self.name, {"different": 1})[0], "stale")
        with patch.object(manager, "exporter_signature", return_value={"new": True}):
            self.assertEqual(manager.inspect(self.root, self.name)[0], "stale")

    def test_replace_preserves_previous_files_and_receipt(self):
        self.build()
        old = self.root / self.name / "icon.png"
        old.write_bytes(b"previous")
        self.build()
        self.assertEqual(old.read_bytes(), b"fixture")
        backups = list((self.root / manager.CONTROL / "backups").iterdir())
        self.assertEqual(len(backups), 1)
        self.assertEqual((backups[0] / self.name / "icon.png").read_bytes(), b"previous")
        self.assertTrue((backups[0] / "receipt.json").is_file())

    def test_export_failure_preserves_existing_pack(self):
        self.build()
        old = manager.inventory(self.root / self.name, manager.PACKS[self.name])
        with patch.object(manager, "run_tool", side_effect=ValueError("broken")):
            with self.assertRaises(ValueError):
                manager.build(self.root, self.name, self.source, self.signature)
        self.assertEqual(manager.inventory(self.root / self.name, manager.PACKS[self.name]), old)
        self.assertEqual(manager.inspect(self.root, self.name)[0], "current")

    def test_receipt_write_failure_restores_old_pack(self):
        self.build()
        (self.root / self.name / "icon.png").write_bytes(b"old")
        with patch.object(manager, "run_tool", side_effect=self.export), \
             patch.object(manager, "atomic_json", side_effect=OSError("disk full")):
            with self.assertRaises(OSError):
                manager.build(self.root, self.name, self.source, self.signature)
        self.assertEqual((self.root / self.name / "icon.png").read_bytes(), b"old")

    def test_schema_and_receipt_validation(self):
        self.build()
        f = self.root / self.name / "hud.json"
        f.write_text('{"schema":99}')
        self.assertEqual(manager.inspect(self.root, self.name)[0], "invalid")
        f.write_text('{"schema":1,"entries":[]}')
        manager.receipt_path(self.root, self.name).write_text("[]")
        self.assertEqual(manager.inspect(self.root, self.name)[0], "invalid")

    def test_reject_symlink(self):
        self.build()
        f = self.root / self.name / "link"
        try:
            f.symlink_to(self.source, target_is_directory=True)
        except OSError:
            self.skipTest("Symlinks not available")
        self.assertEqual(manager.inspect(self.root, self.name)[0], "invalid")

    def test_dependency_preflight_before_export(self):
        with patch.object(manager.importlib.metadata, "version", return_value="9.5.0"):
            with self.assertRaises(ValueError):
                manager.check_dependencies(["maps"], "update")
            manager.check_dependencies(["maps"], "status")
            manager.check_dependencies(["hud"], "update")

    def test_map_only_source_signature(self):
        folder = self.source / "Scenarios"
        folder.mkdir()
        f = folder / "test.BFHP"
        f.write_bytes(b"test")
        sig = manager.source_signature(self.source, ["maps"])
        self.assertEqual(list(sig["maps"]), ["Scenarios/test.BFHP"])
        f.write_bytes(b"changed")
        self.assertNotEqual(sig, manager.source_signature(self.source, ["maps"]))

    def test_candidate_pack_schema_and_inventory(self):
        f = self.root / "native-gate-candidates.json"
        f.write_text('{"schema":1,"maps":[]}')
        self.assertEqual(set(manager.inventory(f, manager.PACKS[f.name])), {"@file"})
        f.write_text('{"schema":2,"maps":[]}')
        with self.assertRaises(ValueError):
            manager.inventory(f, manager.PACKS[f.name])

    def test_authored_camera_fit_and_sprite_scale(self):
        profile = camera.camera_profile((64, 0), (0, 64 * 2 ** -.5), 1, 1080, authored=True)
        self.assertAlmostEqual(profile["zoom"], 8.4375)
        self.assertAlmostEqual(profile["pitch"], 45)
        self.assertEqual(profile["spriteScale"], .6875)
        with self.assertRaises(ValueError):
            camera.camera_profile((64, 0), (0, 64 * 2 ** -.5), 1, 1080)
        with self.assertRaises(ValueError):
            camera.camera_profile((64, 0), (0, 64 * 2 ** -.5), 1, 1080, authored=True, sprite_scale=2)

    def test_recorded_authored_anchor_residuals(self):
        evidence = json.loads((manager.PROJECT / "docs/ck/CK-0.6.7.10.5_VISUAL_EVIDENCE.json").read_text())
        result = camera.authored_anchor_residuals(evidence)
        self.assertEqual(result["anchorCount"], 3)
        self.assertAlmostEqual(result["translation"]["x"], -6264)
        self.assertLess(result["maxAbsX"], 1e-8)
        self.assertLess(result["maxAbsY"], .55)
        self.assertEqual(result["status"], "open")
        evidence["projection"]["building_matches"] = evidence["projection"]["building_matches"][:2]
        with self.assertRaises(ValueError):
            camera.authored_anchor_residuals(evidence)


if __name__ == "__main__":
    unittest.main()
