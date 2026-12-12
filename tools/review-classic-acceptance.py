#!/usr/bin/env python3
"""Generate a conservative, evidence-based Classic acceptance review."""
import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path, PurePosixPath
import time
import xml.etree.ElementTree as ET
import zipfile

ROOT = Path(__file__).resolve().parents[1]
LEDGER = ROOT / "docs/ck/CK-13_14_COMMAND_AUDIT.json"
REFERENCE = "Celtic Kings: Rage of War"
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
    counts = dict(Counter(row["status"] for row in commands))
    if counts != ledger["counts"] or set(counts) - {"partial", "missing", "unresolved", "scenario"}:
        raise ValueError("Command classification totals do not match ledger")
    cases = []
    for row in sorted(commands, key=lambda row: row["index"]):
        source = row["representative_source"]
        if row["status"] == "partial" and (not source or not (root / source).is_file()):
            raise ValueError(f"Missing representative implementation for {row['index']}")
        cases.append({
            "id": f"CMD-{row['index']:03d}", "name": row["name"], "objects": row["objects"],
            "area": row["area"], "implementation": row["status"], "source": source,
            "referenceScripts": row["script_references"], "status": "open",
            "originalObservation": "", "expectedBehavior": "", "actualBehavior": "",
            "reproductionSteps": "", "gameVersion": "", "environment": "",
            "evidencePaths": [], "intentionalDifference": ""
        })
    return cases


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
        duplicates = len({name.casefold() for name in files}) != len(files)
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
        return (report.tag == "test-run" and report.attrib.get("result") == "Passed"
                and int(report.attrib.get("passed", "0")) >= minimum
                and int(report.attrib.get("failed", "-1")) == 0)
    except (OSError, ValueError, ET.ParseError):
        return False


def benchmark_passes(data, count, ticks, mode, players, workload):
    """Recheck workload identity and mandatory benchmark measurements."""
    return (data.get("Passed") is True and data.get("Completed") is True
            and data.get("Mode") == mode and data.get("Players") == players
            and data.get("Workload") == workload and data.get("RequestedUnits") == count
            and data.get("RequestedTicks") == ticks and data.get("ExecutedTicks") == ticks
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
            or options.get("quick") or not isinstance(ticks, int) or ticks < 1200):
        return {"status": "open", "reason": "A current-version standard --final run is required"}
    rows = summary.get("jobs", [])
    results = {row["name"]: row for row in rows}
    jobs = {"managed-tests", "player-launcher-tests", "unity-tests", "windows-build"}
    fixtures = {}
    for count in (5000, 10000, 20000):
        for mode in ("fixed", "gameplay"):
            fixtures[f"{mode}-{count}-{ticks}"] = (count, ticks, mode, 2, "distributed")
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
    for mode, minimum in (("EditMode", 339), ("PlayMode", 26)):
        if not unity_report(directory / "unity" / (mode + ".xml"), minimum):
            failed.append(mode + " XML")
    return {"status": "failed" if failed else "passed", "failedChecks": failed,
            "profile": results.get(f"profile-20000-{ticks}", {}).get("status", "missing"),
            "soakMinutes": options.get("soak_minutes") if options.get("soak") else 0,
            "limit": "Managed boundary-population and automated gates only; 4/8 factions disable infrastructure. No GPU or original-game parity claim."}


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


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--run", type=Path, help="Directory generated by run-classic-acceptance.py --final")
    parser.add_argument("--archive", type=Path, help="Source ZIP without local original art or caches")
    parser.add_argument("--player", type=Path, help="Windows build directory containing aoc-build.json")
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    version = (ROOT / "VERSION").read_text(encoding="utf-8").strip()
    ledger = load(LEDGER)
    cases = ledger_cases(ledger, ROOT)
    automated = {
        "finalRun": checked(review_run, args.run, version) if args.run else {"status": "open"},
        "sourceArchive": checked(review_archive, args.archive, version) if args.archive else {"status": "open"},
        "playerManifest": checked(review_player, args.player, version) if args.player else {"status": "open"},
    }
    manual = [
        ("FA-P01", "20k full Unity gameplay including economy, fog, combat and active orders"),
        ("FA-P02", "CPU/GPU frame pacing, memory, resolution, quality and hardware"),
        ("FA-P03", "Long soak, deterministic repeat and restart/cleanup"),
        ("FA-A01", "Paired original combat, economy, diplomacy, terrain and HUD comparison"),
        ("FA-A02", "Clean Rider/Unity startup, original-art-free player, Windows launch and license review"),
        ("FA-A03", "Explicit Adventure, map editor, save/load and multiplayer scope decisions"),
    ]
    report = {"version": version, "reference": REFERENCE, "commandCounts": ledger["counts"],
              "automated": automated, "manualGates": [{"id": key, "description": text, "status": "open",
                   "environment": "", "reproductionSteps": "", "expected": "", "actual": "", "evidencePaths": []}
                   for key, text in manual],
              "commandCases": cases, "scopeDecisions": {key: "undecided" for key in
                   ("Adventure", "Map editor", "Save/load", "Network multiplayer")},
              "finalClassicAcceptance": "open",
              "note": "The review generates a blank manual evidence matrix; it never certifies parity or closes gates automatically."}
    output = args.output or ROOT / "TestResults" / ("classic-review-" + time.strftime("%Y%m%d-%H%M%S") + f"-{time.time_ns() % 1000000000:09d}.json")
    output.parent.mkdir(parents=True, exist_ok=True)
    with output.open("x", encoding="utf-8") as stream:
        json.dump(report, stream, indent=2, ensure_ascii=False)
    print(f"Review: {output}")
    for key, result in automated.items():
        print(f"{key}: {result['status']}")
    print("Final Classic Acceptance: OPEN (manual evidence required)")
    return 1 if any(result["status"] == "failed" for result in automated.values()) else 0


if __name__ == "__main__":
    raise SystemExit(main())
