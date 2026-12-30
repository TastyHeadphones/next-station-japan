"""Record 79 continuous seconds from the Tōzai gates through boarding and departure.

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

FPS, FRAMES, BOARD = 30, 2370, 960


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
                    "-nsj-uncut", folder.resolve()], timeout=540, check=True)


def inspect_walk(stream):
    rows = csv.DictReader(stream)
    first = prev = None
    transitions = []
    distance = longest = max_turn = count = 0
    arrival = opening = boarding = closing = closed = departure = None
    observed = {"guide": [], "paper": []}
    clear = entering = None
    boarding_step = boarding_turn = boarding_path = 0.0
    flags = ("board", "hud", "used", "guide", "paper", "doorInView")
    if rows.fieldnames != "frame clock eyeX eyeY eyeZ yaw pitch zone trainZ open board hud used travel speed guide paper doorInView".split():
        raise RuntimeError("Unexpected walk trace columns")
    for i, row in enumerate(rows):
        try:
            frame = int(row["frame"])
            sec, x, y, z, yaw, pitch, train, door, travel, speed = values = tuple(
                float(row[k]) for k in ("clock", "eyeX", "eyeY", "eyeZ", "yaw", "pitch", "trainZ",
                                        "open", "travel", "speed"))
        except (TypeError, ValueError) as error:
            raise RuntimeError(f"Malformed sample at {i}") from error
        if not all(map(math.isfinite, values)) or any(row[k] not in ("0", "1") for k in flags) or None in row:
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
            if i == BOARD:
                if (boarding is None or d != 1 or door != 1 or abs(h-91.59) > .2 or not 47 < c-first[3] < 49
                        or math.dist((a, b, c), (-2.91, 1.609, -23/3)) > .02):
                    raise RuntimeError("Unexpected boarding start or closed door")
                platform_distance = distance
            if i >= BOARD and clear is None:
                if (step > .091 or math.hypot(x-a, z-c) > .088 or turn > 3.85 or yaw < h-.01
                        or x < a-.0001 or abs(z+23/3) > .02 or abs(y-1.609) > .018 or door != 1
                        or not -2.92 <= x <= -.279 or not 91 < yaw < 181 or not 0 < pitch < 2.1):
                    raise RuntimeError(f"Discontinuous doorway crossing at {i}")
                boarding_path += step
                boarding_step, boarding_turn = max(boarding_step, step), max(boarding_turn, turn)
                if entering is None and x >= -1.42:
                    entering = i
                if row["zone"] == "saloon":
                    clear = i
                    if (not 34 <= clear-BOARD <= 37 or entering is None or not BOARD+16 <= entering <= BOARD+21
                            or abs(x+.28) > .002 or abs(yaw-180) > .01 or abs(pitch-2) > .01
                            or not 2.62 < boarding_path < 2.65):
                        raise RuntimeError("Incorrect path through the door")
                elif row["zone"] != "door" or i > BOARD+37:
                    raise RuntimeError(f"Did not complete the doorway step at {i}")
            elif (step > .105 or math.hypot(x-a, z-c) > .088 or turn > 1.1 or
                    (z-c if i < BOARD else c-z) < -.001):
                raise RuntimeError(f"Camera discontinuity at {i}")
            longest, max_turn = max(longest, step), max(max_turn, turn)
            distance += step
            if not 0 <= t-train <= .85 or abs(door-d) > .033 or (door < d if i < BOARD else door > d):
                raise RuntimeError(f"Train or door discontinuity at {i}")
        prev = x, y, z, yaw, pitch, train, door
        if not transitions or transitions[-1][0] != row["zone"]:
            transitions.append((row["zone"], i))
        if train == 0 and arrival is None:
            arrival = i
        if door > 0 and opening is None:
            opening = i
        if row["board"] == "1" and boarding is None:
            boarding = i
        if (row["used"] != str(int(i == BOARD)) or (row["zone"] in ("door", "saloon")) != (i >= BOARD)
                or row["hud"] != str(int(28*FPS <= i < 33*FPS or i >= 74*FPS))
                or row["board"] != str(int(door > .97 and i < BOARD))
                or train < 0 or not 0 <= door <= 1 or (door > 0 and (train or travel))
                or travel < 0 or speed < 0 or (i < BOARD and travel)):
            raise RuntimeError(f"Incorrect arrival, boarding or HUD state at {i}")
        if clear is not None:
            if arrival is None or abs(y-1.609) > .02 or abs(x) > .32 or not -17.02 <= z <= -7.64:
                raise RuntimeError(f"Left the aisle at {i}")
            for reader in observed:
                if row[reader] == "1":
                    observed[reader].append(i)
            if i >= 64*FPS and (row["doorInView"] != "1" or abs(z+17) > .02 or abs(yaw-270) > 32):
                raise RuntimeError(f"Lost sight of the platform doorway at {i}")
            if door < 1 and closing is None:
                closing = i
            if door == 0 and closed is None:
                closed = i
            if speed > 0 and departure is None:
                departure = i
            # The train's local displacement stays zero in the rider's
            # frame. Check actual travelled metres and speed against the Tōzai
            # acceleration curve. Rounded arrival can lead by one sample.
            dt = (i-arrival)/FPS-43
            peak = 17.5
            omega = math.pi*.68/peak
            for t, sign in ((max(0, dt-1/FPS), -1), (max(0, dt), 1)):
                metres = peak*.5*(t-math.sin(omega*t)/omega)
                velocity = peak*.5*(1-math.cos(omega*t))
                if sign*(travel-metres) > .01 or sign*(speed-velocity) > .005:
                    raise RuntimeError(f"Unexpected departure motion at {i}")
            if dt < -.05 and (travel or speed):
                raise RuntimeError(f"Early departure at {i}")
        count += 1
    if (count != FRAMES or [name for name, _ in transitions] != ["hall", "stair", "platform", "door", "saloon"]
            or None in (arrival, opening, boarding, entering, clear, closing, closed, departure)
            or not transitions[2][1] < arrival < opening < boarding < 29*FPS
            or abs(arrival-26*FPS) > 1 or abs(closing-66.2*FPS) > 3 or abs(closed-67.8*FPS) > 3
            or abs(departure-69*FPS) > 3 or door != 0 or travel < 19 or speed < 5
            or not 49 < platform_distance < 51 or not 9 < distance-platform_distance-boarding_path < 10):
        raise RuntimeError("Incomplete Ōtemachi boarding or departure sequence")
    for key, start, stop in (("guide", 35, 43), ("paper", 43, 50)):
        if sum(start*FPS <= i < stop*FPS for i in observed[key]) < FPS:
            raise RuntimeError(f"Missing close view of {key}")
    return {"zoneFirstFrame": dict(transitions), "arrivalFrame": arrival, "doorOpeningFrame": opening,
            "boardPromptAvailableFrame": boarding, "hudFrame": 28*FPS, "boardingFrame": BOARD,
            "sillFrame": entering, "aisleFrame": clear, "boardingMetres": round(boarding_path, 3),
            "platformAndStairsMetres": round(platform_distance, 3),
            "maxBoardingStepMetres": round(boarding_step, 5), "maxBoardingTurnDegrees": round(boarding_turn, 4),
            "readerFrames": {k: len(v) for k, v in observed.items()},
            "doorClosingFrame": closing, "doorClosedFrame": closed, "departureFrame": departure,
            "endTrainMetres": travel, "endSpeedMps": speed,
            "distance3DMetres": round(distance, 3), "aisleMetres": round(distance-platform_distance-boarding_path, 3),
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
                or total > 1_200_000_000 or digest in hashes):
            raise RuntimeError("Repeated, oversized or invalid frame " + path.name)
        hashes.add(digest)
        sequence.update(digest)
    movie = folder.parent / "Uncut.mp4"
    subprocess.run([encoder, "-nostdin", "-v", "error", "-xerror", "-n", "-framerate", str(FPS),
                    "-i", folder / "%04d.jpg", "-map", "0:v:0", "-an", "-c:v", "libx264",
                    "-pix_fmt", "yuv420p", "-crf", "16", "-preset", "fast", "-movflags", "+faststart",
                    "-fs", "500000000",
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
              "method": "Ōtemachi gates, Tōzai boarding and departure. Staged before recording, scripted "
                        "walk and a single native boarding action. Camera position and turn are checked "
                        "on every frame including the door. Game HUD at 28–33 and 74–79 seconds. Consecutive screen "
                        "captures at normal game speed. No hardware performance measurement.",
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
