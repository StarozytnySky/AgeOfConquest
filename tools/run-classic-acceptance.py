"""Run separately reported managed performance and acceptance workloads."""
import argparse
import json
import os
import shutil
import platform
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
            if (row["result"] == "Passed" and row["passed"] >= minimum and row["failed"] == 0
                    and not row["failures"] and unity_case_counts_match(root, row) and row["total"] == sum(row[key] for key in
                        ("passed", "failed", "skipped", "inconclusive"))):
                row["status"] = "passed"
            else:
                row["reason"] = "NUnit result, count or completion criteria not satisfied"
        except (OSError, ET.ParseError, ValueError, KeyError) as exc:
            row["reason"] = str(exc)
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
        if row["status"] != "passed":
            detail += f" ({row.get('reason', 'failed')})"
            if row["failures"]:
                first = row["failures"][0]
                message = " ".join(first["message"].split())[:240]
                detail += f"; {first['name']}: {message}"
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
