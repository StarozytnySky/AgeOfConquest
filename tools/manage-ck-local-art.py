#!/usr/bin/env python3
"""Manage authorized local CK packs; never modify the original installation.

Receipts record exporter dependencies, source hashes and every output file.
They are local integrity records, not signatures or proof of native parity.
"""
import argparse
from dataclasses import dataclass
from datetime import datetime, timezone
import hashlib
import importlib.metadata
import json
import os
import re
from pathlib import Path
import shutil
import stat
import subprocess
import sys
import tempfile
import uuid

TOOLS = Path(__file__).resolve().parent
PROJECT = TOOLS.parent
SCHEMA = 1
CONTROL = ".pipeline"


@dataclass(frozen=True)
class Pack:
    script: str
    args: tuple = ()
    required: tuple = ()
    deps: tuple = ()
    maps: bool = False
    file: bool = False
    output_flag: str = "--output"
    report_flag: str = ""
    verifier: tuple = ()
    optional: bool = False


ART = ("import-ck-art.py",)
ARCH = ART + ("prepare-ck-architecture.py",)
UNITS = ART + ("prepare-ck-units.py",)
EXTRA = ARCH + ("prepare-ck-units.py", "prepare-ck-extra-art.py")
SOURCE_MAPS = ("prepare-ck-maps.py",)
SCENARIOS = ART + SOURCE_MAPS + ("inspect-ck-native-footprints.py", "inspect-ck-native-scenarios.py")


def catalog():
    """Fixed allowlist of runtime paths and corresponding local exporters."""
    result = {}
    for season in ("spring", "autumn", "winter"):
        result["classic-local-" + season] = Pack("prepare-ck-terrain.py", ("export", "--season", season.upper()), ("pack.json", "runtime.json"), ART)
        result["native-decor-" + season] = Pack("prepare-ck-native-decor.py", ("--season", season), ("evidence.json", "vegetation.json"), ARCH)
    for season in ("as", "w"):
        result["architecture-" + season] = Pack("prepare-ck-architecture.py", ("--season", season.upper()), ("architecture.json", "layers.json", "center-layers.json"), ART)
        result["fortifications-" + season] = Pack("prepare-ck-architecture.py", ("--season", season.upper(), "--fortifications"), ("architecture.json", "body-layers.json", "shadows.json"), ART)
        result["services-" + season] = Pack("prepare-ck-service-architecture.py", ("--season", season.upper()), ("layers.json", "body-layers.json", "shadows.json"), ARCH)
    for season in ("s", "a", "w"):
        result["foliage-" + season] = Pack("prepare-ck-foliage.py", ("--season", season.upper()), ("foliage.json",), ART)
    result.update({
        "units": Pack("prepare-ck-units.py", required=("units.json",), deps=ART),
        "supplement": Pack("prepare-ck-extra-art.py", required=("supplement.json",), deps=EXTRA),
        "shadows": Pack("prepare-ck-shadows.py", required=("report.json",), deps=ARCH + UNITS),
        "hud": Pack("prepare-ck-hud.py", required=("hud.json",), deps=ART),
        "audio": Pack("prepare-ck-audio.py", required=("audio.json",), deps=ART, verifier=("prepare-ck-audio.py", "--verify"), optional=True),
        "fidelity": Pack("prepare-ck-fidelity-art.py", required=("fidelity.json", "building-hud/hud.json"), deps=EXTRA + ("prepare-ck-shadows.py", "prepare-ck-hud.py", "prepare-ck-building-hud.py", "../Assets/Game/Simulation/ClassicResearch.cs"), verifier=("verify-ck-fidelity-art.py", "--pack")),
        "maps": Pack("prepare-ck-maps.py", required=("catalog.json",), maps=True, verifier=("prepare-ck-maps.py", "--verify")),
        "native-footprints.json": Pack("inspect-ck-native-scenarios.py", deps=SCENARIOS, maps=True, file=True, output_flag="--footprint-pack", report_flag="--output", optional=True),
        "native-gate-candidates.json": Pack("inspect-ck-native-gates.py", deps=SCENARIOS, maps=True, file=True, report_flag="--report", optional=True),
        "native-access-candidates.json": Pack("inspect-ck-native-access.py", deps=SCENARIOS, maps=True, file=True, report_flag="--report", optional=True),
        "native-water-candidates.json": Pack("inspect-ck-native-closeout.py", deps=SCENARIOS + ("inspect-ck-native-admission.py",), maps=True, file=True, report_flag="--report", optional=True),
    })
    return result


PACKS = catalog()


def unsafe(path):
    """Reject symlinks and Windows reparse points (including directory junctions)."""
    try:
        info = path.lstat()
    except FileNotFoundError:
        return False
    return stat.S_ISLNK(info.st_mode) or bool(getattr(info, "st_file_attributes", 0) &
                                            getattr(stat, "FILE_ATTRIBUTE_REPARSE_POINT", 0x400))


def safe_path(path):
    """Check all existing parents before accessing local files."""
    for part in (path, *path.parents):
        if unsafe(part):
            raise ValueError(f"Symbolic link or reparse point refused: {part}")


def digest(path):
    safe_path(path)
    if not stat.S_ISREG(path.stat().st_mode):
        raise ValueError(f"Expected regular file: {path}")
    h = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            h.update(chunk)
    return {"size": path.stat().st_size, "sha256": h.hexdigest()}


def inventory(path, spec):
    """Hash the complete tree, reject unexpected file kinds and validate basic manifests."""
    safe_path(path)
    if spec.file:
        metadata = digest(path)
        obj = json.loads(path.read_text(encoding="utf-8-sig"))
        if not isinstance(obj, dict) or obj.get("schema") != 1:
            raise ValueError("Unsupported candidate pack schema")
        return {"@file": metadata}
    if not path.is_dir():
        raise ValueError("Expected pack directory")
    for rel in spec.required:
        f = path / rel
        safe_path(f)
        if not stat.S_ISREG(f.stat().st_mode):
            raise ValueError(f"Expected regular manifest: {rel}")
        obj = json.loads(f.read_text(encoding="utf-8-sig"))
        if not isinstance(obj, (dict, list) if rel == "layers.json" else dict) or not obj:
            raise ValueError(f"Invalid manifest: {rel}")
        # Some manifests are evidence lists, while versioned runtime descriptors have explicit schemas.
        schemas = {"runtime.json": (1, 2), "pack.json": (1,), "catalog.json": (1,),
                   "audio.json": (1,), "hud.json": (1,), "units.json": (1,), "fidelity.json": (1,),
                   "supplement.json": (1,), "architecture.json": (2, 3), "foliage.json": (1,),
                   "body-layers.json": (4, 5), "shadows.json": (3, 6), "vegetation.json": (14,), "center-layers.json": (15,)}
        manifest_name = Path(rel).name
        if manifest_name in schemas and obj.get("schema") not in schemas[manifest_name]:
            raise ValueError(f"Unsupported manifest schema: {rel}")
    result = {}
    def walk_error(error):
        raise error
    for folder, dirs, files in os.walk(path, followlinks=False, onerror=walk_error):
        for name in sorted(dirs + files):
            safe_path(Path(folder) / name)
        for name in sorted(files):
            f = Path(folder) / name
            result[f.relative_to(path).as_posix()] = digest(f)
    if not result:
        raise ValueError("Empty pack")
    return result


def exporter_signature(spec):
    """Track only relevant exporter scripts and their known transitive dependencies."""
    files = set((spec.script, *spec.deps))
    if spec.verifier:
        files.add(spec.verifier[0])
        if spec.verifier[0] == "verify-ck-fidelity-art.py":
            files.add("verify-ck-atlas-streaming.py")
    return {"files": {name: digest(TOOLS / name) for name in sorted(files)},
            "args": list(spec.args), "output": spec.output_flag, "report": spec.report_flag,
            "required": list(spec.required), "file": spec.file}


def check_dependencies(names, command, deep=False):
    """Fail before any export when required image dependencies are missing."""
    if command == "status" or not (deep or set(names).intersection(("maps", "fidelity"))):
        return
    try:
        version = importlib.metadata.version("Pillow")
        if int(version.split(".")[0]) < 10:
            raise ValueError("Pillow >= 10 is required")
        from PIL import Image  # noqa: F401 - confirm the actual decoder imports
    except (ImportError, ValueError, importlib.metadata.PackageNotFoundError) as error:
        raise ValueError("Install Pillow >= 10: py -3 -m pip install -r requirements.txt") from error


def source_signature(source, names):
    """Hash source inputs once per invocation; all map-dependent packs share the map signature."""
    safe_path(source)
    need_art = any(name != "maps" for name in names)
    need_maps = any(PACKS[name].maps for name in names)
    art = {name: digest(source / name) for name in ("assets.pak", "data.pak", "rle.mmp")} if need_art else {}
    maps = {}
    if need_maps:
        scenarios = source / "Scenarios"
        safe_path(scenarios)
        for path in sorted(scenarios.iterdir()):
            if path.suffix.lower() == ".bfhp":
                maps["Scenarios/" + path.name] = digest(path)
        if not maps:
            raise ValueError("No BFHP scenarios found")
    music = {}
    if "audio" in names:
        folder = source / "Music"
        safe_path(folder)
        if folder.is_dir():
            for path in sorted(folder.iterdir()):
                if re.fullmatch(r"game[0-9]+\.ogg", path.name, re.I):
                    music["Music/" + path.name] = digest(path)
    return {name: ({} if name == "maps" else art) | (maps if PACKS[name].maps else {}) |
            (music if name == "audio" else {}) for name in names}


def receipt_path(root, name):
    return root / CONTROL / "receipts" / (name + ".json")


def inspect(root, name, source=None):
    """Classify a pack without changing files. Unmanaged packs are not silently trusted."""
    spec = PACKS[name]
    target, receipt = root / name, receipt_path(root, name)
    try:
        safe_path(target)
        safe_path(receipt)
        if not target.exists():
            return "missing", "No runtime pack"
        actual = inventory(target, spec)
        if not receipt.exists():
            return "unmanaged", "Existing pack has no pipeline receipt"
        if not stat.S_ISREG(receipt.stat().st_mode):
            return "invalid", "Receipt is not a regular file"
        data = json.loads(receipt.read_text(encoding="utf-8"))
        if not isinstance(data, dict) or data.get("schema") != SCHEMA or data.get("pack") != name:
            return "invalid", "Unsupported receipt"
        if data.get("inventory") != actual:
            return "modified", "Output inventory or file hash differs"
        if data.get("exporter") != exporter_signature(spec):
            return "stale", "Exporter or dependency changed"
        if source is not None and data.get("source") != source:
            return "stale", "Original source inputs changed"
        return "current", "Inventory and exporter match" + ("; source checked" if source is not None else "; source not checked")
    except (OSError, ValueError, TypeError, KeyError) as error:
        return "invalid", str(error)


def atomic_json(path, data):
    safe_path(path)
    path.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.NamedTemporaryFile(mode="w", encoding="utf-8", dir=path.parent, delete=False) as stream:
        temporary = Path(stream.name)
        try:
            json.dump(data, stream, indent=2, sort_keys=True)
            stream.write("\n")
        except BaseException:
            stream.close()
            temporary.unlink(missing_ok=True)
            raise
    try:
        temporary.replace(path)
    finally:
        temporary.unlink(missing_ok=True)


def run_tool(script, args):
    subprocess.run([sys.executable, str(TOOLS / script), *map(str, args)], cwd=PROJECT, check=True)


def build(root, name, source, signature):
    """Stage, verify, then replace one pack; retain previous data and receipt for recovery."""
    spec = PACKS[name]
    control = root / CONTROL
    safe_path(control)
    stage = Path(tempfile.mkdtemp(prefix="stage-", dir=control))
    target, receipt = root / name, receipt_path(root, name)
    new = stage / name
    report = stage / "review.json"
    backup = control / "backups" / (datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%SZ") + "-" + uuid.uuid4().hex)
    old = backup / name
    installed = moved = False
    try:
        args = [*spec.args, "--source", source, spec.output_flag, new]
        if spec.report_flag:
            args += [spec.report_flag, report]
        run_tool(spec.script, args)
        if name == "fidelity":
            # Build the extension in the same staging tree, before verification or replacement.
            run_tool("prepare-ck-building-hud.py", ["--source", source, "--output", new / "building-hud"])
        if spec.verifier:
            run_tool(spec.verifier[0], [*spec.verifier[1:], new])
        files = inventory(new, spec)
        record = {"schema": SCHEMA, "pack": name, "projectVersion": (PROJECT / "VERSION").read_text().strip(),
                  "exporter": exporter_signature(spec), "source": signature, "inventory": files}
        if report.exists():
            record["review"] = json.loads(report.read_text(encoding="utf-8"))
        safe_path(target)
        safe_path(receipt)
        if target.exists() or receipt.exists():
            safe_path(backup)
            backup.mkdir(parents=True)
            if receipt.exists():
                shutil.copy2(receipt, backup / "receipt.json")
            if target.exists():
                target.rename(old)
                moved = True
        new.rename(target)
        installed = True
        atomic_json(receipt, record)
    except BaseException:
        if installed:
            target.rename(new)
        if moved:
            old.rename(target)
        raise
    finally:
        shutil.rmtree(stage)
    print(f"{name}: installed ({len(files)} files)" + (f"; backup: {backup}" if moved else ""))



def verify_images(target, files):
    """Independently decode every PNG in a verified receipt, one image at a time."""
    from PIL import Image
    count = 0
    for name in sorted(files):
        if not name.lower().endswith(".png"):
            continue
        path = target / name
        safe_path(path)
        try:
            with Image.open(path) as image:
                if image.format != "PNG":
                    raise ValueError(f"Not a PNG: {name}")
                image.verify()
            with Image.open(path) as image:
                image.load()
        except Image.DecompressionBombError as error:
            raise ValueError(f"PNG exceeds safe decode limits: {name}") from error
        count += 1
    return count


def verify_packs(root, names, signatures, deep=False):
    """Audit every requested pack, even if an independent verifier fails."""
    rows = []
    for name in names:
        status, reason = inspect(root, name, signatures.get(name))
        row = {"pack": name, "status": status, "reason": reason,
               "sourceChecked": name in signatures, "files": 0, "bytes": 0,
               "decodedPng": 0, "independentVerifier": "not-run"}
        if status == "current":
            try:
                receipt = receipt_path(root, name)
                data = json.loads(receipt.read_text(encoding="utf-8"))
                files = data["inventory"]
                row.update(files=len(files), bytes=sum(f["size"] for f in files.values()),
                           receiptSha256=digest(receipt)["sha256"])
                if PACKS[name].verifier:
                    run_tool(PACKS[name].verifier[0], [*PACKS[name].verifier[1:], root / name])
                    row["independentVerifier"] = "passed"
                if deep and not PACKS[name].file:
                    row["decodedPng"] = verify_images(root / name, files)
                # Detect concurrent/external mutation after the expensive verification.
                if digest(receipt)["sha256"] != row["receiptSha256"]:
                    raise ValueError("Receipt changed during verification")
                final_status, final_reason = inspect(root, name, signatures.get(name))
                if final_status != "current":
                    raise ValueError(f"Pack changed during verification: {final_reason}")
            except (OSError, ValueError, TypeError, KeyError, SyntaxError, subprocess.CalledProcessError) as error:
                row.update(status="invalid", reason=str(error))
                if row["independentVerifier"] == "not-run" and PACKS[name].verifier:
                    row["independentVerifier"] = "failed"
        rows.append(row)
        print(f"{name}: {row['status']} — {row['reason']}", flush=True)
    complete = set(names) == set(PACKS)
    all_current = all(row["status"] == "current" for row in rows)
    return {"schema": 1, "projectVersion": (PROJECT / "VERSION").read_text().strip(),
            "verifiedAtUtc": datetime.now(timezone.utc).isoformat(),
            "completeCatalog": complete, "sourceChecked": len(signatures) == len(names),
            "deepPngVerification": deep, "allCurrent": all_current,
            "offlineComplete": complete and all_current and len(signatures) == len(names) and deep,
            "runtimeVerified": False, "packs": rows,
            "totals": {"packs": len(rows), "current": sum(r["status"] == "current" for r in rows),
                       "files": sum(r["files"] for r in rows), "bytes": sum(r["bytes"] for r in rows),
                       "decodedPng": sum(r["decodedPng"] for r in rows)},
            "sourceSignatures": signatures}


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", choices=("status", "verify", "update"))
    parser.add_argument("--root", type=Path, default=PROJECT / "LocalClassicArt")
    parser.add_argument("--source", type=Path)
    parser.add_argument("--pack", action="append", choices=sorted(PACKS))
    parser.add_argument("--include-experimental", action="store_true", help="Include optional candidate navigation packs")
    parser.add_argument("--force", action="store_true", help="Re-export even current packs (update only)")
    parser.add_argument("--deep", action="store_true", help="Decode every PNG during verify")
    parser.add_argument("--report", type=Path, help="Write structured verification evidence outside source/output directories")
    args = parser.parse_args(argv)
    if args.command == "update" and args.source is None:
        parser.error("update requires --source")
    if args.force and args.command != "update":
        parser.error("--force requires update")
    if (args.deep or args.report) and args.command != "verify":
        parser.error("--deep and --report require verify")
    names = list(dict.fromkeys(args.pack or [n for n, s in PACKS.items() if args.include_experimental or not s.optional]))
    root = args.root.absolute()
    safe_path(root)
    root = root.resolve()
    source = args.source.absolute() if args.source else None
    if source:
        safe_path(source)
        source = source.resolve()
    if source and (root == source or root in source.parents or source in root.parents):
        parser.error("Source installation and local output must not overlap")
    report_path = args.report.absolute() if args.report else None
    if report_path:
        safe_path(report_path)
        report_path = report_path.resolve()
        if report_path == root or root in report_path.parents or (source and (report_path == source or source in report_path.parents)):
            parser.error("Verification report must be outside source and local output")
    check_dependencies(names, args.command, args.deep)
    signatures = source_signature(source, names) if source else {}
    if args.command == "status":
        for name in names:
            status, reason = inspect(root, name, signatures.get(name))
            print(f"{name}: {status} — {reason}")
        return 0
    if args.command == "verify":
        # Do not read a half-installed pack or compete with another manager invocation.
        control = root / CONTROL
        safe_path(control)
        if root.exists():
            control.mkdir(parents=True, exist_ok=True)
            lock = control / "update.lock"
            safe_path(lock)
            with lock.open("x", encoding="utf-8") as handle:
                handle.write("Verification active. Remove only after confirming no manager is active.\n")
            try:
                report = verify_packs(root, names, signatures, args.deep)
            finally:
                lock.unlink()
        else:
            report = verify_packs(root, names, signatures, args.deep)
        if source:
            try:
                if source_signature(source, names) != signatures:
                    raise ValueError("Source signature changed during verification")
            except (OSError, ValueError) as error:
                report.update(allCurrent=False, offlineComplete=False, sourceChangedDuringVerification=True,
                              sourceError=str(error))
        if report_path:
            atomic_json(report_path, report)
            print(f"Verification report: {report_path}")
        return int(not report["allCurrent"])
    control = root / CONTROL
    safe_path(control)
    control.mkdir(parents=True, exist_ok=True)
    lock = control / "update.lock"
    safe_path(lock)
    with lock.open("x", encoding="utf-8") as handle:
        handle.write("Remove only after confirming no exporter is active.\n")
    try:
        for name in names:
            status, reason = inspect(root, name, signatures[name])
            if status == "current" and not args.force:
                print(f"{name}: skipped (current)")
                continue
            print(f"{name}: {status} — {reason}", flush=True)
            build(root, name, source, signatures[name])
        return 0
    finally:
        lock.unlink()


if __name__ == "__main__":
    try:
        sys.exit(main())
    except (OSError, ValueError, KeyError, TypeError, subprocess.CalledProcessError) as error:
        print(f"Local pack operation failed: {error}", file=sys.stderr)
        sys.exit(1)
