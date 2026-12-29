"""Compare the visible response to two isolated settings in PlatformProbe.cs."""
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


def _strip(path, rect):
    _, raw, stride, channels = read_capture(path, companion=True, dimensions=(1920, 1080))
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


def inspect_floor(folder, line):
    """Check for a visible difference, without scoring realism or proving its cause."""
    rect = STRIPS[line]
    pixels = (rect[2]-rect[0]) * (rect[3]-rect[1])

    def compare(label, first, second):
        a = _strip(folder / f"{line}{first}.png", rect)
        b = _strip(folder / f"{line}{second}.png", rect)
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
            raise RuntimeError(f"{line} floor unchanged for {label}: {changed}/{pixels} pixels changed by >=2")
        return {"mean_abs_rgb": total / (3*pixels), "changed_pixels": changed,
                "changed_fraction": changed / pixels}

    return {"rect_px": list(rect), "pixels": pixels,
            "reflections": compare("reflections", "2", "off"),
            "detail": compare("detail", "plain", "lit")}
