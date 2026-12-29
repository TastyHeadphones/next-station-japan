"""Capture the exposed platforms and test the floor and water reflection selection on Metal."""

import argparse
import hashlib
import json
from pathlib import Path
import re
import shutil
import sys
import tempfile

if __package__:
    from . import check_mac_window as window
    from .check_journey import verify_png
    from .platform_pixels import _strip
else:
    import check_mac_window as window
    from check_journey import verify_png
    from platform_pixels import _strip

ROOT = Path(__file__).resolve().parents[1]
PHOTOS = ("Local", "Crossing", "Rapid")
VIEWS = (*PHOTOS, "Detail0", "Detail1", "Detail2", "Detail3", "NoMirror", "Dusk", "Night",
         "DryEnd", "RainEnd", "SnowEnd", "Rain", "Shinjuku", "Underground")
WATER_OR_STONE = {"Crossing", "Rain", "RainEnd", "Underground"}
FLOOR = (624, 765, 1248, 995)
END = (845, 429, 965, 522)


def configure(work):
    window.configure(work)
    scripts = work / "Assets/Scripts"
    for script in ("WindowProbe", "CounterProbe", "PostcardProbe"):
        (scripts / (script + ".cs")).unlink()
    shutil.copyfile(Path(__file__).with_name("PlatformPavingProbe.cs"), scripts / "PlatformPavingProbe.cs")


def read_log(log, earlier=False):
    records = [line for line in log.read_text(errors="replace").splitlines() if line.startswith("[WindowTest]")]
    if len(records) != len(VIEWS)+1 or not re.fullmatch(r"\[WindowTest\] PASS-Paving \d+\.\d+\.\d+", records[-1]):
        raise ValueError("Incomplete paving run")
    positions = {}
    for name, row in zip(VIEWS, records):
        prefix = "[WindowTest] Paving " + name + " "
        pose, sep, active = row.partition(" mirror=")
        mirror = name not in ("Detail0", "NoMirror") if earlier else name in WATER_OR_STONE
        if not pose.startswith(prefix) or not sep or active != str(int(mirror)):
            raise ValueError("Unexpected reflection pass or view in " + name)
        weather = 1 if name.startswith("Rain") else 2 if name == "SnowEnd" else 0
        preset = int(name[-1]) if name.startswith("Detail") else 3
        if not pose.endswith(f" weather={weather} preset={preset}"):
            raise ValueError("Unexpected weather or preset in " + name)
        positions[name] = pose[len(prefix):].split(" weather=")[0]
    for group in (("Detail0", "Detail1", "Detail2", "Detail3", "NoMirror", "Rain"),
                  ("DryEnd", "RainEnd", "SnowEnd")):
        if len({positions[key] for key in group}) != 1:
            raise ValueError("Moved between exposures")
    return records[-1].split()[-1], positions


def difference(first, second, region):
    a, b = (_strip(f, region) for f in (first, second))
    return sum(abs(x-y) for x, y in zip(a, b)) / len(a)


def validate(folder, log, earlier=False):
    version, cameras = read_log(log, earlier)
    frames = {name: folder / (name+".png") for name in VIEWS}
    digests = {name: verify_png(file, companion=True, dimensions=(1920, 1080))
               for name, file in frames.items()}
    # The only legitimate exact repeat is a matte surface with the mirror disabled.
    independent = [v for k, v in digests.items() if k != "NoMirror"]
    if len(set(independent)) != len(independent) or any(
            digests["NoMirror"] == digests[name] for name in VIEWS if name not in ("Detail3", "NoMirror")):
        raise ValueError("Duplicate exposure")
    photos = {}
    for name in PHOTOS:
        data = (folder / (name+".jpg")).read_bytes()
        if not data.startswith(b"\xff\xd8") or not data.endswith(b"\xff\xd9"):
            raise ValueError("Missing print for " + name)
        photos[name] = hashlib.sha256(data).hexdigest()
    metrics = {
        "ultra_vs_no_reflections": difference(frames["Detail3"], frames["NoMirror"], FLOOR),
        "exposed_dry_vs_rain": difference(frames["DryEnd"], frames["RainEnd"], END),
        "exposed_dry_vs_snow": difference(frames["DryEnd"], frames["SnowEnd"], END),
    }
    if not earlier:
        if metrics["ultra_vs_no_reflections"] > 1:
            raise ValueError("Dry finish still responds to a mirror toggle")
        if min(metrics["exposed_dry_vs_rain"], metrics["exposed_dry_vs_snow"]) < 2:
            raise ValueError("Exposed platform did not respond to weather")
    return {"version": version, "resolution": [1920, 1080], "renderer": "Metal", "cameras": cameras,
            "sha256": digests, "photo_sha256": photos, "mean_absolute_rgb_8bit": metrics}


def publish(folder, log, output, earlier=False):
    report = validate(folder, log, earlier)
    if output.exists() or output.is_symlink():
        raise FileExistsError(output)
    output.mkdir(parents=True)
    for name in VIEWS:
        shutil.copyfile(folder / (name+".png"), output / (name+".png"))
    for name in PHOTOS:
        shutil.copyfile(folder / (name+".jpg"), output / (name+".jpg"))
    (output / "report.json").write_text(json.dumps(report, ensure_ascii=False, indent=2)+"\n")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--captures", type=Path, required=True)
    parser.add_argument("--unity", type=Path)
    args = parser.parse_args()
    if sys.platform != "darwin" or args.captures.exists() or args.captures.is_symlink():
        parser.error("Use a Mac desktop and a fresh capture directory")
    version = (ROOT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
    editor = args.unity or Path("/Applications/Unity/Hub/Editor") / version / "Unity.app/Contents/MacOS/Unity"
    if not editor.is_file():
        parser.error("Pass --unity with the installed editor executable")
    with tempfile.TemporaryDirectory(prefix="nsj-paving-") as directory:
        work = Path(directory)
        configure(work)
        app = window.build(work, editor)
        out = work / "Photos"
        out.mkdir()
        log = work / "paving.log"
        window.check(app, log, ["-screen-fullscreen", "0", "-screen-width", "1920",
                                "-screen-height", "1080", "-nsj-paving-shots", str(out)], "PASS-Paving")
        publish(out, log, args.captures)


if __name__ == "__main__":
    main()
