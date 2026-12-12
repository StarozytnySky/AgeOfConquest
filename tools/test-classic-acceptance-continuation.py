"""Offline regression tests for evidence, reproducibility and isolated packaging."""
import importlib.util
import json
from pathlib import Path
import struct
import tempfile
import unittest
import zipfile


def module(name):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(name + ".py"))
    result = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(result)
    return result


review = module("review-classic-acceptance")
runner = module("run-classic-acceptance")
visual = module("record-classic-visual-pair")
clean = module("prepare-clean-classic")


class ContinuationTests(unittest.TestCase):
    def test_repeat_requires_identity_and_digest(self):
        snapshot = {"Seed": 1729, "Mode": "gameplay", "Players": 2, "Workload": "distributed",
                    "RequestedUnits": 20000, "RequestedTicks": 300, "ExecutedTicks": 300,
                    "InfrastructureEnabled": True, "FogEnabled": True, "Completed": True,
                    "ObservableStateSha256": "a" * 64}
        self.assertTrue(runner.matching_observable_state(snapshot, {**snapshot, "P99Ms": 99}))
        for change in ({"ObservableStateSha256": "b" * 64}, {"FogEnabled": False}, {"Seed": 1}, {"Completed": False}):
            self.assertFalse(runner.matching_observable_state(snapshot, {**snapshot, **change}))
        self.assertFalse(runner.matching_observable_state({}, {}))

    def test_infrastructure_cannot_be_omitted(self):
        snapshot = {"Passed": True, "Completed": True, "Mode": "gameplay", "Players": 2,
                    "Workload": "distributed", "RequestedUnits": 20000, "RequestedTicks": 1200,
                    "ExecutedTicks": 1200, "InitialActive": 20000, "TickBudget": True, "P99Ms": 20,
                    "FogEnabled": True, "InfrastructureEnabled": False}
        self.assertFalse(review.benchmark_passes(snapshot, 20000, 1200, "gameplay", 2, "distributed"))
        snapshot["InfrastructureEnabled"] = True
        self.assertTrue(review.benchmark_passes(snapshot, 20000, 1200, "gameplay", 2, "distributed"))

    def template(self):
        return {"version": "0.6.5.1", "reference": review.REFERENCE,
                "commandCases": review.ledger_cases(review.load(review.LEDGER), review.ROOT),
                "manualGates": [], "scopeDecisions": {"Adventure": "undecided"}}

    def test_manual_evidence_retains_notes_and_hashes(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            (root / "note.txt").write_text("observation")
            draft = self.template()
            row = next(r for r in draft["commandCases"] if r["implementation"] == "partial")
            row.update(status="observed-match", originalObservation="original", expectedBehavior="expected",
                       actualBehavior="actual", reproductionSteps="steps", gameVersion=draft["version"],
                       environment="Windows", evidencePaths=["note.txt"])
            path = root / "review.json"
            path.write_text(json.dumps(draft))
            result = self.template()
            verdict = review.import_manual_evidence(result, path)
            self.assertEqual(verdict["status"], "open")
            actual = next(r for r in result["commandCases"] if r["id"] == row["id"])
            self.assertEqual(actual["evidenceHashes"][0]["sha256"], review.sha256(root / "note.txt"))

    def test_missing_ritual_cannot_be_marked_matching(self):
        with tempfile.TemporaryDirectory() as temp:
            draft = self.template()
            row = next(r for r in draft["commandCases"] if r["implementation"] == "missing")
            row.update(status="observed-match", evidencePaths=["../outside"])
            path = Path(temp) / "review.json"
            path.write_text(json.dumps(draft))
            verdict = review.import_manual_evidence(self.template(), path)
            self.assertEqual(verdict["status"], "failed")
            self.assertTrue(any("implementation ledger" in error for error in verdict["errors"]))
            self.assertTrue(any("invalid evidence path" in error for error in verdict["errors"]))

    def test_visual_pair_requires_matching_resolution_and_version(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            ref, cand, image = root / "ref.json", root / "cand.json", root / "image.png"
            # Header-only synthetic fixture; the tool deliberately validates metadata, not PNG decode.
            image.write_bytes(b"\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR" + struct.pack(">II", 800, 600))
            data = {"width": 800, "height": 600, "cameraMode": "tactical", "axisX": {"x": 1, "y": 1},
                    "axisZ": {"x": -1, "y": 1}, "topBarPixels": 20, "bottomBarPixels": 80}
            ref.write_text(json.dumps({**data, "reference": review.REFERENCE}))
            cand.write_text(json.dumps({**data, "version": "0.6.5.1"}))
            self.assertEqual(visual.record(ref, image, cand, image, "0.6.5.1", "camera")["status"], "open")
            with self.assertRaises(ValueError):
                visual.record(ref, image, cand, image, "wrong", "camera")
            cand.write_text(json.dumps({**data, "width": 900, "version": "0.6.5.1"}))
            with self.assertRaises(ValueError):
                visual.record(ref, image, cand, image, "0.6.5.1", "camera")

    def test_clean_extraction_does_not_replace_project(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            source, target = root / "src.zip", root / "new"
            with zipfile.ZipFile(source, "w") as archive:
                archive.writestr("VERSION", "0.6.5.1")
                for name in ("Assets/Game/Simulation/Match.cs", "Packages/manifest.json", "ProjectSettings/ProjectVersion.txt",
                             "Developer/AgeOfConquest.Dev.sln", "Launcher/AgeOfConquest.Launcher.sln"):
                    archive.writestr(name, "fixture")
            self.assertEqual(clean.prepare(source, target, "0.6.5.1"), target)
            self.assertEqual((target / "VERSION").read_text(), "0.6.5.1")
            with self.assertRaises(ValueError):
                clean.prepare(source, target, "0.6.5.1")

    def test_zip_symlink_rejected(self):
        with tempfile.TemporaryDirectory() as temp:
            source = Path(temp) / "src.zip"
            with zipfile.ZipFile(source, "w") as archive:
                entry = zipfile.ZipInfo("Assets/link")
                entry.create_system = 3
                entry.external_attr = 0o120777 << 16
                archive.writestr(entry, "../outside")
            self.assertIn("Assets/link", review.review_archive(source, "0.6.5.1")["forbidden"])


if __name__ == "__main__":
    unittest.main()
