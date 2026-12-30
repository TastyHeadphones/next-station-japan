#!/usr/bin/env python3
"""Pack two verified offline editions together or run their four silent Windows rides."""
import argparse
import hashlib
import json
from pathlib import Path
import sys
import tempfile
import zipfile

if __package__:
    from . import check_windows as qa
else:
    import check_windows as qa

release = qa.release
require = qa.require
EDITIONS = (("Full", "local"), ("Demo", "demo"))
SCRIPTS = (*qa.RUNNERS, Path(__file__))
START = """Next Station Japan   /   Windows x64   /   {version}

Use a fresh standard Windows login, a Direct3D GPU and Python 3.9 or newer.
Check the outer ZIP hash against the publisher's separate message before
extracting. Extract the whole ZIP into a new local folder. Keep the two
inner ZIPs closed. Close any running copies of the game.

Open PowerShell here and run
py -3 -B .\\Tools\\windows_kit.py --play

This starts four interactive rides, full game first, then demo. Each ride
uses a window with sound and Steam disabled. Your progress is saved.
Leave stamp copying and the Shiosai stamp desks alone until all four rides
are complete. For each edition, quit within five minutes on each ride.

1. Enter starts Marunouchi at Otemachi. Ride one stop to Tokyo.
2. After relaunch, choose Travel journal and check the Marunouchi stamp.
   Select the blue Tozai Line. Ride from Otemachi to Nihombashi.
E boards or gets off at open doors. F advances time. Esc > Main menu > Quit.

Return Full-WindowsQA.json and Demo-WindowsQA.json to the publisher.
If a check stops, keep the available report and note the console message.
Retry in a new folder with a fresh test login. Never delete a real save.
"""


def files_for(full, demo, record):
    """Use the retained build evidence, never arbitrary contents of a tester's folder."""
    build = json.loads(record.read_bytes())
    files = {"Tools/" + p.name: (p, release.checksum(p)) for p in SCRIPTS}
    for (role, edition), folder in zip(EDITIONS, (full, demo)):
        packages = folder / "Packages"
        name = release.archive_name(qa.WIN, edition == "demo")
        sha = build["zipSha256"][edition][name]
        saved = json.loads((folder / "Verification/WindowsPackage.json").read_bytes())
        manifest = packages / "manifest.json"
        meta = json.loads(manifest.read_bytes())
        require(saved["mode"] == "package-only" and saved["stage"] == "complete"
                and saved["passed"] is True and saved["packageVerified"] is True
                and saved["edition"] == meta["edition"] == edition
                and saved["version"] == meta["version"] == build["version"]
                and saved["engine"] == build["editor"] and saved["archive"] == name
                and saved["zipSha256"] == sha and meta["tests"] == build["tests"],
                role + " does not match the completed local build")
        checked = {}
        with tempfile.TemporaryDirectory(prefix="nsj-kit-") as tmp:
            qa.install(packages, Path(tmp), sha, checked)
        require(all(saved[k] == value for k, value in checked.items()),
                role + " differs from the retained Windows package check")
        files[role + "/" + name] = (packages / name, sha)
        files[role + "/manifest.json"] = (manifest, checked["manifestSha256"])
    return build["version"], files


def pack(full, demo, output, record=None):
    require(output.suffix.lower() == ".zip" and not output.exists() and not output.is_symlink(),
            "Choose a fresh .zip destination")
    if record is None:
        record = full / "Verification/LocalBuild.json"
        if not record.exists():
            record = full.parent / "LocalBuild.json"
    version, files = files_for(full, demo, record)
    hashes = {key: sha for key, (_, sha) in files.items()}
    # Store the already compressed player ZIPs verbatim. Fixed entry timestamps
    # keep a repeat export independent of either build machine's time zone.
    with output.open("xb") as stream:
        try:
            with zipfile.ZipFile(stream, "w") as kit:
                for key, (path, sha) in files.items():
                    digest = hashlib.sha256()
                    with path.open("rb") as src, kit.open(zipfile.ZipInfo(key), "w") as dest:
                        for block in iter(lambda: src.read(1024 * 1024), b""):
                            digest.update(block)
                            dest.write(block)
                    require(digest.hexdigest() == sha, key + " changed during export")
                kit.writestr(zipfile.ZipInfo("Kit.json"), json.dumps(hashes, indent=2) + "\n")
                kit.writestr(zipfile.ZipInfo("Start here.txt"), START.format(version=version).replace("\n", "\r\n"))
        except BaseException:
            stream.close()
            output.unlink()
            raise
    return release.checksum(output)


def play(root):
    """Only called explicitly on the tester's computer. Never reset guest progress."""
    require(sys.platform == "win32", "The rides require a Windows PC")
    hashes = json.loads((root / "Kit.json").read_bytes())
    paths = ["Tools/" + script.name for script in SCRIPTS]
    jobs = []
    for role, edition in EDITIONS:
        report = root / (role + "-WindowsQA.json")
        require(not report.exists() and not report.is_symlink(), "Keep prior reports. Extract into a new folder.")
        name = role + "/" + release.archive_name(qa.WIN, edition == "demo")
        paths.extend((name, role + "/manifest.json"))
        jobs.append((role, ["--packages", str(root / role), "--play", "--sha256", hashes[name],
                            "--report", str(report)]))
    require(set(hashes) == set(paths), "Incomplete or unexpected kit entries")
    for path in paths:
        require(release.checksum(root / path) == hashes[path], path + " differs from the exported kit")
    for role, edition in EDITIONS:
        require(qa.guest(edition == "demo") == (0, set(), 0), role + " already has progress. Use a fresh test login.")
    for role, args in jobs:
        print(role, "edition. Leave stamp copying and Shiosai stamps until the end.", flush=True)
        require(qa.main(args) == 0, role + " rides failed. Keep the report.")
    print("Return Full-WindowsQA.json and Demo-WindowsQA.json.")


def main(argv=None):
    p = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    p.add_argument("--full", type=Path, help="Local full build directory with Packages and Verification")
    p.add_argument("--demo", type=Path, help="Offline demo directory with Packages and Verification")
    p.add_argument("--record", type=Path, help="Alternate location of the shared LocalBuild.json")
    p.add_argument("--out", type=Path, help="New Windows QA ZIP to create")
    p.add_argument("--play", action="store_true", help="On Windows only, run the extracted kit interactively")
    args = p.parse_args(argv)
    try:
        if args.play:
            if any((args.full, args.demo, args.record, args.out)):
                p.error("Use --play alone in an extracted kit")
            play(release.ROOT)
        else:
            if not all((args.full, args.demo, args.out)):
                p.error("Supply --full, --demo and --out to export")
            print("Windows QA kit SHA-256", pack(args.full, args.demo, args.out, args.record))
    except (OSError, ValueError, KeyError, TypeError, zipfile.BadZipFile) as exc:
        print("Windows QA stopped.", exc, file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
