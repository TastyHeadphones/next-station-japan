"""Record 32 continuous seconds of the passenger walk from the Tōzai gates to an open door.

macOS, isolated mixer-disabled player, caller-supplied FFmpeg with libx264.
python3 -B Tools/check_uncut.py --ffmpeg /path/to/ffmpeg --captures Builds/UncutTrial
"""
import argparse
import csv
import hashlib
import json
import math
from pathlib import Path
import plistlib
import re
import shutil
import subprocess
import sys
import tempfile

if __package__:
    from . import check_mac_window as window
else:
    import check_mac_window as window

FPS, FRAMES = 30, 960


def configure(work):
    window.configure(work)
    scripts = work / "Assets/Scripts"
    for name in ("Window", "Counter", "Postcard"):
        (scripts / (name + "Probe.cs")).unlink()
    shutil.copyfile(Path(__file__).with_name("UncutProbe.cs"), scripts / "UncutProbe.cs")


def capture(app, folder, log):
    info = plistlib.loads((app / "Contents/Info.plist").read_bytes())
    if info.get("CFBundleIdentifier") != window.IDENTITY or log.exists():
        raise RuntimeError("Expected isolated player and fresh log")
    folder.mkdir()
    subprocess.run(["/usr/bin/open", "-g", "-j", "-n", "-W", app, "--args",
                    "-noaudio", "-nsj-offline", "-nsj-window-test", "-logFile", log,
                    "-screen-fullscreen", "0", "-screen-width", "1280", "-screen-height", "720",
                    "-nsj-uncut", folder.resolve()], timeout=300, check=True)


def inspect_walk(stream):
    rows = csv.DictReader(stream)
    first = prev = None
    transitions = []
    distance = longest = max_turn = count = 0
    arrival = opening = boarding = None
    for i, row in enumerate(rows):
        frame = int(row["frame"])
        sec, x, y, z, yaw, pitch, train, door = values = tuple(
            float(row[k]) for k in ("clock", "eyeX", "eyeY", "eyeZ", "yaw", "pitch", "trainZ", "open"))
        if not all(map(math.isfinite, values)) or row["board"] not in ("0", "1") or None in row:
            raise RuntimeError(f"Invalid sample at {i}")
        if i == 0:
            first = frame, sec, y, z
            if train < 300 or door != 0 or abs(y-6.889) > .03:
                raise RuntimeError("Expected gate hall, train approaching from the east")
        if frame != first[0]+i or abs(sec-first[1]-i/FPS) > .001:
            raise RuntimeError(f"Missing frame or altered game time at {i}")
        if prev:
            a, b, c, h, p, t, d = prev
            step = math.dist((x, y, z), (a, b, c))
            turn = math.hypot(yaw-h, pitch-p)
            if step > .105 or math.hypot(x-a, z-c) > .088 or turn > 1.1 or z < c-.001:
                raise RuntimeError(f"Camera discontinuity at {i}")
            if not 0 <= t-train <= .85 or not 0 <= door-d <= .033:
                raise RuntimeError(f"Train or door discontinuity at {i}")
            longest, max_turn = max(longest, step), max(max_turn, turn)
            distance += step
        prev = x, y, z, yaw, pitch, train, door
        if not transitions or transitions[-1][0] != row["zone"]:
            transitions.append((row["zone"], i))
        if train == 0 and arrival is None:
            arrival = i
        if door > 0 and opening is None:
            opening = i
        if row["board"] == "1" and boarding is None:
            boarding = i
        if (train < 0 or not 0 <= door <= 1 or (door > 0 and train != 0)
                or (boarding is not None and (door <= .97 or row["board"] != "1"))
                or row["hud"] != str(int(i >= 28*FPS))):
            raise RuntimeError(f"Incorrect arrival, boarding or HUD state at {i}")
        count += 1
    if (count != FRAMES or [name for name, _ in transitions] != ["hall", "stair", "platform"]
            or not 47 < z-first[3] < 49 or abs(y-1.609) > .03 or door != 1 or yaw < 80
            or None in (arrival, opening, boarding)
            or not transitions[-1][1] < arrival < opening < boarding < 29*FPS):
        raise RuntimeError("Incomplete B2 gate to B3 boarding sequence")
    return {"zoneFirstFrame": dict(transitions), "arrivalFrame": arrival, "doorOpeningFrame": opening,
            "boardPromptAvailableFrame": boarding, "hudFrame": 28*FPS, "distance3DMetres": round(distance, 3),
            "maxStepMetres": round(longest, 5), "maxTurnDegrees": round(max_turn, 4),
            "elapsedGameSecondsFirstToLast": round(sec-first[1], 6)}


def publish(folder, log, encoder, output):
    records = window.check_records(log, "PASS-Uncut")
    match = re.fullmatch(rf"\[WindowTest\] PASS-Uncut ([\w.-]+) {FRAMES}", records[-1])
    files = [folder / f"{i:04d}.jpg" for i in range(FRAMES)]
    trace = folder / "walk.csv"
    if not match or set(folder.iterdir()) != set(files+[trace]):
        raise RuntimeError("Missing or extra captures")
    with trace.open(encoding="utf-8-sig", newline="") as stream:
        walk = inspect_walk(stream)
    hashes = set()
    total = 0
    sequence = hashlib.sha256()
    for path in files:
        data = path.read_bytes()
        total += len(data)
        digest = hashlib.sha256(data).digest()
        if (not data.startswith(b"\xff\xd8") or not data.endswith(b"\xff\xd9")
                or total > 900_000_000 or digest in hashes):
            raise RuntimeError("Repeated, oversized or invalid frame " + path.name)
        hashes.add(digest)
        sequence.update(digest)
    movie = folder.parent / "Uncut.mp4"
    subprocess.run([encoder, "-nostdin", "-v", "error", "-xerror", "-n", "-framerate", str(FPS),
                    "-i", folder / "%04d.jpg", "-map", "0:v:0", "-an", "-c:v", "libx264",
                    "-pix_fmt", "yuv420p", "-crf", "16", "-preset", "fast", "-movflags", "+faststart",
                    movie], check=True)
    # Decode the actual deliverable to a text manifest, with no playback device.
    manifest = subprocess.run([encoder, "-nostdin", "-v", "error", "-xerror", "-i", movie,
                               "-map", "0", "-f", "framehash", "-"], check=True,
                              capture_output=True, text=True).stdout.splitlines()
    if (sum(bool(line) and line[0] != "#" for line in manifest) != FRAMES or
            [line.split(":")[-1].strip() for line in manifest if line.startswith("#media_type")] != ["video"]
            or not any(line.startswith("#dimensions") and line.endswith("1280x720") for line in manifest)
            or not any(line.startswith("#tb ") and line.endswith(" 1/30") for line in manifest)):
        raise RuntimeError("Encoded movie failed stream, size, frame count or timebase check")
    report = {"version": match[1], "frames": FRAMES, "fps": FPS, "seconds": FRAMES/FPS,
              "resolution": "1280 × 720", "audio": False, "renderer": "Metal", "quality": "Ultra",
              "method": "Ōtemachi Tōzai gates to B3. Staged before recording, collision-aware scripted walk, "
                        "game HUD for the last four seconds. One consecutive screen capture per 1/30 game "
                        "second at normal speed. Encoding time and hardware frame rate are outside this test.",
              "walk": walk, "sourceBytes": total, "sequenceSha256": sequence.hexdigest(),
              "traceSha256": hashlib.sha256(trace.read_bytes()).hexdigest(),
              "sha256": hashlib.sha256(movie.read_bytes()).hexdigest()}
    output.mkdir(parents=True)
    for item in (movie, trace):
        shutil.copyfile(item, output / item.name)
    (output / "report.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n")
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--captures", type=Path, required=True, help="New output directory")
    parser.add_argument("--ffmpeg", type=Path, required=True, help="Path to FFmpeg with libx264")
    parser.add_argument("--unity", type=Path)
    parser.add_argument("--library", type=Path, help="Optional warm Library directory on the same APFS volume")
    args = parser.parse_args()
    version = (window.ROOT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
    editor = args.unity or Path("/Applications/Unity/Hub/Editor") / version / "Unity.app/Contents/MacOS/Unity"
    if sys.platform != "darwin" or args.captures.exists() or args.captures.is_symlink():
        parser.error("Choose a fresh output path on macOS")
    if not editor.is_file() or not args.ffmpeg.is_file():
        parser.error("Supply installed Unity and FFmpeg executables")
    if args.library and (args.library.name != "Library" or not args.library.is_dir()):
        parser.error("Supply the Library directory itself")
    with tempfile.TemporaryDirectory(prefix="nsj-uncut-") as temp:
        work = Path(temp)
        configure(work)
        if args.library:
            subprocess.run(["/bin/cp", "-cR", args.library.resolve(), work / "Library"], check=True)
        app = window.build(work, editor)
        folder, log = work / "Frames", work / "uncut.log"
        capture(app, folder, log)
        publish(folder, log, args.ffmpeg.resolve(), args.captures)
        print(args.captures / "Uncut.mp4")


if __name__ == "__main__":
    main()
