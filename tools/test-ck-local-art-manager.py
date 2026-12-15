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
        self.assertEqual(len(manager.PACKS), 26)
        self.assertEqual(sum(p.optional for p in manager.PACKS.values()), 5)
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

    def test_fidelity_rebuild_includes_building_hud_before_install(self):
        def export(script, args):
            if script == "verify-ck-fidelity-art.py":
                self.assertTrue((Path(args[-1]) / "building-hud/hud.json").is_file())
                return
            target = Path(args[args.index("--output") + 1])
            target.mkdir()
            manifest = "fidelity.json" if script == "prepare-ck-fidelity-art.py" else "hud.json"
            (target / manifest).write_text('{"schema":1,"entries":[]}')
        with patch.object(manager, "run_tool", side_effect=export):
            for _ in range(2):
                manager.build(self.root, "fidelity", self.source, self.signature)
        self.assertEqual(manager.inspect(self.root, "fidelity")[0], "current")
        self.assertIn("building-hud/hud.json",
                      manager.inventory(self.root / "fidelity", manager.PACKS["fidelity"]))
        backup = next((self.root / manager.CONTROL / "backups").iterdir())
        self.assertTrue((backup / "fidelity/building-hud/hud.json").is_file())
        previous = manager.inventory(self.root / "fidelity", manager.PACKS["fidelity"])
        def fail_extension(script, args):
            if script == "prepare-ck-building-hud.py":
                raise ValueError("broken extension")
            export(script, args)
        with patch.object(manager, "run_tool", side_effect=fail_extension):
            with self.assertRaisesRegex(ValueError, "broken extension"):
                manager.build(self.root, "fidelity", self.source, self.signature)
        self.assertEqual(manager.inventory(self.root / "fidelity", manager.PACKS["fidelity"]), previous)
        self.assertEqual(manager.inspect(self.root, "fidelity")[0], "current")

    def test_fidelity_verifier_checks_extension_pngs(self):
        import hashlib
        spec = importlib.util.spec_from_file_location("test_fidelity_verifier", manager.TOOLS / "verify-ck-fidelity-art.py")
        verifier = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(verifier)
        target = self.root / "fidelity"
        (target / "hud").mkdir(parents=True)
        (target / "fidelity.json").write_text('{"schema":1,"bodies":[],"shadows":[],"hud":[]}')
        (target / "hud/hud.json").write_text('{"schema":1,"entries":[]}')
        self.assertEqual(verifier.verify(target)["hudTextures"], 0)
        extension = target / "building-hud"
        extension.mkdir()
        entries = []
        for state in range(3):
            id = f"gaul-cmd-building-peasant-{state}"
            data = b"fixture"
            (extension / (id + ".png")).write_bytes(data)
            entries.append(dict(id=id, width=51, height=51, state=state,
                                sha256=hashlib.sha256(data).hexdigest()))
        (extension / "hud.json").write_text(json.dumps(dict(schema=1, entries=entries)))
        # PNG decoder has independent tests; here verify that every extension entry
        # reaches it and undeclared files or incomplete state groups are rejected.
        with patch.object(verifier.png, "verify_png", return_value={"rgba_bytes": 51*51*4}) as decode:
            self.assertEqual(verifier.verify(target)["buildingHudTextures"], 3)
            self.assertEqual(decode.call_count, 3)
            extra = extension / "extra.png"
            extra.write_bytes(b"fixture")
            with self.assertRaisesRegex(ValueError, "Undeclared PNG"):
                verifier.verify(target)
            extra.unlink()
            entries.pop()
            (extension / "hud.json").write_text(json.dumps(dict(schema=1, entries=entries)))
            with self.assertRaisesRegex(ValueError, "Incomplete building HUD"):
                verifier.verify(target)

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

    def test_music_changes_only_audio_source_signature(self):
        for name in ("assets.pak","data.pak","rle.mmp"):
            (self.source / name).write_bytes(b"fixture")
        before = manager.source_signature(self.source, ["audio","hud"])
        folder = self.source / "Music"
        folder.mkdir()
        (folder / "Game4.ogg").write_bytes(b"OggSfixture")
        after = manager.source_signature(self.source, ["audio","hud"])
        self.assertEqual(before["hud"],after["hud"])
        self.assertNotEqual(before["audio"],after["audio"])
        self.assertIn("Music/Game4.ogg",after["audio"])

    def test_candidate_pack_schema_and_inventory(self):
        f = self.root / "native-gate-candidates.json"
        f.write_text('{"schema":1,"maps":[]}')
        self.assertEqual(set(manager.inventory(f, manager.PACKS[f.name])), {"@file"})
        f.write_text('{"schema":2,"maps":[]}')
        with self.assertRaises(ValueError):
            manager.inventory(f, manager.PACKS[f.name])

    def test_report_distinguishes_subset_and_unchecked_source(self):
        self.build()
        report = manager.verify_packs(self.root, [self.name], {}, False)
        self.assertTrue(report["allCurrent"])
        self.assertFalse(report["completeCatalog"])
        self.assertFalse(report["sourceChecked"])
        self.assertFalse(report["offlineComplete"])
        self.assertFalse(report["runtimeVerified"])
        self.assertEqual(report["totals"]["files"], 2)
        self.assertEqual(len(report["packs"][0]["receiptSha256"]), 64)

    def test_deep_verification_rejects_bad_png_even_with_matching_receipt(self):
        self.build()  # Fixture bytes are intentionally not a PNG.
        report = manager.verify_packs(self.root, [self.name], {self.name: self.signature}, True)
        self.assertFalse(report["allCurrent"])
        self.assertEqual(report["packs"][0]["status"], "invalid")
        self.assertEqual(report["packs"][0]["decodedPng"], 0)

    def test_deep_verification_decodes_valid_png(self):
        from PIL import Image
        def export_png(script, args):
            self.export(script, args)
            target = Path(args[args.index("--output") + 1])
            Image.new("RGBA", (2, 2), (1, 2, 3, 255)).save(target / "icon.png")
        with patch.object(manager, "run_tool", side_effect=export_png):
            manager.build(self.root, self.name, self.source, self.signature)
        report = manager.verify_packs(self.root, [self.name], {self.name: self.signature}, True)
        self.assertTrue(report["allCurrent"])
        self.assertEqual(report["totals"]["decodedPng"], 1)

    def test_failed_independent_verifier_does_not_hide_other_results(self):
        from dataclasses import replace
        with patch.dict(manager.PACKS, {self.name: replace(manager.PACKS[self.name], verifier=("prepare-ck-maps.py", "--verify"))}):
            # The mocked verifier must not create output when build invokes it.
            with patch.object(manager, "run_tool", side_effect=lambda script, args: self.export(script, args) if "--output" in args else None):
                manager.build(self.root, self.name, self.source, self.signature)
            with patch.object(manager, "run_tool", side_effect=ValueError("independent failure")):
                report = manager.verify_packs(self.root, [self.name, "units"], {}, False)
        self.assertEqual([r["status"] for r in report["packs"]], ["invalid", "missing"])
        self.assertEqual(report["packs"][0]["independentVerifier"], "failed")
        self.assertFalse(report["allCurrent"])

    def test_verify_report_cli_and_update_lock(self):
        self.build()
        path = Path(self.temp.name) / "report.json"
        args = ["verify", "--root", str(self.root), "--pack", self.name, "--report", str(path)]
        self.assertEqual(manager.main(args), 0)
        self.assertFalse(json.loads(path.read_text())["offlineComplete"])
        lock = self.root / manager.CONTROL / "update.lock"
        self.assertFalse(lock.exists())
        lock.write_text("another process")
        with self.assertRaises(FileExistsError):
            manager.main(args)
        self.assertEqual(lock.read_text(), "another process")

    def test_report_cannot_pollute_pack_inventory(self):
        with self.assertRaises(SystemExit):
            manager.main(["verify", "--root", str(self.root), "--pack", self.name,
                          "--report", str(self.root / "report.json")])

    def test_report_detects_changed_source(self):
        self.build()
        path = Path(self.temp.name) / "report.json"
        with patch.object(manager, "source_signature", side_effect=[{self.name: self.signature}, {self.name: {"changed": 1}}]):
            result = manager.main(["verify", "--root", str(self.root), "--source", str(self.source),
                                   "--pack", self.name, "--report", str(path)])
        report = json.loads(path.read_text())
        self.assertEqual(result, 1)
        self.assertTrue(report["sourceChangedDuringVerification"])
        self.assertFalse(report["allCurrent"])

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
