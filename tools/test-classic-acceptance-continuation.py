"""Offline regression tests for evidence, reproducibility and isolated packaging."""
import importlib.util
import json
from pathlib import Path
import struct
import tempfile
import unittest
import zipfile
import sys
from unittest.mock import patch
from types import SimpleNamespace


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

    def write_unity_fixture(self, directory, mode, passed=400, failed=0, result="Passed", body=""):
        directory.mkdir(parents=True, exist_ok=True)
        if not body and not failed:
            body = "".join(f'<test-case id="{i}" result="Passed"/>' for i in range(passed))
        (directory / (mode + ".xml")).write_text(
            f'<test-run total="{passed + failed}" passed="{passed}" failed="{failed}" '
            f'skipped="0" inconclusive="0" result="{result}">{body}</test-run>', encoding="utf-8")

    def test_unity_diagnostics_extract_case_and_suite_failure(self):
        with tempfile.TemporaryDirectory() as temp:
            directory = Path(temp)
            self.write_unity_fixture(directory, "EditMode")
            self.write_unity_fixture(directory, "PlayMode", 26, 1, "Failed",
                '<test-suite fullname="Fixture"><failure><message>Setup failed</message></failure>'
                '<test-case fullname="Fixture.Test" result="Failed"><failure><message>Assertion failed</message>'
                '<stack-trace>at Fixture.Test()</stack-trace></failure></test-case></test-suite>')
            first, second = runner.unity_test_diagnostics(directory)
            self.assertEqual(first["status"], "passed")
            self.assertEqual(second["status"], "failed")
            self.assertEqual(second["failures"][0]["stackTrace"], "at Fixture.Test()")
            self.assertEqual(second["failures"][1]["message"], "Setup failed")
            self.assertIn("Fixture.Test", runner.describe_unity_tests([first, second]))

    def test_headless_atlas_skips_are_explicit_and_reviewed_consistently(self):
        with tempfile.TemporaryDirectory() as temp:
            directory = Path(temp)
            cases = "".join(f'<test-case id="{i}" result="Passed"/>' for i in range(1291))
            for i, (name, reason) in enumerate(runner.UNITY_HEADLESS_SKIPS.items()):
                cases += (f'<test-case id="skip{i}" fullname="{name}" result="Skipped" label="Ignored">'
                          f'<reason><message>{reason}</message></reason></test-case>')
            xml = ('<test-run total="1293" passed="1291" failed="0" skipped="2" '
                   'inconclusive="0" result="Skipped:Ignored">' + cases + '</test-run>')
            path = directory / "EditMode.xml"
            path.write_text(xml)
            self.write_unity_fixture(directory, "PlayMode", passed=34)
            self.assertEqual(runner.unity_test_diagnostics(directory)[1]["status"], "failed")
            gpu_cases = "".join(f'<test-case id="{i}" result="Passed"/>' for i in range(34))
            gpu_cases += "".join(f'<test-case id="gpu{i}" fullname="{name}" result="Passed"/>'
                                 for i, name in enumerate(sorted(runner.UNITY_GPU_CASES)))
            self.write_unity_fixture(directory, "PlayMode", passed=36, body=gpu_cases)
            first, second = runner.unity_test_diagnostics(directory)
            self.assertEqual([first["status"], second["status"]], ["passed", "passed"])
            self.assertEqual(len(first["skippedCases"]), 2)
            self.assertTrue(all(case["expected"] for case in first["skippedCases"]))
            self.assertIn("2 skipped (2 expected)", runner.describe_unity_tests([first]))
            self.assertTrue(review.unity_report(path, 339))

            for modified in (
                xml.replace("ClassicAtlasStreamingTests.R8Upload", "OtherTests.R8Upload"),
                xml.replace("R8 unavailable.", "Unexpected reason."),
                xml.replace('label="Ignored"', 'label="Explicit"'),
                xml.replace('result="Skipped:Ignored"', 'result="Failed"'),
                xml.replace('inconclusive="0"', 'inconclusive="1"'),
                xml.replace('skipped="2"', 'skipped="1"'),
                xml.replace('id="skip1"', 'id="skip0"'),
                xml.replace('</test-run>', '<test-suite result="Failed"/></test-run>'),
            ):
                with self.subTest(modified=modified[-300:]):
                    path.write_text(modified)
                    self.assertEqual(runner.unity_test_diagnostics(directory)[0]["status"], "failed")
                    self.assertFalse(review.unity_report(path, 339))
            path.write_text(xml)
            (directory / "PlayMode.xml").write_text(xml)
            self.assertEqual(runner.unity_test_diagnostics(directory)[1]["status"], "failed")
            self.assertFalse(review.unity_report(directory / "PlayMode.xml", 26))

    def test_unity_passed_root_does_not_hide_unexpected_skips_or_inconclusive_cases(self):
        with tempfile.TemporaryDirectory() as temp:
            directory = Path(temp)
            cases = "".join(f'<test-case id="{i}" result="Passed"/>' for i in range(339))
            path = directory / "EditMode.xml"
            for outcome, skipped, inconclusive in (("Skipped", 1, 0), ("Inconclusive", 0, 1)):
                path.write_text(
                    f'<test-run total="340" passed="339" failed="0" skipped="{skipped}" '
                    f'inconclusive="{inconclusive}" result="Passed">{cases}'
                    f'<test-case id="extra" fullname="Unlisted.Test" result="{outcome}"/></test-run>')
                self.assertEqual(runner.unity_test_diagnostics(directory)[0]["status"], "failed")
                self.assertFalse(review.unity_report(path, 339))

    def test_unity_missing_malformed_and_insufficient_results_fail(self):
        with tempfile.TemporaryDirectory() as temp:
            directory = Path(temp)
            (directory / "EditMode.xml").write_text("<test-run")
            first, second = runner.unity_test_diagnostics(directory)
            self.assertEqual([first["status"], second["status"]], ["failed", "failed"])
            self.write_unity_fixture(directory, "EditMode", passed=338)
            self.write_unity_fixture(directory, "PlayMode", passed=26)
            first, second = runner.unity_test_diagnostics(directory)
            self.assertEqual([first["status"], second["status"]], ["failed", "passed"])

    def test_unity_missing_xml_reports_editor_compiler_error(self):
        with tempfile.TemporaryDirectory() as temp:
            directory = Path(temp) / "unity"
            directory.mkdir()
            (directory / "EditMode.log").write_text(
                "Starting Unity\\nAssets/Game/Test.cs(1,2): error CS0103: Missing name\\nAborting batchmode\\n")
            first, second = runner.unity_test_diagnostics(directory)
            self.assertEqual(first["status"], "failed")
            self.assertTrue(first["editorLog"]["available"])
            self.assertIn("CS0103", runner.describe_unity_tests([first]))
            self.assertFalse(second["editorLog"]["available"])

    def test_unity_missing_editor_log_reports_launcher_failure(self):
        with tempfile.TemporaryDirectory() as temp:
            directory = Path(temp) / "unity"
            (directory.parent / "unity-tests.log").write_text(
                "Age of Conquest: Unity 6000.7.0f1 was not found.\\n")
            first, second = runner.unity_test_diagnostics(directory)
            for row in (first, second):
                self.assertEqual(row["status"], "failed")
                self.assertFalse(row["editorLog"]["available"])
                self.assertTrue(row["launcherLog"]["available"])
                self.assertIn("was not found", runner.describe_unity_tests([row]))

    def test_tests_only_runs_three_jobs_and_never_qualifies_as_final(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            (root / "tools").mkdir()
            (root / "VERSION").write_text("0.6.7.16")
            commands = []

            def execute(command, **kwargs):
                commands.append(command)
                if "unity-tests" in command:
                    directory = Path(command[-1])
                    self.write_unity_fixture(directory, "EditMode")
                    self.write_unity_fixture(directory, "PlayMode", passed=26)
                return SimpleNamespace(returncode=0)

            with patch.object(runner, "__file__", str(root / "tools/runner.py")), \
                    patch.object(sys, "argv", ["runner", "--tests-only"]), \
                    patch.object(runner.platform, "platform", return_value="fixture"), \
                    patch.object(runner.platform, "processor", return_value="fixture"), \
                    patch.object(runner.subprocess, "run", side_effect=execute):
                self.assertEqual(runner.main(), 0)
            directory = next((root / "TestResults").iterdir())
            summary = json.loads((directory / "summary.json").read_text())
            self.assertEqual(summary["plannedJobs"], ["managed-tests", "player-launcher-tests", "unity-tests"])
            self.assertEqual(len(commands), 3)
            self.assertEqual(summary["finalClassicAcceptance"], "open")
            self.assertEqual(review.review_run(directory, "0.6.7.16")["status"], "open")
            self.assertTrue((directory / "unity-test-diagnostics.json").is_file())

    def test_tests_only_rejects_final_combination(self):
        with patch.object(sys, "argv", ["runner", "--tests-only", "--final"]):
            with self.assertRaises(SystemExit) as exc:
                runner.main()
            self.assertEqual(exc.exception.code, 2)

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
            row = next(r for r in draft["commandCases"] if r["id"] == "CMD-005")
            row.update(implementation="missing", status="observed-match", evidencePaths=["../outside"])
            path = Path(temp) / "review.json"
            path.write_text(json.dumps(draft))
            current = self.template()
            next(r for r in current["commandCases"] if r["id"] == "CMD-005")["implementation"] = "missing"
            verdict = review.import_manual_evidence(current, path)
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
