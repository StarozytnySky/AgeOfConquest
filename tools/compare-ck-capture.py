"""Compare measured equal-length ground axes and HUD fractions; no original assets are required."""
import argparse
import json
import math
import sys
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
    x, z = vector("axisX"), vector("axisZ")
    result = axis_metrics(x, z)
    # A relative angle alone cannot detect a change in tactical world scale.
    # Require an explicit, independently measured world span on both sides.
    if "groundAxisWorldDistance" in data:
        span = float(data["groundAxisWorldDistance"])
        if not math.isfinite(span) or span <= 0:
            raise ValueError("Invalid measured ground-axis distance.")
        result["ground_horizontal_span_per_world_unit_fraction"] = math.hypot(x[0], z[0]) / (span * height)
        result["ground_vertical_span_per_world_unit_fraction"] = math.hypot(x[1], z[1]) / (span * height)
    for name in ("topBarPixels", "bottomBarPixels"):
        pixels = float(data[name])
        if not math.isfinite(pixels) or not 0 <= pixels <= height:
            raise ValueError("Invalid HUD height.")
        result[name + "_fraction"] = pixels / height
    for name in ("portraitFrame", "portraitImage", "infoRect", "minimapRect"):
        if name not in data:
            continue
        rect = data[name]
        width = float(data["width"])
        if not math.isfinite(width) or width <= 0:
            raise ValueError("Invalid image width.")
        x, y, w, h = (float(rect[k]) for k in ("x", "y", "width", "height"))
        if not all(math.isfinite(v) for v in (x, y, w, h)) or min(x, y, w, h) < 0 or x + w > width + .01 or y + h > height + .01:
            raise ValueError("Invalid HUD rectangle: " + name)
        for key, value in (("x", x / width), ("y", y / height), ("width", w / width), ("height", h / height)):
            result[name + "_" + key + "_fraction"] = value
    return result


def compare(reference, capture):
    a, b = metrics(reference), metrics(capture)
    result = {key: {"reference": a[key], "prototype": b[key],
                  "difference": ((b[key] - a[key] + 180) % 360 - 180)
                  if key.endswith("heading_degrees") else b[key] - a[key]}
            for key in a if key in b}
    # Object dimensions are optional manual annotations, never nominal card estimates.
    if reference.get("hasObjectMeasurement") and capture.get("hasObjectMeasurement"):
        label = reference.get("objectLabel")
        if not label or capture.get("objectLabel") != label:
            raise ValueError("Compare only matching annotated object labels and poses.")
        for axis in ("x", "y"):
            def fraction(data):
                value = float(data["objectSizePixels"][axis])
                extent = float(data["width"] if axis == "x" else data["height"])
                if not math.isfinite(value) or not math.isfinite(extent) or not 0 < value <= extent:
                    raise ValueError("Invalid object bounds.")
                return value / extent
            first, second = fraction(reference), fraction(capture)
            result["object_" + ("width" if axis == "x" else "height") + "_fraction"] = {
                "reference": first, "prototype": second, "difference": second - first,
                "candidate_reference_ratio": second / first}
    return result


def camera_profile(axis_x, axis_z, distance, height):
    """Fit a fixed orthographic camera from signed equal ground-axis spans.

    Coordinates use screen X right, screen Y up. Distance is in Unity metres.
    Reject mirrored or sheared observations and excessive residual error.
    """
    values = [*axis_x, *axis_z, distance, height]
    if not all(math.isfinite(v) for v in values) or distance <= 0 or height <= 0:
        raise ValueError("Finite positive distance and viewport height are required")
    xx, xy = axis_x
    zx, zy = axis_z
    horizontal = math.hypot(xx, zx)
    vertical = math.hypot(xy, zy)
    if horizontal <= 0 or vertical <= 0 or vertical > horizontal:
        raise ValueError("Invalid projected ground basis")
    yaw = math.atan2(-zx, xx)
    pitch = math.asin(vertical / horizontal)
    predicted = (horizontal * math.cos(yaw), vertical * math.sin(yaw),
                 -horizontal * math.sin(yaw), vertical * math.cos(yaw))
    residual = math.sqrt(sum((a-b)**2 for a, b in zip((xx, xy, zx, zy), predicted))) / horizontal
    size = height * distance / (2 * horizontal)
    if residual > .025 or not 20 <= math.degrees(pitch) <= 80 or not 10 <= size <= 32:
        raise ValueError("Measurement does not fit supported camera limits (2.5% residual)")
    return {"schema": 1, "pitch": math.degrees(pitch), "yaw": math.degrees(yaw),
            "zoom": size, "relativeResidual": residual,
            "referenceHeight": height, "worldDistance": distance}


def profile_cli(argv):
    """Write a new local profile, without overwriting an existing calibration."""
    parser = argparse.ArgumentParser(description="Fit the measured CK camera")
    parser.add_argument("--axis-x", nargs=2, type=float, required=True)
    parser.add_argument("--axis-z", nargs=2, type=float, required=True)
    parser.add_argument("--distance", type=float, required=True)
    parser.add_argument("--height", type=float, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args(argv)
    profile = camera_profile(args.axis_x, args.axis_z, args.distance, args.height)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("x", encoding="utf-8") as stream:
        json.dump(profile, stream, indent=2)
        stream.write("\n")


if __name__ == "__main__":
    if len(sys.argv) > 1 and sys.argv[1] == "camera-profile":
        profile_cli(sys.argv[2:])
        sys.exit(0)
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("reference", type=Path)
    parser.add_argument("capture", type=Path)
    args = parser.parse_args()
    print(json.dumps(compare(json.loads(args.reference.read_text(encoding="utf-8")),
                             json.loads(args.capture.read_text(encoding="utf-8"))), indent=2))
