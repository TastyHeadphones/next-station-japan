"""Check a QA ZIP, supervise silent Windows rides or review a returned ride report offline."""
import argparse
from datetime import datetime, timezone
import hashlib
import json
from pathlib import Path
import re
import shutil
import stat
import subprocess
import sys
import tempfile
import zipfile

if __package__:
    from . import steam_release as release
else:
    import steam_release as release

WIN = release.WIN
require = release.require
FLAGS = ("-noaudio", "-nsj-offline", "-screen-fullscreen", "0",
         "-screen-width", "1280", "-screen-height", "720")
RUNNERS = (Path(__file__), Path(release.__file__))


def runner_hashes(folder=None):
    """Identify both scripts in a portable kit, independent of their install path."""
    return {path.name: release.checksum(path if folder is None else folder / path.name)
            for path in RUNNERS}


def unpack(stream, files, root):
    expected = {name.removeprefix("content/"): sha for name, sha in files.items()
                if name.startswith("content/Windows/")}
    launcher = release.qa_launcher(WIN)[0]
    with zipfile.ZipFile(stream) as z:
        release.check_qa_launcher(z, WIN)
        entries = z.infolist()
        require(len(entries) <= 4096 and sum(e.file_size for e in entries) <= 2**31,
                "Unexpected Windows ZIP size")
        release.check_windows_paths(entry.filename for entry in entries)
        for entry in entries:
            name = entry.filename
            parts = name.split("/")
            require(name == entry.orig_filename and parts[0] == WIN and len(parts) > 1
                    and not entry.flag_bits & 1
                    and stat.S_IFMT(entry.external_attr >> 16) in (0, stat.S_IFREG),
                    "Unsafe Windows archive entry")
            if name == launcher:
                continue  # Verified separately. Launch the real executable, never the shell.
            require(name in expected, "Unlisted Windows archive member")
            output = root.joinpath(*parts)
            output.parent.mkdir(parents=True, exist_ok=True)
            with z.open(entry) as source, output.open("xb") as dest:
                shutil.copyfileobj(source, dest, 1024 * 1024)
            require(release.checksum(output) == expected.pop(name), "Installed Windows file changed")
        require(not expected, "Files missing from Windows archive")


def install(packages, root, pinned, report):
    manifest = (packages / "manifest.json").read_bytes()
    meta = json.loads(manifest)
    edition, version = meta["edition"], meta["version"]
    require(edition in ("local", "demo") and meta["appId"] is None and meta["depots"] == {}
            and re.fullmatch(r"[0-9]+(?:\.[0-9]+){2,3}", version),
            "Supply a local full QA or offline demo manifest")
    demo = edition == "demo"
    name = release.archive_name(WIN, demo)
    with (packages / name).open("rb") as stream:
        sha = release.stream_checksum(stream)
        require(sha == meta["archives"][name] and (pinned is None or sha == pinned.lower()),
                "Windows ZIP does not match the manifest or supplied publisher hash")
        report.update(version=version, edition=edition, archive=name, zipSha256=sha,
                      manifestSha256=hashlib.sha256(manifest).hexdigest())
        stream.seek(0)
        unpack(stream, meta["files"], root)
    base = root / WIN
    release.check_tree(base)
    data = release.player_data(base, WIN)
    engine = release.player_identity(data, WIN, version, packaged=True)
    release.check_windows(base, engine)
    code = release.check_edition(data, WIN, None, demo, False, version)["Shiosai.dll"]
    release.check_packaged_guides(root, (WIN,), edition, version)
    gameplay = data / "Managed/Shiosai.dll"
    require("-noaudio".encode("utf-16-le") in code and
            (demo or "-nsj-offline".encode("utf-16-le") in code), "Missing silent or offline player option")
    # The first 0.10.30 packages predate the shortcut. Derive the ride
    # plan from the verified assembly, never the tester's reported stops.
    if not demo and "-nsj-solo".encode("utf-16-le") in code:
        report["soloRide"] = True
    report.update(engine=engine, gameplaySha256=release.checksum(gameplay), packageVerified=True)
    return base / (release.GAME + ".exe")


def ride_plan(package):
    plan = [
        ("M", "Press Enter for the red Marunouchi Line at Otemachi. Ride to Tokyo."),
        ("T", "Open Travel journal. Check the Marunouchi stamp. Choose the blue Tozai Line to Nihombashi."),
    ]
    if package.get("soloRide"):
        require(package["edition"] == "local", "Yamanote requires the full game")
        plan.append(("JY", "Choose Harajuku to Shibuya (JY) on the title screen. Board at Harajuku. "
                     "Watch the road through the door window. Get off at Shibuya."))
    return plan


def launch_flags(package):
    return (*FLAGS, "-nsj-solo") if package.get("soloRide") else FLAGS


def export_kit(packages, target, report):
    """Copy only the checked Windows archive and the files needed by a tester."""
    require(not target.exists() and not target.is_symlink(), "Choose a new kit folder")
    with tempfile.TemporaryDirectory(dir=target.parent) as tmp:
        ready = Path(tmp) / "kit"
        (ready / "Tools").mkdir(parents=True)
        for path in RUNNERS:
            shutil.copyfile(path, ready / "Tools" / path.name)
        require(runner_hashes(ready / "Tools") == report["runnerSha256"],
                "Windows QA scripts changed during transfer")
        for name, field in ((report["archive"], "zipSha256"), ("manifest.json", "manifestSha256")):
            shutil.copyfile(packages / name, ready / name)
            require(release.checksum(ready / name) == report[field], "Package changed during transfer")
        (ready / "Start here.txt").write_text(
            f"Next Station Japan   /   {report['edition']} {report['version']}   /   Windows x64\n\n"
            "Use a fresh Windows test user with Python 3.9 or newer. Close all other game instances.\n"
            "Check the ZIP digest below and both script hashes against the publisher's separate record.\n"
            "Get-FileHash .\\Tools\\check_windows.py, .\\Tools\\steam_release.py | Format-List Path,Hash\n"
            "Open PowerShell in this folder. Copy and run the entire next line.\n\n"
            f"py -3 -B .\\Tools\\check_windows.py --packages . --play --sha256 {report['zipSha256']} "
            "--report WindowsQA.json\n\n"
            "This runs the extracted game once per ride, in a window with audio and Steam disabled.\n"
            "It uses the normal offline save for this Windows user. It does not reset progress.\n"
            "Leave stamp copying and Shiosai stamps until both editions have completed their rides.\n"
            + "".join(f"{i}. {text}\n" for i, (_, text) in enumerate(ride_plan(report), 1))
            + "E boards or gets off at open doors. F advances time. Esc > Main menu > Quit ends each ride.\n"
            "Allow up to five minutes per ride. Keep WindowsQA.json with the test results.\n",
            encoding="utf-8")
        ready.rename(target)
    report["kitExported"] = True


def guest_values(values, demo):
    """Shiosai stamps can exist before the first ride, independently of the Tokyo journal."""
    prefix = "OtemachiDemo" if demo else ""
    pattern = re.compile(prefix + r"(Journeys|Stamps|TokyoJournal1(?:\.[0-9]+)?)(?:_h-?[0-9]+)?")
    saved = {}
    for name, value in values:
        key = pattern.fullmatch(name)
        if not key:
            continue
        field = key.group(1)
        require(field in ("Journeys", "Stamps", "TokyoJournal1") and field not in saved,
                "Ambiguous or newer guest profile. Use a fresh Windows test user.")
        if field in ("Journeys", "Stamps"):
            if isinstance(value, bytes) and len(value) == 4:
                value = int.from_bytes(value, "little")
            limit = 7 if field == "Stamps" else 100000000
            require(type(value) is int and 0 <= value <= limit, f"Unrecognized guest {field} value")
        else:
            if isinstance(value, bytes):
                # Our line codes are ASCII. Accept null-terminated binary or wide strings.
                wide = len(value) % 2 == 0 and not any(value[1::2])
                value = value.decode("utf-16-le" if wide else "utf-8").rstrip("\0")
            require(isinstance(value, str) and len(value) <= 512, "Unrecognized guest journal")
        saved[field] = value
    journal = saved.get("TokyoJournal1", "")
    keys = journal.split(",") if journal else []
    require(all(keys) and len(set(keys)) == len(keys), "Invalid entries in guest journal")
    return saved.get("Journeys", 0), set(keys), saved.get("Stamps", 0)


def guest(demo):
    import winreg

    def values():
        # PlayerPrefs may use the product label or its filename-safe form.
        for product in ("Next Station: Japan", "Next Station Japan", "Next Station_ Japan"):
            try:
                key = winreg.OpenKey(winreg.HKEY_CURRENT_USER, "Software\\Shiosai Works\\" + product,
                                     0, winreg.KEY_READ | winreg.KEY_WOW64_64KEY)
            except FileNotFoundError:
                continue
            with key:
                for index in range(winreg.QueryInfoKey(key)[1]):
                    name, value, _ = winreg.EnumValue(key, index)
                    yield name, value

    return guest_values(values(), demo)


FAILURES = {
    "runtime": r"\b[\w.]*Exception\b|assertion failed|crash!!!|fatal error|^\s*(?:error:|\[error\])",
    "graphics": r"shader error|failed to initialize graphics|DXGI_ERROR_|failed to create (?:d3d|graphics)",
    "content": r"failed to load (?:player|assembly|mono)|could not load file or assembly|missing script",
    "online": r"Shiosai (?:roster|joined)|SteamAPI_Init",
}


class PlayerFault(release.Invalid):
    """Only controlled event categories are safe to include in the report."""


def check_log(log, engine):
    for category, pattern in FAILURES.items():
        if re.search(pattern, log, re.M | re.I):
            raise PlayerFault(category)
    if re.findall(r"Initialize engine version:\s*(\S+)", log) != [engine]:
        raise PlayerFault("engine-version")
    # Device recreation can append another graphics block in the same
    # process. A first hardware adapter must not mask a later fallback.
    # Only the Direct3D version and renderer fields are evidence. Ignore
    # version strings from packages and adapters listed in diagnostics.
    api = pending = None
    for field in re.finditer(r"^[ \t]*(?:(Version:[ \t]*Direct3D\b)|Renderer:)([^\r\n]*)", log, re.M | re.I):
        value = field[2].strip()
        if field[1]:
            version = re.match(r"(11|12)\b", value)
            if pending or not version or (api and api != version[1]):
                raise PlayerFault("hardware-renderer")
            pending = version[1]
        else:
            if (not pending or not value or re.search(
                    r"Null|Basic[ \t]+(?:Render|Display[ \t]+Adapter)|Software|WARP", value, re.I)):
                raise PlayerFault("hardware-renderer")
            api, pending = pending, None
    if not api or pending:
        raise PlayerFault("hardware-renderer")
    return "Direct3D " + api


def launch(exe, log, engine, stage, flags=FLAGS):
    require(not log.exists(), "Expected a fresh player log")
    proc = subprocess.Popen([str(exe), *flags, "-logFile", str(log)], cwd=exe.parent,
                            stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        stage["exitCode"] = proc.wait(timeout=300)
    finally:
        if proc.poll() is None:
            proc.kill()
            proc.wait(timeout=10)
    require(stage["exitCode"] == 0, "Player did not exit normally")
    require(log.is_file() and 0 < log.stat().st_size <= 16 * 1024**2, "Missing or oversized player log")
    stage["renderer"] = check_log(log.read_text(encoding="utf-8", errors="replace"), engine)


def rides(exe, folder, report):
    demo = report["edition"] == "demo"
    report["shiosaiStamps"] = []

    def progress():
        count, journal, stamps = guest(demo)
        require(stamps == 0, "Shiosai stamps found. Use a fresh Windows test user and ride only the requested lines.")
        report["shiosaiStamps"].append(stamps)
        return count, journal

    report["stage"] = "empty-guest"
    require(progress() == (0, set()), "Use a fresh Windows test user with an empty offline journal")
    plan = ride_plan(report)
    flags = launch_flags(report)
    report.update(launchFlags=list(flags), rides=[], windowsBuild=sys.getwindowsversion().build)
    for i, (line, start) in enumerate(plan, 1):
        print(f"Ride {i} of {len(plan)}. {start}\n"
              "E boards at open doors. F advances the train. E gets off after one stop.\n"
              "Press Esc, choose Main menu and Quit within five minutes.", flush=True)
        stage = {"line": line}
        report["rides"].append(stage)
        report["stage"] = f"ride-{i}-player"
        launch(exe, folder / f"ride{i}.log", report["engine"], stage, flags)
        report["stage"] = f"ride-{i}-save"
        count, journal = progress()
        require(count == i and journal == {code for code, _ in plan[:i]},
                "Expected one new completed journey and its stamp, preserving previous progress")
        stage.update(journeys=count, journal=sorted(journal))


def review(path, package):
    return review_details(path, package)[0]


def review_details(path, package):
    """Match an unsigned tester report against a fresh install of the builder's own ZIP."""
    def distinct(pairs):
        result = dict(pairs)
        require(len(result) == len(pairs), "Duplicate fields in Windows report")
        return result

    require(path.is_file(), "Supply the tester's WindowsQA.json")
    with path.open("rb") as stream:
        raw = stream.read(65537)
    require(len(raw) <= 65536, "Unexpected Windows report size")
    try:
        data = json.loads(raw.decode("utf-8"), object_pairs_hook=distinct)
    except (json.JSONDecodeError, UnicodeError, RecursionError) as exc:
        raise release.Invalid("Unreadable Windows report") from exc
    require(isinstance(data, dict) and data.get("mode") == "windows-play",
            "Expected a Windows playthrough, not a package check or review")
    identity = {"version", "edition", "archive", "engine", "zipSha256", "manifestSha256", "gameplaySha256"}
    checks = set()
    plan = ride_plan(package)
    if package.get("soloRide"):
        require(data.get("soloRide") is True, "Missing full-game solo ride")
        checks.add("soloRide")
    if "pairedRun" in data:
        pair = data["pairedRun"]
        require(isinstance(pair, dict) and set(pair) == {"session", "kitSha256"}
                and isinstance(pair["session"], str) and re.fullmatch("[0-9a-f]{32}", pair["session"])
                and release.digest_field(pair["kitSha256"]), "Invalid paired Windows run")
        checks.add("pairedRun")
    current = runner_hashes()
    require(package.get("runnerSha256", current) == current, "Windows QA scripts changed during review")
    # A current ZIP in an older kit can still have all the right player hashes.
    if release.player_version(package["version"]) >= (0, 10, 19) or "runnerSha256" in data:
        require(data.get("runnerSha256") == current,
                "Missing or different Windows QA scripts. Review with the original trusted kit revision.")
        checks.add("runnerSha256")
    # Older kits recorded only the journey counter and Tokyo journal.
    if release.player_version(package["version"]) >= (0, 9, 9) or "shiosaiStamps" in data:
        stamps = data.get("shiosaiStamps")
        require(isinstance(stamps, list) and len(stamps) == len(plan) + 1
                and all(type(value) is int and value == 0 for value in stamps),
                "Expected zero Shiosai stamps before launch and after each ride")
        checks.add("shiosaiStamps")
    require(data.keys() == identity | checks | {"mode", "passed", "stage", "windowsGameplayVerified", "packageVerified",
                                       "startedUtc", "finishedUtc", "windowsBuild", "launchFlags", "rides"}
            and data["stage"] == "complete" and data["passed"] is True
            and data["packageVerified"] is True and data["windowsGameplayVerified"] is True,
            "Expected a complete successful Windows playthrough with no fault fields")
    for field in sorted(identity):
        require(data[field] == package[field], f"Windows report differs from checked package in {field}")
    require(type(data["windowsBuild"]) is int and data["windowsBuild"] > 0 and data["launchFlags"] == list(launch_flags(package)),
            "Missing Windows build or incorrect silent offline launch options")
    try:
        start, end = (datetime.fromisoformat(data[field]) for field in ("startedUtc", "finishedUtc"))
    except (TypeError, ValueError) as exc:
        raise release.Invalid("Invalid Windows report times") from exc
    require(start.tzinfo == end.tzinfo == timezone.utc and start < end, "Expected ordered UTC playthrough times")
    runs = data["rides"]
    require(isinstance(runs, list) and len(runs) == len(plan), "Missing or extra Windows rides")
    for i, run in enumerate(runs, 1):
        require(isinstance(run, dict) and run.keys() == {"line", "exitCode", "renderer", "journeys", "journal"}
                and run["line"] == plan[i-1][0] and run["renderer"] in ("Direct3D 11", "Direct3D 12")
                and type(run["exitCode"]) is int and run["exitCode"] == 0
                and type(run["journeys"]) is int and run["journeys"] == i and run["journal"] == sorted(code for code, _ in plan[:i]),
                f"Invalid Windows ride {i} exit, renderer or progress")
    # Keep an exact reference to the evidence, without echoing arbitrary input
    # or issuing a new windows-play result on the reviewer's machine.
    return hashlib.sha256(raw).hexdigest(), data, start, end


def main(argv=None, *, paired_run=None):
    p = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    p.add_argument("--packages", type=Path, required=True, help="Folder with the Windows ZIP and manifest.json")
    p.add_argument("--report", type=Path, required=True, help="New output JSON path")
    p.add_argument("--sha256", help="Publisher's Windows ZIP digest, mandatory for --play")
    mode = p.add_mutually_exclusive_group()
    mode.add_argument("--play", action="store_true", help="On Windows only, open silent interactive rides")
    mode.add_argument("--kit", type=Path, help="Export a checked Windows test folder to a fresh path")
    mode.add_argument("--review", type=Path, metavar="WindowsQA.json",
                      help="Match a tester's ride report to the original package without launching anything")
    args = p.parse_args(argv)
    if args.play and (sys.platform != "win32" or not args.sha256):
        p.error("--play requires Windows and --sha256 from your trusted build machine")
    if args.report.suffix.lower() != ".json":
        p.error("Choose a new .json report file")
    mode_name = "windows-play" if args.play else "windows-review" if args.review else "package-only"
    report = {"mode": mode_name, "packageVerified": False,
              "stage": "package",
              "windowsGameplayVerified": False, "passed": False,
              "startedUtc": datetime.now(timezone.utc).isoformat()}
    try:
        output = args.report.open("x", encoding="utf-8")
    except OSError as error:
        p.error(f"Cannot create a new report. {error}")
    with output:
        try:
            if args.play and paired_run is not None:
                report["pairedRun"] = paired_run
            report["runnerSha256"] = runner_hashes()
            with tempfile.TemporaryDirectory(prefix="nsj-") as tmp:
                folder = Path(tmp).resolve()
                exe = install(args.packages, folder, args.sha256, report)
                if args.play:
                    rides(exe, folder, report)
                    require(report["runnerSha256"] == runner_hashes(), "Windows QA scripts changed during play")
                report["stage"] = "cleanup"
            if args.kit:
                report["stage"] = "kit"
                export_kit(args.packages, args.kit, report)
            if args.review:
                report["stage"] = "review"
                report["reviewedSha256"] = review(args.review, report)
            report.update(passed=True, windowsGameplayVerified=args.play, stage="complete")
        except (Exception, KeyboardInterrupt) as error:
            report["failure"] = type(error).__name__
            if isinstance(error, PlayerFault):
                report["logFault"] = str(error)
            elif report["stage"] == "review" and isinstance(error, release.Invalid):
                report["reviewIssue"] = str(error)
            print("Failed", report["failure"], error, file=sys.stderr)
        report["finishedUtc"] = datetime.now(timezone.utc).isoformat()
        json.dump(report, output, indent=2)
        output.write("\n")
    if report["passed"]:
        print("Passed", report["mode"], report["edition"], report["version"], report["zipSha256"])
    return 0 if report["passed"] else 1


if __name__ == "__main__":
    sys.exit(main())
