"""Check platform settings or compare matched carriage and platform captures."""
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
        region = "floor" if label == "carriage" else label
        raise RuntimeError(f"{view} {region} unchanged for {label}: {changed}/{pixels} pixels changed by >=2")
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


def _view_reports(before, after, edge=False, livery=False, walkers=False):
    previous, current = [json.loads((root / "report.json").read_text()) for root in (before, after)]
    keys = [line + i for line in STRIPS for i in "01"]
    label = "livery" if livery else "platform" if edge else "carriage"
    for field in ("resolution", "renderer", "method", "views"):
        if previous[field] != current[field]:
            raise RuntimeError(f"Mismatched {label} {field}")
    option, marker = ("edge", "edge=") if edge else ("saloon", "doors=")
    if livery:
        option, marker = "livery", "livery="
    if walkers:
        option, marker = "walkers", "commuter="
    if len(current["views"]) != len(keys) or any(not row.startswith(f"[WindowTest] {key} {marker}")
                                                 for key, row in zip(keys, current["views"])):
        raise RuntimeError(f"Expected --{option} camera records")
    return previous, current, label, keys


def compare_walkers(before, after, *, tailoring=False, portrait=False, shoulders=False):
    """Verify the matched walker cameras, then compare specific portrait or clothing regions.

    Centres in the 1920 x 1080 probe are deliberately fixed, not selected
    from the difference image. Motion and likeness still need human review.
    """
    previous, current, _, keys = _view_reports(before, after, walkers=True)
    centres = {"M0": (1103, 403), "M1": (683, 501), "T0": (1082, 400), "T1": (689, 534),
               "C0": (1178, 412), "C1": (816, 476), "I0": (1185, 443), "I1": (805, 518)}
    # Top left of the shoulder and upper sleeve on the same arm in each
    # 0.8.6 reference. Follow the arm's slope without sampling the face.
    arms = {"M0": (1192, 482, 1210, 562), "M1": (784, 595, 816, 678),
            "T0": (1185, 477, 1202, 557), "T1": (813, 610, 830, 698),
            "C0": (978, 497, 960, 576), "C1": (633, 580, 606, 667),
            "I0": (992, 514, 986, 599), "I1": (600, 649, 595, 726)}
    changes = {}
    for key in keys:
        hashes = previous["sha256"][key], current["sha256"][key]
        if not all(isinstance(value, str) for value in hashes):
            raise RuntimeError(f"Missing walker capture digest for {key}")
        x, y = centres[key]
        regions = {"eyes": (x-34, y-13, x+34, y+13), "collar": (x-41, y+70, x+41, y+116)}
        if shoulders:
            sx, sy, ax, ay = arms[key]
            regions = {"shoulder": (sx, sy, sx+96, sy+72),
                       "sleeve": (ax, ay, ax+76, ay+84)}
        elif portrait:
            # The second shot on each platform is closer. Keep the lips
            # clear of the collar and the crown above the eyes.
            mouth = y + (42 if key.endswith("1") else 29)
            regions = {"hair": (x-38, y-65, x+38, y-32),
                       "eyes": regions["eyes"],
                       "mouth": (x-25, mouth-11, x+25, mouth+13)}
        elif tailoring:
            # The nearest sleeve switches sides with the direction of travel.
            # Keep the hair, neck and sleeve separate so a changed face alone
            # cannot satisfy a test of the new clothing.
            left = x-190 if key in ("C1", "I1", "T1") else x+88
            regions = {"hair": (x-38, y-65, x+38, y-32),
                       "collar": regions["collar"],
                       "sleeve": (left, y+124, left+102, y+210)}
        changes[key] = {name: {"rect_px": list(rect), **_compare(
            key, name, rect, before / (key+".png"), after / (key+".png"), hashes)}
            for name, rect in regions.items()}
    return {"before": previous["version"], "after": current["version"], "walkers": changes}


def compare_aisles(before, after):
    """Use separate patches for the first hanging card and the commuters.

    A changed ad cannot make an otherwise identical bench pass. These are
    regression observations, not a score for the quality of the models.
    """
    return _aisle_regions(before, after, {"hanging": (820, 132, 1100, 258), "benches": (600, 362, 1320, 716)})


def compare_straps(before, after):
    """Separate the lower edge of the strap row from the standing passengers.

    Pixel differences only establish a visible change. The moving grip reel
    measures contact directly on the active passenger mesh.
    """
    return _aisle_regions(before, after, {"rings": (636, 288, 1284, 360), "riders": (690, 360, 1230, 760)})


def _aisle_regions(before, after, regions):
    previous, current, _, keys = _view_reports(before, after)
    changes = {}
    for key in keys:
        if not key.endswith("0"):
            continue
        hashes = previous["sha256"][key], current["sha256"][key]
        if not all(isinstance(value, str) for value in hashes):
            raise RuntimeError(f"Missing aisle capture digest for {key}")
        changes[key] = {name: _compare(key, name, rect, before / (key+".png"),
                                      after / (key+".png"), hashes) for name, rect in regions.items()}
    return {"before": previous["version"], "after": current["version"],
            "regions": regions, "aisles": changes}


def _paired_views(before, after, edge=False, livery=False):
    previous, current, label, keys = _view_reports(before, after, edge, livery)
    changes = {}
    for key in keys:
        if livery:
            # Face the body between the door jambs, then look along the
            # belt line. The Marunouchi train is on the opposite side.
            if key[1] == "0":
                rect = (728, 560, 1320, 876)
            else:
                rect = (1032, 810, 1296, 1024) if key == "M1" else (240, 626, 720, 862)
        elif edge:
            # Threshold under the nearest open door, or vents above the destination board.
            if key[1] == "0":
                rect = (832, 520, 1088, 736)
            else:
                rect = (880, 32, 1360, 400) if key == "M1" else (64, 32, 720, 400)
        else:
            # The Marunouchi door faces the opposite platform edge.
            rect = (816, 840, 1104, 1056) if key[1] == "0" else (
                (160, 840, 624, 1056) if key == "M1" else (1296, 840, 1760, 1056))
        hashes = previous["sha256"][key], current["sha256"][key]
        if not all(isinstance(value, str) for value in hashes):
            raise RuntimeError(f"Missing {label} capture digest for {key}")
        changes[key] = {"rect_px": list(rect), **_compare(
            key, label, rect, before / (key + ".png"), after / (key + ".png"), hashes)}
    section = "livery" if livery else "platform" if edge else "floor"
    return {"before": previous["version"], "after": current["version"], section: changes}


def compare_carriages(before, after):
    return _paired_views(before, after, edge=False)


def compare_platforms(before, after):
    return _paired_views(before, after, edge=True)


def compare_liveries(before, after):
    report = _paired_views(before, after, livery=True)
    # These small patches contain only the painted header and the alloy
    # between the window and the door. Keep the existing sill checks too.
    # Jump counts describe high-frequency contrast, not a realism score.
    headers = {}
    for key in ("M1", "T1", "C1", "I1"):
        rect = (950, 31, 1042, 114) if key == "M1" else (502, 174, 644, 256)
        images = []
        for folder in (before, after):
            digest = json.loads((folder / "report.json").read_text())["sha256"][key]
            rgb = _strip(folder / (key + ".png"), rect, digest)
            width = rect[2]-rect[0]
            codes = [2*r + 7*g + b for r, g, b in zip(rgb[::3], rgb[1::3], rgb[2::3])]
            jumps = [abs(v-u) for i, (u, v) in enumerate(zip(codes, codes[1:]), 1) if i % width]
            images.append({"brightness": _brightness(rgb),
                           "mean_horizontal_step": sum(jumps)/(10*len(jumps)),
                           "steps_ge_5": sum(d >= 50 for d in jumps)})
        headers[key] = {"rect_px": list(rect), "before": images[0], "after": images[1]}
    report["headers"] = headers
    # In the T0 view the same blue bench is behind the passenger's left
    # sleeve and the clear glass beside it. Measure that colour boundary
    # independently of the bright hands below and the upper window trim.
    # This is a diagnostic for the fixed camera, not a realism score.
    patches = {"bench": (757, 315, 787, 390), "coat": (816, 315, 846, 390)}
    glass = {"view": "T0", "rect_px": patches}
    for name, folder in (("before", before), ("after", after)):
        digest = json.loads((folder / "report.json").read_text())["sha256"]["T0"]
        values = {}
        for area, rect in patches.items():
            pixels = _strip(folder / "T0.png", rect, digest)
            values[area] = [round(sum(pixels[k::3]) * 3 / len(pixels), 3) for k in range(3)]
        values["rgb_distance"] = round(sum((a-b)**2 for a, b in
                                           zip(values["bench"], values["coat"]))**.5, 3)
        glass[name] = values
    report["glass"] = glass
    return report


if __name__ == "__main__":
    import argparse
    from pathlib import Path

    parser = argparse.ArgumentParser(description="Compare two --saloon, --walkers, --livery or --edge capture folders")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--aisles", action="store_true", help="Compare hanging ads and bench areas in --saloon captures")
    mode.add_argument("--straps", action="store_true", help="Check both the strap row and passenger area in --saloon captures")
    mode.add_argument("--walkers", action="store_true", help="Check the eye and collar areas of matched passing commuters")
    mode.add_argument("--portrait", action="store_true", help="Check hair, eye and mouth areas in --walkers views")
    mode.add_argument("--shoulders", action="store_true", help="Check the shoulder roll and upper sleeve separately in --walkers views")
    mode.add_argument("--tailoring", action="store_true", help="Check hair, collar and sleeve separately in --walkers views")
    mode.add_argument("--livery", action="store_true", help="Compare car sides and window sills")
    mode.add_argument("--edge", action="store_true", help="Compare platform thresholds and overhead fittings")
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    args = parser.parse_args()
    compare = compare_liveries if args.livery else compare_platforms if args.edge else compare_carriages
    if args.aisles:
        compare = compare_aisles
    elif args.straps:
        compare = compare_straps
    elif args.walkers:
        compare = compare_walkers
    elif args.shoulders:
        compare = lambda first, second: compare_walkers(first, second, shoulders=True)
    elif args.portrait:
        compare = lambda first, second: compare_walkers(first, second, portrait=True)
    elif args.tailoring:
        compare = lambda first, second: compare_walkers(first, second, tailoring=True)
    print(json.dumps(compare(args.before, args.after), indent=2))
