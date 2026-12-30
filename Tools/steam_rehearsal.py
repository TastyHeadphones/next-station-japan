#!/usr/bin/env python3
"""Rehearse six Steam desktop players without Steam access or publisher credentials.

Run on macOS with --out NEW_DIR. Recheck the retained build trees, previews,
reports and receipts on the same source snapshot with --out DIR --verify-only.
The dummy-ID players and VDFs must never be distributed or submitted.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import time
import xml.etree.ElementTree as ET

if __package__:
    from . import steam_release as release
else:
    import steam_release as release


PRODUCTS = {
    "Steam": ("Full game", "steam", "4294967001", "4294967002", "4294967012"),
    "SteamDemo": ("Offline demo", "steam-demo", "4294967003", "4294967004", "4294967014"),
    "SteamPlaytest": ("Steam Playtest", "steam-playtest", "4294967005", "4294967006", "4294967016"),
}
TARGETS = {release.WIN: ("Windows", "StandaloneWindows64"), release.MAC: ("Mac", "StandaloneOSX")}
INPUTS = ("Assets", "Packages", "ProjectSettings", "Licenses")


def environment(root):
    # Never pass through NSJ IDs, Steam launch variables or publisher secrets.
    env = {k: os.environ[k] for k in ("HOME", "USER", "LOGNAME", "SHELL", "PATH", "TMPDIR", "LANG",
                                      "LC_ALL", "LC_CTYPE", "TZ", "__CF_USER_TEXT_ENCODING") if k in os.environ}
    env["NSJ_BUILD_ROOT"] = str(root)
    for _, mode, app, win, mac in PRODUCTS.values():
        env[release.APP_VARIABLE[mode]] = app
        env[release.DEPOT_VARIABLE[mode][release.WIN]] = win
        env[release.DEPOT_VARIABLE[mode][release.MAC]] = mac
    return env


def editor_job(editor, project, root, platform=None, suite=None):
    args = [editor, "-batchmode", "-noaudio", "-nsj-offline", "-projectPath", project]
    if suite:
        job = suite
        args += ["-runTests", "-testPlatform", suite, "-testFilter", "Shiosai",
                 "-testResults", root / "Verification" / (suite + ".xml")]
    else:
        suffix, target = TARGETS[platform]
        job = root.name + suffix
        args += ["-quit", "-buildTarget", target, "-executeMethod", "Shiosai.Editor.DesktopBuild." + job]
    print("Running", job, flush=True)
    subprocess.run(args + ["-logFile", root.parent / "Logs" / (job + ".log")],
                   env=environment(root), cwd=project, check=True)


def file_hashes(base):
    # Match copy_player's excluded Unity backup tree. A receipt by itself
    # covers only Shiosai.dll, not the rest of the player or its data.
    release.require(base.is_dir() and not base.is_symlink(), f"Missing player {base}")
    result = {}
    for path in sorted(base.rglob("*")):
        key = path.relative_to(base)
        if key.parts[0] == release.GAME + "_BackUpThisFolder_ButDontShipItWithYourGame" or path.name == ".DS_Store":
            continue
        release.require(not path.is_symlink(), f"Unexpected link {path}")
        if path.is_file():
            result[key.as_posix()] = release.checksum(path)
    release.require(result, f"Empty player {base}")
    return result


def digest(files):
    return hashlib.sha256(json.dumps(files, sort_keys=True, separators=(",", ":")).encode()).hexdigest()


def player_record(root, platform, version, engine, preview_files=None):
    _, _, app, _, _ = PRODUCTS[root.name]
    trial = root.name == "SteamPlaytest"
    demo = root.name == "SteamDemo"
    records = root / "Verification"
    receipt = records / release.receipt_name(platform, trial)
    release.require(receipt.is_file() and not receipt.is_symlink(), f"Missing receipt {receipt}")
    base = root / platform
    data = release.player_data(base, platform)
    release.check_receipt(data, platform, app, records, version, engine, trial)
    files = file_hashes(base)
    if platform == release.MAC:
        bundle = base / (release.GAME + ".app")
        release.check_tree(bundle)
        release.require(release.player_identity(data, platform, version) == engine, "Wrong Mac Unity version")
        release.check_edition(data, platform, app, demo, trial, version)
        release.check_mac_payload(bundle, version, engine)
        # Inspect the editor-generated ad hoc seal. This does not certify distribution.
        release.check_mac(bundle, False, version, demo=demo)
    elif preview_files is not None:
        prefix = "content/Windows/"
        staged = {k[len(prefix):]: v for k, v in preview_files.items() if k.startswith(prefix)}
        release.require(staged == files, "Staged Windows files differ from the built player")
    return {"version": version, "unity": engine, "private sample options": trial,
            "assemblySha256": release.checksum(data / "Managed/Shiosai.dll"),
            "receiptSha256": release.checksum(receipt), "playerSha256": digest(files)}


def versions():
    return (release.project_field("ProjectSettings.asset", "bundleVersion"),
            release.project_field("ProjectVersion.txt", "m_EditorVersion"))


def inspect(out):
    version, engine = versions()
    source = release.source_fingerprint()
    report = dict(version=version, unity=engine, sourceSha256=source,
                  mode="Offline rehearsal with synthetic IDs. Windows previews only. "
                       "Mac players have local ad hoc checks only. No Steam access or distribution approval.",
                  editions={})
    common = None
    for folder, (label, mode, app, win, _) in PRODUCTS.items():
        root = out / folder
        preview = root / "Preview"
        records = root / "Verification"
        release.require(all(p.is_dir() and not p.is_symlink() for p in (out, root, preview, records)),
                        f"Invalid rehearsal folder for {label}")
        meta = release.verify(preview, builds=root)
        release.require(meta["edition"] == mode and meta["uploadScript"] is False and meta["appId"] == app
                        and meta["depots"] == {release.WIN: win}
                        and (folder == "Steam" or meta["fullAppId"] == PRODUCTS["Steam"][2])
                        and (folder != "SteamPlaytest" or meta["demoAppId"] == PRODUCTS["SteamDemo"][2]),
                        f"Unexpected rehearsal product, IDs or upload mode in {label}")
        run, last = release.commercial_run(records, list(TARGETS), folder == "SteamPlaytest")
        tests = release.test_records(records, (run["started"], last))
        if common is None:
            common = tests
        release.require(common == tests == meta["tests"] and run["sourceSha256"] == source,
                        "All six players must share the same tested inputs and XML reports")
        media = {p: player_record(root, p, version, engine, meta["files"]) for p in TARGETS}
        release.check_paired_players(root)
        release.check_packaged_guides(root, set(TARGETS), mode, version)
        report["editions"][label] = {"packaging": mode, "Windows preview only": True,
                                    "previewSha256": release.checksum(preview / "manifest.json"),
                                    "media": media, "tests": {k: v["passed"] for k, v in tests.items()}}
    report["tests"] = common
    return report


def verify(out):
    report = out / "Preview.json"
    release.require(report.is_file() and not report.is_symlink(), "Missing rehearsal report")
    expected = json.loads(report.read_text(encoding="utf-8"))
    release.require(expected == inspect(out), "Rehearsal evidence changed since the initial run")


def build(out, editor, *, work_dir=None):
    release.require(not out.is_symlink(), "Choose a new output folder, not a link")
    out = out.resolve()
    parents = [p for p in (out, *out.parents) if p.exists()]
    for name in (*INPUTS, "Tools", "Docs"):
        folder = release.ROOT / name
        release.require(not any(p.samefile(folder) for p in parents), f"Choose an output outside {name}")
    work_dir = release.build_work_directory(work_dir)
    out.mkdir(parents=True, exist_ok=False)
    (out / "Logs").mkdir()
    version, engine = versions()
    source = release.source_fingerprint()
    initial = {}
    with tempfile.TemporaryDirectory(prefix="nsj-steam-rehearsal-", dir=work_dir) as temp:
        project = Path(temp).resolve()
        for name in INPUTS:
            shutil.copytree(release.ROOT / name, project / name, ignore=shutil.ignore_patterns(".DS_Store"))
        (project / "Docs").mkdir()
        for name in ("First", "Demo", "Playtest"):
            guide = "Docs/" + name + "-journey.txt"
            shutil.copyfile(release.ROOT / guide, project / guide)
        for folder in PRODUCTS:
            release.begin(out / folder)
        first = out / "Steam"
        records = first / "Verification"
        for suite in release.TESTS:
            editor_job(editor, project, first, suite=suite)
        start = json.loads((records / "SteamRun.json").read_text())["started"]
        tests = release.test_records(records, (start, time.time()))
        release.require(source == release.source_fingerprint(), "Inputs changed during import or tests")
        for folder in ("SteamDemo", "SteamPlaytest"):
            for suite in release.TESTS:
                shutil.copy2(records / (suite + ".xml"), out / folder / "Verification")
        for platform in TARGETS:
            for folder, (label, _, _, _, _) in PRODUCTS.items():
                root = out / folder
                editor_job(editor, project, root, platform=platform)
                initial[label, platform] = player_record(root, platform, version, engine)
    for folder, (_, mode, _, win, _) in PRODUCTS.items():
        root = out / folder
        subprocess.run([sys.executable, "-B", "Tools/steam_release.py", mode, "--windows-only",
                        "--windows-depot", win, "--builds", root, "--out", root / "Preview"],
                       cwd=release.ROOT, env=environment(root), check=True)
    report = inspect(out)
    release.require(report["sourceSha256"] == source and report["tests"] == tests,
                    "Inputs or test reports changed after testing")
    for (label, platform), record in initial.items():
        release.require(record == report["editions"][label]["media"][platform],
                        f"{label} {platform} changed after building")
    with (out / "Preview.json").open("x", encoding="utf-8") as stream:
        json.dump(report, stream, indent=2)
        stream.write("\n")


def main():
    parser = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    parser.add_argument("--out", required=True, type=Path)
    parser.add_argument("--unity", type=Path)
    parser.add_argument("--work-dir", type=Path, help="Existing local folder for the temporary Unity project and Library")
    parser.add_argument("--verify-only", action="store_true", help="Check an existing rehearsal without Unity")
    args = parser.parse_args()
    try:
        release.require(sys.platform == "darwin", "Use macOS to verify the Apple silicon players")
        if args.verify_only:
            verify(args.out)
        else:
            editor = args.unity or Path("/Applications/Unity/Hub/Editor") / versions()[1] / "Unity.app/Contents/MacOS/Unity"
            release.require(editor.is_file(), "Missing Unity editor")
            build(args.out, editor.resolve(), work_dir=args.work_dir)
        print("Verified six rehearsal players and three Windows previews.", args.out / "Preview.json")
        return 0
    except (OSError, ValueError, KeyError, TypeError, subprocess.CalledProcessError, ET.ParseError) as error:
        print("Steam rehearsal stopped.", error, file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
