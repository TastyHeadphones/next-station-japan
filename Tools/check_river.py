"""Capture a continuous Ōchanomizu transfer in a silent full-game macOS probe.

python3 -B Tools/check_river.py --ffmpeg /path/to/ffmpeg --captures Builds/TransferTrial
"""
import argparse
import csv
import hashlib
import json
import math
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

if __package__:
    from . import check_mac_window as window
else:
    import check_mac_window as window

FPS, FRAMES = 30, 1500
HEADER = 'frame clock x y z yaw pitch code direction track trainZ open board'.split()


def inspect_walk(stream):
    rows = csv.DictReader(stream)
    if rows.fieldnames != HEADER:
        raise RuntimeError("Unexpected transfer columns")
    previous = None
    phases, tracks = [], []
    distance = step = turn = 0.
    arrival = boarding = None
    count = 0
    for i, row in enumerate(rows):
        try:
            frame = int(row['frame'])
            clock, x, y, z, yaw, pitch, train, door = values = tuple(
                float(row[k]) for k in ('clock', 'x', 'y', 'z', 'yaw', 'pitch', 'trainZ', 'open'))
        except (ValueError, TypeError) as exc:
            raise RuntimeError(f"Malformed frame {i}") from exc
        track = row['track']
        if (None in row or not all(map(math.isfinite, values)) or row['board'] not in ('0', '1')
                or (row['code'], row['direction'], track) not in
                (('JB', '1', '3'), ('JB', '-1', '2'), ('JC', '1', '1'))
                or not 0 <= door <= 1 or (door and train) or not -30 < pitch < 35):
            raise RuntimeError(f"Invalid state at {i}")
        if not i:
            start = frame, clock
            if math.dist((x,y,z), (-5.19,1.609,43)) > .03 or door < .98 or row['board'] != '1':
                raise RuntimeError("Expected open local on track 3")
        if frame != start[0]+i or abs(clock-start[1]-i/FPS) > .001:
            raise RuntimeError(f"Missing frame or altered clock at {i}")
        if previous:
            px, py, pz, h, p = previous
            delta = math.dist((px,py,pz), (x,y,z))
            angles = math.hypot(math.remainder(yaw-h, 360), pitch-p)
            if delta > .096 or angles > 1.42:
                raise RuntimeError(f"Discontinuous camera at {i}")
            distance += delta
            step, turn = max(step, delta), max(turn, angles)
        previous = x, y, z, yaw, pitch
        # Measure in a single station frame even as the line's local axes invert.
        if not 42.98 <= z <= 76.52 or abs(y-1.609-max(0,min(4,(z-64)*.5))) > .03:
            raise RuntimeError(f"Camera left the walkable floor at {i}")
        phase = ('bridge' if z >= 72 else ('up' if x < 0 else 'down') if z > 64
                 else 'local' if x < 0 else 'rapid')
        if ((phase in ('up','down') and abs(abs(x)-8.26)>1.19)
                or (phase == 'local' and track != '3') or (phase == 'bridge' and track != '3')
                or (phase == 'down' and track != '2')):
            raise RuntimeError(f"Incorrect island at {i}")
        if not phases or phases[-1][0] != phase:
            phases.append((phase, i))
        if not tracks or tracks[-1][0] != track:
            tracks.append((track, i))
        if track == '1':
            if arrival is None and train == 0:
                arrival = i
            if i == tracks[-1][1] and train >= 0:
                raise RuntimeError(f"Expected approaching rapid at {i}")
            if row['board'] == '1':
                # Pass one open doorway before stopping at the next one.
                gap = min(abs(z-43), abs(z-(43+14/3)))
                if door <= .97 or x < 10.46 or gap >= 1.39:
                    raise RuntimeError(f"Invalid boarding prompt at {i}")
                if boarding is None:
                    boarding = i
        count += 1
    if (count != FRAMES or [key for key,_ in phases] != ['local','up','bridge','down','rapid']
            or [key for key,_ in tracks] != ['3','2','1'] or arrival is None or boarding is None
            or not 41*FPS < arrival < 44*FPS < boarding < 49*FPS or door < .99 or row['board'] != '1'
            or math.dist((x,y,z), (11.83,1.609,43)) > .03 or not 83 < distance < 90):
        raise RuntimeError("Incomplete local to rapid transfer")
    return dict(phaseFrames=dict(phases), trackFrames=dict(tracks), rapidArrivalFrame=arrival,
                rapidBoardPromptFrame=boarding, metres=round(distance,3), maxStep=round(step,5),
                maxTurnDegrees=round(turn,4), elapsed=round(clock-start[1],6))


def configure(work):
    window.configure(work)
    scripts = work / "Assets/Scripts"
    for name in ("Window", "Postcard", "Counter"):
        (scripts / (name + "Probe.cs")).unlink()
    shutil.copyfile(Path(__file__).with_name("RiverProbe.cs"), scripts / "RiverProbe.cs")


def capture(work, editor):
    app = window.build(work, editor)
    folder = work / 'Frames'
    folder.mkdir()
    subprocess.run(['/usr/bin/open','-g','-j','-n','-W',app,'--args',
                    '-noaudio','-nsj-offline','-nsj-window-test','-logFile',work/'river.log',
                    '-screen-fullscreen','0','-screen-width','1280','-screen-height','720',
                    '-nsj-river',folder], timeout=480, check=True)


def publish(work, encoder, output):
    folder = work/'Frames'
    records = window.check_records(work/'river.log', 'PASS-River ')
    match = re.fullmatch(rf'\[WindowTest\] PASS-River ([\w.-]+) {FRAMES}', records[-1])
    images = [folder/f'{i:04d}.jpg' for i in range(FRAMES)]
    trace = folder/'walk.csv'
    if not match or set(folder.iterdir()) != set(images + [trace]):
        raise RuntimeError('Missing or extra frames')
    with trace.open(encoding='utf-8-sig', newline='') as stream:
        route = inspect_walk(stream)
    sequence = hashlib.sha256()
    seen = set()
    total = 0
    for image in images:
        data = image.read_bytes()
        total += len(data)
        digest = hashlib.sha256(data).digest()
        if digest in seen or total > 850000000 or data[:2] != b'\xff\xd8' or data[-2:] != b'\xff\xd9':
            raise RuntimeError('Repeated, invalid or oversized frame ' + image.name)
        seen.add(digest)
        sequence.update(digest)
    movie = work/'Transfer.mp4'
    ff = [encoder, '-nostdin', '-v', 'error', '-xerror']
    subprocess.run([*ff, '-n', '-framerate','30','-i',folder/'%04d.jpg',
                    '-map','0:v:0','-an','-c:v','libx264','-pix_fmt','yuv420p','-crf','16',
                    '-preset','fast','-movflags','+faststart', movie], check=True)
    records = subprocess.run([*ff, '-i', movie, '-map', '0', '-f', 'framehash', '-'],
                             check=True, capture_output=True, text=True).stdout.splitlines()
    if (sum(bool(s) and not s.startswith('#') for s in records) != FRAMES
            or [s.split(':')[-1].strip() for s in records if s.startswith('#media_type')] != ['video']
            or not any(s.startswith('#dimensions') and s.endswith('1280x720') for s in records)
            or not any(s.startswith('#tb ') and s.endswith(' 1/30') for s in records)):
        raise RuntimeError('Unexpected video stream, resolution, rate or frame count')
    report = dict(version=match[1], frames=FRAMES, fps=FPS, seconds=FRAMES/FPS, audio=False,
                  resolution='1280 × 720', renderer='Metal', quality='Ultra', walk=route,
                  method='Ōchanomizu free roam, JB track 3 to JC track 1 via the eastern footbridge. '
                         'Staged start, scripted walking and looking with the in-game HUD. '
                         'Consecutive frames at normal game speed. No hardware performance measurement.',
                  sourceBytes=total, sequenceSha256=sequence.hexdigest(),
                  sha256=hashlib.sha256(movie.read_bytes()).hexdigest(),
                  traceSha256=hashlib.sha256(trace.read_bytes()).hexdigest())
    output.mkdir(parents=True)
    for path in (trace, movie):
        shutil.copyfile(path, output/path.name)
    for i in (0, 360, 525, 705, 855, 1035, 1263, 1440):
        shutil.copyfile(images[i], output/images[i].name)
    (output/'report.json').write_text(json.dumps(report, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    return report


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--ffmpeg', type=Path, required=True)
    p.add_argument('--captures', type=Path, required=True, help='New output folder')
    p.add_argument('--unity', type=Path)
    p.add_argument('--library', type=Path, help='Optional closed Library on the same APFS volume')
    a = p.parse_args()
    version = (window.ROOT/'ProjectSettings/ProjectVersion.txt').read_text().splitlines()[0].split()[-1]
    editor = a.unity or Path('/Applications/Unity/Hub/Editor')/version/'Unity.app/Contents/MacOS/Unity'
    if sys.platform != 'darwin' or a.captures.exists() or a.captures.is_symlink():
        p.error('Choose a fresh output path on macOS')
    if not editor.is_file() or not a.ffmpeg.is_file():
        p.error('Supply installed Unity and FFmpeg executables')
    if a.library and (a.library.name != 'Library' or not a.library.is_dir()):
        p.error('Supply the Library directory itself')
    with tempfile.TemporaryDirectory(prefix='nsj-transfer-') as tmp:
        work = Path(tmp)
        configure(work)
        if a.library:
            subprocess.run(['/bin/cp', '-cR', a.library.resolve(), work/'Library'], check=True)
        capture(work, editor)
        publish(work, a.ffmpeg.resolve(), a.captures)
        print(a.captures/'Transfer.mp4')


if __name__ == '__main__':
    main()
