#!/usr/bin/env python3
"""Pack two verified editions, run silent Windows rides or review both reports together."""
import argparse
import hashlib
import json
from pathlib import Path
import secrets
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

This starts interactive rides, full game first, then demo. Each ride
uses a window with sound and Steam disabled. Your progress is saved.
Leave stamp copying and the Shiosai stamp desks alone until all rides
are complete. For each edition, quit within five minutes on each ride.

1. Enter starts Marunouchi at Otemachi. Ride one stop to Tokyo.
2. After relaunch, choose Travel journal and check the Marunouchi stamp.
   Select the blue Tozai Line. Ride from Otemachi to Nihombashi.
{extra}E boards or gets off at open doors. F advances time. Esc > Main menu > Quit.

Return Full-WindowsQA.json and Demo-WindowsQA.json from this run together.
Both files include the same random run ID. Do not combine different runs.
If a check stops, keep the available report and note the console message.
Retry in a new folder with a fresh test login. Never delete a real save.
"""


def runner_hashes():
    return {"Tools/" + p.name: release.checksum(p) for p in SCRIPTS}


def files_for(full, demo, record=None):
    """Use the retained build evidence, never arbitrary contents of a tester's folder."""
    if record is None:
        record = full / "Verification/LocalBuild.json"
        if not record.exists():
            record = full.parent / "LocalBuild.json"
    checked_packages = {}
    build = json.loads(record.read_bytes())
    hashes = runner_hashes()
    require(build.get("windowsRunnerSha256") == hashes,
            "Windows QA scripts differ from the build record or lack pins. Use the original build checkout.")
    files = {"Tools/" + p.name: (p, hashes["Tools/" + p.name]) for p in SCRIPTS}
    for (role, edition), folder in zip(EDITIONS, (full, demo)):
        packages = folder / "Packages"
        name = release.archive_name(qa.WIN, edition == "demo")
        sha = build["zipSha256"][edition][name]
        saved = json.loads((folder / "Verification/WindowsPackage.json").read_bytes())
        require(saved.get("runnerSha256") == {p.name: hashes["Tools/" + p.name] for p in qa.RUNNERS},
                role + " runner scripts differ from the original package check")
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
        # Earlier package checks have no soloRide field. The fresh install
        # derives it from the same hash-checked gameplay assembly.
        require(all(saved[k] == value for k, value in checked.items()
                    if k != "soloRide" or k in saved),
                role + " differs from the retained Windows package check")
        checked_packages[role] = checked
        files[role + "/" + name] = (packages / name, sha)
        files[role + "/manifest.json"] = (manifest, checked["manifestSha256"])
    return build["version"], files, checked_packages


def kit_digest(hashes):
    return hashlib.sha256(json.dumps(hashes, sort_keys=True, separators=(",", ":")).encode()).hexdigest()


def review_pair(full, demo, folder, record=None):
    """Recheck the two reports against one trusted build, without starting a player."""
    version, files, packages = files_for(full, demo, record)
    expected = kit_digest({path: value for path, (_, value) in files.items()})
    reports = {}
    sessions = []
    for role, _ in EDITIONS:
        sha, data, start, end = qa.review_details(folder / (role + "-WindowsQA.json"), packages[role])
        pair = data.get("pairedRun")
        require(pair and pair["kitSha256"] == expected, role + " report needs the original paired kit")
        sessions.append((pair["session"], data["windowsBuild"], start, end))
        reports[role] = sha
    (full_id, system, _, finished), (demo_id, demo_system, started, _) = sessions
    require(full_id == demo_id, "Reports came from different Windows sessions")
    require(system == demo_system, "Different Windows builds")
    require(started >= finished, "Expected the full game to finish before the demo")
    return dict(mode="windows-pair-review", version=version, engine=packages["Full"]["engine"],
                kitSha256=expected, reports=reports, windowsBuild=system, passed=True)


def pack(full, demo, output, record=None):
    require(output.suffix.lower() == ".zip" and not output.exists() and not output.is_symlink(),
            "Choose a fresh .zip destination")
    version, files, packages = files_for(full, demo, record)
    extra = "".join(f"{i}. Full game only. {text}\n"
                    for i, (_, text) in enumerate(qa.ride_plan(packages["Full"])[2:], 3))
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
                kit.writestr(zipfile.ZipInfo("Start here.txt"), START.format(version=version, extra=extra).replace("\n", "\r\n"))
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
    pair = {"session": secrets.token_hex(16), "kitSha256": kit_digest(hashes)}
    for role, args in jobs:
        print(role, "edition. Leave stamp copying and Shiosai stamps until the end.", flush=True)
        require(qa.main(args, paired_run=pair) == 0, role + " rides failed. Keep the report.")
    print("Return Full-WindowsQA.json and Demo-WindowsQA.json.")


def main(argv=None):
    p = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    p.add_argument("--full", type=Path, help="Local full build directory with Packages and Verification")
    p.add_argument("--demo", type=Path, help="Offline demo directory with Packages and Verification")
    p.add_argument("--record", type=Path, help="Alternate location of the shared LocalBuild.json")
    p.add_argument("--out", type=Path, help="New Windows QA ZIP or paired review JSON")
    p.add_argument("--review", type=Path, help="Directory containing both returned Windows reports")
    p.add_argument("--play", action="store_true", help="On Windows only, run the extracted kit interactively")
    args = p.parse_args(argv)
    try:
        if args.play:
            if any((args.full, args.demo, args.record, args.out, args.review)):
                p.error("Use --play alone in an extracted kit")
            play(release.ROOT)
        elif args.review:
            if not (args.full and args.demo and args.out and args.out.suffix.lower() == ".json"):
                p.error("Supply --full, --demo and a new --out JSON for paired review")
            result = review_pair(args.full, args.demo, args.review, args.record)
            with args.out.open("x", encoding="utf-8") as stream:
                json.dump(result, stream, indent=2)
                stream.write("\n")
            print("Both Windows reports match the same kit and session.")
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
