"""Run managed acceptance gates and retain logs and machine-readable outcomes."""
import argparse
import json
from pathlib import Path
import subprocess
import sys
import time

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--soak", action="store_true")
    parser.add_argument("--unity", action="store_true")
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[1]
    output = root / "TestResults" / ("classic-acceptance-" + time.strftime("%Y%m%d-%H%M%S"))
    output.mkdir(parents=True, exist_ok=False)
    launcher = ["dotnet", "run", "--project", "Developer/Aoc.Launcher", "-c", "Release", "--"]
    jobs = [("managed-tests", ["dotnet", "test", "Developer/AgeOfConquest.Dev.sln", "-c", "Release"])]
    workloads = [(n, 1200) for n in (5000, 10000, 20000, 30000, 50000)]
    if args.soak:
        workloads.append((20000, 216000))
    for count, ticks in workloads:
        name = f"classic-{count}-{ticks}"
        jobs.append((name, launcher + ["benchmark-classic", str(count), str(ticks), str(output / (name + ".json"))]))
    if args.unity:
        jobs.append(("unity-tests", launcher + ["unity-tests"]))
    results = []
    for name, command in jobs:
        start = time.monotonic()
        with (output / (name + ".log")).open("w", encoding="utf-8") as log:
            try:
                code = subprocess.run(command, cwd=root, stdout=log, stderr=subprocess.STDOUT).returncode
                status = "passed" if code == 0 else "failed"
            except OSError as exc:
                log.write(str(exc))
                code, status = None, "blocked"
        results.append({"name": name, "status": status, "exitCode": code, "wallSeconds": time.monotonic() - start})
        print(name, status, flush=True)
        (output / "summary.json").write_text(json.dumps({"jobs": results, "finalClassicAcceptance": "open"}, indent=2), encoding="utf-8")
    print(output)
    return 0 if all(item["status"] == "passed" for item in results) else 1

if __name__ == "__main__":
    sys.exit(main())
