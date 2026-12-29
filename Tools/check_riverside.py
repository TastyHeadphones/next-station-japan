"""Capture reproducible platform comparisons in a separate, silent macOS player."""
import argparse
import json
from pathlib import Path
import shutil
import struct
import sys
import tempfile

import check_mac_window as window
from check_journey import verify_png

VIEWS = ("island", "quiet", "river", "dusk", "rain", "west")


def configure(work):
    window.configure(work)
    scripts = work / "Assets/Scripts"
    for name in ("CounterProbe", "PostcardProbe", "WindowProbe"):
        (scripts / (name + ".cs")).unlink()
    shutil.copyfile(Path(__file__).with_name("RiversideProbe.cs"), scripts / "RiversideProbe.cs")


def capture(work, app, output):
    folder = work / "RiverViews"
    folder.mkdir()
    options = ["-screen-fullscreen", "0", "-screen-width", "1920", "-screen-height", "1080",
               "-nsj-river-shots", str(folder)]
    rows = window.check(app, work / "river.log", options, "PASS-Riverside")
    if len(rows) != len(VIEWS) + 1:
        raise RuntimeError("Unexpected number of platform records")
    checksums = {}
    for name, row in zip(VIEWS, rows):
        path = folder / (name + ".png")
        checksums[name] = verify_png(path, companion=True)
        with path.open("rb") as stream:
            dimensions = struct.unpack_from(">II", stream.read(24), 16)
        if dimensions != (1920, 1080) or not row.startswith(f"[WindowTest] River {name} site="):
            raise RuntimeError("Bad view or resolution for " + name)
    if len(set(checksums.values())) != len(VIEWS) or set(folder.iterdir()) != {folder / (n + ".png") for n in VIEWS}:
        raise RuntimeError("Duplicate or unexpected frame")
    report = {"version": rows[-1].split()[-1], "renderer": "Metal", "resolution": "1920 × 1080",
              "settings": "Ultra, first person, no HUD, simulation frozen", "views": rows[:-1],
              "sha256": checksums}
    (folder / "report.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n")
    shutil.copytree(folder, output)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--captures", required=True, type=Path)
    parser.add_argument("--unity", type=Path)
    args = parser.parse_args()
    if sys.platform != "darwin" or args.captures.exists() or args.captures.is_symlink():
        parser.error("Choose a new capture directory in a macOS desktop session")
    version = (window.ROOT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
    editor = args.unity or Path("/Applications/Unity/Hub/Editor") / version / "Unity.app/Contents/MacOS/Unity"
    if not editor.is_file():
        parser.error("Pass --unity with the installed editor executable")
    with tempfile.TemporaryDirectory(prefix="nsj-river-") as temp:
        work = Path(temp)
        configure(work)
        capture(work, window.build(work, editor), args.captures)


if __name__ == "__main__":
    main()
