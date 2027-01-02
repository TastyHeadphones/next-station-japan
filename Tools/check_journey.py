"""Exercise shared journeys in the separate LabMac or LabWindows player."""
import argparse
import hashlib
import json
import math
import os
from pathlib import Path
import plistlib
import re
import shutil
import signal
import struct
import subprocess
import sys
import tempfile
import time
import zlib

if __package__:
    from .companion_relay import CompanionRelay
else:
    from companion_relay import CompanionRelay


PLATFORM_PHASES = ("waiting", "boarded", "along", "moving", "clear")
COMPANION_VIEWS = ("roster", "invitation", "paired", "hud", "walking", "expired", "offer",
                   "confirm", "platform", "doors", "aboard")
TICKET_LANGUAGES = ("zh-Hans", "ru", "es-ES", "pt-BR", "de", "fr", "ja", "pl", "ko")
WAIT_LANGUAGES = {"host": ("en", *TICKET_LANGUAGES),
                  "guest": ("ja", *("en" if code == "ja" else code for code in TICKET_LANGUAGES))}
COMPANION_ID = "jp.shiosai.companiontrial"
VIEW_HEADINGS = {"waiting": (96, -84), "boarded": (98, -82), "along": (102, -78), "moving": (144, -36)}


def read_capture(path, companion=False, *, dimensions=None):
    """Validate RGB(A) player PNGs and return the digest and filtered scanlines."""
    maximum = 48_000_000 if companion else 5_000_000
    if path.is_symlink() or not path.is_file() or not 100 < path.stat().st_size < maximum:
        raise RuntimeError(f"Missing or invalid capture {path.name}")
    data = path.read_bytes()
    width, height, depth, color, compression, filters, interlace = struct.unpack_from(">IIBBBBB", data, 16)
    if (not data.startswith(b"\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR") or
            (depth, compression, filters, interlace) != (8, 0, 0, 0) or color not in (2, 6) or
            not (640 <= width <= 5120 and 360 <= height <= 2880) or
            (dimensions is not None and (width, height) != dimensions) or
            (not companion and (width, height, color) != (1280, 720, 2))):
        raise RuntimeError(f"Unexpected PNG frame format in {path.name}, found {width}x{height} "
                           f"depth {depth} colour {color} interlace {interlace}, expected {dimensions or 'supported size'}")
    pos = 8
    packed = bytearray()
    while pos + 12 <= len(data):
        length, kind = struct.unpack_from(">I4s", data, pos)
        end = pos + 8 + length
        if end + 4 > len(data) or zlib.crc32(data[pos+4:end]) != struct.unpack_from(">I", data, end)[0]:
            raise RuntimeError(f"Corrupt PNG chunk in {path.name}")
        if kind == b"IDAT":
            packed.extend(data[pos+8:end])
        if kind == b"IEND":
            if length or end + 4 != len(data):
                raise RuntimeError(f"Invalid PNG end in {path.name}")
            break
        pos = end + 4
    else:
        raise RuntimeError(f"Incomplete PNG {path.name}")
    stride = 1 + width * (3 if color == 2 else 4)
    inflater = zlib.decompressobj()
    try:
        pixels = inflater.decompress(packed, stride*height+1)
    except zlib.error as error:
        raise RuntimeError(f"Corrupt PNG pixels in {path.name}") from error
    if not inflater.eof or inflater.unused_data or len(pixels) != stride*height or max(pixels[::stride]) > 4:
        raise RuntimeError(f"Invalid PNG scanlines in {path.name}")
    return hashlib.sha256(data).hexdigest(), pixels, stride, (3 if color == 2 else 4)


def verify_png(path, companion=False, *, dimensions=None):
    return read_capture(path, companion, dimensions=dimensions)[0]


SAMPLE_VIEWS = ("platform", "moving", "change", "second-hall", "second-hall-plan", "second-platform",
                "second-empty", "second-incoming",
                "second-open", "second-one", "second-both", "second-train", "second-through", "second-through-later", "second-arrival")
FINISH_VIEWS = ("local", "crossing", "rapid", "stamp")
CAMERA_PRINTS = {f"{phase}-{role}.png" for phase in ("portrait", "arrival") for role in ("host", "guest")}


def capture_pipeline(root, hashes):
    """Reconcile completed native saves with the images checked by the runner.

    Pre-0.10.9 labs did not record queue statistics. Keep those reports
    readable without attributing a zero latency to unmeasured work.
    """
    # Souvenirs come from the in-game camera roll. They have their own
    # dimensions and hashes, but never pass through the lab readback queue.
    queued = hashes.keys() - CAMERA_PRINTS
    result = {}
    for role in ("host", "guest"):
        log = root / (role + ".log")
        if not log.is_file():
            continue
        prefix = f"Journey lab • {role} captures="
        records = [line[len(prefix):] for line in log.read_text(encoding="utf-8", errors="replace").splitlines()
                   if line.startswith(prefix)]
        if not records:
            continue
        match = re.fullmatch(r"(\d+) peak=(\d+) maxCompletionMs=(\d+[.,]\d) asyncGPU=(True|False)",
                             records[0])
        if not match or len(records) != 1:
            raise RuntimeError(f"Unexpected {role} capture summary")
        count, peak = int(match[1]), int(match[2])
        expected = sum(name.endswith("-" + role + ".png") for name in queued)
        latency = float(match[3].replace(",", "."))
        if count != expected or not 1 <= peak <= min(count, 12) or not math.isfinite(latency):
            raise RuntimeError(f"Invalid {role} capture count, queue depth or completion time "
                               f"(saved {count}, expected {expected}, peak {peak}, ms {latency})")
        result[role] = dict(saved=count, peakOutstanding=peak, maxCompletionMs=latency,
                            asyncGPU=match[4] == "True")
    if result and (len(result) != 2 or sum(row["saved"] for row in result.values()) != len(queued)):
        raise RuntimeError("Missing capture summary for one or more views")
    return result


def save_views(root, destination, case="platform", complete=False, missed=False, gap=False, bench=False):
    source = root / "views"
    companion = case == "companion"
    if missed:
        if not companion:
            raise ValueError("Missed departure views require the companion case")
        complete = True
    phases = SAMPLE_VIEWS if case == "sample" else COMPANION_VIEWS if companion else PLATFORM_PHASES
    if case == "river":
        phases = ("JB-open", "JB-inside", "JB-outside", "JC-open", "JC-inside", "JC-moving")
    if case == "akasaka":
        phases = ("M-wave", "M-moving")
    if gap:
        phases += ("signal", "absent", "resumed")
    if bench:
        phases += ("quick", "hello", "thanks", "bench-walk", "bench-near", "bench-joined",
                   "bench-seated", "bench-thanks", "portrait")
    if complete:
        phases = phases + FINISH_VIEWS + ("arrival",)
    if missed:
        phases += ("open", "missed", "waiting")
    expected = {f"{phase}-{role}.png" for phase in phases for role in ("host", "guest")}
    if case == "sample":
        expected.update(f"second-hall-{code}-host.png" for code in TICKET_LANGUAGES)
    if companion:
        expected.update(f"ticket-{code}-host.png" for code in TICKET_LANGUAGES)
    if complete:
        expected.update(f"arrival-{code}-host.png" for code in TICKET_LANGUAGES)
    if bench:
        expected.update(("meet-host.png", "moved-host.png"))
        expected.update(f"moved-{code}-host.png" for code in TICKET_LANGUAGES)
        expected.update(f"quick-{code}-host.png" for code in TICKET_LANGUAGES)
    if missed:
        for role, codes in WAIT_LANGUAGES.items():
            expected.update(f"wait-{code}-{role}.png" for code in codes[1:])
        expected.update(("pass-host.png", "ready-host.png"))
    if source.is_symlink() or not source.is_dir() or {p.name for p in source.iterdir()} != expected:
        raise RuntimeError(f"Expected {len(expected)} distinct {case} views")
    native = companion or case == "sample"
    dimensions = (1280, 720) if case == "sample" else None
    digests = {name: verify_png(source / name, native,
                                dimensions=(1920, 1280) if name in CAMERA_PRINTS else dimensions)
               for name in sorted(expected)}
    if len(set(digests.values())) != len(expected):
        raise RuntimeError(f"Duplicate {case} view, check rendering")
    destination.mkdir(parents=True, exist_ok=False)
    try:
        for name, digest in digests.items():
            shutil.copyfile(source / name, destination / name)
            if verify_png(destination / name, native) != digest:
                raise RuntimeError(f"Capture changed during copy: {name}")
    except Exception:
        shutil.rmtree(destination)
        raise
    return digests


def verify_meetings(steps):
    """Reject an older lab executable which only checked the shared timetable."""
    def value(name):
        row = steps.get(name)
        if not isinstance(row, dict) or not isinstance(row.get("value"), str):
            raise RuntimeError(f"Missing meeting result {name}")
        return row["value"]

    # The player enforces strict bounds on unrounded positions. Its evidence
    # is printed to two decimal places, so include the rounded endpoints.
    for mode in ("welcome", "roster"):
        event = "guest.landing." + mode
        result = re.fullmatch(r"M y=4\.00 gap=(\d+\.\d\d)", value(event))
        if not result or not .60 <= float(result[1]) <= 1.10:
            raise RuntimeError(f"Invalid upper landing position in {event}")
    for role in ("late", "second", "guest"):
        event = role + ".vestibule"
        pattern = r"gap=(\d+\.\d\d) screen=(\d+\.\d\d),(\d+\.\d\d)"
        if role == "guest":
            pattern += r" visitor=(\d+\.\d\d)"
        result = re.fullmatch(pattern, value(event))
        if not result or not (.79 <= float(result[1]) <= 3 and
                              all(.42 <= float(v) <= .58 for v in result.groups()[1:3])):
            raise RuntimeError(f"Host out of view or reach in {event}")
        if role == "guest" and float(result[4]) < .58:
            raise RuntimeError("Overlapping visitors in moving train")

    # Each arrival independently observes the other via the network. Distinct
    # client-side choices alone would miss a stale or duplicated remote pose.
    positions = {}
    for role in ("late", "second"):
        row = re.fullmatch(r"x=(-?\d+\.\d\d) z=(-?\d+\.\d\d) otherX=(-?\d+\.\d\d) "
                           r"otherZ=(-?\d+\.\d\d) guest=(\d+\.\d\d)", value(role + ".spacing"))
        if not row:
            raise RuntimeError("Invalid welcome spacing for " + role)
        x, z, other_x, other_z, guest = map(float, row.groups())
        if (not all(math.isfinite(n) for n in (x, z, other_x, other_z, guest)) or guest < .58
                or math.hypot(x - other_x, z - other_z) < .58):
            raise RuntimeError("Overlapping welcome positions for " + role)
        positions[role] = ((x, z), (other_x, other_z))
    if any(math.dist(a, b) > .02 for a, b in zip(positions["late"], reversed(positions["second"]))):
        raise RuntimeError("Visitors disagree about welcome positions")


def verify_reader(steps):
    """Require the guest's remote renderer observations from the four-player lab."""
    expected = {
        "guest.reader.aboard": "body 28 guide 28",
        "guest.reader.blocked": "hidden",
        "guest.reading": "M 0 3 4 8",
        "guest.folded": "seated",
        "guest.reader.platform": "body 0 guide 0",
    }
    for key, value in expected.items():
        if steps.get(key, {}).get("value") != value:
            raise RuntimeError(f"Missing or unexpected remote reader check {key}, expected {value}")


def verify_river(steps):
    # Check the opposite passenger in each observer's coordinate frame.
    # The two lines face opposite ways, so both projected Z and yaw flip.
    for phase, host_x, guest_x, crossed in (
        ("banks", -11.50, -5.00, False),
        ("meeting", -8.80, -7.72, False),
        ("cross", -6.20, -10.32, True),
        ("across", -5.00, -11.50, True),
    ):
        for observer, x, yaw, on_rapid in (
            ("host", guest_x, -90, not crossed),
            ("guest", host_x, 90, crossed),
        ):
            key = f"{observer}.river.{phase}"
            track = "JB 3" if on_rapid else "JC 4"
            expected = (f"{track} x={x:.2f} z=2.00 yaw={yaw} "
                        f"viewZ={-2 if on_rapid else 2:.2f} viewYaw={-yaw if on_rapid else yaw}")
            observed = steps.get(key, {}).get("value")
            if observed != expected:
                raise RuntimeError(f"Unexpected {key}: {observed!r}, expected {expected}")

    def rapid_departure(seconds):
        # Independent distance at the national railway's acceleration limit.
        # Both views must agree with the run even if sampled a few ticks apart.
        ramp = 24.5 / .68
        return 12.25 * (seconds - ramp / math.pi * math.sin(math.pi * seconds / ramp))

    previous = {"host": 0, "guest": 0}
    last_service = -math.inf
    for code, phases in (("JB", ("open", "inside", "outside")), ("JC", ("open", "inside", "moving", "next"))):
        try:
            service = float(steps[f"service.river.{code}.open"]["value"])
        except (KeyError, TypeError, ValueError) as error:
            raise RuntimeError("Missing or invalid river service " + code) from error
        if not math.isfinite(service) or service <= last_service:
            raise RuntimeError("Invalid river service " + code)
        last_service = service
        for phase in phases:
            for observer in previous:
                key = f"{observer}.river.{code}.{phase}"
                value = steps.get(key, {}).get("value", "")
                try:
                    if not isinstance(value, str):
                        raise ValueError("malformed pose")
                    label, seq, elapsed, *fields = value.split()
                    elapsed, seq = float(elapsed), int(seq)
                    if not previous[observer] < seq <= 0xffffffff:
                        raise ValueError("old pose")
                    previous[observer] = seq
                    values = list(map(float, fields))
                    if not all(math.isfinite(v) for v in [elapsed, *values]):
                        raise ValueError("invalid coordinates")
                    if phase == "next":
                        gap, = values
                        if label != "hidden" or not 101 <= elapsed <= 111 or not (
                                -195 < gap < -35 if observer == "host" else gap == 0):
                            raise ValueError("the old rider reappeared on the next train")
                        continue
                    moving = phase == "moving"
                    distance = rapid_departure(elapsed-31) if moving else 0
                    if moving and (len(values) != 6 or abs(values.pop()-distance) > .025):
                        raise ValueError("the rapid did not follow the rider's acceleration")
                    x, z, middle, u, v = values
                    actor = (code == "JB") == (observer == "host")
                    aboard = not actor and phase in ("inside", "moving")
                    expected = -14.4 if code == "JC" else -2.12
                    if not aboard:
                        expected = -11.5 if observer == "host" else -5 if code == "JB" and phase == "open" else -4.61
                    if label != ("rider" if aboard else "walker") or abs(x-expected) > .02:
                        raise ValueError("wrong side of the island")
                    target = 3 + (distance if aboard else 0)
                    if abs(z-target) > .025 or not (36 <= elapsed <= 39 if moving else 1 <= elapsed <= 28):
                        raise ValueError("wrong service offset or time")
                    if not (.33 <= v <= .67 and (.5 < u <= .87 if moving else .4 <= u <= .6)):
                        raise ValueError("passenger outside the camera")
                    if not actor and phase in ("inside", "outside") and not .65 <= middle <= 2.56:
                        raise ValueError("missing motion through the doorway")
                except (ValueError, TypeError) as error:
                    raise RuntimeError(f"Invalid river phase {key}: {value!r}") from error


def verify_central(steps):
    # Observer-specific offsets in station metres for M +1, JO +1 and JO -1.
    origins = {"M": (6.72, 4, 0), "JO": (76.02, 18, 19), "reverse": (43.98, 18, 19)}
    previous = {"host": 0, "guest": 0}
    for phase, host, guest in (
        ("origin", ("M", -3.25, -4, 1.5), ("JO", -69, -18, -1.5)),
        ("halls", ("M", -60.6, 0, 52.59), ("JO", -59.4, -14, 13)),
        ("meeting", ("M", -60.6, -7, 32), ("JO", -59.4, -7, 32)),
        ("cross", ("JO", -60.6, -8.5, 29), ("M", -59.4, -5.5, 35)),
        ("landing", ("JO", -60.6, -14, 13), ("JO", -59.4, -14, 13)),
        ("split", ("JO", -69, -16, 4), ("reverse", -51, -16, 4)),
        ("platforms", ("JO", -69, -18, -1.5), ("reverse", -51, -18, -1.5)),
    ):
        near = int(math.dist(host[1:], guest[1:]) < 12)
        for role, here, peer, yaw in (("host", host, guest, -90), ("guest", guest, host, 90)):
            key = f"{role}.central.{phase}"
            value = steps.get(key, {}).get("value", "")
            try:
                line, direction, *pairs = value.split()
                fields = dict(pair.split("=") for pair in pairs)
                seq = int(fields["seq"])
                actual = [float(fields[k]) for k in "xyz"]
                expected = [p + origin for p, origin in zip(peer[1:], origins[here[0]])]
                if (len(pairs) != 6 or not previous[role] < seq <= 0xffffffff or
                        (line, direction) != (("JO", "-1") if peer[0] == "reverse" else (peer[0], "1")) or
                        not math.dist(actual, expected) < .02 or int(fields["yaw"]) != yaw or
                        int(fields["near"]) != near):
                    raise ValueError("unexpected track, frame, proximity or stale sequence")
                previous[role] = seq
            except (KeyError, ValueError) as error:
                raise RuntimeError(f"Invalid {key} observation: {value!r}") from error


def verify_akasaka(steps):
    # Track centres and Y offsets are in station metres. Independent checks
    # use the scene transforms and service timestamps each player observed.
    try:
        arrival = float(steps["akasaka.service"]["value"])
        if not math.isfinite(arrival):
            raise ValueError("non-finite arrival")
    except (KeyError, ValueError) as error:
        raise RuntimeError("Missing or invalid Akasaka M service") from error
    previous = {"host": 0, "guest": 0}
    for phase, host, guest in (
        ("origin", ("G", 1, -2.68, 0, 3), ("M", 1, 2.68, 0, -3)),
        ("cross", ("M", 1, 2.68, 0, 3), ("G", 1, -2.68, 0, -3)),
        ("stairs", ("M", -1, .55, -2.8, 20), ("G", 1, -.55, -2, 21.6)),
        ("slab", ("M", -1, 2.68, -4.8, 15), ("G", 1, -2.68, 0, 15)),
        ("lower", ("M", -1, 2.68, -4.8, 3), ("G", -1, -2.68, -4.8, -3)),
        ("across", ("M", -1, 5.17, -4.8, 3), ("G", -1, -2.68, -4.8, -3)),
        ("aboard", ("M", -1, 5.17, -4.8, 3), ("M", -1, 5.17, -4.8, -3)),
    ):
        near = int(abs(host[3] - guest[3]) < 3 and math.dist(host[2:], guest[2:]) < 12)
        for role, here, peer, yaw in (("host", host, guest, -90), ("guest", guest, host, 90)):
            key = f"{role}.akasaka.{phase}"
            value = steps.get(key, {}).get("value", "")
            rider = phase == "aboard" or (phase == "across" and role == "guest")
            origin = (-5.45 if here[0] == "G" else 5.45, 0 if here[1] > 0 else -4.8, 0)
            expected = [p - offset for p, offset in zip(peer[2:], origin)]
            try:
                line, direction, *pairs = value.split()
                fields = dict(pair.split("=") for pair in pairs)
                seq = int(fields["seq"])
                actual = [float(fields[k]) for k in "xyz"]
                service = float(fields["arrival"])
                if (len(pairs) != 8 or not previous[role] < seq <= 0xffffffff or
                        (line, int(direction)) != peer[:2] or not math.dist(actual, expected) < .02 or
                        int(fields["yaw"]) != yaw or int(fields["near"]) != near or
                        int(fields["rider"]) != int(rider) or not math.isfinite(service) or
                        (rider and abs(service - arrival) > .01)):
                    raise ValueError("unexpected frame, proximity, sequence or M service")
                previous[role] = seq
            except (KeyError, ValueError) as error:
                raise RuntimeError(f"Invalid {key} observation: {value!r}") from error


    for phase in ("wave", "moving", "next"):
        for role in ("host", "guest"):
            key = f"{role}.akasaka.{phase}"
            try:
                label, seq, instant, *rest = steps[key]["value"].split()
                values = list(map(float, rest))
                t = float(instant)
                if not all(math.isfinite(v) for v in [t, *values]) or not previous[role] < int(seq) <= 0xffffffff:
                    raise ValueError("non-finite observation or old pose")
                previous[role] = int(seq)
                if phase == "next":
                    offset, = values
                    if label != "hidden" or not 100 < t < 115 or not (offset == 0 if role == "host" else 40 < offset < 110):
                        raise ValueError("passenger reappeared in replacement")
                    continue
                distance, avatar, u, v = values
                moving = phase == "moving"
                if label != "wave" or not (36 <= t <= 37.4 if moving else 24 <= t <= 25.4):
                    raise ValueError("expected a wave at the scheduled time")
                ramp = 17.5 / .68
                offset = -8.75*((t-31)-ramp/math.pi*math.sin(math.pi*(t-31)/ramp)) if moving else 0
                expected = 3 + (-offset if role == "host" else offset)
                if abs(offset-distance) > .025 or abs(expected-avatar) > .025 or not (
                        .33 <= v <= .67 and (.5 < u <= .92 if moving else .45 <= u <= .55)):
                    raise ValueError("platform, rider or screen position mismatch")
            except (AttributeError, KeyError, TypeError, ValueError) as error:
                raise RuntimeError(f"Invalid {key} service observation") from error


def verify_platform(steps, views=False):
    # Check each frame independently from the scene transforms recorded by
    # the lab. Sample times differ slightly between the two real processes.
    service = None
    for observer in ("host", "guest"):
        host = observer == "host"
        previous = 0
        for phase in PLATFORM_PHASES:
            key = f"{observer}.platform.{phase}"
            if views and steps.get(key + ".framed", {}).get("value") != "ok":
                raise RuntimeError(f"No synchronized camera check for {key}")
            evidence = steps.get(key, {}).get("value", "")
            try:
                mode, *pairs = evidence.split()
                fields = dict(pair.split("=") for pair in pairs)
                values = {name: float(value) for name, value in fields.items()}
                sequence = int(fields["seq"])
                if (len(fields) != len(pairs) or not all(math.isfinite(v) for v in values.values())
                        or not previous < sequence <= 0xffffffff):
                    raise ValueError("invalid sequence or numbers")
                previous = sequence
                t = values["t"]
                if phase == "clear":
                    if mode != "hidden" or not 66 <= t <= 70:
                        raise ValueError("avatar did not retire")
                    continue
                if service is None:
                    service = values["service"]
                riding = not host and phase != "waiting"
                advanced = phase in ("along", "moving")
                shifted = phase == "moving"
                if (mode != ("rider" if riding else "walker") or values["service"] != service
                        or not (50 <= t <= 53 if shifted else 3 <= t <= 40)):
                    raise ValueError("wrong peer mode, train or time")
                # The +1 train is stationary in the host's frame. Its track
                # is 3.92 m left of the guest's, at a different service phase.
                train = values["trainZ"]
                station = values["stationZ"]
                travel = train - station
                if not (7 <= travel <= 21 if shifted else abs(travel) < .01):
                    raise ValueError("unexpected departure distance")
                local_z = -7 if host and advanced else -5 if advanced else -3
                yaw = (-70 if advanced else -90) if host else (60 if advanced else 90)
                if views:
                    local_z = (-7 if advanced else -4) if host else (-5.62 if advanced else -3)
                    yaw = VIEW_HEADINGS[phase][1 if host else 0]
                expected = {
                    "trainX": 0 if host else -3.92,
                    "x": 6.42 if host else -4.2 if riding else -6.42,
                    "z": (train if riding else station) + local_z,
                    "yaw": yaw,
                }
                expected["trainZ" if host else "stationZ"] = 0
                for field, value in expected.items():
                    if abs(values[field] - value) > .015:
                        raise ValueError(f"expected {field}={value:.3f}")
            except (KeyError, ValueError) as error:
                raise RuntimeError(f"Unexpected {key}: {evidence!r} ({error})") from error


def verify_reunion(steps):
    """Check timetable values and the independent observation clock separately."""
    if not isinstance(steps, dict):
        raise RuntimeError("Missing reunion observations")

    def event(key):
        mark = steps.get(key)
        if not isinstance(mark, dict) or not isinstance(mark.get("value"), str) or not mark["value"].strip():
            raise RuntimeError(f"Missing reunion observation {key}")
        elapsed = mark.get("seconds")
        if type(elapsed) not in (int, float) or not 0 <= elapsed < math.inf:
            raise RuntimeError(f"Invalid observation time for {key}")
        return mark

    def value(role, phase):
        return event(f"{role}.split.{phase}")["value"]

    def number(role, phase):
        try:
            v = float(value(role, phase))
        except ValueError as error:
            raise RuntimeError(f"Invalid {role} timetable value {phase}") from error
        if not math.isfinite(v):
            raise RuntimeError(f"Invalid {role} timetable value {phase}")
        return v

    def ordered(*keys):
        # Mark files are discovered in batches every 120 ms. Adjacent marks
        # can tie or appear slightly reversed during the same directory scan.
        latest = 0
        for key in keys:
            elapsed = event(key)["seconds"]
            if elapsed + .15 < latest:
                raise RuntimeError(f"Out-of-order reunion observation {key}")
            latest = max(latest, elapsed)

    for role, expected in (("host", ("OnboardWait", "Regroup", "WaitHere")),
                           ("guest", ("JoinTrain", "NextService", "Regroup"))):
        if tuple(value(role, phase) for phase in ("open", "missed", "waiting")) != expected:
            raise RuntimeError(f"Inconsistent catch-up directions for {role}")
        if value(role, "rejoined") not in ("Board", "WaitDoors"):
            raise RuntimeError(f"Wrong onward platform for {role}")
        # The leader waits after leaving the local. The other passenger
        # reports the meeting point from inside the following local.
        for phase in ("missed", "aboard", "local", "waiting", "crossing", "boarding"):
            if event(f"{role}.track.{phase}")["value"] != "4":
                raise RuntimeError(f"Wrong track for {role} at {phase}")
        languages = WAIT_LANGUAGES[role]
        views = tuple(f"waitview.{n}" for n in range(len(languages)))
        if (tuple(event(f"{role}.{name}")["value"] for name in views) != languages or
                value(role, "language") != languages[0]):
            raise RuntimeError(f"Wrong waiting languages for {role}")
        if value(role, "arrival") != "-1":
            raise RuntimeError(f"Stale arrival after crossing for {role}")
        local = ("track.local", "finish.local")
        waiting = ("track.waiting", *views, "split.language", "split.waiting")
        middle = local + waiting if role == "host" else waiting + local
        phases = ("pair.doors", "split.open", "track.missed", "split.missed", "split.departure",
                  "split.interval", "track.aboard", "pair.aboard", *middle,
                  "track.crossing", "split.arrival", "split.rejoined", "finish.crossing")
        ordered(*(f"{role}.{phase}" for phase in phases), "rapid.open", f"{role}.track.boarding", f"{role}.split.rapid",
                f"{role}.finish.rapid", f"{role}.finish.stamp", f"{role}.journal")
        other = "guest" if role == "host" else "host"
        ordered(f"{role}.track.waiting", f"{other}.waitview.0")
        for i in range(len(views)-1):
            ordered(f"{role}.waitview.{i}", f"{other}.waitview.{i+1}")

    ordered("host.split.open", "guest.split.missed", "host.split.departure")
    ordered("guest.split.open", "host.split.missed", "guest.split.departure")
    ordered("guest.split.departure", "host.split.waiting", "guest.finish.local", "host.split.rejoined")
    if event("rapid.open")["value"] != "ok":
        raise RuntimeError("No confirmed onward boarding window")
    if event("host.split.departure")["seconds"] >= event("guest.split.departure")["seconds"]:
        raise RuntimeError("No separation between the two local departures")

    interval = number("host", "interval")
    if not 0 < interval == number("guest", "interval"):
        raise RuntimeError("Different timetables")
    first, following = number("host", "departure"), number("guest", "departure")
    if following <= first or abs(following - first - interval) > .01:
        raise RuntimeError("Did not take consecutive trains")
    ordered("guest.split.departure", "host.eta.first", "host.track.waiting", "host.split.language",
            "host.eta.last", "host.split.waiting")
    samples = []
    for phase in ("first", "last"):
        try:
            raw, service, duration, now = event("host.eta." + phase)["value"].split()
            remaining = int(raw)
            service, duration, now = map(float, (service, duration, now))
        except ValueError as error:
            raise RuntimeError("Invalid companion arrival sample") from error
        if (not all(map(math.isfinite, (service, duration, now))) or abs(service-following) > .01
                or not 0 < remaining <= duration or not service <= now < service+duration
                or abs(service+duration-now-remaining) > 1.06):
            raise RuntimeError("Arrival estimate does not match the following local")
        samples.append((remaining, duration, now))
    start, end = samples
    if not (start[0] > 30 and start[0] > end[0] and start[1] == end[1] and start[2] < end[2]):
        raise RuntimeError("Expected a real countdown to the late passenger's arrival")
    rapid = (number("host", "rapid"), number("guest", "rapid"))
    if min(rapid) <= following:
        raise RuntimeError("Onward service must follow both local trains")
    if abs(rapid[0] - rapid[1]) > .01:
        raise RuntimeError("Different onward services")
    ordered("host.split.waiting", "host.split.skipped", "host.split.rapidInterval", "host.split.pass",
            "host.split.clear", "guest.finish.local", "host.finish.crossing", "host.split.readyService",
            "host.split.ready", "rapid.open")
    ordered("guest.finish.crossing", "host.split.ready")
    for phase, expected in (("pass", "WaitHere track=4 board=hidden pass=1"),
                            ("clear", "WaitHere track=4 moving=1 pass=0"),
                            ("ready", "Board track=4 board=shown pass=0")):
        if value("host", phase) != expected:
            raise RuntimeError(f"Inconsistent rapid guidance at {phase}")
    skipped = number("host", "skipped")
    ready = number("host", "readyService")
    rapid_interval = number("host", "rapidInterval")
    # Ochanomizu has a 31-second dwell. The guest arrives after that
    # window, then the pair board the very next rapid together.
    if (not following < skipped or not skipped + 31 < following + end[1] < ready or
            rapid_interval <= 0 or abs(ready-skipped-rapid_interval) > .01 or abs(ready-rapid[0]) > .01):
        raise RuntimeError("Expected the next rapid after letting the earlier train pass")


def verify_gap(steps, board_gap=False):
    joined = {}
    for role in ("host", "guest"):
        host = role == "host"
        resumed = ("pairOutside OnboardWait" if host else "pairOnTrain JoinTrain") if board_gap else "ready"
        previous = steps.get(role + ".pair.doors", {}).get("seconds")
        for phase, expected in (("signal", "held"), ("absent", "hidden"), ("resumed", resumed)):
            item = steps.get(role + ".gap." + phase, {})
            if (item.get("value") != expected or previous is None or
                    not previous < item.get("seconds", -1) < steps[role + ".pair.aboard"]["seconds"]):
                raise RuntimeError(f"Missing or unordered {role} signal observation at {phase}")
            previous = item["seconds"]
        if not board_gap:
            continue
        # The controller polls files, so an action and its immediately
        # preceding check may first be seen in the same polling interval.
        choice = steps.get(role + ".gap.choice", {})
        if (choice.get("value") != ("boarded alone" if host else "waited outside") or
                not steps[role + ".gap.signal"]["seconds"] <= choice.get("seconds", -1)
                < steps[role + ".gap.absent"]["seconds"]):
            raise RuntimeError(f"Missing independent {role} decision during interruption")
        both = steps.get(role + ".gap.joined", {})
        values = both.get("value", "").split()
        if (not previous <= both.get("seconds", -1) <= steps[role + ".pair.aboard"]["seconds"]
                or len(values) != 6 or values[0] != "pairAboard"):
            raise RuntimeError(f"Missing {role} reunion after independent boarding")
        try:
            sample = tuple(map(float, values[1:]))
        except ValueError as exc:
            raise RuntimeError(f"Invalid {role} reunion record") from exc
        if not all(map(math.isfinite, sample)):
            raise RuntimeError(f"Nonfinite {role} reunion record")
        joined[role] = sample
    if board_gap:
        # Run start, our X/Z and the other passenger's received X/Z.
        h, g = joined["host"], joined["guest"]
        if (abs(h[0]-g[0]) > .05 or math.dist(h[1:3], g[3:]) > .02 or math.dist(g[1:3], h[3:]) > .02 or
                abs(h[1]-g[1]) > .02 or abs(abs(h[1])-.28) > .02 or abs(h[2]-g[2]-2.1) > .02):
            raise RuntimeError("Independent boarding ended on different services or at incompatible positions")


def verify_bench(steps, portraits=False, *, stalls=False, first_draw=False):
    if first_draw and (not portraits or stalls):
        raise ValueError("First-draw stalls require a separate native companion trial")
    opening = verify_opening(steps, portraits)
    roles = ("host", "guest")

    def at(key, after, expected=None):
        item = steps.get(key)
        seconds = item.get("seconds") if isinstance(item, dict) else None
        if (type(seconds) not in (int, float) or not math.isfinite(seconds) or seconds < after or
                (expected is not None and item.get("value") != expected)):
            raise RuntimeError(f"Missing, invalid or out-of-order bench observation at {key}")
        return seconds

    def barrier(phase, after, host=None, guest=None):
        return max(at("host." + phase, after, host), at("guest." + phase, after, guest))

    def bend(role, step, after):
        key = f"{role}.bench.{step}"
        if first_draw and role == "host":
            if step == "rise":
                after = at("host.bench.ready.return", after, "ready")
            pending, held, resumed = (f"host.bench.{phase}.{step}" for phase in ("pending", "hold", "resumed"))
            for marker in (pending, held, resumed):
                after = at(marker, after)
            try:
                frame, old, claim, seat, initial, error = steps[pending]["value"].split()
                seen, same, slept, delta, age, remaining, phase, drift = steps[held]["value"].split()
                active, fresh, latest_age, elapsed = steps[resumed]["value"].split()
                if not (0 < int(frame) < int(seen) < int(active) and int(seen) == int(frame)+1 and
                        0 <= int(old) < int(claim) == int(same) < int(fresh) <= 0xffffffff and
                        int(seat) == (1 if step == "lower" else -1) and float(initial) == float(phase) == 0 and
                        0 <= float(error) < .02 and 0 <= float(drift) < .02 and
                        all(1.331 <= float(x) < 2 for x in (slept, delta, age)) and
                        0 < float(remaining) <= .10001 and 0 <= float(latest_age) < .35 and
                        0 < float(elapsed) <= .20001):
                    raise ValueError
            except (KeyError, ValueError, AttributeError) as exc:
                raise RuntimeError(f"Unverified first-draw observer stall at {key}") from exc
        if stalls:
            pause = f"{role}.bench.stall.{step}"
            after = at(pause, after)
            target = {("guest", "lower"): 692, ("host", "lower"): 1464,
                      ("guest", "rise"): 1661, ("host", "rise"): 692}[role, step]
            try:
                requested, elapsed, frame, observed = steps[pause]["value"].split()
                minimum = target / 1000 - .01
                if (int(requested) != target or not minimum <= float(elapsed) < 2 or
                        not minimum <= float(frame) < 2 or int(observed) != (2 if role == "host" else 0)):
                    raise ValueError
            except (KeyError, ValueError, AttributeError) as exc:
                raise RuntimeError(f"Unverified observer stall at {pause}") from exc
        when = at(key, after)
        try:
            hips, distance = map(float, steps[key].get("value").split())
        except (AttributeError, ValueError) as exc:
            raise RuntimeError(f"Unreadable {role} bench measurement") from exc
        # During the fold the body moves between 0.566 and 0.988 m across
        # the car. On lowering the committed pose is the seat. On rising
        # it is the aisle at x=0. Rotation into the curved car preserves
        # distance. Allow several cm around the ends and F4 rounding.
        low, high = (.015, .46) if step == "lower" else (.52, 1.04)
        if not .56 <= hips <= .74 or not low <= distance <= high:
            raise RuntimeError(f"Expected {role} to observe a partial {step} before the endpoint")
        return when

    # File polls can group many frames together. Compare frames within each
    # client only, and use shared barriers for ordering across clients.
    def gesture(key, after):
        ready = barrier("quick.ready." + key, after, "ready", "ready")
        seated = key == "bench-thanks"
        threshold = {"hello": .24, "thanks": 8, "bench-thanks": 3}[key]
        replies, second, finished = [], [], []
        for role in roles:
            prefix = role + ".quick."
            times, frames = {}, {}
            for part in (("echo", "peer", "reply") if seated else ("echo", "peer")):
                name = prefix + part + "." + key
                times[part] = at(name, ready)
                try:
                    fields = steps[name].get("value").split()
                    if part == "reply":
                        state, frame = fields
                        if state != "rest":
                            raise ValueError
                    else:
                        frame, power, *detail = fields
                        if not .81 < float(power) <= 1 or (key == "hello" and float(power) != 1):
                            raise ValueError
                        if part == "peer":
                            motion, age, sequence = detail
                            if (not threshold < float(motion) <= (1 if key == "hello" else 180)
                                    or not 0 <= float(age) < .35 or not 0 <= int(sequence) < 2**32):
                                raise ValueError
                        elif detail:
                            raise ValueError
                    frames[part] = int(frame)
                    if frames[part] <= 0:
                        raise ValueError
                except (AttributeError, ValueError) as exc:
                    raise RuntimeError(f"Invalid greeting observation at {name}") from exc
            if seated:
                first, last = ("echo", "peer") if role == "host" else ("peer", "echo")
                if not (frames[first] < frames["reply"] < frames[last] and
                        times[first] <= times["reply"] <= times[last]):
                    raise RuntimeError(f"{role} did not recover before the seated reply")
                replies.append(times["reply"])
                second.append(times[last])
            finished.append(at(prefix + key, max(times.values()), "echo peer local-only"))
        if seated and max(replies) > min(second):
            raise RuntimeError("The seated reply preceded the other rider's recovery")
        return max(finished)

    exchanged = gesture("thanks", gesture("hello", 0))
    echo = at("guest.quick.goodbye", exchanged, "echo")
    silence = at("host.quick.goodbye", echo, "muted")
    preview = barrier("pair.meeting", silence, "ticket=2 partner=2 page=Together", "ticket=2 partner=2 page=Ride")
    stayed = at("host.meeting.held", preview, "ticket=2 partner=13 stayed=Tokyo")
    opened = barrier("pair.opening", stayed)
    aboard = barrier("pair.aboard", opened)
    # The observer signals receipt of two new stationary poses before the
    # partner acts. Both players must see the bend before the paired view.
    first = at("guest.bench.ready.first", aboard, "ready")
    walk = barrier("bench.walk", bend("guest", "lower", first), "seated", "approaching")
    near = barrier("bench.near", walk, "seated", "sit beside")
    second = at("host.bench.ready.second", near, "ready")
    settled = bend("host", "lower", second)
    if portraits:
        settled = barrier("bench.joined", settled, "first person", "first person")
    seated = barrier("bench.seated", settled)
    seated = gesture("bench-thanks", seated)
    if portraits:
        seated = barrier("bench.print", seated, "two seals", "two seals")
    leave = at("guest.bench.ready.leave", seated, "ready")
    guest_saw_host = bend("guest", "rise", leave)
    host_saw_guest = bend("host", "rise", guest_saw_host)
    # The guest can report standing before the host sees the second rise.
    at("guest.bench.stood", guest_saw_host, "standing clear")
    at("host.bench.stood", host_saw_guest, "standing clear")

    # Both players report the run start, their own X/Z and the peer's received X/Z.
    seats = {}
    for role in roles:
        observed = steps[role + ".bench.seated"].get("value")
        fields = observed.split() if isinstance(observed, str) else []
        if len(fields) != 6 or fields[0] != "together":
            raise RuntimeError(f"Missing {role} seated positions")
        try:
            seats[role] = tuple(map(float, fields[1:]))
        except ValueError as exc:
            raise RuntimeError(f"Invalid {role} seated positions") from exc
        if not all(map(math.isfinite, seats[role])):
            raise RuntimeError(f"Nonfinite {role} seated positions")
        # The boarding sample is round-trip precision, the bench uses F3.
        if any(abs(seats[role][0] - arrival) > .0505 for arrival in opening):
            raise RuntimeError(f"{role} changed service between boarding and the bench")
    h, g = seats["host"], seats["guest"]
    if (abs(h[0]-g[0]) > .05 or math.dist(h[1:3], g[3:]) > .02 or math.dist(g[1:3], h[3:]) > .02 or
            abs(h[1]-.988) > .01 or abs(g[1]-.988) > .01 or abs(g[2]-h[2]-.64) > .01):
        raise RuntimeError("Passengers disagree on the service or adjacent bench positions")


def verify_opening(steps, views=False):
    """Both ticket holders observed the same local before either boarded."""
    arrivals = []
    for role in ("host", "guest"):
        key = role + ".pair.opening"
        record = steps.get(key)
        sample = record.get("value") if isinstance(record, dict) else None
        try:
            ticket, track, cue, run, peer, age, sequence, frame, repaint, held = sample.split()
            run, peer, age = map(float, (run, peer, age))
            sequence, frame, repaint, held = map(int, (sequence, frame, repaint, held))
        except (AttributeError, ValueError) as error:
            raise RuntimeError(f"Missing or malformed {key}: {sample!r}") from error
        if ((ticket, track, cue) != ("11", "4", "Board") or not 0 <= age < 1.5 or
                not math.isfinite(run) or not math.isfinite(peer) or not 0 <= sequence <= 0xffffffff or
                frame <= 0 or repaint != (frame if views else -1) or held < 0):
            raise RuntimeError(f"Unconfirmed boarding frame at {key}: {sample!r}")
        arrivals.extend((run, peer))
    if max(arrivals) - min(arrivals) >= .05:
        raise RuntimeError(f"Companions disagree on the opening service: {arrivals}")
    return arrivals


def verify_final_photo(steps, role):
    expected = {"doors": "aboard", "print": "JC 神田 2 seals", "away": "ordinary"}
    expected.update({"outside": "pairRiding", "languages": "10"} if role == "host" else {"inside": "GetOff"})
    for stage, value in expected.items():
        key = f"{role}.final.{stage}"
        if steps.get(key, {}).get("value") != value:
            raise RuntimeError(f"Missing or inconsistent arrival photo evidence at {key}")


def verify_companion(steps, complete=False, missed=False):
    if missed:
        complete = True
        verify_reunion(steps)
    try:
        ids = [int(steps[role + ".ready"]["value"]) for role in ("host", "guest")]
    except (ValueError, KeyError) as error:
        raise RuntimeError("Missing companion identities") from error
    if ids[0] != 0 or ids[1] in (-1, 0):
        raise RuntimeError(f"Invalid host and guest identities: {ids}")
    # A new invitation is necessary each time a passenger restores consent.
    # The saved trip must survive the complete interaction on both machines.
    for i, role in enumerate(("host", "guest")):
        for state, expected in (("hidden", "hidden meet=0 tickets=1"), ("restored", "visible tickets=2")):
            key = f"{role}.privacy.{state}"
            if steps.get(key, {}).get("value") != expected:
                raise RuntimeError(f"Missing or unexpected passenger privacy check {key}, expected {expected}")
        moved = False
        for phase in ("roster", "invitation", "declined", "reverse", "paired", "hud", "walking",
                      "muted", "unmuted", "renew", "renewed", "blocked", "unblocked",
                      "again", "accepted", "ended"):
            moved |= phase == "walking"
            if phase in ("invitation", "renew"):
                state = ("Sent", "Received")[i]
            elif phase in ("reverse", "again"):
                state = ("Received", "Sent")[i]
            elif phase in ("paired", "hud", "walking", "renewed", "accepted"):
                state = "Paired"
            else:
                state = "None"
            peer = -1 if state == "None" else ids[1-i]
            z = ((1, 5) if moved else (-1, 7))[i]
            key = f"{role}.companion.{phase}"
            expected = f"{state} peer={peer} visible={int(state == 'Paired')} ticket=2 z={z:.2f}"
            observed = steps.get(key, {}).get("value")
            if observed != expected:
                raise RuntimeError(f"Unexpected {key}: {observed!r}, expected {expected}")

        for phase, first, second, panel in (
                ("ready", 2, 2, False), ("review", 2, 13, True),
                ("expired", 2, 11, True), ("offer", 2, 11, True),
                ("confirm", 2, 11, True), ("platform", 11, 11, False),
                ("doors", 11, 11, False), ("aboard", 11, 11, False)):
            own, peer = (first, second) if not i else (second, first)
            page = "Together" if phase == "offer" or panel and not i else "Ride"
            key = f"{role}.pair.{phase}"
            observed = steps.get(key, {}).get("value")
            expected = f"ticket={own} partner={peer} page={page}"
            if observed != expected:
                raise RuntimeError(f"Unexpected companion ticket result at {key}: {observed!r}, expected {expected}")

        if complete:
            for phase, value in zip(FINISH_VIEWS, (
                    "JB 御茶ノ水 Walk stamps=0", "JC 御茶ノ水 BoardSecond stamps=0",
                    "JC 御茶ノ水 RideSecond stamps=0", "JC 神田 Complete stamps=1")):
                key = f"{role}.finish.{phase}"
                if steps.get(key, {}).get("value") != value:
                    raise RuntimeError(f"Missing or inconsistent completed journey at {key}")
            verify_final_photo(steps, role)
            if steps.get(f"{role}.journal", {}).get("value") != "11 x 1":
                raise RuntimeError(f"Missing individual journal for {role}")


def verify_sample(steps, root, *, native=False):
    """Prove the actual train and ticket match, then audit all four process logs."""
    if __package__:
        from . import check_local as local
    else:
        import check_local as local

    def value(key):
        mark = steps.get(key)
        if not isinstance(mark, dict) or not isinstance(mark.get("value"), str):
            raise RuntimeError(f"Missing sample observation {key}")
        return mark["value"]

    try:
        host, guest = (int(value(f"{role}.ready")) for role in ("host", "guest"))
        a, b = (float(value(f"{role}.sample.service")) for role in ("host", "guest"))
    except ValueError as error:
        raise RuntimeError("Invalid sample identity or train") from error
    if host != 0 or guest in (0, -1) or not math.isfinite(a) or not math.isfinite(b) or abs(a-b) > .01:
        raise RuntimeError("Expected two distinct passengers on one service")
    for key, expected in (("standard.passed", "disconnected"), ("overflow.passed", "roomFull"),
                          ("guest.sample.opted", "02"), ("sample.doors", "ok")):
        if value(key) != expected:
            raise RuntimeError(f"Unexpected sample observation {key}")
    for role, peer in (("host", guest), ("guest", host)):
        for key, expected in (
                ("scope", "M T C I tickets=8 capacity=2 TokyoOnly"),
                ("platform", f"peer={peer} M 東京 BoardFirst ticket=2"),
                ("moving", f"peer={peer} M 東京 RideFirst ticket=2"),
                ("change", f"peer={peer} M 大手町 Walk ticket=2"),
                ("next", "C 5 日比谷")):
            if value(f"{role}.sample.{key}") != expected:
                raise RuntimeError(f"Wrong sample {role} at {key}")
        previous = 0
        for key in ("host.ready", "standard.passed", "guest.ready", "guest.sample.opted",
                    role+".sample.platform", "overflow.passed", "sample.doors", role+".sample.service",
                    role+".sample.moving", role+".sample.change", role+".sample.next", role+".passed"):
            elapsed = steps.get(key, {}).get("seconds")
            if type(elapsed) not in (float, int) or not 0 <= elapsed < math.inf or elapsed + .15 < previous:
                raise RuntimeError(f"Invalid sample order at {key}")
            previous = max(previous, elapsed)
        if value(role+".passed") != "ok":
            raise RuntimeError(f"Unfinished sample {role}")

    observers = {}
    mismatch = 0
    notices_by_role = {"standard": [], "overflow": local.translations()}
    for role in ("host", "standard", "guest", "overflow"):
        notices = notices_by_role.get(role)
        watcher = observers[role] = local.Observer(role, "Tokyo", notices)
        watcher.allow_denial = role == "host"
        expected = {guest} if role == "host" else {host}
        visible = False
        log = (root / f"{role}.log").read_text(encoding="utf-8", errors="replace").splitlines()
        for line in log:
            if role == "host" and line.strip() == "Shiosai denied • incompatible sample":
                mismatch += 1
                continue
            watcher.event(line.strip(), 0)
            if watcher.peers:
                if watcher.peers != expected:
                    raise RuntimeError(f"Unexpected sample roster for {role}")
                visible = True
        if role in ("host", "guest"):
            if native:
                # Visible-count changes are logged in both players. Only batch
                # players emit roster dumps. In a window bind the engine log
                # to the same session and peer at all three observations.
                counts = {line for line in log if line.startswith("Shiosai visible •")}
                if not counts <= {"Shiosai visible • Tokyo 0", "Shiosai visible • Tokyo 1"}:
                    raise RuntimeError(f"Unexpected visible count for {role}")
                visible = "Shiosai visible • Tokyo 1" in counts
                for phase in ("ready", "sample.platform", "sample.moving", "sample.change"):
                    key = role + "." + phase
                    if log.count(f"Journey lab • {key} {value(key)}") != 1:
                        raise RuntimeError(f"Missing unique native log for {key}")
            elif watcher.identity != (host if role == "host" else guest):
                raise RuntimeError(f"Missing sample roster for {role}")
            if not visible or watcher.introduced != 1 or watcher.synced != 1:
                raise RuntimeError(f"Missing unique visible sample partner for {role}")
    denied = observers["host"].denied_id
    if mismatch != 1 or denied in (None, host, guest) or not observers["overflow"].refusal:
        raise RuntimeError("Missing incompatible or excess passenger refusal")
    local.check_sends(observers.values(), denied)
    return {"standardRefused": True, "overflowId": denied, "notice": observers["overflow"].refusal}


def verify_sample_hud(steps):
    """Cross-check localized labels, boarding cues and the intermediate stop's countdown."""
    source = Path(__file__).resolve().parents[1] / "Assets/Resources/Passenger.txt"
    rows = [s.split("|") for s in source.read_text(encoding="utf-8-sig").splitlines()]
    labels = {row[0]: dict(zip(rows[0][1:], row[1:])) for row in rows if row[0] in ("pairMeet", "dep", "arr")}
    clocks = {}
    for role, codes in (("host", WAIT_LANGUAGES["host"]), ("guest", ("ja",))):
        last = 0

        def read(suffix):
            nonlocal last
            key = suffix if suffix == "study.doors" else role + "." + suffix
            mark = steps.get(key)
            if not isinstance(mark, dict) or not isinstance(mark.get("value"), str):
                raise RuntimeError("Missing sample HUD observation "+key)
            when = mark.get("seconds")
            if type(when) not in (int, float) or not 0 <= when < math.inf or when + .15 < last:
                raise RuntimeError("Invalid sample HUD timing at "+key)
            last = max(last, when)
            return mark["value"]

        def check_cue(phase, intent, prompt, low, high):
            fields = read("study."+phase).split(" ")
            if (len(fields) != 5 or fields[:4] != [codes[0], "5", intent, prompt] or
                    not re.fullmatch(r"[0-9]+(?:\.[0-9]+)?", fields[4])):
                raise RuntimeError(f"Incorrect track 5 {phase} cue for {role}")
            seconds = float(fields[4])
            if not low <= seconds <= high:
                raise RuntimeError(f"Invalid track 5 {phase} countdown for {role}")

        read("sample.next")
        for code in codes:
            if read("study.hall."+code) != labels.get("pairMeet", {}).get(code):
                raise RuntimeError("Missing translated meeting prompt for "+code)
        if read("study.language") != codes[0]:
            raise RuntimeError("Did not restore "+role+" language")
        if read("study.plan") != codes[0]+" B1 C 5 released":
            raise RuntimeError("Missing live station plan for "+role)
        read("study.hall")
        read("study.platform")
        # The two trains must be separated by a clear track. Both passengers
        # observe the departing tail before the next train pulls up to them.
        check_cue("leaving", "Departing", "0", 65, 84.1)
        check_cue("wait", "Wait", "0", 32, 46)
        check_cue("incoming", "Arriving", "0", 14, 24)
        if read("study.doors") != "ok":
            raise RuntimeError("Missing shared track 5 door opening")
        # The door marker comes from the host alone. Require each passenger's
        # own view of the other walker on the new service at the captured frame.
        ready = read("study.ready")
        if not re.fullmatch(r"[0-9]+\.[0-9]{3} [0-9]+\.[0-9]{3} [0-9]+\.[0-9]{8}", ready):
            raise RuntimeError("Malformed track 5 partner evidence for "+role)
        local_run, peer_run, age = map(float, ready.split())
        if not (math.isfinite(local_run) and local_run == peer_run and 0 <= age < 1.5):
            raise RuntimeError("Stale or mismatched track 5 partner for "+role)
        check_cue("open", "Board", "1", 10, 43)
        if read("study.one") != ("pairOutside" if role == "host" else "pairOnTrain"):
            raise RuntimeError("Wrong platform or train status for "+role)
        if read("study.both") != "pairAboard":
            raise RuntimeError("Missing shared carriage confirmation for "+role)
        service = float(read("study.service"))
        if service != local_run:
            raise RuntimeError("Boarded a different service after the track 5 view for "+role)
        read("study.train")
        # Chiyoda, 543 m to Nijubashimae and 785 m to Hibiya. Both legs
        # reach cruising speed. The 43 s hub dwell precedes the first leg.
        predicted = service + 43 + 543/17.5 + 17.5/.68
        samples = clocks[role] = []
        for phase in ("early", "later", "last", "departed"):
            if phase == "later":
                read("study.through")
            key = "study.clock."+phase
            try:
                code, text, start, now, dwell, remaining, run, label = read(key).split(" ", 7)
                start, now, dwell, remaining, run = map(float, (start, now, dwell, remaining, run))
            except ValueError as error:
                raise RuntimeError("Malformed sample HUD timer "+key) from error
            moving = phase == "departed"
            elapsed = now-start
            expected = dwell-elapsed + (run if moving else 0)
            if (not all(map(math.isfinite, (start, now, dwell, remaining, run))) or
                    abs(start-predicted) > .01 or dwell != 31 or abs(run-(785/17.5+17.5/.68)) > .01 or
                    not 0 < remaining < 120 or abs(remaining-expected) > .02 or
                    code != codes[0] or label != labels.get("arr" if moving else "dep", {}).get(code)):
                raise RuntimeError("Wrong stop, timer or language at "+role+"."+key)
            seconds = math.ceil(remaining)
            if text != f"{seconds//60:02}:{seconds%60:02}":
                raise RuntimeError("Incorrect HUD time "+text)
            if not ({"early": 5 <= elapsed <= 6.25, "later": 10 <= elapsed <= 11.25,
                     "last": 30 <= elapsed < 31, "departed": 31 <= elapsed <= 32}[phase]):
                raise RuntimeError("Unexpected departure timing at "+phase)
            samples.append((now, seconds, last))
        read("study.arrival")
        a, b = samples[:2]
        if not (4 <= b[0]-a[0] <= 6 and 4 <= a[1]-b[1] <= 6 and 3.5 <= b[2]-a[2] <= 7):
            raise RuntimeError("Frozen or mistimed departure countdown")
        # The independent parent clock should advance with the train as well.
        # Leave margin for PNG encoding and the mark directory's 120 ms poll.
        for now, _, observed in samples[2:]:
            if abs((observed-a[2])-(now-a[0])) > 2.5:
                raise RuntimeError("Unexpected real-time dwell length at Nijubashimae")
    for a, b in zip(clocks["host"], clocks["guest"]):
        if abs(a[0]-b[0]) > 1 or abs(a[1]-b[1]) > 1 or abs(a[2]-b[2]) > 1.5:
            raise RuntimeError("Passenger clocks disagree at Nijubashimae")


def verify_sample_arrival(steps):
    """Require both players to make the entire transfer on one service."""
    services = []
    for role in ("host", "guest"):
        last = 0
        for name, expected in (
                ("sample.next", "C 5 日比谷"),
                ("study.hall", "M 大手町 Walk stamps=0"),
                ("study.platform", "C 大手町 BoardSecond stamps=0"),
                ("doors", "ok"), ("study.service", None),
                ("study.train", "C 大手町 RideSecond stamps=0"),
                ("study.through", "C 二重橋前 RideSecond stamps=0"),
                ("study.arrival", "C 日比谷 Complete stamps=1"),
                ("study.saved", role+" tokyo-hibiya 1"), ("passed", "ok")):
            key = "study.doors" if name == "doors" else role + "." + name
            event = steps.get(key, {})
            t = event.get("seconds")
            if type(t) not in (int,float) or not 0 <= t < math.inf or t+.15 < last:
                raise RuntimeError("Missing or out-of-order "+key)
            last=max(last,t)
            if expected is None:
                try:
                    service = float(event.get("value"))
                except (ValueError,TypeError) as e:
                    raise RuntimeError("Invalid train at "+key) from e
                if not math.isfinite(service) or service <= float(steps[role+".sample.service"]["value"]):
                    raise RuntimeError("Invalid Chiyoda service at "+key)
                services.append(service)
            elif event.get("value") != expected:
                raise RuntimeError("Unexpected "+key)
    if abs(services[0]-services[1]) > .01:
        raise RuntimeError("Different Chiyoda services")
    verify_sample_hud(steps)


def companion_app(exe):
    if sys.platform != "darwin":
        raise RuntimeError("Companion screens require the disposable macOS trial")
    app = exe.parents[2]
    info = plistlib.loads((app / "Contents/Info.plist").read_bytes())
    if (app.suffix != ".app" or info.get("CFBundleIdentifier") != COMPANION_ID or
            exe != app / "Contents/MacOS" / info["CFBundleExecutable"] or
            not (app / "Contents/Resources/Data/Managed/Shiosai.NetworkLab.dll").is_file()):
        raise RuntimeError("Requires the dedicated companiontrial LabMac player")
    return app


def stop_trial(exe, root, role, launcher):
    # open -W is only the launcher. Target the exact player PID registered
    # by our lab, after checking its binary, private temp path and role.
    try:
        launcher.wait(timeout=3)
    except subprocess.TimeoutExpired:
        pass
    marker = root / f"{role}.pid"
    if not marker.is_file():
        return
    pid = int(marker.read_text())
    if pid <= 1:
        return
    for sig in (signal.SIGTERM, signal.SIGKILL):
        command = subprocess.run(["/bin/ps", "-ww", "-p", str(pid), "-o", "command="],
                                 capture_output=True, text=True, timeout=3).stdout.strip()
        if not (command.startswith(str(exe) + " ") and "-nsj-companion-views" in command and
                f"-nsj-lab {root} -nsj-role {role} " in command):
            return
        try:
            os.kill(pid, sig)
        except ProcessLookupError:
            return
        time.sleep(.5)


def verify_phases(steps, phases, crash=False):
    """Markers from one scan may tie. Only the crash controller writes an empty election."""
    last = 0
    for phase in phases:
        for key in phase:
            row = steps.get(key, {})
            seconds = row.get("seconds", -1)
            if row.get("value") != ("" if crash and key == "elected" else "ok"):
                raise RuntimeError(f"Missing or failed host recovery marker: {key}")
            if type(seconds) not in (float, int) or not math.isfinite(seconds) or seconds < last:
                raise RuntimeError(f"Out-of-order host recovery marker: {key}")
        last = max(steps[key]["seconds"] for key in phase)


def verify_transfer(steps, swap, *, tokyo=False):
    if swap:
        verify_phases(steps, (("elected",), ("listening",), ("first.switched", "next.switched")))
        if tokyo:
            verify_phases(steps, (("first.moving", "next.ready"), ("elected",)))
            for role in ("first", "next"):
                verify_phases(steps, (("listening",), (role+".retained",), (role+".switched",)))
        # Each process can finish before its peer observes the chat reply.
        for role in ("first", "next"):
            verify_phases(steps, ((role+".switched",), (role+".finished",)))
        return
    verify_phases(steps, (("removed.passed",), ("next.waiting", "rider.waiting"),
                          ("elected",), ("listening",), ("restored",), ("reunited",),
                          ("vacant",), ("cancelled",)))
    # The old host confirms leaving independently of the new listener.
    for before, after in (("removed.passed", "removed.finished"), ("elected", "left"),
                          ("left", "first.finished"), ("vacant", "next.finished"),
                          ("cancelled", "rider.finished")):
        verify_phases(steps, ((before,), (after,)))


def verify_crash(steps, election_delay):
    phases = (("removed.passed",), ("next.waiting", "rider.waiting"), ("kill",),
              ("elected",), ("listening",), ("restored",), ("reunited",),
              ("vacant",), ("timed-out",))
    verify_phases(steps, phases, crash=True)
    for before, after in (("removed.passed", "removed.finished"), ("vacant", "next.finished"),
                          ("timed-out", "rider.finished")):
        verify_phases(steps, ((before,), (after,)))
    # The harness records rounded hundredths, not Steam callback timings.
    if steps["elected"]["seconds"] - steps["kill"]["seconds"] + .01 < election_delay:
        raise RuntimeError("Replacement was advertised before the requested delay")


def observe_markers(root, steps, started):
    # One scan cannot establish the order of two events. In particular
    # guest.passed sorts before guest.sample.next. A slow read or console
    # write must not invent a gap between them. Keep separate scans timed.
    pending = sorted(root.iterdir())
    elapsed = round(time.monotonic() - started, 2)
    for mark in pending:
        if mark.name in steps or mark.suffix in (".log", ".tmp") or not mark.is_file():
            continue
        value = mark.read_text(encoding="utf-8")
        steps[mark.name] = dict(seconds=elapsed, value=value)
        print(f"{elapsed:6.2f}  {mark.name}  {value}", flush=True)


def rehearse(exe, root, case, port=27831, *, views=False, relay=None, complete=False, missed=False, gap=False,
             board_gap=False, bench=False, stalls=False, first_draw=False, election_delay=0):
    if not 0 <= election_delay <= 10 or (election_delay and not case.endswith("-crash")):
        raise ValueError("Election delay must be 0 to 10 seconds and requires a host crash")
    if first_draw and (not bench or not views or stalls):
        raise ValueError("First-draw stalls require a separate native bench trial")
    if stalls and not bench:
        raise ValueError("Bench stalls require the bench trial")
    gap = gap or board_gap
    complete = complete or missed
    if bench and (case != "companion" or complete or gap):
        raise ValueError("Bench seating requires the standard companion trip")
    if complete and (case != "companion" or not views):
        raise ValueError("A complete trip needs the isolated companion trial")
    if views and case not in ("platform", "river", "akasaka", "companion", "sample"):
        raise ValueError("Rendered views require --case platform, river, akasaka, companion or sample")
    if relay is not None and (case != "companion" or relay.host_port != port):
        raise ValueError("Impairment requires one companion guest and the selected lab host port")
    if gap and (relay is None or complete):
        raise ValueError("Use the impaired companion boarding rehearsal for --gap")
    sample = case == "sample"
    original = sample or case in ("journey", "tickets", "west", "river", "central", "akasaka", "platform", "companion")
    first = "host" if original else "first"
    election_at = None
    departed = False
    crash = case.endswith("-crash")
    started = time.monotonic()
    processes = {}
    steps = {}
    app = companion_app(exe) if (sample or case == "companion") and views else None
    succeeded = False

    def role_port(role):
        return relay.port if relay is not None and role == "guest" else port

    def launch(role):
        transport = ["-nsj-host"] if role == first else ["-nsj-client", "127.0.0.1"]
        flags = [] if case.startswith("shiosai") else ["-nsj-tokyo"]
        if case in ("tickets", "west", "river", "central", "akasaka", "platform", "companion"):
            flags.append(f"-nsj-{case}")
        if sample:
            flags.append("-nsj-sample")
            if role != "standard":
                flags.append("-nsj-otemachi-pair")
        if gap:
            flags.append("-nsj-signal-gap")
        if board_gap:
            flags.append("-nsj-board-gap")
        if bench:
            flags.append("-nsj-bench")
            if stalls:
                flags.append("-nsj-bench-stalls")
            if first_draw and role == "host":
                flags.append("-nsj-bench-first-draw")
        if missed:
            flags.append("-nsj-missed")
        if case.endswith("-swap"):
            flags.append("-nsj-swap")
        if crash:
            flags.append("-nsj-abrupt")
        graphics = f"-nsj-{case}-views" if views else "-nographics"
        launch_args = [str(exe), "-batchmode"]
        if sample and views:
            graphics = "-nographics"
            if role in ("host", "guest"):
                graphics = "-nsj-companion-views"
                flags.append("-nsj-companion")
        if app and role in ("host", "guest"):
            launch_args = ["/usr/bin/open", "-g", "-j", "-n", "-W", str(app), "--args"]
            flags += ["-screen-fullscreen", "0", "-screen-width", "1280", "-screen-height", "720"]
        processes[role] = subprocess.Popen([
            *launch_args, "-noaudio", graphics, "-nsj-offline", *flags,
            "-nsj-lab" if original else "-nsj-handoff", str(root), "-nsj-role", role, "-logFile", str(root / f"{role}.log"),
            "-nsj-lab-port", str(role_port(role)), *transport], stdout=subprocess.DEVNULL, stderr=subprocess.STDOUT)

    def check(role, proc, finishing=False):
        log = root / f"{role}.log"
        data = log.read_text(encoding="utf-8", errors="replace") if log.exists() else ""
        if app and role in ("host", "guest") and (any(error in data for error in ("Shader error:", "AudioClip.SetData failed", "Crash!!!")) or
                    finishing and f"Companion trial complete {role}" not in data.splitlines()):
            raise RuntimeError(f"Companion player {role} did not finish cleanly\n{data[-2500:]}")
        expected = role_port(role)
        if finishing and (sample or relay is not None or port != 27831) and f"Shiosai lab port {expected}" not in data.splitlines():
            raise RuntimeError(f"{role} did not confirm UDP port {expected}")
        if ("Exception:" in data or "Assertion failed" in data or
                (proc.poll() is not None and (not finishing or proc.returncode))):
            raise RuntimeError(f"{role} failed\n{data[-2500:]}")

    try:
        launch(first)
        limit = 960 if sample and views else 375 if sample else 820 if complete else 225 if case == "companion" else 180
        if case == "river":
            limit = 415  # Wait for a natural service on each line and the following rapid.
        if case == "akasaka":
            limit = 290  # Include the next inbound M train on B2.
        while time.monotonic() - started < limit:
            for role, proc in processes.items():
                # The two denied clients exit after reporting their own refusal.
                rejected = sample and role in ("standard", "overflow") and (root / f"{role}.passed").is_file()
                check(role, proc, rejected)
            observe_markers(root, steps, started)
            if gap and relay.gap_start is None and all(role + ".pair.doors" in steps for role in ("host", "guest")):
                relay.interrupt()
            if sample and "host.ready" in steps and "standard" not in processes:
                launch("standard")
            if ("standard.passed" if sample else "host.ready") in steps and "guest" not in processes:
                if relay is not None:
                    # The host has already bound its chosen port. The guest
                    # alone connects to the newly allocated loopback socket.
                    relay.open()
                    print(f"Companion relay 127.0.0.1:{relay.port} to 127.0.0.1:{port}", flush=True)
                launch("guest")
            if sample and "overflow" not in processes and all(f"{p}.sample.platform" in steps for p in ("host", "guest")):
                launch("overflow")
            if "moving" in steps and "late" not in processes:
                launch("late")
                if case == "journey":
                    launch("second")
            if original:
                riders = ("host", "guest", "late", "second") if case == "journey" else ("host", "guest")
                done = all(f"{role}.passed" in steps for role in riders)
                if done and case == "journey":
                    verify_reader(steps)
                    verify_meetings(steps)
                if done and case == "west":
                    required = {"plaza.pair", "west.rebased", "gate.pair", "west.platform", "west.arrived"}
                    if required.difference(steps):
                        raise RuntimeError(f"Missing west passage checks: {sorted(required.difference(steps))}")
                    # Each observer reports the other passenger's verified
                    # remote pose, head mesh and jacket, never its own choices.
                    for observer, initial, changed in (
                        ("host", "guest style 2 coat 3", "guest style 5 coat 4"),
                        ("guest", "host style 0 coat 1", "host style 4 coat 5"),
                    ):
                        for phase, expected in (("firstLook", initial), ("changedLook", changed), ("gateLook", changed)):
                            key = f"{observer}.{phase}"
                            if steps.get(key, {}).get("value") != expected:
                                raise RuntimeError(f"Missing or unexpected {key}, expected {expected}")
                if done and case == "river":
                    verify_river(steps)
                if done and case == "central":
                    verify_central(steps)
                if done and case == "akasaka":
                    verify_akasaka(steps)
                if done and case == "platform":
                    verify_platform(steps, views)
                if done and case == "companion":
                    verify_companion(steps, complete, missed)
                    if bench:
                        verify_bench(steps, portraits=views, stalls=stalls, first_draw=first_draw)
                    else:
                        verify_opening(steps, views)
                    if relay is not None:
                        relay.verify()
                        if gap:
                            relay.verify_interruption()
                            verify_gap(steps, board_gap)
            elif case.endswith("-swap"):
                if "first.id" in steps and "next" not in processes:
                    launch("next")
                done = all(r+".finished" in steps for r in ("first", "next"))
            else:
                for before, after in (("first", "next"), ("next", "rider"), ("rider", "removed")):
                    if before+".id" in steps and after not in processes:
                        launch(after)
                if crash and "kill" in steps and not departed:
                    # Interrupt the real host without a goodbye. Only the election
                    # result is provided externally, as Steam would do online.
                    host = processes.pop(first)
                    host.kill()
                    host.wait(timeout=10)
                    departed = True
                    election_at = time.monotonic() + election_delay
                if election_at is not None and time.monotonic() >= election_at:
                    (root / "elected").touch()
                    election_at = None
                done = all(role+".finished" in steps for role in ("next", "rider", "removed"))
                done = done and (departed if crash else "first.finished" in steps)
            if done:
                (root / ("all.passed" if original else "finished")).touch()
                for role, proc in processes.items():
                    proc.wait(timeout=12)
                    check(role, proc, True)
                if sample:
                    refusal = verify_sample(steps, root, native=views)
                    if views:
                        verify_sample_arrival(steps)
                    steps["sample.admission"] = dict(seconds=round(time.monotonic()-started, 2), value=refusal)
                if crash:
                    verify_crash(steps, election_delay)
                elif not original:
                    verify_transfer(steps, case.endswith("-swap"), tokyo=case.startswith("tokyo"))
                succeeded = True
                return steps
            if relay is not None and relay.port is not None:
                relay.pump(.12)
            else:
                time.sleep(.12)
        raise RuntimeError("Timed out waiting for the journey rehearsal")
    finally:
        if relay is not None:
            relay.close()
        if app and not succeeded:
            (root / "stop").touch()
            for role, proc in processes.items():
                stop_trial(exe, root, role, proc)
        for proc in reversed(list(processes.values())):
            if proc.poll() is None:
                proc.terminate()
        for proc in processes.values():
            try:
                proc.wait(timeout=5)
            except subprocess.TimeoutExpired:
                proc.kill()
                proc.wait()
        if relay is not None:
            print("Companion relay", json.dumps(relay.summary(), sort_keys=True), flush=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--exe", type=Path, required=True, help="Standalone lab player executable")
    parser.add_argument("--report", type=Path)
    parser.add_argument("--captures", type=Path, metavar="NEW_DIR",
                        help="Save silent frames for --case platform/river/akasaka (camera) or companion/sample (including HUD)")
    parser.add_argument("--port", type=int, default=27831, help="Use a distinct UDP port for each concurrent case")
    parser.add_argument("--complete", action="store_true", help="Verify the full two-train companion trial")
    interruption = parser.add_mutually_exclusive_group()
    interruption.add_argument("--gap", action="store_true",
                              help="Interrupt both directions for 5.4 seconds while both wait at the open door")
    interruption.add_argument("--board-gap", action="store_true",
                              help="Host boards during the interruption, guest joins after fresh positions return")
    interruption.add_argument("--bench", action="store_true", help="Walk to a free seat beside a companion on ticket 11")
    parser.add_argument("--bench-stalls", action="store_true",
                        help="With --bench, pause the observer before and during remote sitting and rising")
    parser.add_argument("--bench-first-draw", action="store_true",
                        help="With --bench --captures, pause the host after the seat packet and before the first draw")
    parser.add_argument("--impaired", action="store_true",
                        help="Companion only. Add 70 ±20 ms each way and drop one in 25 UDP packets per direction")
    parser.add_argument("--case", choices=("journey", "tickets", "west", "river", "central", "akasaka", "platform", "companion", "sample", "tokyo", "tokyo-swap", "tokyo-crash", "shiosai", "shiosai-crash", "shiosai-swap"),
                        default="journey")
    parser.add_argument("--missed", action="store_true", help="Verify a missed first departure and subsequent reunion")
    parser.add_argument("--election-delay", type=int, default=0, choices=range(11),
                        help="Seconds to retain the stale directory owner after a host crash")
    args = parser.parse_args()
    if args.election_delay and not args.case.endswith("-crash"):
        parser.error("--election-delay requires a crash case")
    if args.missed:
        args.complete = True
    if not 1024 <= args.port <= 65535:
        parser.error("Lab port must be between 1024 and 65535")
    if args.complete and (args.case != "companion" or not args.captures):
        parser.error("--complete requires the temporary companion player and --captures")
    if args.bench_stalls and not args.bench:
        parser.error("--bench-stalls requires --bench")
    if args.bench_first_draw and (not args.bench or not args.captures or args.bench_stalls):
        parser.error("--bench-first-draw requires --bench --captures without --bench-stalls")
    if args.bench and (args.complete or args.case != "companion"):
        parser.error("--bench requires the standard --case companion rehearsal")
    if args.gap or args.board_gap:
        if args.complete or args.case != "companion":
            parser.error("--gap and --board-gap require the standard --case companion rehearsal")
        args.impaired = True
    if args.impaired and args.case != "companion":
        parser.error("--impaired requires --case companion")
    if args.captures:
        if args.case not in ("platform", "river", "akasaka", "companion", "sample"):
            parser.error("--captures requires --case platform, river, akasaka, companion or sample")
        if args.captures.exists() or args.captures.is_symlink():
            parser.error("--captures must name a new directory")
        if args.report and args.captures.resolve() in (args.report.resolve(), *args.report.resolve().parents):
            parser.error("--report must be outside the capture directory")
    exe = args.exe.resolve(strict=True)
    data = exe.parents[1] / "Resources/Data" if sys.platform == "darwin" else exe.with_name(exe.stem + "_Data")
    if not (data / "Managed/Shiosai.NetworkLab.dll").is_file():
        sys.exit("This test requires the dedicated LabMac or LabWindows build.")
    with tempfile.TemporaryDirectory() as temp:
        root = Path(temp)
        relay = CompanionRelay(args.port) if args.impaired else None
        result = rehearse(exe, root, args.case, args.port, views=bool(args.captures), relay=relay, complete=args.complete,
                          missed=args.missed, gap=args.gap, board_gap=args.board_gap, bench=args.bench,
                          stalls=args.bench_stalls, first_draw=args.bench_first_draw, election_delay=args.election_delay)
        report = {"case": args.case, "platform": sys.platform, "transport": "KCP loopback",
                  "port": args.port, "steps": result}
        if args.election_delay:
            report["electionDelaySeconds"] = args.election_delay
        if relay is not None:
            report["relay"] = relay.summary()
        if args.missed:
            report["missedDeparture"] = True
        if args.board_gap:
            report["boardingDuringGap"] = "host"
        if args.bench:
            report["bench"] = True
            if args.bench_stalls:
                report["benchStalls"] = True
            if args.bench_first_draw:
                report["benchFirstDraw"] = True
        if args.captures:
            report["captureSha256"] = save_views(root, args.captures, args.case, args.complete, args.missed,
                                                   args.gap or args.board_gap, args.bench)
            report["capturePipeline"] = capture_pipeline(root, report["captureSha256"])
            print(f"Verified {len(report['captureSha256'])} {args.case} views in", args.captures)
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"Passed {args.case}")


if __name__ == "__main__":
    main()
