"""Run separately reported managed performance and acceptance workloads."""
import argparse
import json
import platform
from pathlib import Path
import subprocess
import sys
import time


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--final", action="store_true", help="Run standard, stress, profiling, both Unity test modes, launcher tests and Windows build; manual gates remain open")
    parser.add_argument("--soak", action="store_true", help="Include the long gameplay workload")
    parser.add_argument("--soak-minutes", type=int, choices=(5, 15, 30, 180), default=180)
    parser.add_argument("--unity", action="store_true")
    parser.add_argument("--quick", action="store_true", help="15 seconds of simulated time at 5k and 20k")
    parser.add_argument("--extreme", action="store_true", help="Include optional 30k and 50k workloads")
    parser.add_argument("--ticks", type=int, default=1200)
    parser.add_argument("--warmup", type=int, default=40)
    parser.add_argument("--profile", action="store_true")
    parser.add_argument("--stress", action="store_true", help="Include multi-faction, battle, orders and economy workloads")
    args = parser.parse_args()
    if not 1 <= args.ticks <= 1000000 or not 0 <= args.warmup <= 1000:
        parser.error("ticks or warmup outside launcher bounds")
    if args.final and (args.quick or args.ticks < 1200):
        parser.error("--final requires the standard workload with at least 1200 ticks")
    if args.final:
        args.profile = args.stress = args.unity = True
    root = Path(__file__).resolve().parents[1]
    output = root / "TestResults" / ("classic-acceptance-" + time.strftime("%Y%m%d-%H%M%S") + f"-{time.time_ns() % 1000000000:09d}")
    output.mkdir(parents=True, exist_ok=False)
    launcher = ["dotnet", "run", "--project", "Developer/Aoc.Launcher", "-c", "Release", "--"]
    jobs = [("managed-tests", ["dotnet", "test", "Developer/AgeOfConquest.Dev.sln", "-c", "Release"], True, None)]
    if args.final:
        jobs.append(("player-launcher-tests", ["dotnet", "test", "Launcher/Aoc.PlayerLauncher.Tests/Aoc.PlayerLauncher.Tests.csproj", "-c", "Release"], True, None))
    counts = [5000, 20000] if args.quick else [5000, 10000, 20000]
    if args.extreme:
        counts += [30000, 50000]
    ticks = 300 if args.quick else args.ticks

    def add(mode, count, duration, required, label=None, players=2, workload="distributed"):
        name = f"{label or mode}-{count}-{duration}"
        report = output / (name + ".json")
        jobs.append((name, launcher + ["benchmark-classic", str(count), str(duration), str(report), mode, str(args.warmup), str(players), workload], required, report))

    for count in counts:
        for mode in ("fixed", "gameplay"):
            add(mode, count, ticks, count <= 20000)
    if args.profile:
        add("profile", 20000, ticks, False)
    if args.stress:
        for players in (4, 8):
            add("fixed", 20000, ticks, True, f"fixed-{players}players", players)
        for workload in ("battle", "orders", "economy"):
            add("gameplay", 20000, ticks, True, workload, 2, workload)
    if args.soak:
        add("gameplay", 20000, args.soak_minutes * 60 * 20, True, "soak")
    if args.unity:
        jobs.append(("unity-tests", launcher + ["unity-tests", str(output / "unity")], True, None))
    if args.final:
        jobs.append(("windows-build", launcher + ["build"], True, None))
    results = []
    metadata = {"version": (root / "VERSION").read_text(encoding="utf-8").strip(),
                "host": {"platform": platform.platform(), "machine": platform.machine(), "processor": platform.processor()},
                "options": vars(args), "plannedJobs": [name for name, *_ in jobs]}

    def save():
        (output / "summary.json").write_text(json.dumps({**metadata, "jobs": results, "finalClassicAcceptance": "open"}, indent=2), encoding="utf-8")

    save()
    for name, command, required, report in jobs:
        start = time.monotonic()
        code, status, detail = None, "interrupted", ""
        try:
            with (output / (name + ".log")).open("w", encoding="utf-8") as log:
                try:
                    code = subprocess.run(command, cwd=root, stdout=log, stderr=subprocess.STDOUT).returncode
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
                    if data["Passed"] is not True:
                        status = "failed"
                except (OSError, ValueError, KeyError, TypeError) as exc:
                    detail = f"Missing or invalid benchmark report: {exc}"
                    if status == "passed":
                        status = "failed"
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
