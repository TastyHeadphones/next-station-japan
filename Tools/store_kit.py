"""Prepare local store artwork for review. No upload, credentials or game binary."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile

if __package__:
    from . import check_station_walk, steam_artwork_test
    from .check_journey import verify_png
else:
    import check_station_walk
    import steam_artwork_test
    from check_journey import verify_png


ART = {
    "Store": ("header.png", "small.png", "main.png", "vertical.png"),
    "Library": ("library_header.png", "library_capsule.png", "library_logo.png"),
    "Icons": ("app_icon.jpg", "shortcut.png"),
    "Proof": ("Proof/Boarding-266.png", "Proof/Layout.png", "Proof/Thumbnail.png"),
}
SCREENSHOTS = ("Press/M-86.png", "Press/T-62.png", "Walk/09.jpg", "Walk/11.jpg",
               "Walk/12.jpg", "Walk/16.jpg", "Walk/01.jpg")
HERO = "Press/Library-86.png"
MOVIE = "Boarding/Boarding.mp4"


def digest(path):
    if path.is_symlink() or not path.is_file():
        raise ValueError(f"Expected a regular file at {path}")
    return hashlib.sha256(path.read_bytes()).hexdigest()


def sources(build):
    """Only the recorded hashes are authoritative for the selected originals."""
    reports = {}
    hashes = {}
    for name in ("Boarding", "Walk", "Press"):
        path = build / name / "report.json"
        hashes[f"{name}/report.json"] = digest(path)
        reports[name] = json.loads(path.read_text(encoding="utf-8"))
    board, walk, press = (reports[key] for key in ("Boarding", "Walk", "Press"))
    version = board["version"]
    if (not re.fullmatch(r"\d+\.\d+\.\d+", version) or walk["version"] != version
            or press["version"] != version or board["records"][-1] != f"[WindowTest] PASS-Boarding {version} 720"):
        raise ValueError("Boarding, Walk and Press must come from the same version")
    if (press["audio"] is not False or press["platform"] != [1920, 1080] or press["library"] != [3840, 1240]
            or not any(r.startswith("[WindowTest] Press T-62 eye=") for r in press["captures"])
            or not any(r.startswith("[WindowTest] Press M-86 eye=") and
                       r.replace("] Press ", "] Library ") in press["captures"] for r in press["captures"])):
        raise ValueError("Expected matching M-86 and library cameras and T-62")
    for name, expected in [(MOVIE, board["sha256"]), ("Walk/path.csv", walk["sha256"]["path.csv"])]:
        hashes[name] = digest(build / name)
        if hashes[name] != expected:
            raise ValueError(f"Wrong capture digest: {name}")
    with (build / "Walk/path.csv").open(encoding="utf-8-sig") as stream:
        tour = check_station_walk.inspect(stream)
    if any(walk[key] != value for key, value in tour.items()):
        raise ValueError("Walking landmarks do not match the recorded trip")
    chosen = {}
    for name in (*SCREENSHOTS, HERO):
        path = build / name
        if name.startswith("Press/"):
            size = (3840, 1240) if name == HERO else (1920, 1080)
            sha = verify_png(path, companion=True, dimensions=size)
            expected = press["sha256"][path.stem]
        else:
            sha = digest(path)
            expected = walk["sha256"][path.name]
            data = path.read_bytes()
            if (not data.startswith(b"\xff\xd8") or not data.endswith(b"\xff\xd9")
                    or b"\xff\xc0\x00\x11\x08\x04\x38\x07\x80" not in data):
                raise ValueError(f"Expected a native 1920 × 1080 walk photo: {name}")
        if sha != expected or sha in chosen.values():
            raise ValueError(f"Wrong or duplicate capture: {name}")
        chosen[name] = sha
    return version, hashes, chosen


def render(art, video, ffmpeg):
    # Regenerate even when the build folder contains older review layouts.
    script = Path(__file__).with_name("steam_artwork.swift")
    subprocess.run(["swift", script, art, "--boarding", video, ffmpeg], check=True,
                   stdout=subprocess.DEVNULL, timeout=120)
    return steam_artwork_test.verify(art, video, ffmpeg)


def pack(build, ffmpeg, out):
    if not ffmpeg.is_absolute() or not ffmpeg.is_file() or not os.access(ffmpeg, os.X_OK):
        raise ValueError("Supply an absolute executable FFmpeg path")
    if out.exists() or out.is_symlink():
        raise FileExistsError(f"Choose a new output directory: {out}")
    version, inputs, chosen = sources(build)
    out.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=out.parent, prefix=".store-review-") as temp:
        stage, art = Path(temp) / "kit", Path(temp) / "render"
        if render(art, build / MOVIE, ffmpeg) != version or digest(build / MOVIE) != inputs[MOVIE]:
            raise ValueError("Boarding source changed while rendering")
        files = {}

        def copy(src, dest, origin, expected):
            target = stage / dest
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(src, target)
            if digest(target) != expected:
                raise ValueError(f"Copy changed: {dest}")
            files[dest] = {"source": origin, "sha256": expected}

        for group, names in ART.items():
            for name in names:
                copy(art / name, f"{group}/{Path(name).name}", f"Render/{name}", digest(art / name))
        copy(build / HERO, "Library/library_hero.png", HERO, chosen[HERO])
        for order, name in enumerate(SCREENSHOTS, 1):
            copy(build / name, f"Screenshots/{order:02d}-{Path(name).name}", name, chosen[name])
        report = dict(version=version, mode="Local review only. Keep Proof and this report out of uploads.",
                      groups=["Store", "Library", "Icons", "Screenshots"], inputs=inputs,
                      renderer="Tools/steam_artwork.swift", boardingFrame=266, files=files)
        (stage / "report.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
        if out.exists() or out.is_symlink():
            raise FileExistsError(out)
        stage.rename(out)
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("build", "ffmpeg", "out"):
        parser.add_argument("--" + name, required=True, type=Path)
    args = parser.parse_args()
    try:
        result = pack(args.build, args.ffmpeg, args.out)
    except (OSError, ValueError, KeyError, IndexError, TypeError, RuntimeError, subprocess.SubprocessError) as error:
        parser.error(str(error))
    print(f"{result['version']} · seven original screenshots and boarding artwork at {args.out}")


if __name__ == "__main__":
    main()
