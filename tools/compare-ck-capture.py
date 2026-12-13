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
    if "groundAxisWorldDistance" in data and data.get("hasGroundAxisWorldDistance", True):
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


def camera_profile(axis_x, axis_z, distance, height, authored=False, sprite_scale=None):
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
    if not math.isfinite(horizontal) or not math.isfinite(vertical) or horizontal <= 0 or vertical <= 0 or vertical > horizontal:
        raise ValueError("Invalid projected ground basis")
    yaw = math.atan2(-zx, xx)
    pitch = math.asin(vertical / horizontal)
    predicted = (horizontal * math.cos(yaw), vertical * math.sin(yaw),
                 -horizontal * math.sin(yaw), vertical * math.cos(yaw))
    residual = math.sqrt(sum((a-b)**2 for a, b in zip((xx, xy, zx, zy), predicted))) / horizontal
    size = height * distance / (2 * horizontal)
    minimum = 5 if authored else 10
    if not math.isfinite(residual) or not math.isfinite(size) or residual > .025 or not 20 <= math.degrees(pitch) <= 80 or not minimum <= size <= 32:
        raise ValueError("Measurement does not fit supported camera limits (2.5% residual)")
    if sprite_scale is None:
        sprite_scale = 44 / 64 if authored else 1
    if not math.isfinite(sprite_scale) or not (.625 if authored else .75) <= sprite_scale <= 1.25:
        raise ValueError("Sprite scale outside supported profile limits")
    return {"schema": 1, "pitch": math.degrees(pitch), "yaw": math.degrees(yaw),
            "zoom": size, "relativeResidual": residual, "spriteScale": sprite_scale,
            "referenceHeight": height, "worldDistance": distance}


def camera_profile_batch(document, authored=False, sprite_scale=None):
    """Fit several independently annotated spans at one viewport height, rejecting disagreement.

    Each sample supplies signed screen-up vectors for +world X and +world Z of the
    same known length. Normalize each by its own length before fitting. This checks
    consistency of manual measurements, not independence or authenticity of the image.
    """
    if document.get("reference") != "Celtic Kings: Rage of War":
        raise ValueError("Measurements must identify the original Celtic Kings")
    height = float(document["referenceHeight"])
    samples = document["samples"]
    if not isinstance(samples, list) or not 3 <= len(samples) <= 64:
        raise ValueError("Supply 3–64 independently annotated equal-axis pairs")
    vectors, ids = [], set()
    for row in samples:
        label = row.get("id")
        if not isinstance(label, str) or not label.strip() or label in ids:
            raise ValueError("Sample identifiers must be unique and nonempty")
        ids.add(label)
        span = float(row["groundAxisWorldDistance"])
        axes = [float(row[axis][component]) for axis in ("axisX", "axisZ") for component in ("x", "y")]
        # Validate each observation before averaging; contradictory or mirrored pairs
        # must not cancel into an apparently valid camera.
        camera_profile(axes[:2], axes[2:], span, height, authored, sprite_scale)
        vector = tuple(v / span for v in axes)
        if not all(math.isfinite(v) for v in vector):
            raise ValueError("Invalid normalized ground span")
        vectors.append((label, vector))
    mean = tuple(math.fsum(v[i] / len(vectors) for _, v in vectors) for i in range(4))
    profile = camera_profile(mean[:2], mean[2:], 1, height, authored, sprite_scale)
    yaw, pitch = (math.radians(profile[k]) for k in ("yaw", "pitch"))
    density = height / (2 * profile["zoom"])
    vertical = density * math.sin(pitch)
    predicted = (density * math.cos(yaw), vertical * math.sin(yaw),
                 -density * math.sin(yaw), vertical * math.cos(yaw))
    residuals = [{"id": label, "relativeResidual": math.hypot(*(a-b for a,b in zip(v,predicted))) / density}
                 for label, v in vectors]
    worst = max(r["relativeResidual"] for r in residuals)
    if not math.isfinite(worst) or worst > .025:
        raise ValueError("Independent ground spans disagree with one camera (2.5% residual)")
    profile["relativeResidual"] = worst
    return {**profile, "sampleCount": len(vectors), "samples": residuals,
            "status": "open", "limit": "Manual reference consistency only; not a runtime or visual parity pass."}


def authored_anchor_residuals(evidence):
    """Check a fixed, axis-aligned authored projection against manually matched anchors.

    Source Y and screenshot Y increase downwards. Height moves upward on screen.
    Fit only translation: do not fit pitch, density or height from the same few anchors.
    """
    projection = evidence["projection"]
    pitch = math.radians(float(projection["pitch_degrees"]))
    source_units = float(projection["source_units_per_world_m"])
    density = float(projection["reference_pixels_per_world_m"])
    height_mm = float(projection["height_mm_per_sample"])
    if (float(projection["yaw_degrees"]) != 0 or
            not all(math.isfinite(x) and x > 0 for x in (source_units, density, height_mm)) or
            not math.radians(20) <= pitch <= math.radians(80)):
        raise ValueError("An explicit finite axis-aligned authored model is required")
    offsets = []
    anchors = projection["building_matches"]
    if len(anchors) < 3 or len({(a["source_x"], a["source_y"]) for a in anchors}) < 3:
        raise ValueError("At least three distinct anchors are required")
    for anchor in anchors:
        x, y, h, sx, sy = (float(anchor[k]) for k in ("source_x", "source_y", "raw_height", "screen_x", "screen_y"))
        if not all(math.isfinite(v) for v in (x, y, h, sx, sy)):
            raise ValueError("Non-finite anchor")
        predicted_x = density * x / source_units
        predicted_y = density * (math.sin(pitch) * y / source_units - math.cos(pitch) * h * height_mm / 1000)
        offsets.append((sx - predicted_x, sy - predicted_y))
    dx = sum(a for a, _ in offsets) / len(offsets)
    dy = sum(b for _, b in offsets) / len(offsets)
    residuals = [{"label": a.get("class_name", ""), "x": x - dx, "y": y - dy}
                 for a, (x, y) in zip(anchors, offsets)]
    return {"anchorCount": len(anchors), "translation": {"x": dx, "y": dy},
            "maxAbsX": max(abs(r["x"]) for r in residuals),
            "maxAbsY": max(abs(r["y"]) for r in residuals),
            "rmsPixels": math.sqrt(sum(r["x"]**2 + r["y"]**2 for r in residuals) / len(residuals)),
            "residuals": residuals, "referenceImageSha256": evidence.get("reference_image_sha256"),
            "status": "open", "limit": "Fixed-model residuals from recorded anchors, not a new screenshot or runtime parity check."}


def profile_cli(argv):
    """Write a new local profile, without overwriting an existing calibration."""
    parser = argparse.ArgumentParser(description="Fit the measured CK camera")
    parser.add_argument("--axis-x", nargs=2, type=float, required=True)
    parser.add_argument("--axis-z", nargs=2, type=float, required=True)
    parser.add_argument("--distance", type=float, required=True)
    parser.add_argument("--height", type=float, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--authored", action="store_true", help="Use authored-map zoom and sprite-scale limits")
    parser.add_argument("--sprite-scale", type=float, help="Explicit measured sprite scale, not a fitting parameter")
    args = parser.parse_args(argv)
    profile = camera_profile(args.axis_x, args.axis_z, args.distance, args.height, args.authored, args.sprite_scale)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("x", encoding="utf-8") as stream:
        json.dump(profile, stream, indent=2)
        stream.write("\n")


def batch_profile_cli(argv):
    """Write a multi-observation profile without replacing existing local calibration."""
    parser = argparse.ArgumentParser(description="Fit a camera from several measured original ground spans")
    parser.add_argument("--measurements", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--authored", action="store_true")
    parser.add_argument("--sprite-scale", type=float)
    args = parser.parse_args(argv)
    profile = camera_profile_batch(json.loads(args.measurements.read_text(encoding="utf-8-sig")),
                                   args.authored, args.sprite_scale)
    # The runtime profile loader has an 8 KiB bound. Keep it valid even for long sample labels.
    text = json.dumps(profile, indent=2) + "\n"
    if len(text.encode("utf-8")) > 8192:
        raise ValueError("Profile exceeds the runtime limit; shorten sample identifiers")
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("x", encoding="utf-8") as stream:
        stream.write(text)


if __name__ == "__main__":
    if len(sys.argv) > 1 and sys.argv[1] == "camera-profile-batch":
        batch_profile_cli(sys.argv[2:])
        sys.exit(0)
    if len(sys.argv) > 1 and sys.argv[1] == "authored-anchors":
        parser = argparse.ArgumentParser(description="Review recorded authored camera anchors")
        parser.add_argument("evidence", type=Path)
        args = parser.parse_args(sys.argv[2:])
        print(json.dumps(authored_anchor_residuals(json.loads(args.evidence.read_text(encoding="utf-8-sig"))), indent=2))
        sys.exit(0)
    if len(sys.argv) > 1 and sys.argv[1] == "camera-profile":
        profile_cli(sys.argv[2:])
        sys.exit(0)
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("reference", type=Path)
    parser.add_argument("capture", type=Path)
    args = parser.parse_args()
    print(json.dumps(compare(json.loads(args.reference.read_text(encoding="utf-8")),
                             json.loads(args.capture.read_text(encoding="utf-8"))), indent=2))
