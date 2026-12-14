#!/usr/bin/env python3
"""Generate a conservative, evidence-based Classic acceptance review."""
import argparse
from collections import Counter
import hashlib
import importlib.util
import stat
import json
from pathlib import Path, PurePosixPath
import time
import xml.etree.ElementTree as ET
import zipfile

ROOT = Path(__file__).resolve().parents[1]
LEDGER = ROOT / "docs/ck/CK-13_14_COMMAND_AUDIT.json"
REFERENCE = "Celtic Kings: Rage of War"
_runner_spec = importlib.util.spec_from_file_location("acceptance_runner", Path(__file__).with_name("run-classic-acceptance.py"))
_runner = importlib.util.module_from_spec(_runner_spec)
_runner_spec.loader.exec_module(_runner)
# The project owner deferred Adventure on 2026-12-12. Ordinals are pinned to COMMANDS.XML.
DEFERRED_COMMANDS = {6: "Adventure inn transportation UI (party travel)",
                     9: "Adventure party travel to an open inn"}
SCOPE_DECISIONS = {
    "Adventure": {"decision": "deferred", "rationale": "Optional campaign add-on after Classic; party-only transportation excluded.",
                  "approvedBy": "Project owner (2026-12-12)"},
}
SOURCE_HASH = "ed62dd6faea1d3d3a45297122a6d6992f936caf3828193f57d043412cc1eebbd"
EXCLUDED = {"library", "temp", "obj", "bin", "logs", "usersettings", "builds",
            "testresults", ".git", ".idea", ".vs", "__pycache__", "localclassicart", "localclassicart.meta"}
RAW_EXTENSIONS = {".pak", ".hmm", ".mmp", ".vs", ".rar", ".7z", ".exe", ".dll", ".pyc"}


def load(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def ledger_cases(ledger, root):
    """Validate the pinned source inventory and generate manual comparison cases."""
    if ledger["reference"] != REFERENCE or ledger["command_sha256"] != SOURCE_HASH:
        raise ValueError("Unexpected Classic reference identity")
    commands = ledger["commands"]
    if sorted(row["index"] for row in commands) != list(range(150)):
        raise ValueError("Command ledger does not cover 150 unique original ordinals")
    allowed = {"partial", "missing", "unresolved", "scenario"}
    counts = Counter(row["status"] for row in commands)
    if set(counts) - allowed or dict((key, counts[key]) for key in allowed) != ledger["counts"]:
        raise ValueError("Command classification totals do not match ledger")
    cases = []
    for row in sorted(commands, key=lambda row: row["index"]):
        if (row["index"] in DEFERRED_COMMANDS) != (row["status"] == "scenario"):
            raise ValueError(f"Unexpected campaign scope classification for {row['index']}")
        source = row["representative_source"]
        if row["status"] == "partial" and (not source or not (root / source).is_file()):
            raise ValueError(f"Missing representative implementation for {row['index']}")
        cases.append({
            "id": f"CMD-{row['index']:03d}", "name": row["name"], "objects": row["objects"],
            "area": row["area"], "implementation": row["status"], "source": source,
            "referenceScripts": row["script_references"], "status": "open",
            "scope": "adventure-deferred" if row["index"] in DEFERRED_COMMANDS else "classic-required",
            "scopeReason": DEFERRED_COMMANDS.get(row["index"], ""),
            "originalObservation": "", "expectedBehavior": "", "actualBehavior": "",
            "reproductionSteps": "", "gameVersion": "", "environment": "",
            "evidencePaths": [], "intentionalDifference": ""
        })
    return cases


def gameplay_progress(cases):
    """Count coverage and evidence separately; deferred cases never imply a verified match."""
    required = [row for row in cases if row["scope"] == "classic-required"]
    deferred = [row for row in cases if row["scope"] == "adventure-deferred"]
    implementation = dict(Counter(row["implementation"] for row in required))
    observations = dict(Counter(row["status"] for row in required))
    pending = [row["id"] for row in required if row["implementation"] != "partial" or row["status"] != "observed-match"]
    areas = {}
    for area in sorted({row["area"] for row in required}):
        rows = [row for row in required if row["area"] == area]
        areas[area] = {"required": len(rows),
                       "implementation": dict(Counter(row["implementation"] for row in rows)),
                       "pending": [row["id"] for row in rows if row["id"] in pending]}
    return {"required": len(required), "deferred": len(deferred),
            "implementation": implementation, "observations": observations, "areas": areas,
            "pending": pending, "status": "open" if pending else "observations-recorded",
            "limit": "Observations are not an automatic parity certification."}


def safe_relative(name):
    """Reject absolute, traversal and Windows-drive paths in portable manifests."""
    path = PurePosixPath(name)
    return bool(name and "\\" not in name and ":" not in name and not path.is_absolute()
                and all(part not in ("", ".", "..") for part in name.split("/")))


def forbidden_source(name):
    """Detect known local art/cache paths and raw proprietary/container formats."""
    if not safe_relative(name):
        return True
    path = PurePosixPath(name.lower())
    return bool(set(path.parts) & EXCLUDED or path.suffix in RAW_EXTENSIONS)


def review_archive(path, version):
    """Check source ZIP paths and required entry points, not asset license provenance."""
    with zipfile.ZipFile(path) as archive:
        files = [entry.filename for entry in archive.infolist() if not entry.is_dir()]
        directories = [entry.filename.rstrip("/") for entry in archive.infolist() if entry.is_dir()]
        denied = sorted(name for name in files + directories if forbidden_source(name))
        duplicates = len({name.casefold() for name in files + directories}) != len(files + directories)
        denied.extend(entry.filename for entry in archive.infolist() if stat.S_ISLNK(entry.external_attr >> 16))
        required = {"VERSION", "Assets/Game/Simulation/Match.cs", "Packages/manifest.json",
                    "ProjectSettings/ProjectVersion.txt", "Developer/AgeOfConquest.Dev.sln",
                    "Launcher/AgeOfConquest.Launcher.sln"}
        missing = sorted(required - set(files))
        version_match = "VERSION" in files and archive.read("VERSION").decode("utf-8-sig").strip() == version
        corrupt = archive.testzip()
    passed = not denied and not duplicates and not missing and version_match and corrupt is None
    return {"status": "passed" if passed else "failed", "files": len(files), "forbidden": denied,
            "duplicatePaths": duplicates, "missing": missing, "versionMatches": version_match,
            "corruptEntry": corrupt, "limit": "Known-path/format check only; not a legal provenance audit or clean startup test."}


def unity_report(path, minimum):
    """Require a fresh runner XML with sufficient passing tests and zero failures."""
    try:
        report = ET.parse(path).getroot()
        counts = {key: int(report.attrib[key]) for key in ("total", "passed", "failed", "skipped", "inconclusive")}
        return (report.tag == "test-run" and report.attrib.get("result") == "Passed"
                and all(value >= 0 for value in counts.values())
                and counts["passed"] >= minimum and counts["failed"] == 0
                and counts["total"] == sum(counts[key] for key in ("passed", "failed", "skipped", "inconclusive"))
                and not any(case.get("result") == "Failed" for case in report.iter("test-case"))
                and not any(suite.find("failure") is not None for suite in report.iter("test-suite")))
    except (OSError, ValueError, KeyError, ET.ParseError):
        return False


def benchmark_passes(data, count, ticks, mode, players, workload):
    """Recheck workload identity and mandatory benchmark measurements."""
    return (data.get("Passed") is True and data.get("Completed") is True
            and data.get("Mode") == mode and data.get("Players") == players
            and data.get("Workload") == workload and data.get("RequestedUnits") == count
            and data.get("RequestedTicks") == ticks and data.get("ExecutedTicks") == ticks
            and data.get("InfrastructureEnabled") is True and data.get("FogEnabled") is True
            and data.get("InitialActive", -1) >= count and data.get("TickBudget") is True
            and 0 <= data.get("P99Ms", float("inf")) <= 50
            and (mode != "fixed" or (data.get("SustainedPopulation") is True
                and data.get("MinimumActive", -1) >= count and data.get("ReplacementFailures") == 0)))


def review_run(directory, version):
    """Recheck the standard final runner and the identity of its benchmark reports."""
    summary = load(directory / "summary.json")
    options = summary.get("options", {})
    ticks = options.get("ticks", 0)
    if (summary.get("version") != version or options.get("final") is not True
            or options.get("quick") or options.get("tests_only") or not isinstance(ticks, int) or ticks < 1200):
        return {"status": "open", "reason": "A current-version standard --final run is required"}
    rows = summary.get("jobs", [])
    results = {row["name"]: row for row in rows}
    jobs = {"managed-tests", "player-launcher-tests", "unity-tests", "windows-build"}
    fixtures = {}
    for count in (5000, 10000, 20000):
        for mode in ("fixed", "gameplay"):
            fixtures[f"{mode}-{count}-{ticks}"] = (count, ticks, mode, 2, "distributed")
    fixtures[f"repeat-20000-{ticks}"] = (20000, ticks, "gameplay", 2, "distributed")
    for players in (4, 8):
        fixtures[f"fixed-{players}players-20000-{ticks}"] = (20000, ticks, "fixed", players, "distributed")
    for workload in ("battle", "orders", "economy"):
        fixtures[f"{workload}-20000-{ticks}"] = (20000, ticks, "gameplay", 2, workload)
    if options.get("soak"):
        duration = options.get("soak_minutes", 0) * 60 * 20
        fixtures[f"soak-20000-{duration}"] = (20000, duration, "gameplay", 2, "distributed")
    jobs.update(fixtures)
    failed = sorted(name for name in jobs if results.get(name, {}).get("status") != "passed"
                    or results.get(name, {}).get("exitCode") != 0)
    if len(results) != len(rows):
        failed.append("duplicate job names")
    if set(summary.get("plannedJobs", [])) - set(results):
        failed.append("unfinished planned jobs")
    for name, params in fixtures.items():
        try:
            if not benchmark_passes(load(directory / (name + ".json")), *params):
                failed.append(name + " measurement")
        except (OSError, ValueError, KeyError, TypeError):
            failed.append(name + " missing or invalid measurement")
    try:
        if not _runner.matching_observable_state(load(directory / f"gameplay-20000-{ticks}.json"), load(directory / f"repeat-20000-{ticks}.json")):
            failed.append("observable state repeat mismatch")
    except (OSError, ValueError, TypeError):
        failed.append("missing or invalid observable state repeat")
    try:
        build = load(directory / "aoc-build.json")
        if build.get("version") != version or build.get("platform") != "win-x64" or not (directory / "unity-build.log").is_file():
            failed.append("fresh build evidence")
    except (OSError, ValueError, TypeError):
        failed.append("missing build evidence")
    for mode, minimum in _runner.UNITY_TEST_MODES:
        if not unity_report(directory / "unity" / (mode + ".xml"), minimum):
            failed.append(mode + " XML")
    return {"status": "failed" if failed else "passed", "failedChecks": failed,
            "profile": results.get(f"profile-20000-{ticks}", {}).get("status", "missing"),
            "soakMinutes": options.get("soak_minutes") if options.get("soak") else 0,
            "limit": "Managed boundary-population and automated gates only; All faction counts require infrastructure. No GPU or original-game parity claim."}


def sha256(path):
    """Hash a file in bounded chunks."""
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def review_player(directory, version):
    """Verify local Windows player manifest content and detect unexpected files."""
    root = directory.resolve()
    manifest = load(root / "aoc-build.json")
    bad = []
    if manifest.get("schemaVersion") != 1 or manifest.get("version") != version or manifest.get("platform") != "win-x64":
        bad.append("manifest identity")
    declared = set()
    for entry in manifest["files"]:
        name = entry["path"]
        if not safe_relative(name) or name.casefold() in declared:
            bad.append(name)
            continue
        declared.add(name.casefold())
        path = root / name
        if not path.resolve().is_relative_to(root) or not path.is_file() or path.is_symlink():
            bad.append(name)
            continue
        if path.stat().st_size != entry["size"] or sha256(path) != entry["sha256"]:
            bad.append(name)
    if "ageofconquest.exe" not in declared:
        bad.append("AgeOfConquest.exe")
    extras = []
    for path in root.rglob("*"):
        if not path.is_file():
            continue
        rel = path.relative_to(root)
        top = rel.parts[0].lower()
        if top.endswith(("_burstdebuginformation_donotship", "_backupthisfolder_butdontshipitwithyourgame")):
            continue
        if rel.as_posix().casefold() not in declared | {"aoc-build.json"}:
            extras.append(rel.as_posix())
    return {"status": "failed" if bad or extras else "passed", "invalidFiles": bad, "unexpectedFiles": sorted(extras),
            "limit": "Manifest integrity only; inspect clean build, local art exclusion and startup separately."}


def checked(action, *args):
    """Report invalid or missing evidence explicitly rather than passing it."""
    try:
        return action(*args)
    except (OSError, ValueError, KeyError, TypeError, zipfile.BadZipFile) as exc:
        return {"status": "failed", "reason": str(exc)}


def import_manual_evidence(report, path):
    """Preserve current-version observations without trusting supplied gate identities or automated statuses."""
    previous = load(path)
    if previous.get("version") != report["version"] or previous.get("reference") != report["reference"]:
        raise ValueError("Evidence must match the candidate version and original reference")
    root = path.resolve().parent
    errors, pending = [], []
    for group, fields in (("commandCases", ("originalObservation", "expectedBehavior", "actualBehavior", "reproductionSteps", "gameVersion", "environment")),
                          ("manualGates", ("environment", "reproductionSteps", "expected", "actual"))):
        incoming = previous[group]
        lookup = {row["id"]: row for row in incoming}
        if len(lookup) != len(incoming) or set(lookup) != {row["id"] for row in report[group]}:
            raise ValueError(f"Invalid or incomplete {group} identifiers")
        for row in report[group]:
            old = lookup[row["id"]]
            status = old.get("status", "open")
            if status not in ("open", "observed-match", "observed-difference", "blocked"):
                errors.append(row["id"] + ": unsupported status")
                continue
            for key in fields + ("evidencePaths", "intentionalDifference"):
                if key in old and key in row:
                    row[key] = old[key]
            row["status"] = status
            required = row.get("scope") != "adventure-deferred"
            if status in ("open", "blocked"):
                if required:
                    pending.append(row["id"])
                continue
            if status == "observed-difference" and required:
                pending.append(row["id"])
            if status == "observed-match" and row.get("implementation") in ("missing", "unresolved", "scenario"):
                errors.append(row["id"] + ": update the implementation ledger before claiming a match")
            if any(not isinstance(row.get(key), str) or not row[key].strip() for key in fields):
                errors.append(row["id"] + ": incomplete observations")
            if group == "commandCases" and row.get("gameVersion") != report["version"]:
                errors.append(row["id"] + ": candidate version mismatch")
            paths = row.get("evidencePaths")
            if not isinstance(paths, list) or not paths:
                errors.append(row["id"] + ": missing evidence files")
                continue
            hashes = []
            for name in paths:
                if not isinstance(name, str) or not safe_relative(name):
                    errors.append(row["id"] + ": invalid evidence path")
                    continue
                evidence = root / name
                if not evidence.resolve().is_relative_to(root) or not evidence.is_file() or evidence.stat().st_size == 0:
                    errors.append(row["id"] + ": missing or empty evidence " + name)
                    continue
                hashes.append({"path": name, "sha256": sha256(evidence)})
            row["evidenceHashes"] = hashes
    scope = previous.get("scopeDecisions", {})
    if set(scope) != set(report["scopeDecisions"]):
        raise ValueError("Unexpected scope identifiers")
    for key, decision in scope.items():
        pinned = SCOPE_DECISIONS.get(key)
        if pinned and report["scopeDecisions"].get(key) == pinned:
            if decision != pinned:
                errors.append(key + ": conflicts with recorded project-owner scope decision")
            continue
        if decision == "undecided":
            pending.append(key)
        elif not isinstance(decision, dict) or decision.get("decision") not in ("included", "deferred") or not all(isinstance(decision.get(k), str) and decision[k].strip() for k in ("rationale", "approvedBy")):
            errors.append(key + ": explicit rationale and approval required")
        else:
            report["scopeDecisions"][key] = decision
    return {"status": "failed" if errors else "open" if pending else "recorded", "errors": errors, "pending": pending,
            "evidenceRoot": str(root), "limit": "Checks completeness, not authenticity or parity; observed differences remain reviewable."}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--run", type=Path, help="Directory generated by run-classic-acceptance.py --final")
    parser.add_argument("--archive", type=Path, help="Source ZIP without local original art or caches")
    parser.add_argument("--player", type=Path, help="Windows build directory containing aoc-build.json")
    parser.add_argument("--output", type=Path)
    parser.add_argument("--evidence", type=Path, help="Previously filled review JSON; relative evidence paths are resolved beside it")
    args = parser.parse_args()
    version = (ROOT / "VERSION").read_text(encoding="utf-8").strip()
    ledger = load(LEDGER)
    cases = ledger_cases(ledger, ROOT)
    automated = {
        "finalRun": checked(review_run, args.run, version) if args.run else {"status": "open"},
        "sourceArchive": checked(review_archive, args.archive, version) if args.archive else {"status": "open"},
        "playerManifest": checked(review_player, args.player, version) if args.player else {"status": "open"},
    }
    if args.run and args.player and automated["playerManifest"]["status"] == "passed":
        try:
            if sha256(args.run / "aoc-build.json") != sha256(args.player / "aoc-build.json"):
                automated["playerManifest"] = {"status": "failed", "reason": "Player manifest differs from the selected run"}
        except OSError as exc:
            automated["playerManifest"] = {"status": "failed", "reason": str(exc)}
    manual = [
        ("FA-P01", "20k full Unity gameplay including economy, fog, combat and active orders"),
        ("FA-P02", "CPU/GPU frame pacing, memory, resolution, quality and hardware"),
        ("FA-P03", "Long soak, deterministic repeat and restart/cleanup"),
        ("FA-A01", "Paired original combat, economy, diplomacy, terrain and HUD comparison"),
        ("FA-A02", "Clean Rider/Unity startup, original-art-free player, Windows launch and license review"),
        ("FA-A03", "Confirm map editor, save/load and original multiplayer scope; Adventure is deferred"),
    ]
    report = {"version": version, "reference": REFERENCE, "commandCounts": ledger["counts"],
              "automated": automated, "manualGates": [{"id": key, "description": text, "status": "open",
                   "environment": "", "reproductionSteps": "", "expected": "", "actual": "", "evidencePaths": []}
                   for key, text in manual],
              "commandCases": cases, "scopeDecisions": {**{key: "undecided" for key in
                   ("Map editor", "Save/load", "Network multiplayer")}, **SCOPE_DECISIONS},
              "finalClassicAcceptance": "open",
              "note": "Manual evidence can be imported and checked for completeness; this never certifies parity or approves scope automatically."}
    if args.evidence:
        report["manualEvidenceValidation"] = checked(import_manual_evidence, report, args.evidence)
    report["gameplayProgress"] = gameplay_progress(cases)
    if report.get("manualEvidenceValidation", {}).get("status") == "failed":
        report["gameplayProgress"]["status"] = "invalid-evidence"
    default_folder = args.evidence.resolve().parent if args.evidence else ROOT / "TestResults"
    output = args.output or default_folder / ("classic-review-" + time.strftime("%Y%m%d-%H%M%S") + f"-{time.time_ns() % 1000000000:09d}.json")
    if args.evidence and output.resolve().parent != default_folder:
        parser.error("Imported evidence reports must stay beside their relative evidence files")
    output.parent.mkdir(parents=True, exist_ok=True)
    with output.open("x", encoding="utf-8") as stream:
        json.dump(report, stream, indent=2, ensure_ascii=False)
    print(f"Review: {output}")
    for key, result in automated.items():
        print(f"{key}: {result['status']}")
    progress = report["gameplayProgress"]
    print(f"Classic gameplay: {progress['required']} required, {progress['deferred']} Adventure-deferred, "
          f"{len(progress['pending'])} required cases open")
    print("Final Classic Acceptance: OPEN (manual evidence required)")
    return 1 if (any(result["status"] == "failed" for result in automated.values()) or
                 report.get("manualEvidenceValidation", {}).get("status") == "failed") else 0


if __name__ == "__main__":
    raise SystemExit(main())
