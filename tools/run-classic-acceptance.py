"""Run separately reported managed performance and acceptance workloads."""
import argparse
import json
import os
import shutil
import platform
import re
from pathlib import Path
import subprocess
import sys
import time
import xml.etree.ElementTree as ET


def matching_observable_state(first, second):
    """Check the same workload and observable snapshot, never timing equality."""
    keys = ("Seed", "Mode", "Players", "Workload", "RequestedUnits", "RequestedTicks", "ExecutedTicks", "InfrastructureEnabled", "FogEnabled")
    digest = first.get("ObservableStateSha256")
    return (all(key in first and key in second and first[key] == second[key] for key in keys)
            and first.get("Completed") is True and second.get("Completed") is True
            and isinstance(digest, str) and len(digest) == 64
            and all(c in "0123456789abcdef" for c in digest)
            and second.get("ObservableStateSha256") == digest)


UNITY_TEST_MODES = (("EditMode", 339), ("PlayMode", 26))


# EditMode is deliberately run with -nographics. These exact conditional skips
# are covered again by required graphics-enabled PlayMode regression tests.
UNITY_HEADLESS_SKIPS = {
    "Aoc.Tests.ClassicAtlasStreamingTests.MatchesUnityPngDecoder": "No graphics device.",
    "Aoc.Tests.ClassicAtlasStreamingTests.R8Upload": "R8 unavailable.",
}


UNITY_GPU_CASES = {
    "Aoc.Tests.LocalArtLifecycleTests.AtlasMatchesUnityPngDecoderOnGraphicsDevice",
    "Aoc.Tests.LocalArtLifecycleTests.AtlasR8UploadOnGraphicsDevice",
}


def unity_skipped_cases(root, mode):
    """Report each skip and authorize only the known headless atlas cases."""
    rows = []
    for case in root.iter("test-case"):
        if case.get("result") != "Skipped":
            continue
        name = case.get("fullname") or case.get("name") or "(unnamed)"
        reason = (case.findtext("reason/message") or "").strip()
        rows.append({"name": name, "label": case.get("label"), "reason": reason,
                     "expected": mode == "EditMode" and case.get("label") == "Ignored"
                     and UNITY_HEADLESS_SKIPS.get(case.get("fullname")) == reason})
    return rows


def unity_report_passes(root, counts, minimum, mode):
    """Require complete, consistent NUnit evidence with only documented skips."""
    skips = unity_skipped_cases(root, mode)
    result = root.get("result")
    return (root.tag == "test-run" and all(counts[k] >= 0 for k in
                ("total", "passed", "failed", "skipped", "inconclusive"))
            and counts["passed"] >= minimum and counts["failed"] == counts["inconclusive"] == 0
            and counts["total"] == sum(counts[k] for k in ("passed", "failed", "skipped", "inconclusive"))
            and unity_case_counts_match(root, counts)
            and len(skips) == counts["skipped"] and all(row["expected"] for row in skips)
            and len({row["name"] for row in skips}) == len(skips)
            and (result == "Passed" or (result == "Skipped:Ignored" and bool(skips)))
            and not any(suite.find("failure") is not None or
                        (suite.get("result") or "").startswith("Failed")
                        for suite in root.iter("test-suite")))


def unity_case_counts_match(root, counts):
    """Check individual NUnit cases against the summary; counts alone are not evidence."""
    observed = dict.fromkeys(("passed", "failed", "skipped", "inconclusive"), 0)
    identities = set()
    for case in root.iter("test-case"):
        identity = case.get("id") or case.get("fullname")
        result = (case.get("result") or "").lower()
        if not identity or identity in identities or result not in observed:
            return False
        identities.add(identity)
        observed[result] += 1
        if case.find("failure") is not None:
            return False
    return all(observed[key] == counts[key] for key in observed)


# Prefer concrete startup/compilation errors to a generic missing-XML symptom.
UNITY_LOG_ERROR = re.compile(
    r"error (?:CS\\d+|[A-Z]{2,}\\d+)|compilation failed|compiler errors|"
    r"scripts have compiler errors|another Unity instance|multiple Unity instances|"
    r"project is already open|failed to (?:start|initialize|resolve|load)|"
    r"license.*(?:fail|error|invalid|not found)|"
    r"Unity .* was not found|UNITY_EDITOR_PATH does not point|"
    r"build failed|fatal error|aborting batchmode|batchmode.*failure|"
    r"exception:|Age of Conquest:", re.IGNORECASE)


def unity_log_evidence(path):
    """Read a bounded excerpt of a fresh log, retaining real errors and a short tail."""
    try:
        with path.open("rb") as stream:
            stream.seek(0, os.SEEK_END)
            size = stream.tell()
            limit = 512 * 1024
            stream.seek(max(0, size - limit))
            content = stream.read(limit).decode("utf-8", errors="replace")
        lines = [line.strip() for line in content.splitlines() if line.strip()]
        matches = list(dict.fromkeys(line[:1000] for line in lines if UNITY_LOG_ERROR.search(line)))
        return {"file": path.name, "available": True, "truncated": size > limit,
                "errors": matches[:12], "tail": [line[:1000] for line in lines[-12:]]}
    except OSError:
        return {"file": path.name, "available": False, "errors": [], "tail": []}


def unity_test_diagnostics(directory):
    """Summarize fresh NUnit results without treating absent or incomplete XML as success."""
    results = []
    for mode, minimum in UNITY_TEST_MODES:
        path = directory / (mode + ".xml")
        row = {"mode": mode, "minimumPassed": minimum, "status": "failed",
               "xml": path.name, "log": mode + ".log", "failures": []}
        try:
            root = ET.parse(path).getroot()
            if root.tag != "test-run":
                raise ValueError("Expected NUnit test-run root")
            for key in ("total", "passed", "failed", "skipped", "inconclusive"):
                row[key] = int(root.attrib[key])
                if row[key] < 0:
                    raise ValueError("Negative NUnit count: " + key)
            row["result"] = root.get("result")
            for case in root.iter("test-case"):
                if case.get("result") != "Failed":
                    continue
                failure = case.find("failure")
                row["failures"].append({
                    "name": case.get("fullname") or case.get("name") or "(unnamed)",
                    "message": (failure.findtext("message") or "").strip() if failure is not None else "",
                    "stackTrace": (failure.findtext("stack-trace") or "").strip() if failure is not None else ""})
            # A setup/teardown failure can occur at suite level without a failed test-case.
            for suite in root.iter("test-suite"):
                failure = suite.find("failure")
                if failure is not None:
                    row["failures"].append({
                        "name": suite.get("fullname") or suite.get("name") or "(suite)",
                        "message": (failure.findtext("message") or "").strip(),
                        "stackTrace": (failure.findtext("stack-trace") or "").strip()})
            row["skippedCases"] = unity_skipped_cases(root, mode)
            if mode == "PlayMode" and results[0].get("skipped"):
                passed_gpu = {case.get("fullname") for case in root.iter("test-case")
                              if case.get("result") == "Passed"}
                row["missingGraphicsCases"] = sorted(UNITY_GPU_CASES - passed_gpu)
            if unity_report_passes(root, row, minimum, mode) and not row.get("missingGraphicsCases"):
                row["status"] = "passed"
            else:
                unexpected = [case["name"] for case in row["skippedCases"] if not case["expected"]]
                row["reason"] = ("Unexpected skipped tests: " + ", ".join(unexpected)
                                 if unexpected else
                                 "Missing graphics-enabled atlas tests: " + ", ".join(row["missingGraphicsCases"])
                                 if row.get("missingGraphicsCases") else
                                 "NUnit result, count or completion criteria not satisfied")
        except (OSError, ET.ParseError, ValueError, KeyError) as exc:
            row["reason"] = str(exc)
        if row["status"] != "passed":
            editor = unity_log_evidence(directory / row["log"])
            row["editorLog"] = editor
            if not editor["available"] or not editor["errors"]:
                row["launcherLog"] = unity_log_evidence(directory.parent / "unity-tests.log")
        results.append(row)
    return results


def describe_unity_tests(results):
    """Provide a compact console summary; full messages and traces remain in JSON."""
    details = []
    for row in results:
        mode = row["mode"]
        if "passed" in row:
            detail = f"{mode}: {row['passed']} passed, {row.get('failed', '?')} failed"
        else:
            detail = f"{mode}: no usable NUnit XML"
        if row.get("skipped"):
            detail += f", {row['skipped']} skipped ({sum(case['expected'] for case in row.get('skippedCases', []))} expected)"
        if row["status"] != "passed":
            detail += f" ({row.get('reason', 'failed')})"
            if row["failures"]:
                first = row["failures"][0]
                message = " ".join(first["message"].split())[:240]
                detail += f"; {first['name']}: {message}"
            elif "editorLog" in row:
                editor = row["editorLog"]
                launcher = row.get("launcherLog", {})
                evidence = editor["errors"] or launcher.get("errors", [])
                if evidence:
                    detail += "; " + evidence[0][:240]
                elif not editor["available"]:
                    detail += "; editor log absent; see unity-tests.log"
                else:
                    detail += "; see " + editor["file"] + " and unity-tests.log"
        details.append(detail)
    return " | ".join(details)



def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--final", action="store_true", help="Run standard, stress, profiling, both Unity test modes, launcher tests and Windows build; manual gates remain open")
    parser.add_argument("--tests-only", action="store_true", help="Run managed, launcher and both Unity test modes only; never full acceptance")
    parser.add_argument("--soak", action="store_true", help="Include the long gameplay workload")
    parser.add_argument("--soak-minutes", type=int, choices=(5, 15, 30, 180), default=180)
    parser.add_argument("--unity", action="store_true")
    parser.add_argument("--quick", action="store_true", help="15 seconds of simulated time at 5k and 20k")
    parser.add_argument("--extreme", action="store_true", help="Include optional 30k and 50k workloads")
    parser.add_argument("--ticks", type=int, default=1200)
    parser.add_argument("--warmup", type=int, default=40)
    parser.add_argument("--profile", action="store_true")
    parser.add_argument("--stress", action="store_true", help="Include multi-faction, battle, orders and economy workloads")
    parser.add_argument("--repeat", action="store_true", help="Repeat the 20k gameplay workload and compare observable state")
    args = parser.parse_args()
    if not 1 <= args.ticks <= 1000000 or not 0 <= args.warmup <= 1000:
        parser.error("ticks or warmup outside launcher bounds")
    if args.tests_only and any((args.final, args.soak, args.quick, args.extreme, args.profile, args.stress, args.repeat)):
        parser.error("--tests-only cannot be combined with benchmark or full acceptance modes")
    if args.final and (args.quick or args.ticks < 1200):
        parser.error("--final requires the standard workload with at least 1200 ticks")
    if args.final:
        args.profile = args.stress = args.unity = args.repeat = True
    root = Path(__file__).resolve().parents[1]
    output = root / "TestResults" / ("classic-acceptance-" + time.strftime("%Y%m%d-%H%M%S") + f"-{time.time_ns() % 1000000000:09d}")
    output.mkdir(parents=True, exist_ok=False)
    launcher = ["dotnet", "run", "--project", "Developer/Aoc.Launcher", "-c", "Release", "--"]
    jobs = [("managed-tests", ["dotnet", "test", "Developer/AgeOfConquest.Dev.sln", "-c", "Release"], True, None)]
    if args.final or args.tests_only:
        jobs.append(("player-launcher-tests", ["dotnet", "test", "Launcher/Aoc.PlayerLauncher.Tests/Aoc.PlayerLauncher.Tests.csproj", "-c", "Release"], True, None))
    counts = [5000, 20000] if args.quick else [5000, 10000, 20000]
    if args.extreme:
        counts += [30000, 50000]
    ticks = 300 if args.quick else args.ticks

    def add(mode, count, duration, required, label=None, players=2, workload="distributed"):
        name = f"{label or mode}-{count}-{duration}"
        report = output / (name + ".json")
        jobs.append((name, launcher + ["benchmark-classic", str(count), str(duration), str(report), mode, str(args.warmup), str(players), workload], required, report))

    if not args.tests_only:
        for count in counts:
            for mode in ("fixed", "gameplay"):
                add(mode, count, ticks, count <= 20000)
    if args.repeat:
        add("gameplay", 20000, ticks, True, "repeat")
    if args.profile:
        add("profile", 20000, ticks, False)
    if args.stress:
        for players in (4, 8):
            add("fixed", 20000, ticks, True, f"fixed-{players}players", players)
        for workload in ("battle", "orders", "economy"):
            add("gameplay", 20000, ticks, True, workload, 2, workload)
    if args.soak:
        add("gameplay", 20000, args.soak_minutes * 60 * 20, True, "soak")
    if args.unity or args.tests_only:
        jobs.append(("unity-tests", launcher + ["unity-tests", str(output / "unity")], True, None))
    if args.final:
        jobs.append(("windows-build", launcher + ["build"], True, None))
    build_output = root / "Builds" / "Acceptance" / output.name
    results = []
    metadata = {"version": (root / "VERSION").read_text(encoding="utf-8").strip(),
                "host": {"platform": platform.platform(), "machine": platform.machine(), "processor": platform.processor()},
                "options": vars(args), "plannedJobs": [name for name, *_ in jobs],
                "buildDirectory": build_output.relative_to(root).as_posix() if args.final else None}

    def save():
        (output / "summary.json").write_text(json.dumps({**metadata, "jobs": results, "finalClassicAcceptance": "open"}, indent=2), encoding="utf-8")

    save()
    for name, command, required, report in jobs:
        start = time.monotonic()
        code, status, detail = None, "interrupted", ""
        try:
            with (output / (name + ".log")).open("w", encoding="utf-8") as log:
                try:
                    env = os.environ.copy()
                    env.pop("AOC_ACCEPTANCE_BUILD_OUTPUT", None)
                    if name == "windows-build":
                        env["AOC_ACCEPTANCE_BUILD_OUTPUT"] = str(build_output)
                    code = subprocess.run(command, cwd=root, stdout=log, stderr=subprocess.STDOUT, env=env).returncode
                    status = "passed" if code == 0 else "failed"
                except OSError as exc:
                    log.write(str(exc))
                    status, detail = "blocked", str(exc)
            if report is not None and status != "blocked":
                try:
                    data = json.loads(report.read_text(encoding="utf-8"))
                    detail = (f"ticks={data['ExecutedTicks']}/{data['RequestedTicks']}, "
                              f"initial={data['InitialActive']}, min={data['MinimumActive']}, "
                              f"P99={data['P99Ms']:.2f}ms, over-budget={data['OverBudgetTicks']}, "
                              f"population={data['SustainedPopulation']}, tick-budget={data['TickBudget']}")
                    if (data["Passed"] is not True or data.get("InfrastructureEnabled") is not True
                            or data.get("FogEnabled") is not True):
                        status = "failed"
                        detail += ", workload settings or benchmark failed"
                    if name.startswith("repeat-"):
                        original = json.loads((output / f"gameplay-20000-{ticks}.json").read_text(encoding="utf-8"))
                        same = matching_observable_state(original, data)
                        detail += f", observable-state-match={same}"
                        if not same:
                            status = "failed"
                except (OSError, ValueError, KeyError, TypeError) as exc:
                    detail = f"Missing or invalid benchmark report: {exc}"
                    if status == "passed":
                        status = "failed"
            if name == "unity-tests" and status != "blocked":
                diagnostics = unity_test_diagnostics(output / "unity")
                (output / "unity-test-diagnostics.json").write_text(json.dumps(diagnostics, indent=2, ensure_ascii=False), encoding="utf-8")
                detail = describe_unity_tests(diagnostics) + "; see unity-test-diagnostics.json"
                if any(row["status"] != "passed" for row in diagnostics):
                    status = "failed"
            if name == "windows-build" and status != "blocked":
                try:
                    shutil.copyfile(root / "Logs" / "rider-build.log", output / "unity-build.log")
                    if status == "passed":
                        shutil.copyfile(build_output / "aoc-build.json", output / "aoc-build.json")
                        detail = f"Fresh build: {build_output}"
                except OSError as exc:
                    if status == "passed":
                        status, detail = "failed", f"Missing build evidence: {exc}"
            if status != "passed" and not detail:
                detail = f"See {name}.log"
        except KeyboardInterrupt:
            detail = "Interrupted by user"
        finally:
            results.append({"name": name, "required": required, "status": status, "exitCode": code,
                            "detail": detail, "wallSeconds": time.monotonic() - start})
            save()
            print(f"{name}: {status} ({'required' if required else 'optional'}) {detail}", flush=True)
        if status == "interrupted":
            print(output)
            return 130
    print(output)
    return 0 if all(item["status"] == "passed" for item in results if item["required"]) else 1


if __name__ == "__main__":
    sys.exit(main())
