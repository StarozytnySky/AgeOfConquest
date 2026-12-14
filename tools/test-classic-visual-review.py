"""Offline acceptance evidence regression tests, using synthetic data only."""
import csv
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest

from PIL import Image

spec = importlib.util.spec_from_file_location("visual_review", Path(__file__).with_name("review-classic-visual.py"))
review = importlib.util.module_from_spec(spec)
spec.loader.exec_module(review)
VERSION = (review.ROOT / "VERSION").read_text().strip()


class VisualReviewTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)

    def json(self, name, data):
        path = self.root / name
        path.write_text(json.dumps(data), encoding="utf-8")
        return path

    def pair(self, case):
        geometry = {"width": 64, "height": 48, "cameraMode": case.get("cameraMode", "tactical"),
                    "axisX": {"x": 4, "y": 0}, "axisZ": {"x": 0, "y": 3},
                    "topBarPixels": 5, "bottomBarPixels": 5}
        ref = {**geometry, "reference": review.REFERENCE, "nativeMapId": case.get("mapId"),
               "season": case.get("season", "spring")}
        cand = {**geometry, "version": VERSION, "schema": 4, "mapKind": "authored",
                "nativeMapId": case.get("mapId"), "presentation": {"season": case.get("season", "spring").title()},
                "computerOnlyPreviewCount": case.get("expectedComputerOnlyPreviewCount") or 0,
                **dict.fromkeys(("experimentalGatePanels", "experimentalBuildingAccess", "experimentalWaterPorts",
                                 "experimentalTeamGrouping", "experimentalMixedHomes", "experimentalUnmappedLandmark"), False)}
        self.json("ref.json", ref)
        self.json("cand.json", cand)
        Image.new("RGB", (64, 48), "red").save(self.root / "ref.png")
        Image.new("RGB", (64, 48), "blue").save(self.root / "cand.png")
        return {"pair": {"referenceJson": "ref.json", "referencePng": "ref.png",
                         "candidateJson": "cand.json", "candidatePng": "cand.png"}}

    def benchmark(self, **overrides):
        fields = ("tick", "alive", "submitted_sprites", "local_sprites", "local_shadows",
                  "pending_atlases", "failed_atlases", "width", "height", "managed_bytes",
                  "total_unity_allocated_bytes", "unit_atlas_bytes", "shadow_atlas_bytes",
                  "directional_wall_atlas_bytes", "service_atlas_bytes", "dropped_arrow_visuals",
                  "dropped_world_effects", "world_effect_sprites", "world_effect_events",
                  "corpse_sprites", "dropped_unit_casualties",
                  "frame_ms", "sprite_cpu_ms", "upload_cpu_ms", "device_cpu_ms", "device_gpu_ms")
        csv_path = self.root / "bench.csv"
        with csv_path.open("w", newline="", encoding="utf-8") as stream:
            writer = csv.DictWriter(stream, fieldnames=fields)
            writer.writeheader()
            for i in range(300):
                writer.writerow({**dict.fromkeys(fields, 0), "tick": i, "alive": 20000,
                                 "submitted_sprites": 1234, "local_sprites": 1234,
                                 "width": 1920, "height": 1080, "frame_ms": 16.7,
                                 "device_cpu_ms": 12, "device_gpu_ms": 9, **overrides})
        return self.json("bench.json", {"schema": 2, "gameVersion": VERSION,
                         "cameraMode": "tactical", "editor": True, "requestedUnits": 20000,
                         "sampleCount": 300, "stableWarmupFrames": 30, "fog": True,
                         "infrastructure": True, "localArtRequested": True,
                         "csvSha256": review._review.sha256(csv_path)})

    def test_matrix_has_all_authored_maps_and_no_matches(self):
        matrix = review.load(review.MATRIX)["cases"]
        maps = [case for case in matrix if case.get("mapId")]
        self.assertEqual(len(maps), 22)
        self.assertEqual(len({case["mapId"] for case in maps}), 22)
        self.assertEqual(sum(case["initialStatus"] == "blocked" for case in maps), 8)
        self.assertEqual(sum(case["admissionProfile"] == "strict-candidate" for case in maps), 8)
        self.assertEqual(sum(case["admissionProfile"] == "experimental-candidate" for case in maps), 6)
        strict = review.load(review.ROOT / "native-admission-review.json")["maps"]
        experimental = review.load(review.ROOT / "docs/ck/CK-0.6.7.16.17_NATIVE_SCENARIO_EVIDENCE.json")["maps"]
        by_id = {row["sha256"][:24]: row for row in strict}
        by_name = {row["name"]: row for row in experimental}
        for case in maps:
            source = by_id[case["mapId"]]
            opt_in = by_name[source["name"]]
            expected = ("strict-candidate" if source["compatible_metadata"] else
                        "experimental-candidate" if opt_in["compatible"] else "blocked")
            self.assertEqual(case["admissionProfile"], expected)
            self.assertEqual(case["expectedComputerOnlyPreviewCount"],
                             len(opt_in["computer_slots"]) if opt_in["compatible"] else None)
        results = review.review_observations(review.template(VERSION), self.root, VERSION)
        self.assertEqual(len(results), 45)
        self.assertTrue(all(row["status"] in ("not-run", "blocked") for row in results))

    def test_duplicate_and_wrong_version_rejected(self):
        draft = review.template(VERSION)
        draft["observations"].append(draft["observations"][0])
        with self.assertRaises(ValueError):
            review.review_observations(draft, self.root, VERSION)
        with self.assertRaises(ValueError):
            review.review_observations(review.template("old"), self.root, VERSION)

    def test_current_pair_checks_pixels_and_geometry(self):
        case = review.load(review.MATRIX)["cases"][0]
        record = review.pair_record(self.root, case, self.pair(case), VERSION)
        self.assertEqual(record["pixels"]["exactPixelFraction"], 0)
        self.assertFalse(record["identicalImages"])
        self.assertEqual(record["measurements"]["axis_length_ratio"]["difference"], 0)

    def test_wrong_map_id_or_season_rejected(self):
        case = review.load(review.MATRIX)["cases"][0]
        row = self.pair(case)
        path = self.root / "cand.json"
        original = review.load(path)
        for changes in ({"nativeMapId": "wrong"}, {"presentation": {"season": "Winter"}},
                        {"schema": 3}, {"version": "old"}, {"mapKind": "generated"}):
            self.json("cand.json", {**original, **changes})
            with self.assertRaises(ValueError):
                review.pair_record(self.root, case, row, VERSION)

    def test_experimental_capture_reports_actual_scenario_profile(self):
        case = next(c for c in review.load(review.MATRIX)["cases"]
                    if c.get("expectedComputerOnlyPreviewCount") == 1)
        row = self.pair(case)
        original = review.load(self.root / "cand.json")
        self.json("cand.json", {**original, "experimentalTeamGrouping": True})
        profile = review.pair_record(self.root, case, row, VERSION)["scenarioProfile"]
        self.assertEqual(profile["computerOnlyPreviewCount"], 1)
        self.assertEqual(profile["enabledPreviewFlags"], ["experimentalTeamGrouping"])
        for change in ({"computerOnlyPreviewCount": 0}, {"computerOnlyPreviewCount": True},
                       {"experimentalTeamGrouping": "true"}):
            self.json("cand.json", {**original, **change})
            with self.assertRaises(ValueError):
                review.pair_record(self.root, case, row, VERSION)
        del original["computerOnlyPreviewCount"]
        self.json("cand.json", original)
        with self.assertRaises(ValueError):
            review.pair_record(self.root, case, row, VERSION)

    def test_truncated_png_rejected(self):
        case = review.load(review.MATRIX)["cases"][0]
        row = self.pair(case)
        path = self.root / "cand.png"
        path.write_bytes(path.read_bytes()[:24])
        with self.assertRaises((OSError, ValueError, SyntaxError)):
            review.pair_record(self.root, case, row, VERSION)

    def test_evidence_paths_and_same_file_rejected(self):
        case = review.load(review.MATRIX)["cases"][0]
        row = self.pair(case)
        for path in ("../outside.png", "C:/outside.png", "ref.png"):
            row["pair"]["candidatePng"] = path
            with self.assertRaises(ValueError):
                review.pair_record(self.root, case, row, VERSION)

    def test_motion_needs_two_recordings(self):
        case = next(c for c in review.load(review.MATRIX)["cases"] if c["kind"] == "pair-motion")
        draft = review.template(VERSION)
        row = next(r for r in draft["observations"] if r["id"] == case["id"])
        row.update(**self.pair(case), status="observed-match", environment="fixture", steps="steps",
                   expected="expected", actual="actual")
        results = review.review_observations(draft, self.root, VERSION)
        self.assertEqual(next(r for r in results if r["id"] == case["id"])["status"], "invalid")
        for name in ("original.mp4", "candidate.mp4"):
            (self.root / name).write_bytes(b"synthetic content, not a decoded recording")
        row["recordings"] = {"reference": "original.mp4", "candidate": "candidate.mp4"}
        results = review.review_observations(draft, self.root, VERSION)
        self.assertEqual(next(r for r in results if r["id"] == case["id"])["status"], "invalid")
        (self.root / "candidate.mp4").write_bytes(b"distinct synthetic candidate")
        results = review.review_observations(draft, self.root, VERSION)
        self.assertEqual(next(r for r in results if r["id"] == case["id"])["status"], "observed-match")

    def test_tactical_scale_requires_independent_distance(self):
        case = next(c for c in review.load(review.MATRIX)["cases"] if c["id"] == "CAM-TACTICAL")
        row = self.pair(case)
        with self.assertRaises(ValueError):
            review.pair_record(self.root, case, row, VERSION)
        for name in ("ref.json", "cand.json"):
            self.json(name, {**review.load(self.root / name), "groundAxisWorldDistance": 1})
        result = review.pair_record(self.root, case, row, VERSION)
        self.assertIn("ground_horizontal_span_per_world_unit_fraction", result["measurements"])

    def test_unknown_world_distance_not_used(self):
        data = {"height": 100, "axisX": {"x": 10, "y": 0}, "axisZ": {"x": 0, "y": 7},
                "topBarPixels": 0, "bottomBarPixels": 0,
                "groundAxisWorldDistance": 0, "hasGroundAxisWorldDistance": False}
        result = review._pair._compare.metrics(data)
        self.assertNotIn("ground_horizontal_span_per_world_unit_fraction", result)

    def test_benchmark_actual_population_and_editor_coverage(self):
        result = review.review_render(self.benchmark(), VERSION)
        self.assertEqual(result["status"], "measurements-recorded")
        self.assertEqual(result["minimumAlive"], 20000)
        self.assertEqual(result["timings"]["device_gpu_ms"]["p99"], 9)
        coverage = review.benchmark_coverage([result])
        self.assertEqual(sum(row["status"] == "recorded" for row in coverage), 1)
        self.assertTrue(all(row["status"] == "not-run" for row in coverage if not row["editor"]))

    def test_benchmark_insufficient_population_overflow_and_missing_gpu(self):
        result = review.review_render(self.benchmark(alive=19999, dropped_world_effects=1, device_gpu_ms=0), VERSION)
        self.assertEqual(result["status"], "observed-issues")
        self.assertIsNone(result["timings"]["device_gpu_ms"])
        self.assertEqual(len(result["issues"]), 3)

    def test_benchmark_casualty_overflow_is_reported(self):
        result = review.review_render(self.benchmark(corpse_sprites=7, dropped_unit_casualties=2), VERSION)
        self.assertEqual(result["status"], "observed-issues")
        self.assertEqual(result["maxima"]["corpse_sprites"], 7)
        self.assertEqual(result["maxima"]["dropped_unit_casualties"], 2)
        self.assertTrue(any("dropped_unit_casualties" in issue for issue in result["issues"]))

    def test_benchmark_legacy_schema_rejected(self):
        path = self.benchmark()
        data = review.load(path)
        data["schema"] = 1
        self.json(path.name, data)
        with self.assertRaisesRegex(ValueError, "Current tactical benchmark"):
            review.review_render(path, VERSION)

    def test_benchmark_hash_and_version_rejected(self):
        path = self.benchmark()
        with self.assertRaises(ValueError):
            review.review_render(path, "old")
        with (self.root / "bench.csv").open("a") as stream:
            stream.write("extra")
        with self.assertRaises(ValueError):
            review.review_render(path, VERSION)

    def test_identical_copied_screenshot_rejected(self):
        case = review.load(review.MATRIX)["cases"][0]
        row = self.pair(case)
        (self.root / "cand.png").write_bytes((self.root / "ref.png").read_bytes())
        with self.assertRaisesRegex(ValueError, "identical file bytes"):
            review.pair_record(self.root, case, row, VERSION)

    def test_benchmark_incomplete_samples_and_impossible_sprite_count(self):
        path = self.benchmark(local_sprites=1235)
        csv_path = path.with_suffix(".csv")
        with csv_path.open(newline="") as stream:
            reader = csv.DictReader(stream)
            fields, rows = reader.fieldnames, list(reader)
        rows[0]["device_gpu_ms"] = "0"
        rows[1]["local_sprites"] = "0"
        with csv_path.open("w", newline="") as stream:
            writer = csv.DictWriter(stream, fieldnames=fields)
            writer.writeheader()
            writer.writerows(rows)
        data = review.load(path)
        data["csvSha256"] = review._review.sha256(csv_path)
        self.json(path.name, data)
        result = review.review_render(path, VERSION)
        self.assertEqual(result["status"], "observed-issues")
        self.assertEqual(len(result["issues"]), 3)
        self.assertEqual(result["timings"]["device_gpu_ms"]["samples"], 299)

    def test_benchmark_nonfinite_time_rejected(self):
        with self.assertRaises(ValueError):
            review.review_render(self.benchmark(frame_ms="nan"), VERSION)


if __name__ == "__main__":
    unittest.main()
