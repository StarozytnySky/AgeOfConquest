"""Regression tests for the conservative final acceptance review."""
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest
import zipfile

spec = importlib.util.spec_from_file_location("review", Path(__file__).with_name("review-classic-acceptance.py"))
review = importlib.util.module_from_spec(spec)
spec.loader.exec_module(review)


class ReviewTests(unittest.TestCase):
    def test_all_commands_remain_open(self):
        ledger = review.load(review.LEDGER)
        cases = review.ledger_cases(ledger, review.ROOT)
        self.assertEqual(len(cases), 150)
        self.assertEqual(len({case["id"] for case in cases}), 150)
        self.assertTrue(all(case["status"] == "open" for case in cases))

    def test_adventure_scope_preserves_full_inventory(self):
        cases = review.ledger_cases(review.load(review.LEDGER), review.ROOT)
        progress = review.gameplay_progress(cases)
        self.assertEqual(progress["required"], 148)
        self.assertEqual(progress["deferred"], 2)
        self.assertEqual(progress["implementation"], {"partial": 148})
        self.assertEqual(len(progress["pending"]), 148)
        self.assertEqual({row["id"] for row in cases if row["scope"] == "adventure-deferred"},
                         {"CMD-006", "CMD-009"})

    def test_difference_and_missing_implementation_remain_open(self):
        cases = review.ledger_cases(review.load(review.LEDGER), review.ROOT)
        for row in cases:
            row["status"] = "observed-match"
        cases[7]["status"] = "observed-difference"
        # Inject a synthetic missing implementation to exercise the conservative gate.
        cases[5]["implementation"] = "missing"
        progress = review.gameplay_progress(cases)
        self.assertEqual(set(progress["pending"]), {"CMD-005", "CMD-007"})
        self.assertEqual(progress["status"], "open")

    def test_import_difference_not_closed_and_scope_cannot_be_overwritten(self):
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp) / "review.json"
            (path.parent / "note.txt").write_text("paired observation")
            def template():
                return {"version": "0.6.6.7", "reference": review.REFERENCE,
                        "commandCases": review.ledger_cases(review.load(review.LEDGER), review.ROOT),
                        "manualGates": [], "scopeDecisions": dict(review.SCOPE_DECISIONS)}
            old = template()
            row = old["commandCases"][7]
            row.update(status="observed-difference", originalObservation="original", expectedBehavior="expected",
                       actualBehavior="different", reproductionSteps="steps", gameVersion=old["version"],
                       environment="Windows", evidencePaths=["note.txt"], scope="adventure-deferred")
            path.write_text(json.dumps(old))
            result = template()
            verdict = review.import_manual_evidence(result, path)
            self.assertIn("CMD-007", verdict["pending"])
            self.assertNotIn("CMD-006", verdict["pending"])
            self.assertEqual(result["commandCases"][7]["scope"], "classic-required")
            old["scopeDecisions"]["Adventure"] = "undecided"
            path.write_text(json.dumps(old))
            self.assertEqual(review.import_manual_evidence(template(), path)["status"], "failed")

    def test_partial_cave_and_help_commands_remain_open(self):
        ledger = review.load(review.LEDGER)
        commands = {entry["index"]: entry for entry in ledger["commands"]}
        self.assertEqual(commands[16]["status"], "partial")
        self.assertIn("SUBAI\\UNIT_TELEPORT.VS", commands[16]["script_references"])
        self.assertIn("CLASSES\\TELEPORT_1.SC.XML", commands[16]["script_references"])
        self.assertEqual(commands[30]["status"], "partial")
        self.assertIn("SUBAI\\DRUID_HELP_VERIFY.VS", commands[30]["script_references"])
        self.assertEqual(commands[9]["status"], "scenario")
        self.assertTrue(all(case["status"] == "open" for case in review.ledger_cases(ledger, review.ROOT)))

    def test_duplicate_command_rejected(self):
        ledger = review.load(review.LEDGER)
        ledger["commands"][1]["index"] = 0
        with self.assertRaises(ValueError):
            review.ledger_cases(ledger, review.ROOT)

    def test_wrong_reference_rejected(self):
        ledger = review.load(review.LEDGER)
        ledger["reference"] = "Other game"
        with self.assertRaises(ValueError):
            review.ledger_cases(ledger, review.ROOT)

    def test_source_exclusions(self):
        for name in ("Assets/LocalClassicArt/a.png", "LocalClassicArt/a.png",
                     "Assets/LocalClassicArt.meta", "Library/cache", "x/DATA.PAK",
                     "../file", "C:/file", "x\\file"):
            self.assertTrue(review.forbidden_source(name), name)
        self.assertFalse(review.forbidden_source("Assets/Game/Simulation/Match.cs"))

    def test_incomplete_zip_rejected(self):
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp) / "source.zip"
            with zipfile.ZipFile(path, "w") as archive:
                archive.writestr("VERSION", "0.6.5")
                archive.writestr("Library/cache", "cache")
            result = review.review_archive(path, "0.6.5")
            self.assertEqual(result["status"], "failed")
            self.assertIn("Library/cache", result["forbidden"])

    def test_fixed_population_is_not_natural_gameplay(self):
        data = {"Passed": True, "Completed": True, "Mode": "fixed", "Players": 2,
                "Workload": "distributed", "RequestedUnits": 20000, "RequestedTicks": 1200,
                "ExecutedTicks": 1200, "InitialActive": 20000, "TickBudget": True,
                "P99Ms": 20, "InfrastructureEnabled": True, "FogEnabled": True, "SustainedPopulation": True, "MinimumActive": 20000,
                "ReplacementFailures": 0}
        self.assertTrue(review.benchmark_passes(data, 20000, 1200, "fixed", 2, "distributed"))
        data["MinimumActive"] = 19999
        self.assertFalse(review.benchmark_passes(data, 20000, 1200, "fixed", 2, "distributed"))
        data["Mode"] = "gameplay"
        data["SustainedPopulation"] = False
        self.assertTrue(review.benchmark_passes(data, 20000, 1200, "gameplay", 2, "distributed"))
        self.assertFalse(review.benchmark_passes(data, 20000, 1200, "gameplay", 4, "distributed"))
        data["P99Ms"] = 51
        self.assertFalse(review.benchmark_passes(data, 20000, 1200, "gameplay", 2, "distributed"))

    def test_multifaction_infrastructure_required(self):
        for players in (4, 8):
            data = {"Passed": True, "Completed": True, "Mode": "fixed", "Players": players,
                    "Workload": "distributed", "RequestedUnits": 20000, "RequestedTicks": 1200,
                    "ExecutedTicks": 1200, "InitialActive": 20000, "TickBudget": True,
                    "P99Ms": 20, "InfrastructureEnabled": True, "FogEnabled": True,
                    "SustainedPopulation": True, "MinimumActive": 20000, "ReplacementFailures": 0}
            self.assertTrue(review.benchmark_passes(data, 20000, 1200, "fixed", players, "distributed"))
            data["InfrastructureEnabled"] = False
            self.assertFalse(review.benchmark_passes(data, 20000, 1200, "fixed", players, "distributed"))

    def test_unity_xml_requires_discovery_and_no_failures(self):
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp) / "results.xml"
            header = '<test-run result="Passed" total="26" passed="26" failed="0" skipped="0" inconclusive="0">'
            cases = "".join(f'<test-case id="{i}" result="Passed"/>' for i in range(26))
            path.write_text(header + cases + '</test-run>')
            self.assertTrue(review.unity_report(path, 26))
            self.assertFalse(review.unity_report(path, 27))
            path.write_text('<test-run result="Passed" total="27" passed="26" failed="1" skipped="0" inconclusive="0"/>')
            self.assertFalse(review.unity_report(path, 26))

    def test_unity_review_rejects_incomplete_or_contradictory_evidence(self):
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp) / "results.xml"
            good = '<test-run result="Passed" total="26" passed="26" failed="0" skipped="0" inconclusive="0">'
            for xml in (
                '<test-run result="Passed" passed="26" failed="0"/>',
                good.replace('total="26"', 'total="27"') + '</test-run>',
                good.replace('skipped="0"', 'skipped="-1"') + '</test-run>',
                good + '<test-suite><failure><message>Teardown failed</message></failure></test-suite></test-run>',
                good + '<test-case result="Failed"/></test-run>',
            ):
                with self.subTest(xml=xml):
                    path.write_text(xml)
                    self.assertFalse(review.unity_report(path, 26))

    def test_unity_review_requires_unique_complete_case_details(self):
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp) / "results.xml"
            header = '<test-run result="Passed" total="2" passed="2" failed="0" skipped="0" inconclusive="0">'
            case = '<test-case id="1" result="Passed"/>'
            for body in ("", case, case * 2, case + '<test-case id="2" result="Skipped"/>'):
                path.write_text(header + body + '</test-run>')
                self.assertFalse(review.unity_report(path, 2))
            path.write_text(header + case + '<test-case id="2" result="Passed"/></test-run>')
            self.assertTrue(review.unity_report(path, 2))

    def test_quick_run_never_closes_final(self):
        with tempfile.TemporaryDirectory() as temp:
            directory = Path(temp)
            (directory / "summary.json").write_text(json.dumps({"version": "0.6.5", "options": {"quick": True}}))
            self.assertEqual(review.review_run(directory, "0.6.5")["status"], "open")

    def test_missing_final_jobs_fail(self):
        with tempfile.TemporaryDirectory() as temp:
            directory = Path(temp)
            (directory / "summary.json").write_text(json.dumps({"version": "0.6.5", "options": {"final": True, "ticks": 1200}, "jobs": []}))
            self.assertEqual(review.review_run(directory, "0.6.5")["status"], "failed")

    def test_manifest_verifies_content_and_extras(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            exe = root / "AgeOfConquest.exe"
            exe.write_bytes(b"synthetic fixture")
            manifest = {"schemaVersion": 1, "version": "0.6.5", "platform": "win-x64",
                        "files": [{"path": exe.name, "size": exe.stat().st_size, "sha256": review.sha256(exe)}]}
            (root / "aoc-build.json").write_text(json.dumps(manifest))
            self.assertEqual(review.review_player(root, "0.6.5")["status"], "passed")
            (root / "extra.txt").write_text("extra")
            self.assertEqual(review.review_player(root, "0.6.5")["status"], "failed")
            (root / "extra.txt").unlink()
            exe.write_bytes(b"changed")
            self.assertEqual(review.review_player(root, "0.6.5")["status"], "failed")


if __name__ == "__main__":
    unittest.main()
