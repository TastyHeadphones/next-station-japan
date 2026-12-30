"""Trace a single Ōtemachi visit in an isolated, silent Mac build and publish a bilingual guide."""
import argparse
import csv
import hashlib
import json
import math
from pathlib import Path
import re
import shutil
import tempfile

if __package__:
    from . import check_mac_window as window
else:
    import check_mac_window as window

ROOT = Path(__file__).resolve().parent
IDS = ("start redStairs hall bank passage link blueStairs tozai return junction "
       "greenStairs chiyoda south gates greyStairs mita").split()
LINES = "MMTTTTTTCCCCIIII"
LEVELS = "2211112321121112"
COUNTS = "1111111222233334"


def configure(work):
    window.configure(work)
    scripts = work / "Assets/Scripts"
    for name in ("Counter", "Postcard", "Window"):
        (scripts / (name + "Probe.cs")).unlink()
    shutil.copyfile(ROOT / "StationWalkProbe.cs", scripts / "StationWalkProbe.cs")


def capture(app, work):
    folder = work / "Photos"
    folder.mkdir()
    return window.check(app, work / "tour.log", [
        "-screen-fullscreen", "0", "-screen-width", "1920", "-screen-height", "1080",
        "-nsj-station-walk", str(folder.resolve())], "PASS-Walk")


def inspect(stream):
    """Use measured 3D stride lengths, counting the shared steps only once per traversal."""
    rows = csv.DictReader(stream)
    if rows.fieldnames != "step id line level count x y z yaw pitch platform".split():
        raise ValueError("Unexpected path header")
    distance = 0.0
    last = None
    steps = count = 0
    stops = []
    seen = []
    for r in rows:
        pos = tuple(float(r[k]) for k in ("x", "y", "z"))
        if not all(math.isfinite(value) for value in (*pos, float(r["yaw"]), float(r["pitch"]))):
            raise ValueError("Invalid coordinate")
        index, current = int(r["step"]), int(r["count"])
        if r["line"] not in ("M", "T", "C", "I") or r["platform"] not in ("0", "1"):
            raise ValueError("Invalid station")
        if r["platform"] == "1" and r["line"] not in seen:
            seen.append(r["line"])
        if current != len(seen) or current not in (count, count+1) or "".join(seen) != "MTCI"[:current]:
            raise ValueError("Unexpected platform stamp sequence")
        count = current
        if r["id"]:
            i = len(stops)
            if i >= len(IDS) or r["id"] != IDS[i] or str(current) != COUNTS[i] or r["level"] != LEVELS[i]:
                raise ValueError("Unexpected landmark at " + r["id"])
            if index != steps or (last is not None and pos != last):
                raise ValueError("Moved between walking and taking the photo")
            if r["line"] != "MTCI"[count-1] or (r["platform"] == "1") != (i in (0, 1, 7, 11, 15)):
                raise ValueError("Landmark on the wrong platform")
            if abs(pos[1] - (2 - int(r["level"])) * 5.28) > .02:
                raise ValueError("Wrong floor height")
            stops.append(dict(id=r["id"], line=LINES[i], active=r["line"], image=f"{i+1:02d}.jpg",
                              level=int(r["level"]), metres=round(distance, 2), x=pos[0], z=pos[2]))
        else:
            if last is None or index != steps+1 or r["level"] not in ("1", "2", "3"):
                raise ValueError("Missing walk step")
            length = math.dist(last, pos)
            if not 0 < length <= .181:
                raise ValueError("Discontinuous stride")
            distance += length
            steps += 1
        last = pos
    if len(stops) != 16 or stops[-1]["metres"] != round(distance, 2) or not 730 < distance < 790:
        raise ValueError("Incomplete tour")
    return {"points": stops, "steps": steps, "metres": round(distance, 2), "visited": seen}


def publish(work, output):
    folder = work / "Photos"
    log = work / "tour.log"
    with (folder / "path.csv").open(encoding="utf-8-sig") as stream:
        report = inspect(stream)
    lines = window.check_records(log, "PASS-Walk")
    end = re.fullmatch(r"\[WindowTest\] PASS-Walk ([0-9.]+) (\d+) 16", lines[-1])
    if not end or int(end[2]) != report["steps"] or len(lines) != 17:
        raise ValueError("Incomplete camera log")
    report["version"] = end[1]
    report["sha256"] = {}
    for i, point in enumerate(report["points"], 1):
        if not lines[i-1].startswith(f'[WindowTest] Walk {i} {point["id"]} '):
            raise ValueError("Unexpected landmark log")
        name = point["image"]
        data = (folder / name).read_bytes()
        if not (data.startswith(b"\xff\xd8") and data.endswith(b"\xff\xd9") and
                b"\xff\xc0\x00\x11\x08\x04\x38\x07\x80" in data):
            raise ValueError("Expected a 1920 by 1080 JPEG")
        report["sha256"][name] = hashlib.sha256(data).hexdigest()
    if len(set(report["sha256"].values())) != len(IDS):
        raise ValueError("Duplicate view")
    report["sha256"]["path.csv"] = hashlib.sha256((folder / "path.csv").read_bytes()).hexdigest()
    output.parent.mkdir(parents=True, exist_ok=True)
    if output.exists():
        raise FileExistsError(output)
    with tempfile.TemporaryDirectory(dir=output.parent) as d:
        stage = Path(d) / "walk"
        stage.mkdir()
        for name in report["sha256"]:
            shutil.copyfile(folder / name, stage / name)
        shutil.copyfile(ROOT.parent / "Docs/StationWalk/index.html", stage / "index.html")
        manifest = json.dumps(report, indent=2)
        (stage / "report.json").write_text(manifest+"\n")
        (stage / "walk.js").write_text("window.walk = " + manifest + ";\n")
        stage.rename(output)
    return report


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--unity", type=Path)
    parser.add_argument("--captures", required=True, type=Path)
    args = parser.parse_args()
    if args.captures.exists():
        parser.error("Choose a new output directory")
    settings = (ROOT.parent / "ProjectSettings/ProjectVersion.txt").read_text()
    version = re.search(r"^m_EditorVersion: (\S+)", settings, re.M)[1]
    unity = args.unity or Path("/Applications/Unity/Hub/Editor") / version / "Unity.app/Contents/MacOS/Unity"
    with tempfile.TemporaryDirectory() as d:
        w = Path(d)
        configure(w)
        capture(window.build(w, unity), w)
        print(publish(w, args.captures)["metres"], "m walked")
