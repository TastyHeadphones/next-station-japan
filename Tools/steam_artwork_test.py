"""Check the generated boarding kit without opening a player.

python3 -B Tools/steam_artwork_test.py OUTPUT Boarding.mp4 /absolute/path/to/ffmpeg
"""
import argparse
import hashlib
import json
from pathlib import Path
import struct
import subprocess


def verify(folder, video, ffmpeg):
    """Compare a real recorded frame with the source still and all six crops."""
    def pixels(path, width, height, frame=0):
        # Match the source in RGB without resizing or correcting aspect ratio.
        if path.suffix == ".png":
            with path.open("rb") as handle:
                head = handle.read(24)
            if head[:8] != b"\x89PNG\r\n\x1a\n" or head[16:] != struct.pack(">II", width, height):
                raise ValueError(f"Expected {width} x {height} PNG at {path}")
        data = subprocess.check_output([
            ffmpeg, "-nostdin", "-loglevel", "error", "-protocol_whitelist", "file", "-i", path,
            "-an", "-sn", "-dn", "-vf", f"select=eq(n\\,{frame})", "-frames:v", "1",
            "-pix_fmt", "rgb24", "-f", "rawvideo", "pipe:1"], timeout=35)
        if len(data) != width * height * 3:
            raise ValueError(f"Wrong decoded size for {path}")
        return data

    report = json.loads(video.with_name("report.json").read_text())
    if (report["sha256"] != hashlib.sha256(video.read_bytes()).hexdigest()
            or report["audio"] is not False or report["fps"] != 30 or report["frames"] != 720
            or not any("Boarding 180 M " in line for line in report["records"])):
        raise ValueError("Expected the silent four-line boarding recording and matching report")
    source = pixels(video, 1920, 1080, 266)
    if source != pixels(folder / "Proof/Boarding-266.png", 1920, 1080):
        raise ValueError("Source still differs from frame 266")

    # Landmarks on the original 1920 × 1080 composition. Sample small
    # intervals around the door from ceiling to shoe, clear of the type.
    def check(name, width, height, subject, scale, top):
        crop = pixels(folder / (name + ".png"), width, height)
        error = []
        for y in range(120, 835, 7):
            for x in range(782, 1120, 7):
                px = int(width * subject + (x - 892) * scale)
                py = int(top + y * scale)
                if not (0 <= px < width and 0 <= py < height):
                    raise ValueError(f"Missing boarding area in {name}")
                i, j = 3 * (1920 * y + x), 3 * (width * py + px)
                error.extend(abs(source[i + k] - crop[j + k]) for k in range(3))
        if sum(error) / len(error) > 10:
            raise ValueError(f"Check passenger crop and lettering in {name}")
        return crop

    header = check("header", 920, 430, .734, 447.2 / 1080, -8.77)
    if header != pixels(folder / "library_header.png", 920, 430):
        raise ValueError("Header variants differ")
    check("main", 1232, 706, .704, 734.24 / 1080, -14.4)
    check("small", 462, 174, .785, 214.89 / 1080, -20.85)
    check("vertical", 748, 896, .5, 653.36 / 1080, 0)
    check("library_capsule", 600, 900, .4144, 723.3 / 1080, 0)
    thumb = pixels(folder / "Proof/Thumbnail.png", 120, 45)
    layout = pixels(folder / "Proof/Layout.png", 1424, 895)
    for y in range(45):
        begin = ((765 + y) * 1424 + 499) * 3
        if layout[begin:begin + 360] != thumb[y * 360:y * 360 + 360]:
            raise ValueError("Proof sheet does not show the true 120 × 45 thumbnail")
    return report["version"]


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for key in ("folder", "video", "ffmpeg"):
        parser.add_argument(key, type=Path)
    args = parser.parse_args()
    version = verify(args.folder, args.video, args.ffmpeg)
    print(f"{version} · matched recording, frame 266, six capsules and thumbnail. Review lettering by eye.")
