"""Compare two saved Ōtemachi preset runs offline, with one camera per platform.

python3 -B Tools/check_polish.py Builds/TailorTest/Presets Builds/MitaTest/Presets

The two releases are intentional. Island dimensions come from their OtemachiPlan
definitions, not a measurement inferred from the screenshots.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re

if __package__:
    from .check_journey import verify_png
    from .check_platforms import LINES, SCALES
    from .platform_pixels import inspect_floor
else:
    from check_journey import verify_png
    from check_platforms import LINES, SCALES
    from platform_pixels import inspect_floor


ISLANDS = {"0.8.5": {"width_m": 9.5, "length_m": 170}, "0.8.6": {"width_m": 9, "length_m": 165}}
CUSTOM = {"off": "High without reflections", "plain": "Off pair with Low surface detail",
          "lit": "Off pair with Balanced surface detail"}
# The rectangles in platform_pixels.STRIPS were picked for these views.
VIEWS = {
    "M": "(219.410, 0.000, 210.500) yaw=14 pitch=3",
    "T": "(229.000, -5.280, 2.840) yaw=174 pitch=3",
    "C": "(-0.150, 0.000, 26.100) yaw=-1 pitch=1",
    "I": "(-30.930, 0.000, -116.000) yaw=-18 pitch=4",
}


def _mita_site(view):
    match = re.fullmatch(r"\((-?\d+\.\d{3}), 0\.000, (-?\d+\.\d{3})\) yaw=-18 pitch=4", view)
    if not match:
        raise RuntimeError("Mita camera height or aim changed")
    return tuple(float(n) for n in match.groups())


def _metadata(folder, version):
    path = folder / "report.json"
    if path.is_symlink() or not path.is_file():
        raise RuntimeError(f"Missing preset report in {folder}")
    data = path.read_bytes()
    report = json.loads(data)
    if not isinstance(report, dict) or report.get("version") != version:
        raise RuntimeError(f"Expected the {version} preset report in {folder}")
    if (report.get("renderer") != "Metal" or report.get("resolution") != "1920 × 1080" or
            report.get("custom") != CUSTOM or not isinstance(report.get("method"), str) or
            "still camera, stopped simulation, normal crowd, no HUD" not in report["method"]):
        raise RuntimeError(f"{version} preset settings changed")
    for key in ("views", "floor"):
        if not isinstance(report.get(key), dict) or set(report[key]) != set(LINES):
            raise RuntimeError(f"{version} missing or extra {key}")
    for code, view in report["views"].items():
        if code == "I" and version == "0.8.6" and isinstance(view, str):
            x, z = _mita_site(view)
            old_x, old_z = _mita_site(VIEWS["I"])
            # Allow repositioning with the moved edge or end of the island.
            if abs(x-old_x) <= .25 and abs(z-old_z) <= 2.5:
                continue
        if view != VIEWS[code]:
            raise RuntimeError(f"{version} unexpected camera for {LINES[code]}")
    expected = [(name, quality) for name in LINES.values() for quality in ("Low", "Balanced", "High", "Ultra")]
    samples = report.get("measurements")
    if not isinstance(samples, list) or len(samples) != len(expected):
        raise RuntimeError(f"{version} expected sixteen preset measurements")
    for row, pair in zip(samples, expected):
        if (not isinstance(row, dict) or (row.get("view"), row.get("preset")) != pair or
                type(row.get("cameraRenders")) is not int or row["cameraRenders"] < 120 or
                not isinstance(row.get("intervalsUs"), list) or len(row["intervalsUs"]) != 120 or
                any(type(t) is not int or t <= 0 for t in row["intervalsUs"])):
            raise RuntimeError(f"{version} invalid preset measurement for {pair}")
    keys = {line + suffix for line in LINES for suffix in SCALES}
    hashes = report.get("sha256")
    if (not isinstance(hashes, dict) or set(hashes) != keys or
            not all(isinstance(h, str) for h in hashes.values()) or len(set(hashes.values())) != len(keys) or
            {f.stem for f in folder.glob("*.png")} != keys):
        raise RuntimeError(f"{version} expected 28 distinct preset captures and digests")
    for key, expected_hash in hashes.items():
        image = folder / (key + ".png")
        if verify_png(image, companion=True, dimensions=(1920, 1080)) != expected_hash:
            raise RuntimeError(f"{version} wrong digest for {image.name}")
    return report, hashlib.sha256(data).hexdigest()


def compare(before, after):
    """Return measured changes. Fail if either switch stops working or the response grows."""
    old, old_hash = _metadata(before, "0.8.5")
    new, new_hash = _metadata(after, "0.8.6")
    if old["method"] != new["method"]:
        raise RuntimeError("Mismatched preset capture methods")
    changes = {}
    for code, name in LINES.items():
        first, second = inspect_floor(before, code), inspect_floor(after, code)
        if first != old["floor"][code] or second != new["floor"][code]:
            raise RuntimeError(f"Recorded floor measurements disagree with the images for {name}")
        start = first["reflections"]["mean_abs_rgb"]
        end = second["reflections"]["mean_abs_rgb"]
        if not 0 < end < start:
            raise RuntimeError(f"{name} High versus off response did not decrease ({start:.4f} to {end:.4f})")
        changes[code] = {"name": name, "before": first, "after": second,
                         "reduction_percent": 100 * (start-end) / start}
    a, b = (_mita_site(doc["views"]["I"]) for doc in (old, new))
    return {
        "before": old["version"], "after": new["version"],
        "report_sha256": {"before": old_hash, "after": new_hash},
        "renderer": old["renderer"], "resolution": old["resolution"], "custom": CUSTOM,
        "views": {"before": old["views"], "after": new["views"]},
        "mita": {"island": ISLANDS, "camera_moved": a != b,
                 "site_delta_xz_m": [round(y-x, 3) for x, y in zip(a, b)],
                 "note": "The island is narrower and shorter. The Mita strip can show different scenery."},
        "metric": "Mean absolute RGB difference between High and High without reflections within each run. "
                  "Lower values indicate less response in the sampled strip. This does not measure realism.",
        "floor": changes,
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("before", type=Path, help="0.8.5 Presets directory")
    parser.add_argument("after", type=Path, help="0.8.6 Presets directory")
    args = parser.parse_args()
    try:
        print(json.dumps(compare(args.before, args.after), indent=2, ensure_ascii=False, allow_nan=False))
    except (OSError, RuntimeError, ValueError) as exc:
        parser.error(str(exc))


if __name__ == "__main__":
    main()
