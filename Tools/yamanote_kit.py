"""Package a trusted --road-film capture for local review. No upload."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import shutil
import subprocess
import tempfile

if __package__:
    from .check_journey import verify_png
else:
    from check_journey import verify_png


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def frames(ffmpeg, path, count):
    data = subprocess.check_output([ffmpeg, "-nostdin", "-v", "error", "-xerror", "-i", path,
                                    "-map", "0", "-fps_mode", "passthrough", "-f", "framehash", "-"],
                                   text=True, timeout=90).splitlines()
    rows = [line.split(",") for line in data if not line.startswith("#")]
    if (len(rows) != count or "#tb 0: 1/30" not in data or "#dimensions 0: 1920x1080" not in data
            or [line for line in data if line.startswith("#media_type")] != ["#media_type 0: video"]
            or len({row[-1] for row in rows}) != count):
        raise ValueError("Expected unique silent 1080p30 frames")
    for i, row in enumerate(rows):
        if len(row) != 6 or list(map(int, row[:4])) != [0, i, i, 1]:
            raise ValueError("Non-contiguous video timestamps")


def validate(report):
    if (report["line"], report["origin"], report["destination"]) != ("JY", "原宿", "渋谷"):
        raise ValueError("Expected Harajuku to Shibuya")
    film = report["movie"]
    if (report["windows"] != ["Left", "LeftLater", "Right"] or report["external"] != ["Bogie", "Train", "Road"]
            or film["frames"] != 360 or film["fps"] != 30 or film["audio"] is not False
            or not re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", report["version"])):
        raise ValueError("Unexpected three-shot capture")


def pack(source, ffmpeg, out):
    if out.exists() or out.is_symlink():
        raise FileExistsError(out)
    report = json.loads((source / "report.json").read_text())
    validate(report)
    with tempfile.TemporaryDirectory(dir=out.parent) as scratch:
        root = Path(scratch) / "Review"
        game, ref = root / "Full-game", root / "Reference"
        game.mkdir(parents=True)
        ref.mkdir()
        for name in report["windows"]:
            path = game / (name + ".png")
            shutil.copyfile(source / path.name, path)
            if digest(path) != report["sha256"][name]:
                raise ValueError("Window screenshot changed")
            verify_png(path, companion=True, dimensions=(1920, 1080))
        if len({digest(p) for p in game.iterdir()}) != 3:
            raise ValueError("Duplicate screenshot")
        movie, window = ref / "Yamanote.mp4", game / "Window.mp4"
        shutil.copyfile(source / movie.name, movie)
        if digest(movie) != report["movie"]["sha256"]:
            raise ValueError("Reference movie changed")
        frames(ffmpeg, movie, 360)
        subprocess.run([ffmpeg, "-nostdin", "-v", "error", "-xerror", "-i", movie, "-an",
                        "-vf", "trim=start_frame=120:end_frame=240,setpts=PTS-STARTPTS",
                        "-c:v", "libx264", "-crf", "14", "-pix_fmt", "yuv420p",
                        "-movflags", "+faststart", window], check=True, timeout=120)
        frames(ffmpeg, window, 120)
        shutil.copyfile(Path(__file__).with_name("Yamanote.html"), root / "index.html")
        files = {p.relative_to(root).as_posix(): digest(p) for p in sorted(root.rglob("*")) if p.is_file()}
        manifest = dict(gameVersion=report["version"], sourceFrames=[120, 239], fps=30, audio=False,
                        edition="Full game", referenceOnly=["Reference/Yamanote.mp4"], sha256=files)
        (root / "manifest.json").write_text(json.dumps(manifest, indent=2)+"\n")
        root.rename(out)


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("source", type=Path)
    cli.add_argument("ffmpeg", type=Path)
    cli.add_argument("output", type=Path)
    args = cli.parse_args()
    pack(args.source, args.ffmpeg, args.output)
