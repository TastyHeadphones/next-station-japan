"""Check platform settings or compare the floors in two sets of carriage views."""
import json


if __package__:
    from .check_journey import read_capture
else:
    from check_journey import read_capture


# Lower strips of paving in the four fixed views. Avoid the Mita carriage,
# platform edges and nearest commuters. Bounds are half-open.
STRIPS = {
    "M": (320, 832, 1536, 1056),
    "T": (768, 832, 1408, 1056),
    "C": (192, 832, 1696, 1056),
    "I": (928, 832, 1504, 1056),
}


def _unfilter(row, above, mode):
    # RGB channels predict independently. The first pixel sees a black left neighbour.
    if mode == 1:  # Sub
        for i in range(3, len(row)):
            row[i] = (row[i] + row[i-3]) & 255
    elif mode == 2:  # Up
        for i, b in enumerate(above):
            row[i] = (row[i] + b) & 255
    elif mode == 3:  # Average
        for i, b in enumerate(above):
            a = row[i-3] if i >= 3 else 0
            row[i] = (row[i] + ((a+b) >> 1)) & 255
    elif mode == 4:  # Paeth
        for i, b in enumerate(above):
            a = row[i-3] if i >= 3 else 0
            c = above[i-3] if i >= 3 else 0
            da, db, dc = abs(b-c), abs(a-c), abs(a+b-2*c)
            prediction = a if da <= db and da <= dc else b if db <= dc else c
            row[i] = (row[i] + prediction) & 255


def _strip(path, rect, expected=None):
    digest, raw, stride, channels = read_capture(path, companion=True, dimensions=(1920, 1080))
    if expected is not None and expected != digest:
        raise RuntimeError(f"Wrong capture digest for {path.name}")
    left, top, right, bottom = rect
    # Start at the last row whose filter needs no preceding scanline.
    start = top
    while start and raw[start*stride] > 1:
        start -= 1
    above = bytes(right*3)
    result = bytearray()
    for y in range(start, bottom):
        p = y*stride
        row = bytearray(raw[p+1:p+1+right*channels])
        if channels == 4:
            del row[3::4]
        _unfilter(row, above, raw[p])
        if y >= top:
            result.extend(row[left*3:])
        above = row
    return result


def _brightness(rgb):
    """Nearest-rank percentiles of display codes, independent of the display's physical output."""
    # Integer tenths preserve the 2:7:1 channel weighting, including at the cutoffs.
    codes = sorted(2*r + 7*g + b for r, g, b in zip(rgb[::3], rgb[1::3], rgb[2::3]))
    return {f"p{p:02}": codes[(len(codes)*p - 1)//100] / 10 for p in (5, 50, 95)}


def _compare(view, label, rect, first, second, digests=(None, None)):
    pixels = (rect[2]-rect[0]) * (rect[3]-rect[1])
    a = _strip(first, rect, digests[0])
    b = _strip(second, rect, digests[1])
    total = changed = 0
    for i in range(0, len(a), 3):
        r = abs(a[i]-b[i])
        g = abs(a[i+1]-b[i+1])
        blue = abs(a[i+2]-b[i+2])
        total += r + g + blue
        changed += max(r, g, blue) >= 2
    # Discount one-code rounding noise and isolated specks. Only 0.1% of
    # the strip has to respond, so subtle reflections can still pass.
    if changed * 1000 < pixels:
        raise RuntimeError(f"{view} floor unchanged for {label}: {changed}/{pixels} pixels changed by >=2")
    result = {"mean_abs_rgb": total / (3*pixels), "changed_pixels": changed,
              "changed_fraction": changed / pixels}
    if label == "carriage":
        result["brightness"] = {"before": _brightness(a), "after": _brightness(b)}
    return result


def inspect_floor(folder, line):
    """Check for a visible difference, without scoring realism or proving its cause."""
    rect = STRIPS[line]
    pixels = (rect[2]-rect[0]) * (rect[3]-rect[1])

    def compare(label, first, second):
        return _compare(line, label, rect, folder / f"{line}{first}.png", folder / f"{line}{second}.png")

    return {"rect_px": list(rect), "pixels": pixels,
            "reflections": compare("reflections", "2", "off"),
            "detail": compare("detail", "plain", "lit")}


def compare_carriages(before, after):
    """Use the aisle and doorway crops in the eight fixed SaloonViews cameras."""
    previous, current = [json.loads((root / "report.json").read_text()) for root in (before, after)]
    keys = [line + i for line in STRIPS for i in "01"]
    for field in ("resolution", "renderer", "method", "views"):
        if previous[field] != current[field]:
            raise RuntimeError("Mismatched carriage " + field)
    if len(current["views"]) != len(keys) or any(
            not row.startswith("[WindowTest] " + key + " doors=")
            for key, row in zip(keys, current["views"])):
        raise RuntimeError("Expected --saloon camera records")
    changes = {}
    for key in keys:
        # The Marunouchi door faces the opposite platform edge.
        rect = (816, 840, 1104, 1056) if key[1] == "0" else (
            (160, 840, 624, 1056) if key == "M1" else (1296, 840, 1760, 1056))
        hashes = previous["sha256"][key], current["sha256"][key]
        if not all(isinstance(value, str) for value in hashes):
            raise RuntimeError("Missing carriage capture digest for " + key)
        changes[key] = {"rect_px": list(rect), **_compare(
            key, "carriage", rect, before / (key + ".png"), after / (key + ".png"), hashes)}
    return {"before": previous["version"], "after": current["version"], "floor": changes}


if __name__ == "__main__":
    import argparse
    from pathlib import Path

    parser = argparse.ArgumentParser(description="Compare two --saloon capture folders")
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    args = parser.parse_args()
    print(json.dumps(compare_carriages(args.before, args.after), indent=2))
