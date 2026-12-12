"""Regression tests for source projectile exports and offline dependency diagnostics."""
import importlib.util
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch


def load(name, file):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(file))
    module = importlib.util.module_from_spec(spec)
    sys.modules[spec.name] = module
    spec.loader.exec_module(module)
    return module


fidelity = load("projectile_fidelity", "prepare-ck-fidelity-art.py")
verify = load("projectile_verify", "verify-ck-fidelity-art.py")


class ProjectileTests(unittest.TestCase):
    def test_four_original_variants_require_32_directions_and_matching_shadows(self):
        evidence = dict(bodies=[], shadows=[])
        assets = type("Pack", (), {"read": lambda self, key: b"<entity/>"})()
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp)
            with patch.object(fidelity.extra, "body_clip", return_value={"frames": 512}) as body, \
                 patch.object(fidelity.shadows, "unit_clip", return_value={"entries": [{}] * 512}) as shadow:
                fidelity.export_projectiles(assets, None, path, evidence)
                self.assertEqual(body.call_count, 4)
                self.assertEqual(shadow.call_count, 4)
                self.assertTrue(all(call.kwargs["allowed_directions"] == (32,) for call in body.call_args_list))
                self.assertEqual([x["id"] for x in evidence["bodies"]], ["Arrow1", "Arrow2", "Arrow3", "FireArrow"])

    def test_mismatched_shadow_fails_export(self):
        assets = type("Pack", (), {"read": lambda self, key: b"<entity/>"})()
        with tempfile.TemporaryDirectory() as temp:
            with patch.object(fidelity.extra, "body_clip", return_value={"frames": 512}), \
                 patch.object(fidelity.shadows, "unit_clip", return_value={"entries": [{}] * 511}):
                with self.assertRaises(ValueError):
                    fidelity.export_projectiles(assets, None, Path(temp), dict(bodies=[], shadows=[]))

    def test_missing_pillow_reports_install_command_without_traceback(self):
        result = subprocess.run([sys.executable, "-S", str(Path(__file__).with_name("verify-ck-fidelity-art.py")), "--help"],
                                capture_output=True, text=True)
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("pip install -r requirements.txt", result.stderr)
        self.assertNotIn("Traceback", result.stderr)

    def test_verifier_accepts_32_direction_projectile_only_with_matching_shadow(self):
        with tempfile.TemporaryDirectory() as temp:
            pack = Path(temp)
            crops = [(0, 0, 1, 1, bytes([0, 0, 0, 255]))] * 512
            d = fidelity.extra.write_clip(pack / "Arrow1", "idle", crops, 16, 32, [33]*16, list(range(16)))
            shadow = pack / "shadows" / "Arrow1"
            shadow.mkdir(parents=True)
            import shutil
            shutil.copyfile(pack / "Arrow1" / "idle.png", shadow / "idle.png")
            (shadow / "idle.json").write_text(json.dumps(d), encoding="utf-8")
            (pack / "hud").mkdir()
            (pack / "hud" / "hud.json").write_text(json.dumps(dict(schema=1, entries=[])), encoding="utf-8")
            evidence = dict(schema=1, bodies=[dict(id="Arrow1", clips=[dict(pose="idle",frames=512)])],
                            shadows=[dict(id="Arrow1",pose="idle",frames=512)], hud=[])
            manifest = pack / "fidelity.json"
            manifest.write_text(json.dumps(evidence), encoding="utf-8")
            self.assertEqual(verify.verify(pack)["bodyFrames"], 512)
            evidence["shadows"] = []
            manifest.write_text(json.dumps(evidence), encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "Incomplete projectile"):
                verify.verify(pack)


if __name__ == "__main__":
    unittest.main()
