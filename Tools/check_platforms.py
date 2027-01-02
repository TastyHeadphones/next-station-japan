"""Compare four quality presets and isolated lighting changes at Ōtemachi on Mac."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

if __package__:
    from . import check_mac_window as window
    from .check_journey import verify_png
    from .platform_pixels import inspect_floor
else:
    import check_mac_window as window
    from check_journey import verify_png
    from platform_pixels import inspect_floor

LINES = {"M": "Marunouchi", "T": "Tōzai", "C": "Chiyoda", "I": "Mita"}
SCALES = {"0": 80, "1": 100, "2": 100, "3": 125, "off": 100, "plain": 100, "lit": 100}
LOCALES = ("en", "zh-Hans", "ru", "es-ES", "pt-BR", "de", "fr", "ja", "pl", "ko")


def configure(work):
    window.configure(work)
    scripts = work / "Assets/Scripts"
    # The probe window stays hidden. The demo's isolated copy can route its
    # own virtual controller through the ticket UI without taking focus.
    menu = scripts / "MenuPad.cs"
    source = menu.read_text()
    anchor = "                TicketPadTick(Application.isFocused && !overlayActive?pad:null);"
    if source.count(anchor) != 1:
        raise RuntimeError("Ticket pad dispatch changed")
    menu.write_text(source.replace(anchor, """
#if NSJ_OTEMACHI_DEMO && UNITY_STANDALONE_OSX && !UNITY_EDITOR
                TicketPadTick(!overlayActive && pad?.name=="onwardvirtual"?pad:null);
#else
""" + anchor + """
#endif"""))
    # Only the isolated Mac player can use a test pad while the real
    # window is hidden. Leave every other gate on the shortcut intact.
    ticket = scripts / "Tokyo/TicketPanel.cs"
    source = ticket.read_text()
    guard = "            (Application.isFocused || Application.isBatchMode);"
    if source.count(guard) != 1:
        raise RuntimeError("Solo ticket input guard changed")
    ticket.write_text(source.replace(guard, guard[:-2] + ' || Gamepad.current?.name=="onwardvirtual");'))
    for name in ("Window", "Counter", "Postcard"):
        (scripts / (name + "Probe.cs")).unlink()
    shutil.copyfile(Path(__file__).with_name("PlatformProbe.cs"), scripts / "PlatformProbe.cs")


def validate(folder, log):
    lines = log.read_text(errors="replace").splitlines()
    records = [line for line in lines if line.startswith("[WindowTest]")]
    if (len(records) != len(LINES) * len(SCALES) + 1 or
            not re.fullmatch(r"\[WindowTest\] PASS-Platforms [\w.-]+", records[-1])):
        raise RuntimeError("Incomplete platform run")
    samples = window.frame_summary(lines, views=LINES)
    digest, cameras, differences = {}, {}, {}
    for line in LINES:
        for variant, scale in SCALES.items():
            key = line + variant
            view = records[len(digest)]
            prefix, suffix = "[WindowTest] " + key + " site=", " scale=" + str(scale) + "%"
            if not view.startswith(prefix) or not view.endswith(suffix):
                raise RuntimeError("Invalid view or scale for " + key)
            pose = view[len(prefix):-len(suffix)]
            if not pose or cameras.setdefault(line, pose) != pose:
                raise RuntimeError("Camera changed on " + line)
            path = folder / (key + ".png")
            digest[key] = verify_png(path, companion=True, dimensions=(1920, 1080))
        differences[line] = inspect_floor(folder, line)
    if (len(set(digest.values())) != len(digest) or
            set(folder.iterdir()) != {folder / (key + ".png") for key in digest}):
        raise RuntimeError("Duplicate or extra capture")
    return {
        "version": records[-1].split()[-1], "resolution": "1920 × 1080", "renderer": "Metal",
        "method": "Isolated hidden Mac player, still camera, stopped simulation, normal crowd, no HUD. "
                  "Presets in ascending order with no frame cap or VSync. Each sample records 120 real "
                  "intervals after 32 warm-up frames. Includes background load. Excludes PNG encoding. "
                  "This is a short diagnostic, unsuitable for setting system requirements.",
        "custom": {"off": "High without reflections", "plain": "Off pair with Low surface detail",
                   "lit": "Off pair with Balanced surface detail"},
        "views": cameras, "sha256": digest, "floor": differences, "measurements": samples,
    }


def publish(folder, log, output):
    report = validate(folder, log)
    # Only embed the version and measured values in the local viewer. No file:// fetches.
    timing = {}
    for line, view in LINES.items():
        rows = (row for row in report["measurements"] if row["view"] == view)
        for level, row in enumerate(rows):
            timing[line + str(level)] = {k: row[k] for k in ("medianMs", "p95Ms")}
    template = Path(__file__).with_name("PlatformViews.html").read_text()
    page = template.replace("__NSJ_TIMING__", json.dumps(timing)).replace("__NSJ_VERSION__", report["version"])
    shutil.copytree(folder, output)
    (output / "report.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n")
    (output / "index.html").write_text(page)


def publish_press(folder, log, output):
    """Check all four platform sequences and the corresponding wide Marunouchi render."""
    rows = window.check_records(log, "PASS-Press")
    passes = re.fullmatch(r"\[WindowTest\] PASS-Press (\d+\.\d+\.\d+) 720", rows[-1])
    instants = (24, 62, 86, 114)
    shots = [("Press", line, frame) for line in "TMCI" for frame in instants]
    shots.extend(("Library", "M", frame) for frame in instants)
    if not passes or len(rows) != len(shots) + 1:
        raise RuntimeError("Incomplete boarding captures")
    stamps, hashes = {}, {}
    for (mode, line, frame), row in zip(shots, rows):
        key = f"{line}-{frame}"
        marker = f"[WindowTest] {mode} {key} eye="
        if not row.startswith(marker):
            raise RuntimeError(f"Missing or out-of-order {key}")
        stamp = row[len(marker):]
        match = re.fullmatch(r"\((-?\d+\.\d+), (-?\d+\.\d+), (-?\d+\.\d+)\) time=(\d+\.\d+)", stamp)
        if (not match or abs(float(match[4]) - (10 + (frame + 13) / 30)) > .001
                or not 1.3 < float(match[2]) < 1.9 or stamp != stamps.setdefault(key, stamp)):
            raise RuntimeError(f"Wrong viewpoint or service time for {key}")
        wide = mode == "Library"
        name = f"Library-{frame}" if wide else key
        hashes[name] = verify_png(folder / (name + ".png"), companion=True,
                                  dimensions=(3840, 1240) if wide else (1920, 1080))
    if len(set(hashes.values())) != len(shots) or set(folder.iterdir()) != {folder / (k + ".png") for k in hashes}:
        raise RuntimeError("Duplicate or unexpected press image")
    report = dict(version=passes[1], renderer="Metal", audio=False, quality="Ultra",
                  platform=[1920, 1080], library=[3840, 1240], captures=rows[:-1], sha256=hashes)
    shutil.copytree(folder, output)
    (output / "report.json").write_text(json.dumps(report, indent=2) + "\n")


def publish_first_trip(folder, log, output, *, demo=False):
    """Check the title before and after the first stamp in the same player."""
    mode = "DemoFirstTrip" if demo else "FirstTrip"
    next_ticket = "02" if demo else "13"
    def tickets(number):
        return [f"Ticket{number}" + ("" if locale == "en" else "-" + locale) for locale in LOCALES]

    keys = (*LOCALES, *tickets("01"), *(k + "-return" for k in LOCALES), *tickets(next_ticket))
    rows = [s for s in log.read_text(errors="replace").splitlines() if s.startswith("[WindowTest]")]
    if (rows[:-1] != [f"[WindowTest] {mode} {key}" for key in keys]
            or not re.fullmatch(rf"\[WindowTest\] PASS-{mode} \d+\.\d+\.\d+", rows[-1])
            or set(folder.iterdir()) != {folder / (k + ".png") for k in keys}):
        raise RuntimeError("Incomplete or mismatched first-trip sequence")
    hashes = {k: verify_png(folder / (k + ".png"), companion=True, dimensions=(1920, 1080)) for k in keys}
    if len(set(hashes.values())) != len(keys):
        raise RuntimeError("Repeated first-trip image")
    report = dict(version=rows[-1].split()[-1], resolution="1920 × 1080", renderer="Metal", audio=False,
                  edition="demo" if demo else "full",
                  method="Offline title in ten languages with an empty journal and then one stamp. "
                         f"In each language K opens 01 and then {next_ticket}. Each capture checks the "
                         "selected ticket and unchanged journal. Escape returns without starting "
                         "either ticket or changing the stamps. Enter with the original empty journal "
                         "starts a free Tokyo ride.", sha256=hashes)
    shutil.copytree(folder, output)
    (output / "report.json").write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n")


def publish_signs(folder, log, output, *, demo=False):
    """Both ways to replay must reach Tokyo without duplicating the stamp."""
    keys = ("Offer", "Depart", "Signs", "Help", "Return")
    expected = ["Carriage " + k for k in keys[:-1]]
    expected += ["Replay L help=R3 stamps=1", "Replay R3 help=none stamps=1", "Carriage Return"]
    rows = [line[13:] for line in log.read_text(errors="replace").splitlines() if line.startswith("[WindowTest] ")]
    edition = "DemoSigns" if demo else "Signs"
    if (rows[:-1] != expected or not re.fullmatch(rf"PASS-{edition} [\w.-]+", rows[-1])
            or set(folder.iterdir()) != {folder / (k + ".png") for k in keys}):
        raise RuntimeError("Incomplete station sign replay")
    hashes = {k: verify_png(folder / (k + ".png"), companion=True, dimensions=(1920, 1080)) for k in keys}
    if len(set(hashes.values())) != len(keys):
        raise RuntimeError("Repeated station sign image")
    report = dict(version=rows[-1].split()[-1], resolution="1920 × 1080", renderer="Metal", audio=False,
                  edition="demo" if demo else "full", events=rows,
                  method="Complete ticket 01. Replay with L, use R3 to restore directions during the walk "
                         "without moving, then finish at Tokyo. Replay with R3 without restoring directions. "
                         "Check that the journal still has one stamp after each arrival.", sha256=hashes)
    shutil.copytree(folder, output)
    (output / "report.json").write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n")


def publish_onward(folder, log, output, *, demo=False):
    """Check receipt, platform and controller-selected ticket for each language."""
    rows = [line[13:] for line in log.read_text(errors="replace").splitlines() if line.startswith("[WindowTest] ")]
    phases = ("stamp", "platform", "guide", "preview", "example", "transfer3", "transfer4", "transfer1", "keyboard", "book") if demo else ("stamp", "platform", "book")
    keys = [f"{code}-{phase}" for code in LOCALES for phase in phases]
    keys += [f"Case{i}-{j}" for i in range(4) for j in range(3)]
    edition = "DemoOnward" if demo else "Onward"
    if (rows[:-1] != ["Carriage " + k for k in keys] or not re.fullmatch(rf"PASS-{edition} [\w.-]+", rows[-1])
            or set(folder.iterdir()) != {folder / (k + ".png") for k in keys}):
        raise RuntimeError("Incomplete next-ticket or briefcase sequence")
    hashes = {k: verify_png(folder / (k + ".png"), companion=True, dimensions=(1920, 1080)) for k in keys}
    if len(set(hashes.values())) != len(keys):
        raise RuntimeError("Repeated next-ticket or briefcase image")
    report = dict(version=rows[-1].split()[-1], resolution="1920 × 1080", renderer="Metal", audio=False,
                  edition="demo" if demo else "full",
                  method="Ticket 01 completed at Tokyo. Original receipt, simulated expiry, D-pad Up opens "
                         "ticket 02 on the same platform. Four staged walkers at Tōzai Ōtemachi, two "
                         "stride positions and a close view of each handle.", sha256=hashes)
    if demo:
        report["method"] += (" Before opening the book, virtual RB opens the guide without a selection. "
                             "A focuses Shinjuku. Y shows ticket 11. D-pad and A visit all four examples. "
                             "B returns to the guide and platform. "
                             "Keys 1–4, P and Escape repeat "
                             "the check on a virtual keyboard. A and Enter have no travel action. "
                             "The selected ticket, trip, position and saved stamps stay unchanged.")
    shutil.copytree(folder, output)
    (output / "report.json").write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n")


def publish_rail(folder, log, output):
    """Keep the four motion checks and the corresponding in-game frames together."""
    records = [s[13:] for s in log.read_text(errors="replace").splitlines() if s.startswith("[WindowTest] ")]
    keys = ["Receipt", "Pad", "Book"]
    for code in LINES:
        keys.extend(f"{code}-{key}" for key in ("low", "mid", "high", "left", "face"))
    if ([s[9:] for s in records if s.startswith("Carriage ")] != keys or
            len(records) != len(keys) + len(LINES)*4 + 1 or
            not re.fullmatch(r"PASS-Rail [\w.-]+", records[-1]) or
            set(folder.iterdir()) != {folder / (key + ".png") for key in keys}):
        raise RuntimeError("Incomplete carriage run")
    for code in LINES:
        rows = [s for s in records if s.startswith(f"Anchors {code} ")]
        if not rows:
            raise RuntimeError("Missing anchor checks on " + code)
        first = re.fullmatch(r"Anchors \w car=(\d+) limit=12 grips=1", rows[0])
        if not first or rows != [f"Anchors {code} car={first[1]} limit={n*12} grips={n}" for n in (1, 2, 3)]:
            raise RuntimeError("Unexpected crowd progression on " + code)
        motion = [s for s in records if s.startswith(f"Moving {code} ")]
        match = re.fullmatch(r"Moving \w hands=3 range=(-?[\d.]+)\.\.([\d.]+) gap=([\d.]+)", motion[0]) if motion else None
        if not match or not (float(match[1]) < -.04 and float(match[2]) > .04 and float(match[3]) < .001):
            raise RuntimeError("Missing or inaccurate moving grip on " + code)
    hashes = {k: verify_png(folder / (k + ".png"), companion=True, dimensions=(1920, 1080)) for k in keys}
    if len(set(hashes.values())) != len(keys):
        raise RuntimeError("Duplicate carriage view")
    report = dict(version=records[-1].split()[-1], resolution="1920 × 1080", renderer="Metal", audio=False,
                  method="Ticket 01 at Tokyo. Same view at Light, Normal and Busy in each sampled car at Ōtemachi. "
                         "Two views of the second rider. Three grips followed at 60 points in each run.",
                  records=records[:-1], sha256=hashes)
    shutil.copytree(folder, output)
    (output / "report.json").write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n")


def publish_views(folder, log, output, *, saloon=False, edge=False, livery=False, greetings=False, profiles=False,
                  bench_views=False, hair=False, tailoring=False):
    lines = log.read_text(errors="replace").splitlines()
    views = [line for line in lines if line.startswith("[WindowTest]")]
    keys = [line + str(sample) for line in LINES for sample in (0, 1)]
    mode = "Livery" if livery else "Edge" if edge else "Saloon" if saloon else "Walkers"
    if greetings:
        mode = "Greetings"
        keys = [f"T{profile}-{stage}" for profile in range(6) for stage in ("idle", "wave")]
    if profiles or hair or tailoring:
        mode = "Tailoring" if tailoring else "Hair" if hair else "Profiles"
        angles = (0, 32, 156) if tailoring else (133, 180, 307) if hair else (0, 43, 82)
        keys = [f"Face{profile}-{angle}" for profile in range(12) for angle in angles]
    if bench_views:
        mode = "BenchViews"
        keys = [f"{line}{pose}-{camera}" for line in LINES for pose in range(3) for camera in range(2)]
        eyes = {}
    if (len(views) != len(keys) + 1 or not re.fullmatch(rf"\[WindowTest\] PASS-{mode} [\w.-]+", views[-1]) or
            set(folder.iterdir()) != {folder / (key + ".png") for key in keys}):
        raise RuntimeError("Incomplete " + mode + " views")
    hashes = {}
    for index, (key, row) in enumerate(zip(keys, views)):
        label = "doors=" + ("3" if key[0] == "M" else "4") + " eye=" if saloon else "commuter="
        if greetings:
            label = f"seed={71 + int(key[1])} feet="
        if profiles or hair or tailoring:
            label = f"seed={71 + int(key[4:].split('-')[0])} feet="
        if edge or livery:
            label = ("livery=" if livery else "edge=") + ("-1" if key[0] == "M" else "1") + " eye="
        if bench_views:
            label = f"profile={index // 2} eye="
        if not row.startswith(f"[WindowTest] {key} {label}"):
            raise RuntimeError("Bad camera key " + key)
        if bench_views:
            line, camera = key[0], key[-1]
            eye = row.partition(" eye=")[2]
            if (not re.fullmatch(r"\(-?\d+\.\d{3}, -?\d+\.\d{3}, -?\d+\.\d{3}\)", eye)
                    or eyes.setdefault((line, camera), eye) != eye
                    or camera == "1" and eyes[line, "0"] == eye):
                raise RuntimeError("Invalid bench camera for " + key)
        hashes[key] = verify_png(folder / (key + ".png"), companion=True, dimensions=(1920, 1080))
    if len(set(hashes.values())) != len(keys):
        raise RuntimeError("Duplicate " + mode + " view")
    if (profiles or hair or tailoring) and len({row.split(" feet=")[-1] for row in views[:-1]}) != 1:
        raise RuntimeError("Passenger moved between profile views")
    report = {"version": views[-1].split()[-1], "resolution": "1920 × 1080", "renderer": "Metal",
              "method": "Ultra with Busy crowds, first person at 50 degrees, stopped simulation, no HUD.",
              "views": views[:-1], "sha256": hashes}
    if saloon:
        report["method"] = "Ultra, first person at 66 degrees, open doors at Ōtemachi, stopped simulation, no HUD."
    if livery:
        report["method"] = "Ultra, 58 degrees, open doors at Ōtemachi, crowds off, stopped simulation. Coach side and window line."
    if edge:
        report["method"] = "Ultra, first person, open doors, crowds off, still timetable. Door threshold and overhead fixtures."
    if greetings:
        for idle, wave in zip(views[::2], views[1::2]):
            if idle.split(" feet=")[-1] != wave.split(" feet=")[-1]:
                raise RuntimeError("Passenger moved between greeting views")
        report["method"] = ("Ultra, 50 degrees, still timetable at Ōtemachi on Tōzai. "
                            "Six staged player profiles, idle and full wave at the same animation time.")
    if profiles:
        report["method"] = ("Ultra, Tōzai platform at Ōtemachi. Twelve passengers at a fixed idle instant. "
                            "Body turns by 0, 43 and 82 degrees. Pitch follows eye height.")
    if tailoring:
        report["audio"] = False
        report["method"] = ("Ultra, Tōzai platform at Ōtemachi. Two colours for each of six cuts. "
                            "Body turns by 0, 32 and 156 degrees. Pitch follows the jacket.")
    if hair:
        report["audio"] = False
        report["method"] = ("Ultra, Tōzai platform at Ōtemachi. Twelve passengers at a fixed idle instant. "
                            "Body turns by 133, 180 and 307 degrees. Pitch follows the nape or eyes.")
    if bench_views:
        report["audio"] = False
        report["method"] = ("Ultra, stationary first car on each of the four Ōtemachi lines. "
                            "Three staged seated passengers per line, including a newspaper reader. "
                            "Two camera positions at the same animation time, no HUD.")
    shutil.copytree(folder, output)
    (output / "report.json").write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n")


def publish_wall(app, folder, log, options, output):
    records = window.check(app, log, [*options, "-nsj-wall"], "PASS-Wall")
    names = ("Sign", "Lamps")
    if (len(records) != 3 or set(folder.iterdir()) != {folder / (name + ".png") for name in names}
            or not re.fullmatch(r"\[WindowTest\] PASS-Wall [\w.-]+", records[-1])):
        raise RuntimeError("Incomplete Tōzai wall captures")
    views, digest = {}, {}
    for name, row in zip(names, records):
        if not row.startswith("[WindowTest] " + name + " site="):
            raise RuntimeError("Wrong Tōzai viewpoint")
        views[name] = row.split(" site=")[1]
        digest[name] = verify_png(folder / (name + ".png"), companion=True, dimensions=(1920, 1080))
    if len(set(digest.values())) != 2:
        raise RuntimeError("Duplicate Tōzai wall capture")
    report = dict(version=records[-1].split()[-1], views=views, sha256=digest,
                  method="Tōzai track wall, first person, Ultra, 1920 × 1080, silent stationary Mac player.")
    shutil.copytree(folder, output)
    (output / "report.json").write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n")


def check_door_walk(records):
    if len(records) != 7:
        raise RuntimeError("Missing DoorWalk samples")
    for shot in range(2):
        for i, frame in enumerate((0, 14, 119)):
            label = f"[WindowTest] DoorWalk {120*shot+frame} board={shot==0} step={frame==14} opening="
            line = records[shot*3+i]
            sample = re.fullmatch(r"(\d+) feet=\((-?\d+\.\d{3}), 0\.000, (-?\d+\.\d{3})\)", line[len(label):])
            if not line.startswith(label) or not sample:
                raise RuntimeError("Invalid DoorWalk sample")
            opening, x, z = map(float, sample.groups())
            if i == 0:
                start = (x, z)
            if i < 2 and (opening or start[0] != x or abs(z-start[1]-.08*i) > .002):
                raise RuntimeError("Skipped the buffered stride at DoorWalk handoff")
            if i == 2:
                a, b = ((2.18, .28), (.43, 2.77))[shot]
                if (not 8 <= opening < 105 or abs(abs(start[0])-a) > .001 or abs(abs(x)-b) > .001
                        or x*start[0] <= 0 or abs(z-start[1]-1.19) > .002):
                    raise RuntimeError("Missing DoorWalk crossing")


def check_sway(records):
    steps = (0, 30, 59, 60, 90, 119)
    if len(records) != 2*len(steps)+1:
        raise RuntimeError("Missing seated motion observations")
    idle = {}
    for shot in range(2):
        for index, step in enumerate(steps):
            label = f"[WindowTest] Sway {shot*120+step} baseline={shot==0} step={step} "
            match = re.fullmatch(re.escape(label) + r"head=\(([^()]+)\) load=\(([^()]+)\)", records[shot*len(steps)+index])
            if not match:
                raise RuntimeError("Unexpected seated frame or camera order")
            head, load = [tuple(map(float, group.split(','))) for group in match.groups()]
            if len(head) != 3 or len(load) != 2 or not all(abs(v)<2 for v in head+load):
                raise RuntimeError("Invalid measured position or load")
            if not shot:
                idle[step] = head, load
                continue
            before, inputs = idle[step]
            if inputs != load or (step in (0, 119) and (any(load) or head != before)):
                raise RuntimeError("Mismatched acceleration or rest pose")
            if step in (30, 90):
                sign = 1 if step == 30 else -1
                if not (.1 < sign*load[0] < .12 and .035 < sign*(before[2]-head[2]) < .055):
                    raise RuntimeError("Missing or reversed response to the train")


def publish_reel(app, folder, log, options, encoder, output, *, straps=False, people=False, bench=False, courtesy=False, boarding=False, seat_turn=False, door_walk=False, sway=False):
    """A muted visual QA reel. The capture step does not measure real-time frame rate."""
    frames, mode = ((240, "Sway") if sway else (240, "DoorWalk") if door_walk else (150, "SeatTurn") if seat_turn else (720, "Boarding") if boarding else
                    (720, "Courtesy") if courtesy else (300, "Bench") if bench else (720, "People") if people else
                    (480, "Straps") if straps else (780, "Reel"))
    records = window.check(app, log, [*options, "-nsj-" + mode.lower()], "PASS-" + mode)
    match = re.fullmatch(r"\[WindowTest\] PASS-" + mode + r" ([\w.-]+) " + str(frames), records[-1])
    if not match or set(folder.iterdir()) != {folder / f"{i:04d}.jpg" for i in range(frames)}:
        raise RuntimeError("Incomplete " + mode + " footage")
    if sway:
        check_sway(records)
    elif door_walk:
        check_door_walk(records)
    elif seat_turn:
        if len(records) != 11:
            raise RuntimeError("Missing SeatTurn samples")
        eyes = {}
        for i, side in enumerate((-1, 1)):
            for n, j in enumerate((0, 12, 37, 52, 74)):
                row = records[5*i+n]
                label = f"[WindowTest] SeatTurn {75*i+j} side={side} seated={j==37} eye="
                eye = re.fullmatch(r"\((-?\d+\.\d{3}), (-?\d+\.\d{3}), (-?\d+\.\d{3})\)", row[len(label):])
                if not row.startswith(label) or not eye:
                    raise RuntimeError("Invalid SeatTurn sample at frame " + str(75*i+j))
                position = tuple(map(float, eye.groups()))
                if eyes.setdefault(side, position) != position:
                    raise RuntimeError("SeatTurn camera moved within a shot")
        if eyes[-1] == eyes[1]:
            raise RuntimeError("SeatTurn repeated a camera")
    elif courtesy:
        shots = [f"{i*120+n} T{i} {action}" for i in range(6) for n, action in ((24, "wave"), (82, "bow"))]
        if len(records) != 13 or any(not row.startswith(f"[WindowTest] Courtesy {shot} yaw=")
                                     for shot, row in zip(shots, records)):
            raise RuntimeError("Missing a wave or bow in the six passenger profiles")
    elif bench:
        shots = [f"{i*150+j} shoulder={i==0} seated={j<90}" for i in range(2) for j in (38, 65, 105, 140)]
        if len(records) != 9 or any(not row.startswith(f"[WindowTest] Bench {shot} eye=")
                                    for shot, row in zip(shots, records)):
            raise RuntimeError("Missing seated transition or return to the aisle")
    elif people or boarding:
        shots = [(i*180+j, code) for i, code in enumerate("TMCI") for j in (0, 179)]
        if len(records) != 9 or any(not row.startswith(f"[WindowTest] {mode} {n} {code} eye=")
                                    for (n, code), row in zip(shots, records)):
            raise RuntimeError("Missing platform, doorway or seated view")
    elif straps:
        if len(records) != 3 or any(not record.startswith("[WindowTest] Grip " + code + " frames=240 ")
                                     for record, code in zip(records, ("I", "C"))):
            raise RuntimeError("Missing moving grip observations")
    elif not any("Reel 645 M " in entry and entry.endswith("aboard=True") for entry in records):
        raise RuntimeError("Missing boarding action")
    # Explicit video input only. The output has no audio stream.
    # Keep the encoded movie with this take. Two passes (for example
    # standing normally and looking down) can share the same parent.
    movie = folder / ("Otemachi.mp4" if mode == "Reel" else mode + ".mp4")
    subprocess.run([encoder, "-nostdin", "-v", "error", "-xerror", "-framerate", "30",
                    "-i", folder / "%04d.jpg", "-an", "-c:v", "libx264", "-pix_fmt", "yuv420p",
                    "-crf", "16", "-preset", "fast", "-movflags", "+faststart", movie], check=True)
    if not movie.is_file() or not movie.stat().st_size:
        raise RuntimeError("Encoder did not write " + movie.name)
    report = {"version": match[1], "resolution": "1920 × 1080", "frames": frames,
              "fps": 30, "audio": False, "renderer": "Metal", "quality": "Ultra",
              "method": ("Chiyoda sleeper without and with train forces. Each 120-frame shot compresses acceleration and braking, cutting out cruise."
                         if sway else "Remote rider boarding and leaving at Tōzai Ōtemachi. Local 15 Hz pose replay, fixed platform camera."
                         if door_walk else "Chiyoda sit and stand on each side of the aisle, two fixed cameras, 75 frames per shot."
                         if seat_turn else "Six staged profiles at Tōzai Ōtemachi, each waving and bowing with the gameplay rig."
                         if courtesy else "Chiyoda seat action, shoulder view followed by first person."
                         if bench else "Platform view of eight steps into the train on Tōzai, Marunouchi, Chiyoda and Mita."
                         if boarding else "Tōzai walk, Marunouchi boarding and seated views on Chiyoda and Mita."
                         if people else "Fixed-step Mita departure and Chiyoda approach. Scripted camera, measured palm centre."
                         if straps else "Fixed-step offline player, scripted walk, cuts between platforms."),
              "records": records, "sha256": hashlib.sha256(movie.read_bytes()).hexdigest()}
    output.mkdir(parents=True)
    shutil.copyfile(movie, output / movie.name)
    (output / "report.json").write_text(json.dumps(report, indent=2) + "\n")


ROAD_VIEWS = ("Bogie", "Train", "Road", "Left", "LeftLater", "Right")


def road_continuity(log):
    # The full network includes one repeated terminus on the Yamanote ring.
    data = (window.ROOT / "Assets/Resources/Tokyo1980.txt").read_text(encoding="utf-8")
    counts = {}
    for raw in data.splitlines():
        row = raw.strip()
        if row.startswith("@"):
            code = row.split("|", 1)[0][1:]
            counts[code] = 0
        elif row:
            counts[code] += 1
    links = sum(2 * (stops - 1) for stops in counts.values())
    resumes = 2 * (len(counts) - 1) + 2 * (counts["JY"] - 1)
    expected = f"[Trackside] Matched {links} directed links on {len(counts)} lines, {resumes} shared-clock resumes"
    markers = [line for line in log.read_text(errors="replace").splitlines() if line.startswith("[Trackside]")]
    if len(markers) != 2 or markers[0] != expected:
        raise RuntimeError("Incomplete route continuity check")
    match = re.fullmatch(r"\[Trackside\] Shibuya street=(-?\d+\.\d{4}) car=(-?\d+\.\d{4})", markers[1])
    if not match:
        raise RuntimeError("Missing Shibuya arrival")
    street, car = map(float, match.groups())
    if abs(street) > .01 or not .3 <= abs(car) <= .5:
        raise RuntimeError("Street or vehicle jumped on arrival")
    return dict(lines=len(counts), directedLinks=links, sharedClockResumes=resumes,
                arrivalSeconds=.05, streetDeltaMetres=street, carDeltaMetres=car)


def frame_metrics(samples, minimum=10):
    """Nearest-rank percentiles of elapsed microseconds, including stalls."""
    if len(samples) < max(1, minimum) or min(samples) <= 0:
        raise RuntimeError("Insufficient valid camera intervals")
    ordered = sorted(samples)
    size, total = len(samples), sum(samples)
    return dict(frames=size, seconds=round(total/1e6, 4), meanFps=round(1e6*size/total, 2),
                p95ms=ordered[(95*size-1)//100]/1000, p99ms=ordered[(99*size-1)//100]/1000,
                worstMs=ordered[-1]/1000, worstFrame=samples.index(ordered[-1])+1,
                over33ms=sum(n*30 > 1000000 for n in samples), over50ms=sum(n > 50000 for n in samples))


def publish_road_timing(folder, log, output):
    rows = window.check_records(log, "PASS-RideTiming")
    if len(rows) != 9 or not re.fullmatch(r"\[WindowTest\] PASS-RideTiming [0-9.]+", rows[-1]):
        raise RuntimeError("Incomplete ride timing log")
    presets, raw = {}, {}
    for level, label in enumerate(("Low", "Balanced", "High", "Ultra")):
        phases = [[], [], []]
        for part in (0, 1):
            name = f"ride-{level}-{part}.csv"
            path = folder / name
            if path.is_symlink() or not path.is_file() or path.stat().st_size > 512000:
                raise RuntimeError("Missing or invalid sample " + name)
            raw[name] = path.read_bytes()
            if not raw[name].endswith(b"\n"):
                raise RuntimeError("Truncated timing row in " + name)
            try:
                text = raw[name].decode("ascii")
            except UnicodeDecodeError:
                raise RuntimeError("Non-ASCII timing data in " + name) from None
            # The probe writes bare LF rows. Reject CR, BOM or other separators
            # that splitlines() would silently absorb or split on.
            lines = text.split("\n")[:-1]
            count = len(lines)-1
            if not 0 < count <= 16384 or lines[0] != "phase,microseconds" or (
                    rows[2*level+part] != f"[WindowTest] RideTiming {level} {part} {count} 24"):
                raise RuntimeError("Mismatched camera counts or traffic in " + name)
            for row in lines[1:]:
                match = re.fullmatch(r"([012]),([1-9][0-9]{0,8})", row)
                if not match:
                    raise RuntimeError("Invalid frame interval in " + name)
                phase, elapsed = map(int, match.groups())
                if (part == 0) != (phase == 0) or (phase == 1 and phases[2]):
                    raise RuntimeError("Out-of-order phase in " + name)
                phases[phase].append(elapsed)
        # The probe labels the frame containing the arrival update as the
        # first station sample. A long arrival stall shortens the two-second
        # station window, so report it rather than rejecting it as too few
        # frames. Row counts are already matched against the player log.
        station = frame_metrics(phases[2], minimum=1)
        station["arrivalMs"] = phases[2][0]/1000
        presets[label] = dict(cruise=frame_metrics(phases[0]), approach=frame_metrics(phases[1]),
                              station=station)
    if set(raw) != {path.name for path in folder.iterdir()}:
        raise RuntimeError("Unexpected timing files")
    result = dict(version=rows[-1].split()[-1], route="JY Harajuku to Shibuya", outputPixels=[1920, 1080],
                  mode="Silent windowed Metal, uncapped, one main camera render per sample",
                  scope="Short elapsed frame intervals, including system load. No display or GPU timing.",
                  presets=presets, sha256={k: hashlib.sha256(v).hexdigest() for k, v in raw.items()})
    output.mkdir()
    for name, data in raw.items():
        (output / name).write_bytes(data)
    (output / "report.json").write_text(json.dumps(result, indent=2) + "\n")
    return result


def publish_road(folder, log, output, encoder=None, *, cab_close=False, night=False):
    rows = window.check_records(log, "PASS-Road")
    expected = {folder / (key + ".png") for key in ROAD_VIEWS}
    film = folder / "Ride"
    if encoder:
        expected.add(film)
    if (len(rows) != len(ROAD_VIEWS) + 1 or not re.fullmatch(r"\[WindowTest\] PASS-Road [\w.-]+", rows[-1])
            or set(folder.iterdir()) != expected):
        raise RuntimeError("Incomplete trackside run")
    distance = []
    hashes = {}
    for key, row in zip(ROAD_VIEWS, rows):
        match = re.fullmatch(rf"\[WindowTest\] Road {key} travel=(\d+\.\d{{3}})", row)
        if not match:
            raise RuntimeError("Unexpected trackside view " + key)
        distance.append(float(match.group(1)))
        hashes[key] = verify_png(folder / (key + ".png"), companion=True, dimensions=(1920, 1080))
    if (len(set(hashes.values())) != len(hashes) or len(set(distance[:4])) != 1
            or distance[4] != distance[5] or distance[0] <= 300 or not 0 < distance[4] - distance[0] < 40):
        raise RuntimeError("Changed or stationary trackside take")
    report = dict(continuity=road_continuity(log), version=rows[-1].split()[-1], line="JY", origin="原宿", destination="渋谷",
                  external=list(ROAD_VIEWS[:3]), windows=list(ROAD_VIEWS[3:]),
                  oneSecondMetres=round(distance[4] - distance[0], 3), sha256=hashes)
    if night:
        report["roadLighting"] = "night"
    if cab_close:
        report["trainView"] = "cab-close"
    if encoder:
        frames = [film / f"{i:04d}.jpg" for i in range(360)]
        if not film.is_dir() or set(film.iterdir()) != set(frames):
            raise RuntimeError("Incomplete 360-frame ride")
        digests = {hashlib.sha256(frame.read_bytes()).digest() for frame in frames}
        if len(digests) != len(frames):
            raise RuntimeError("Repeated frame in moving ride")
        movie = folder / "Yamanote.mp4"
        subprocess.run([encoder, "-nostdin", "-v", "error", "-xerror", "-framerate", "30",
                        "-i", film / "%04d.jpg", "-an", "-c:v", "libx264", "-pix_fmt", "yuv420p",
                        "-crf", "16", "-preset", "fast", "-movflags", "+faststart", movie], check=True)
        if not movie.is_file() or not movie.stat().st_size:
            raise RuntimeError("No Yamanote film")
        report["movie"] = dict(frames=360, fps=30, audio=False,
                               sha256=hashlib.sha256(movie.read_bytes()).hexdigest())
    shutil.copytree(folder, output, ignore=shutil.ignore_patterns("Ride"))
    (output / "report.json").write_text(json.dumps(report, ensure_ascii=False, indent=2)+"\n", encoding="utf-8")


def publish_glass(folder, log, output):
    keys = [f"Glass{style}-{angle}" for style in (0, 3, 7, 11) for angle in (0, 43, 60)]
    frames = [key + suffix for key in keys for suffix in ("-on", "-off")]
    rows = window.check_records(log, "PASS-Glass")
    if (len(rows) != len(keys) + 1 or not re.fullmatch(r"\[WindowTest\] PASS-Glass [\w.-]+", rows[-1]) or
            set(folder.iterdir()) != {folder / (frame + ".png") for frame in frames}):
        raise RuntimeError("Incomplete spectacle test")
    measurements = {}
    for key, row in zip(keys, rows):
        match = re.fullmatch(rf"\[WindowTest\] {key} changed=(\d+) noise=(\d+) peak=(\d+)", row)
        if not match:
            raise RuntimeError("Unexpected spectacle view " + key)
        changed, noise, peak = map(int, match.groups())
        # Two discs of radius 120 pixels, centred on the projected rims.
        if not noise + 80 <= changed <= 2 * 240**2 or not 8 <= peak <= 255:
            raise RuntimeError("Insufficient or invalid lens signal " + key)
        measurements[key] = dict(changed=changed, noise=noise, peak=peak)
    hashes = {key: verify_png(folder / (key + ".png"), companion=True, dimensions=(1920, 1080))
              for key in frames}
    if len(set(hashes.values())) != len(frames):
        raise RuntimeError("Duplicate spectacle capture")
    report = dict(version=rows[-1].split()[-1], resolution="1920 × 1080", renderer="Metal", audio=False,
                  method="Tōzai at Ōtemachi, Ultra. Compare one glazed and two unglazed exposures. "
                         "Count pixels near the lenses with a change of at least 8 in any RGB channel. "
                         "The second bare exposure measures variation and is discarded.",
                  measurements=measurements, sha256=hashes)
    shutil.copytree(folder, output)
    (output / "report.json").write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n")


def check_fixations(records):
    """Validate both hold times, including the initial blink avoidance."""
    if len(records) != 15:
        raise RuntimeError("Expected two six-second close-ups")
    match = re.fullmatch(r"\[WindowTest\] PASS-Glance ([\w.-]+)", records[-1])
    if not match:
        raise RuntimeError("Missing close-up receipt")
    for index, profile in enumerate((1, 6)):
        for offset, frame in enumerate((0, 30, 60, 90, 120, 150, 179)):
            row = records[index*7+offset]
            shot = re.fullmatch(rf"\[WindowTest\] Close {profile} {frame} (\d+\.\d+) seed={71+profile} pitch=(-?\d+\.\d+)", row)
            if not shot:
                raise RuntimeError("Missing or reordered close-up")
            t, pitch = map(float, shot.groups())
            if frame == 0:
                start, angle = t, pitch
                if start not in (1.5, 1.82) or not -30 < angle < 30:
                    raise RuntimeError("Incorrect idle pose or view")
            if abs(t-start-frame/30) > .00001 or angle != pitch:
                raise RuntimeError("Changed clock or lens")
    return match[1]


def check_stride(records):
    """Check the tracked distance, speed and lens for both walks."""
    if len(records) != 15:
        raise RuntimeError("Expected two three-second tracking shots")
    match = re.fullmatch(r"\[WindowTest\] PASS-Stride ([\w.-]+)", records[-1])
    if not match:
        raise RuntimeError("Missing walk receipt")
    for index, (profile, speed, yaw, pitch) in enumerate(((0, 1.24, 23, 14), (4, .92, -41, 20))):
        for offset, frame in enumerate((0, 15, 30, 45, 60, 75, 89)):
            row = records[index*7+offset]
            shot = re.fullmatch(rf"\[WindowTest\] Stride {profile} {frame} travel=(\d+\.\d+) "
                                r"yaw=(-?\d+\.\d+) pitch=(\d+\.\d+)", row)
            if not shot:
                raise RuntimeError("Missing or reordered progress sample")
            distance, heading, angle = map(float, shot.groups())
            if index == 0 and offset == 0:
                side = 1 if heading > 0 else -1
            if abs(distance-frame*speed/30) > .00001 or heading != side*yaw or angle != pitch:
                raise RuntimeError("Unexpected stride distance or camera")
    return match[1]


def publish_glance(folder, log, output, *, stride=False):
    records = window.check_records(log, "PASS-Stride " if stride else "PASS-Glance ")
    version = check_stride(records) if stride else check_fixations(records)
    profiles, count = ((0, 4), 90) if stride else ((1, 6), 180)
    names = {f"{key}-{i:03}.jpg" for key in profiles for i in range(count)}
    if set(folder.iterdir()) != {folder / name for name in names}:
        raise RuntimeError("Unexpected close-up exposures")
    hashes = {}
    for name in sorted(names):
        data = (folder / name).read_bytes()
        if not data.startswith(b"\xff\xd8") or not data.endswith(b"\xff\xd9"):
            raise RuntimeError("Incomplete close-up frame")
        hashes[name] = hashlib.sha256(data).hexdigest()
    if len(set(hashes.values())) != len(names):
        raise RuntimeError("Duplicate close-up frames")
    report = dict(version=version, audio=False, resolution="1920 × 1080", renderer="Metal",
                  framesPerProfile=count, fps=30, records=records, sha256=hashes,
                  method="Tōzai platform, Ultra. Staged parallel tracking shots of 01 and 05 at 30 Hz."
                  if stride else "Tōzai platform, Ultra. Staged, fixed idle clock samples at 30 Hz. Profiles 02 and 07.")
    shutil.copytree(folder, output)
    (output / "report.json").write_text(json.dumps(report, indent=2)+"\n")
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--captures", required=True, type=Path)
    parser.add_argument("--unity", type=Path)
    scenes = parser.add_mutually_exclusive_group()
    scenes.add_argument("--road-timing", action="store_true", help="Measure moving Yamanote window and Shibuya arrival frames")
    scenes.add_argument("--road-film", type=Path, metavar="FFMPEG", help="Record a silent 12-second Yamanote ride and six comparison views")
    scenes.add_argument("--road-night", action="store_true", help="Inspect street traffic at 21:00 on the Yamanote Line")
    scenes.add_argument("--cab-close", action="store_true", help="Inspect the Yamanote cab glass in Train.png")
    scenes.add_argument("--road", action="store_true", help="Inspect wheelsets and passing traffic on the Yamanote Line")
    scenes.add_argument("--press", action="store_true", help="Capture 16 platform views and four native 3840 × 1240 library banners")
    scenes.add_argument("--reel", type=Path, metavar="FFMPEG", help="Encode 26 seconds of silent gameplay with the supplied FFmpeg executable")
    scenes.add_argument("--straps", type=Path, metavar="FFMPEG", help="Measure grip alignment and encode 16 silent seconds on two moving trains")
    scenes.add_argument("--people", type=Path, metavar="FFMPEG", help="Record 24 silent seconds of platform, boarding and bench movement")
    scenes.add_argument("--bench", type=Path, metavar="FFMPEG", help="Record sitting and standing from two perspectives")
    scenes.add_argument("--sway", type=Path, metavar="FFMPEG", help="Compare the same seated rider with and without the train load")
    scenes.add_argument("--seat-turn", type=Path, metavar="FFMPEG", help="Record five silent seconds of turning to sit and stand on both sides of a Chiyoda car")
    scenes.add_argument("--door-walk", type=Path, metavar="FFMPEG", help="Replay and check a remote rider's entrance and exit at the Tōzai doors")
    scenes.add_argument("--walkers", action="store_true", help="Capture two commuters per line at Ultra")
    scenes.add_argument("--greetings", action="store_true", help="Compare all six passenger profiles at rest and waving")
    scenes.add_argument("--glance", action="store_true", help="Record two close-up passenger sequences at 30 Hz")
    scenes.add_argument("--stride", action="store_true", help="Track two platform walkers at 30 Hz")
    scenes.add_argument("--profiles", action="store_true", help="Compare both portrait sheets from three angles")
    scenes.add_argument("--tailoring", action="store_true", help="Inspect lapels, sleeves and back panels on twelve coats")
    scenes.add_argument("--hair", action="store_true", help="Inspect hair and necklines on all twelve profiles")
    scenes.add_argument("--bench-views", action="store_true", help="Inspect twelve seated passengers from two angles")
    scenes.add_argument("--glass", action="store_true", help="Compare the four spectacle frames with and without glass")
    scenes.add_argument("--rail", action="store_true", help="Compare three crowd settings and track both hands in motion")
    scenes.add_argument("--by-signs", action="store_true", help="Replay a transfer by the signs with L and R3")
    scenes.add_argument("--demo-by-signs", action="store_true", help="Replay ticket 01 twice in the demo")
    scenes.add_argument("--onward", action="store_true", help="Test the next-trip shortcut in ten languages and inspect luggage")
    scenes.add_argument("--demo-onward", action="store_true", help="Test the same controls in the eight-ticket demo")
    scenes.add_argument("--first-trip", action="store_true", help="Check new and returning title cards, tickets 01 and 13, and free ride")
    scenes.add_argument("--demo-first-trip", action="store_true", help="Check the first trip in the eight-ticket demo")
    scenes.add_argument("--boarding", type=Path, metavar="FFMPEG", help="Follow the queue and sill crossing on all four Ōtemachi platforms")
    scenes.add_argument("--courtesy", type=Path, metavar="FFMPEG", help="Record six waves and bows on the Tōzai platform")
    scenes.add_argument("--wall", action="store_true", help="Inspect the Tōzai track wall at two angles")
    scenes.add_argument("--saloon", action="store_true", help="Capture the aisle and a bench on each of the four lines")
    scenes.add_argument("--livery", action="store_true", help="Compare the paintwork and window line of each train")
    scenes.add_argument("--edge", action="store_true", help="Look across each platform edge and along the ceiling")
    args = parser.parse_args()
    if sys.platform != "darwin" or args.captures.exists() or args.captures.is_symlink():
        parser.error("Choose a new capture directory in a macOS desktop session")
    version = (window.ROOT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
    editor = args.unity or Path("/Applications/Unity/Hub/Editor") / version / "Unity.app/Contents/MacOS/Unity"
    if not editor.is_file():
        parser.error("Pass --unity with the installed editor executable")
    with tempfile.TemporaryDirectory(prefix="nsj-platforms-") as temp:
        work = Path(temp)
        configure(work)
        app = window.build(work, editor, demo=args.demo_onward or args.demo_first_trip or args.demo_by_signs)
        folder = work / "Presets"
        folder.mkdir()
        options = ["-screen-fullscreen", "0", "-screen-width", "1920", "-screen-height", "1080",
                   "-nsj-platforms", str(folder)]
        log = work / "presets.log"
        encoder = args.sway or args.door_walk or args.seat_turn or args.reel or args.straps or args.people or args.bench or args.courtesy or args.boarding
        if args.glance or args.stride:
            kind = "Stride" if args.stride else "Glance"
            window.check(app, log, [*options, "-nsj-" + kind.lower()], f"PASS-{kind} ")
            publish_glance(folder, log, args.captures, stride=args.stride)
            print(args.captures / "report.json")
        elif args.press:
            window.check(app, log, [*options, "-nsj-press"], "PASS-Press")
            publish_press(folder, log, args.captures)
            print(args.captures / "report.json")
        elif encoder:
            publish_reel(app, folder, log, options, encoder,
                         args.captures, straps=bool(args.straps), people=bool(args.people), bench=bool(args.bench),
                         courtesy=bool(args.courtesy), boarding=bool(args.boarding), seat_turn=bool(args.seat_turn),
                         door_walk=bool(args.door_walk), sway=bool(args.sway))
            print(args.captures / ("Sway.mp4" if args.sway else "DoorWalk.mp4" if args.door_walk else "SeatTurn.mp4" if args.seat_turn else "Boarding.mp4" if args.boarding else
                                   "Courtesy.mp4" if args.courtesy else "Bench.mp4" if args.bench else "People.mp4" if args.people else
                                   "Straps.mp4" if args.straps else "Otemachi.mp4"))
        elif args.first_trip or args.demo_first_trip:
            marker = "PASS-DemoFirstTrip" if args.demo_first_trip else "PASS-FirstTrip"
            window.check(app, log, [*options, "-nsj-firsttrip"], marker)
            publish_first_trip(folder, log, args.captures, demo=args.demo_first_trip)
            print(args.captures / "report.json")
        elif args.by_signs or args.demo_by_signs:
            marker = "PASS-DemoSigns" if args.demo_by_signs else "PASS-Signs"
            window.check(app, log, [*options, "-nsj-onward", "-nsj-signs"], marker)
            publish_signs(folder, log, args.captures, demo=args.demo_by_signs)
            print(args.captures / "report.json")
        elif args.onward or args.demo_onward:
            marker = "PASS-DemoOnward" if args.demo_onward else "PASS-Onward"
            window.check(app, log, [*options, "-nsj-onward"], marker)
            publish_onward(folder, log, args.captures, demo=args.demo_onward)
            print(args.captures / "report.json")
        elif args.road_timing:
            window.check(app, log, [*options, "-nsj-road-timing", "-nsj-solo"], "PASS-RideTiming")
            publish_road_timing(folder, log, args.captures)
            print(args.captures / "report.json")
        elif args.road or args.road_film or args.cab_close or args.road_night:
            flags = ["-nsj-road", "-nsj-solo"]
            if args.road_night:
                flags.append("-nsj-road-night")
            if args.cab_close:
                flags.append("-nsj-cab-close")
            if args.road_film:
                flags.append("-nsj-road-film")
            window.check(app, log, [*options, *flags], "PASS-Road")
            publish_road(folder, log, args.captures, args.road_film, cab_close=args.cab_close, night=args.road_night)
            print(args.captures / "report.json")
        elif args.glass:
            window.check(app, log, [*options, "-nsj-glass"], "PASS-Glass")
            publish_glass(folder, log, args.captures)
            print(args.captures / "report.json")
        elif args.rail:
            window.check(app, log, [*options, "-nsj-rail"], "PASS-Rail")
            publish_rail(folder, log, args.captures)
            print(args.captures / "report.json")
        elif args.wall:
            publish_wall(app, folder, log, options, args.captures)
            print(args.captures / "report.json")
        elif (args.walkers or args.saloon or args.edge or args.livery or args.greetings or
              args.profiles or args.hair or args.tailoring or args.bench_views):
            mode = "Livery" if args.livery else "Edge" if args.edge else "Saloon" if args.saloon else "Walkers"
            if args.greetings:
                mode = "Greetings"
            if args.profiles:
                mode = "Profiles"
            if args.tailoring:
                mode = "Tailoring"
            if args.hair:
                mode = "Hair"
            if args.bench_views:
                mode = "BenchViews"
            window.check(app, log, [*options, "-nsj-" + mode.lower()], "PASS-" + mode)
            publish_views(folder, log, args.captures, saloon=args.saloon, edge=args.edge, livery=args.livery,
                          greetings=args.greetings, profiles=args.profiles, bench_views=args.bench_views, hair=args.hair,
                          tailoring=args.tailoring)
            print(args.captures / "report.json")
        else:
            window.check(app, log, options, "PASS-Platforms")
            publish(folder, log, args.captures)
            print(args.captures / "index.html")


if __name__ == "__main__":
    main()
