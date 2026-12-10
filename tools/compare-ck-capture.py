"""Compare measured equal-length ground axes and HUD fractions; no original assets are required."""
import argparse
import json
import math
from pathlib import Path


def axis_metrics(x, z):
    # The reference vectors must use a bottom-left Y axis, like Unity.
    lx, lz = math.hypot(*x), math.hypot(*z)
    if min(lx, lz) <= 0 or not all(math.isfinite(v) for v in [*x, *z]):
        raise ValueError("Both measured ground vectors must be finite and nonzero.")
    dot = sum(a * b for a, b in zip(x, z)) / (lx * lz)
    return {
        "axis_length_ratio": lx / lz,
        "axis_angle_degrees": math.degrees(math.acos(max(-1, min(1, dot)))),
        "x_heading_degrees": math.degrees(math.atan2(x[1], x[0])),
        "z_heading_degrees": math.degrees(math.atan2(z[1], z[0])),
    }


def metrics(data):
    def vector(name):
        value = data[name]
        return [float(value["x"]), float(value["y"])]
    height = float(data["height"])
    if height <= 0 or not math.isfinite(height):
        raise ValueError("Invalid image height.")
    result = axis_metrics(vector("axisX"), vector("axisZ"))
    for name in ("topBarPixels", "bottomBarPixels"):
        pixels = float(data[name])
        if not math.isfinite(pixels) or not 0 <= pixels <= height:
            raise ValueError("Invalid HUD height.")
        result[name + "_fraction"] = pixels / height
    return result


def compare(reference, capture):
    a, b = metrics(reference), metrics(capture)
    return {key: {"reference": a[key], "prototype": b[key],
                  "difference": ((b[key] - a[key] + 180) % 360 - 180)
                  if key.endswith("heading_degrees") else b[key] - a[key]}
            for key in a}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("reference", type=Path)
    parser.add_argument("capture", type=Path)
    args = parser.parse_args()
    print(json.dumps(compare(json.loads(args.reference.read_text(encoding="utf-8")),
                             json.loads(args.capture.read_text(encoding="utf-8"))), indent=2))
