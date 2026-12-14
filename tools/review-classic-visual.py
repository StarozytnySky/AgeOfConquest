#!/usr/bin/env python3
"""Review current Classic visual evidence without automatically certifying original-game parity."""
import argparse
import csv
import hashlib
import importlib.util
import json
import math
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
MATRIX = ROOT / "docs/ck/CK-0.6.7.16_VISUAL_MATRIX.json"
COUNTS = (5000, 10000, 20000)
REFERENCE = "Celtic Kings: Rage of War"


def sibling(name):
    """Load an existing project tool without requiring package installation."""
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(name + ".py"))
    module = importlib.util.module_from_spec(spec)
    sys.modules[spec.name] = module
    spec.loader.exec_module(module)
    return module


_review = sibling("review-classic-acceptance")
_pair = sibling("record-classic-visual-pair")


def load(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def evidence_file(root, value):
    """Accept only nonempty regular evidence files inside the evidence directory."""
    if not isinstance(value, str) or not _review.safe_relative(value):
        raise ValueError("Expected a portable relative evidence path")
    path = root / value
    if not path.resolve().is_relative_to(root) or not path.is_file() or path.stat().st_size == 0:
        raise ValueError("Missing or external evidence: " + value)
    return path


def file_record(root, name):
    return {"path": name, "sha256": _review.sha256(evidence_file(root, name))}


def pair_record(root, case, observation, version):
    """Decode both PNGs and compare declared identity and measured geometry."""
    paths = observation.get("pair")
    keys = ("referenceJson", "referencePng", "candidateJson", "candidatePng")
    if not isinstance(paths, dict) or set(paths) != set(keys):
        raise ValueError("Both original and candidate PNG/JSON pairs are required")
    files = [evidence_file(root, paths[key]) for key in keys]
    if len(set(f.resolve() for f in files)) != 4:
        raise ValueError("Original and candidate evidence files must be separate")
    if _review.sha256(files[1]) == _review.sha256(files[3]):
        raise ValueError("Original and candidate screenshots contain identical file bytes; provide independent captures")
    ref, cand = load(files[0]), load(files[2])
    if not isinstance(ref, dict) or not isinstance(cand, dict) or not isinstance(cand.get("presentation"), dict):
        raise ValueError("Expected original and F8 capture objects")
    if cand.get("schema") != 4:
        raise ValueError("Current F8 schema-4 capture is required")
    if case.get("mapId") and (cand.get("mapKind") != "authored" or
            cand.get("nativeMapId") != case["mapId"] or ref.get("nativeMapId") != case["mapId"]):
        raise ValueError("Authored map identity mismatch")
    if case.get("cameraMode") and cand.get("cameraMode") != case["cameraMode"]:
        raise ValueError("Unexpected camera mode")
    if case.get("season") and (str(ref.get("season", "")).lower() != case["season"] or
            str((cand.get("presentation") or {}).get("season", "")).lower() != case["season"]):
        raise ValueError("Reference/candidate season mismatch")
    scenario_profile = None
    if case.get("mapId"):
        count = cand.get("computerOnlyPreviewCount")
        if type(count) is not int or not 0 <= count <= 8:
            raise ValueError("Current F8 computer-only preview count is required")
        expected = case.get("expectedComputerOnlyPreviewCount")
        if expected is not None and count != expected:
            raise ValueError("Computer-only preview participant count differs from the map admission profile")
        flags = ("experimentalGatePanels", "experimentalBuildingAccess", "experimentalWaterPorts",
                 "experimentalTeamGrouping", "experimentalMixedHomes", "experimentalUnmappedLandmark")
        if any(type(cand.get(flag)) is not bool for flag in flags):
            raise ValueError("Current F8 scenario preview flags are required")
        scenario_profile = {"admissionProfile": case.get("admissionProfile"),
                            "computerOnlyPreviewCount": count,
                            "enabledPreviewFlags": [flag for flag in flags if cand[flag]]}
    # Existing geometry recorder validates original reference, candidate version and matched dimensions.
    geometry = _pair.record(*files, version, case["title"])
    if case["id"] == "CAM-TACTICAL" and "ground_horizontal_span_per_world_unit_fraction" not in geometry["measurements"]:
        raise ValueError("An independently measured world span is required for tactical scale evidence")
    images = sibling("compare-ck-images")
    first, second = images.load_png(files[1]), images.load_png(files[3])
    for path in (files[1], files[3]):
        with images.Image.open(path) as image:
            image.verify()
    if first.size != second.size or list(first.size) != geometry["resolution"]:
        raise ValueError("Decoded screenshot dimensions differ")
    # These are descriptive statistics only, not a threshold or automatic match.
    pixels, _ = images.compare(first, second)
    return {"files": {key: file_record(root, paths[key]) for key in keys},
            "measurements": geometry["measurements"], "pixels": pixels,
            "scenarioProfile": scenario_profile,
            "identicalImages": _review.sha256(files[1]) == _review.sha256(files[3])}


def template(version):
    matrix = load(MATRIX)
    return {"schema": 1, "version": version, "reference": REFERENCE,
            "observations": [{"id": case["id"], "status": case["initialStatus"],
                              "environment": "", "steps": "", "expected": "", "actual": "",
                              "pair": {}, "recordings": {}, "files": []}
                             for case in matrix["cases"]]}


def review_observations(draft, root, version):
    """Validate identities and completeness, never turn an observation into a parity certificate."""
    if draft.get("schema") != 1 or draft.get("version") != version or draft.get("reference") != REFERENCE:
        raise ValueError("Evidence schema, version or original-game identity mismatch")
    cases = load(MATRIX)["cases"]
    rows = draft["observations"]
    lookup = {row["id"]: row for row in rows}
    if len(lookup) != len(rows) or set(lookup) != {case["id"] for case in cases}:
        raise ValueError("Missing, duplicate or unexpected matrix case IDs")
    results = []
    for case in cases:
        row = lookup[case["id"]]
        result = {"id": case["id"], "gate": case["gate"], "title": case["title"],
                  "status": row.get("status"), "blocker": case.get("blocker", ""),
                  "admissionProfile": case.get("admissionProfile")}
        try:
            status = result["status"]
            if status not in ("not-run", "blocked", "observed-match", "observed-difference"):
                raise ValueError("Unknown observation status")
            if status in ("observed-match", "observed-difference"):
                if not all(isinstance(row.get(k), str) and row[k].strip()
                           for k in ("environment", "steps", "expected", "actual")):
                    raise ValueError("Complete environment, steps, expected and actual observations required")
                if case["kind"].startswith("pair"):
                    result["pair"] = pair_record(root, case, row, version)
                if case["kind"] == "pair-motion":
                    clips = row.get("recordings", {})
                    if not isinstance(clips, dict) or set(clips) != {"reference", "candidate"}:
                        raise ValueError("Separate original and candidate motion recordings required")
                    if evidence_file(root, clips["reference"]).resolve() == evidence_file(root, clips["candidate"]).resolve():
                        raise ValueError("Motion recordings must be separate")
                    result["recordings"] = {key: file_record(root, value) for key, value in clips.items()}
                    if result["recordings"]["reference"]["sha256"] == result["recordings"]["candidate"]["sha256"]:
                        raise ValueError("Original and candidate recordings contain identical file bytes")
                files = row.get("files", [])
                if not isinstance(files, list) or case["kind"] == "runtime" and not files:
                    raise ValueError("Runtime logs or supporting evidence required")
                result["files"] = [file_record(root, name) for name in files]
                # Preserve manual observations alongside the evidence hashes.
                result.update({k: row[k] for k in ("environment", "steps", "expected", "actual")})
        except (OSError, ValueError, KeyError, TypeError, ImportError, SyntaxError) as exc:
            result.update(status="invalid", error=str(exc))
        results.append(result)
    return results


def number(row, field, integer=False):
    """Reject missing, negative and nonfinite measurement values."""
    value = int(row[field]) if integer else float(row[field])
    if value < 0 or not math.isfinite(value):
        raise ValueError("Invalid benchmark value: " + field)
    return value


def statistics(values):
    values = sorted(values)
    if not values:
        return None
    return {"samples": len(values), "mean": sum(values)/len(values),
            "p95": values[math.ceil(.95*len(values))-1],
            "p99": values[math.ceil(.99*len(values))-1], "max": values[-1]}


def review_render(path, version):
    """Read the actual full-render fixture CSV and its new metadata, not nominal unit counts."""
    data = load(path)
    if not isinstance(data, dict):
        raise ValueError("Expected benchmark metadata object")
    if (data.get("schema") != 2 or data.get("gameVersion") != version or
            type(data.get("editor")) is not bool or data.get("cameraMode") != "tactical"):
        raise ValueError("Current tactical benchmark metadata required")
    count = data["requestedUnits"]
    if type(count) is not int or count not in (*COUNTS, 50000):
        raise ValueError("Unsupported requested workload")
    csv_path = path.with_suffix(".csv")
    if _review.sha256(csv_path) != data.get("csvSha256"):
        raise ValueError("CSV does not match its metadata")
    with csv_path.open(encoding="utf-8-sig", newline="") as stream:
        rows = list(csv.DictReader(stream))
    if len(rows) != 300 or data.get("sampleCount") != len(rows):
        raise ValueError("Exactly 300 actual fixture samples are required")
    fields = ("tick", "alive", "submitted_sprites", "local_sprites", "local_shadows",
              "pending_atlases", "failed_atlases", "width", "height", "managed_bytes",
              "total_unity_allocated_bytes", "unit_atlas_bytes", "shadow_atlas_bytes",
              "directional_wall_atlas_bytes", "service_atlas_bytes", "dropped_arrow_visuals",
              "dropped_world_effects", "world_effect_sprites", "world_effect_events",
              "corpse_sprites", "dropped_unit_casualties")
    integers = {key: [number(row, key, True) for row in rows] for key in fields}
    times = {key: [number(row, key) for row in rows] for key in
             ("frame_ms", "sprite_cpu_ms", "upload_cpu_ms", "device_cpu_ms", "device_gpu_ms")}
    if min(times["frame_ms"]) <= 0 or min(integers["width"]) <= 0 or min(integers["height"]) <= 0:
        raise ValueError("Invalid frame times or viewport")
    issues = []
    if any(b < a for a, b in zip(integers["tick"], integers["tick"][1:])) or integers["tick"][-1] <= integers["tick"][0]:
        issues.append("Simulation did not advance monotonically")
    if min(integers["alive"]) < count:
        issues.append("Requested living population was not sustained throughout the sample")
    if max(integers["failed_atlases"]) or max(integers["pending_atlases"]) or data.get("stableWarmupFrames", 0) < 30:
        issues.append("Atlas warmup or streaming is incomplete")
    if data.get("fog") is not True or data.get("infrastructure") is not True or data.get("localArtRequested") is not True:
        issues.append("Required fog, infrastructure or local-art workload not enabled")
    if max(integers["submitted_sprites"]) == 0 or max(integers["local_sprites"]) == 0:
        issues.append("No actual local unit sprites submitted")
    elif min(integers["submitted_sprites"]) == 0 or min(integers["local_sprites"]) == 0:
        issues.append("Local unit sprite submission missing in some sampled frames")
    if any(local > submitted for local, submitted in zip(integers["local_sprites"], integers["submitted_sprites"])):
        issues.append("Local unit sprite count exceeds total submitted sprites")
    if len(set(zip(integers["width"], integers["height"]))) != 1:
        issues.append("Viewport changed during sampling")
    for key in ("dropped_arrow_visuals", "dropped_world_effects", "dropped_unit_casualties"):
        if max(integers[key]):
            issues.append(key + " is nonzero; explain overflow before acceptance")
    for key in ("device_cpu_ms", "device_gpu_ms"):
        available = sum(value > 0 for value in times[key])
        if available == 0:
            issues.append(key + " unavailable")
        elif available != len(rows):
            issues.append(f"{key} incomplete ({available}/{len(rows)} positive samples)")
    return {"status": "observed-issues" if issues else "measurements-recorded",
            "requestedUnits": count, "editor": data["editor"],
            "resolution": [integers["width"][0], integers["height"][0]],
            "minimumAlive": min(integers["alive"]), "maximumAlive": max(integers["alive"]),
            "tickRange": [integers["tick"][0], integers["tick"][-1]],
            "maxima": {key: max(value) for key, value in integers.items()},
            "timings": {key: statistics([v for v in values if v > 0] if key.startswith("device_") else values)
                        for key, values in times.items()},
            "metadataSha256": _review.sha256(path), "csvSha256": data["csvSha256"],
            "hardware": {key: data.get(key) for key in ("cpu", "gpu", "graphicsApi", "unityVersion",
                                                        "operatingSystem", "graphicsMemoryMB", "vSync", "targetFrameRate")},
            "issues": issues,
            "limit": "Tactical 300-frame fixture only; not a long soak, dense-fight or strategic-switch certification."}


def benchmark_coverage(results):
    """Keep editor and standalone player evidence separate."""
    return [{"editor": editor, "requestedUnits": count,
             "status": "recorded" if any(r.get("editor") is editor and r.get("requestedUnits") == count and
                      r.get("status") == "measurements-recorded" for r in results)
                       else "issues" if any(r.get("editor") is editor and r.get("requestedUnits") == count
                                            for r in results) else "not-run"}
            for editor in (True, False) for count in COUNTS]


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True, help="New draft or report JSON")
    parser.add_argument("--evidence", type=Path, help="Filled draft created by this tool")
    parser.add_argument("--run", type=Path, help="Current standard --final runner directory")
    parser.add_argument("--archive", type=Path, help="Current source release ZIP")
    parser.add_argument("--player", type=Path, help="Current Windows build directory")
    parser.add_argument("--benchmark", type=Path, action="append", default=[], help="New benchmark JSON sidecar; repeat")
    args = parser.parse_args(argv)
    version = (ROOT / "VERSION").read_text(encoding="utf-8").strip()
    if args.evidence:
        draft = load(args.evidence)
        root = args.evidence.resolve().parent
    else:
        draft, root = template(version), args.output.resolve().parent
    # Paths in observations remain relative to the draft directory, not the output path.
    cases = review_observations(draft, root, version)
    benchmarks = [_review.checked(review_render, path, version) for path in args.benchmark]
    automated = {key: _review.checked(func, value, version) if value else {"status": "not-run"}
                 for key, func, value in (("finalRun", _review.review_run, args.run),
                                          ("sourceArchive", _review.review_archive, args.archive),
                                          ("playerManifest", _review.review_player, args.player))}
    if args.run and args.player and automated["playerManifest"]["status"] == "passed":
        try:
            if _review.sha256(args.run / "aoc-build.json") != _review.sha256(args.player / "aoc-build.json"):
                automated["playerManifest"] = {"status": "failed", "reason": "Player differs from selected run"}
        except OSError as exc:
            automated["playerManifest"] = {"status": "failed", "reason": str(exc)}
    report = {**draft, "evidenceRoot": str(root), "automated": automated, "reviewedCases": cases,
              "renderBenchmarks": benchmarks, "renderCoverage": benchmark_coverage(benchmarks),
              "visualAcceptance": "open",
              "limit": "Evidence completeness and descriptive measurements only. Original-game parity requires independent runtime observation and owner review."}
    if args.evidence and args.output.resolve().parent != root:
        parser.error("Keep the reviewed report beside the evidence draft")
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("x", encoding="utf-8") as stream:
        json.dump(report, stream, indent=2, ensure_ascii=False, allow_nan=False)
    print(f"Visual acceptance OPEN: {len(cases)} cases, {sum(c['status']=='observed-match' for c in cases)} recorded matches")
    print(f"Report: {args.output}")
    return int(any(c["status"] == "invalid" for c in cases) or
               any(r["status"] in ("failed", "observed-issues") for r in benchmarks) or
               any(r["status"] == "failed" for r in automated.values()))


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, ValueError, KeyError, TypeError) as exc:
        print(f"Visual review failed: {exc}", file=sys.stderr)
        raise SystemExit(1)
