#!/usr/bin/env python3
"""Record an explicitly measured original/candidate visual pair, without declaring parity."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import struct

ROOT = Path(__file__).resolve().parents[1]
_spec = importlib.util.spec_from_file_location("capture_compare", Path(__file__).with_name("compare-ck-capture.py"))
_compare = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(_compare)


def png_size(path):
    """Read PNG signature and dimensions without decoding or modifying the image."""
    with path.open("rb") as stream:
        header = stream.read(24)
    if len(header) != 24 or header[:8] != b"\x89PNG\r\n\x1a\n" or header[8:16] != b"\x00\x00\x00\rIHDR":
        raise ValueError(f"Not a PNG header: {path}")
    width, height = struct.unpack(">II", header[16:24])
    if not width or not height:
        raise ValueError(f"Invalid dimensions: {path}")
    return width, height


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest() if hasattr(hashlib, "file_digest") else hashlib.sha256(stream.read()).hexdigest()


def record(reference_json, reference_png, candidate_json, candidate_png, version, scenario):
    """Require matching metadata and screenshot dimensions; calculate geometric differences only."""
    if not scenario.strip():
        raise ValueError("A scenario description is required")
    reference = json.loads(reference_json.read_text(encoding="utf-8-sig"))
    candidate = json.loads(candidate_json.read_text(encoding="utf-8-sig"))
    if candidate.get("version") != version:
        raise ValueError("Candidate capture version mismatch")
    if reference.get("reference") != "Celtic Kings: Rage of War":
        raise ValueError("Reference must explicitly identify the original game")
    for data, png in ((reference, reference_png), (candidate, candidate_png)):
        if png_size(png) != (data["width"], data["height"]):
            raise ValueError("Screenshot dimensions differ from measurement metadata")
    if (reference["width"], reference["height"]) != (candidate["width"], candidate["height"]):
        raise ValueError("Use the same resolution for both captures")
    if reference.get("cameraMode") not in ("tactical", "strategic") or reference["cameraMode"] != candidate.get("cameraMode"):
        raise ValueError("Camera modes must match")
    return {"version": version, "scenario": scenario, "cameraMode": candidate["cameraMode"],
            "resolution": [candidate["width"], candidate["height"]],
            "inputs": [{"file": str(path.resolve()), "sha256": digest(path)} for path in
                       (reference_json, reference_png, candidate_json, candidate_png)],
            "measurements": _compare.compare(reference, candidate), "status": "open",
            "limit": "Checks PNG headers and annotated geometry, not image authenticity, animation, textures or visual parity."}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("reference-json", "reference-png", "candidate-json", "candidate-png", "output"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--scenario", required=True)
    args = parser.parse_args()
    result = record(args.reference_json, args.reference_png, args.candidate_json, args.candidate_png,
                    (ROOT / "VERSION").read_text().strip(), args.scenario)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("x", encoding="utf-8") as stream:
        json.dump(result, stream, indent=2)
    print(args.output)


if __name__ == "__main__":
    main()
