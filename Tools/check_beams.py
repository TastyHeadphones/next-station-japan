"""Offline regression check for truck headlight beams in the fixed 1920x1080 truck camera."""
import json
import math
from pathlib import Path

if __package__:
    from . import platform_pixels
else:
    import platform_pixels

# Fixed regions (left, top, right, bottom), half-open, in the truck camera.
BEAM = {"ahead": (310, 815, 620, 935), "front": (410, 760, 545, 825)}
CONTROL = {"building": (240, 185, 690, 315), "rails": (1480, 650, 1760, 920)}
OBSERVED = {"behind": (1140, 380, 1235, 442)}
REGIONS = {**BEAM, **CONTROL, **OBSERVED}
# One bounding strip per image, so each capture is decoded only once.
BOUNDS = (min(r[0] for r in REGIONS.values()), min(r[1] for r in REGIONS.values()),
          max(r[2] for r in REGIONS.values()), max(r[3] for r in REGIONS.values()))
JOURNEY = {"line": "JY", "origin": "原宿", "destination": "渋谷"}
MATCHED = ("continuity", "external", "oneSecondMetres")

MIN_RISE, MIN_LIT = 5.0, 0.25      # night beam: median code rise, fraction brightened
MAX_RISE, MAX_LIT = 2.0, 0.05      # day and night controls
STEP = 100                         # per-pixel rise of 10 display codes, in tenths


def _report(root, mode):
    where = root / mode / "report.json"
    try:
        report = json.loads(where.read_text(encoding="utf-8"))
        digest = report["sha256"]["Road"]
    except (OSError, ValueError, KeyError, TypeError) as error:
        raise ValueError(f"Bad report {where}: {error}") from None
    if not isinstance(digest, str) or not digest:
        raise ValueError(f"Missing Road digest in {where}")
    for key, expected in JOURNEY.items():
        if report.get(key) != expected:
            raise ValueError(f"{where} {key} is {report.get(key)!r}, expected {expected!r}")
    external = report.get("external")
    if not isinstance(external, list) or not all(isinstance(x, str) for x in external) \
            or "Road" not in external:
        raise ValueError(f"{where} external must be a list of captures including Road")
    metres = report.get("oneSecondMetres")
    if isinstance(metres, bool) or not isinstance(metres, (int, float)) \
            or not math.isfinite(metres) or metres <= 0:
        raise ValueError(f"{where} oneSecondMetres is {metres!r}")
    if not isinstance(report.get("continuity"), dict) or not report["continuity"]:
        raise ValueError(f"Missing continuity in {where}")
    if mode == "Night":
        if report.get("roadLighting") != "night":
            raise ValueError(f"{where} roadLighting is {report.get('roadLighting')!r}, expected 'night'")
    elif "roadLighting" in report:
        raise ValueError(f"{where} Day report has roadLighting {report['roadLighting']!r}")
    return report


def _capture(root, mode, digest):
    path = root / mode / "Road.png"
    try:
        # Module attribute lookup, so tests can patch platform_pixels._strip.
        return platform_pixels._strip(path, BOUNDS, digest)
    except (OSError, RuntimeError, ValueError, KeyError, IndexError, TypeError) as error:
        raise ValueError(f"Bad capture {path}: {error}") from None


def _crop(strip, rect):
    left, top, right, _ = BOUNDS
    width = right - left
    if len(strip) != width * (BOUNDS[3] - top) * 3:
        raise ValueError(f"Unexpected strip size {len(strip)}")
    l, t, r, b = rect
    out = bytearray()
    for y in range(t, b):
        p = ((y - top) * width + (l - left)) * 3
        out += strip[p:p + (r - l) * 3]
    return out


def _measure(a, b):
    codes = lambda rgb: [2*r + 7*g + bl for r, g, bl in zip(rgb[::3], rgb[1::3], rgb[2::3])]
    lit = sum(q - p >= STEP for p, q in zip(codes(a), codes(b))) / (len(a) // 3)
    before, after = platform_pixels._brightness(a), platform_pixels._brightness(b)
    return {"before": before, "after": after,
            "p50_rise": round(after["p50"] - before["p50"], 1), "brightened": round(lit, 4)}


def compare(before: Path, after: Path) -> dict:
    """Return measurements when every check passes; raise ValueError on any failure."""
    before, after = Path(before), Path(after)
    reports = {(root, mode): _report(root, mode) for root in (before, after) for mode in ("Day", "Night")}
    for key in MATCHED:
        if len({json.dumps(r[key], sort_keys=True) for r in reports.values()}) != 1:
            raise ValueError(f"Mismatched {key} evidence")
    for root in (before, after):
        if reports[root, "Day"]["sha256"]["Road"] == reports[root, "Night"]["sha256"]["Road"]:
            raise ValueError(f"Day and Night captures share a digest in {root}")

    failures, regions = [], {}
    for mode in ("Day", "Night"):
        a_strip, b_strip = (_capture(root, mode, reports[root, mode]["sha256"]["Road"])
                            for root in (before, after))
        regions[mode] = {}
        for name, rect in REGIONS.items():
            m = regions[mode][name] = {"rect_px": list(rect),
                                       **_measure(_crop(a_strip, rect), _crop(b_strip, rect))}
            if mode == "Night" and name in BEAM:
                if m["p50_rise"] < MIN_RISE or m["brightened"] < MIN_LIT:
                    failures.append(f"Night {name}: beam effect missing")
            elif name not in OBSERVED and (m["p50_rise"] > MAX_RISE or m["brightened"] > MAX_LIT):
                failures.append(f"{mode} {name}: materially brightened")
    if failures:
        raise ValueError("; ".join(failures))
    return {"passed": True, "failures": [], **JOURNEY, "regions": regions}


if __name__ == "__main__":
    import argparse
    import sys

    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    args = parser.parse_args()
    try:
        result = compare(args.before, args.after)
    except ValueError as error:
        print(json.dumps({"passed": False, "error": str(error)}, indent=2, ensure_ascii=False))
        sys.exit(1)
    print(json.dumps(result, indent=2, ensure_ascii=False))
