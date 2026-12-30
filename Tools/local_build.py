#!/usr/bin/env python3
"""Test and package a fresh local desktop build on macOS. No Steam IDs or upload."""
import argparse
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET

if __package__:
    from . import steam_release as release
else:
    import steam_release as release


def editor_command(editor, project, logs, target, job):
    command = [editor, "-batchmode", "-noaudio", "-nsj-offline", "-projectPath", project,
               "-logFile", logs / (job + ".log")]
    if job in release.TESTS:
        # -quit would terminate the asynchronous Play Mode runner early.
        return command + ["-runTests", "-testPlatform", job, "-testFilter", "Shiosai",
                          "-testResults", target / "Verification" / (job + ".xml")]
    platforms = {"LabMac": "StandaloneOSX", "Mac": "StandaloneOSX", "Windows": "StandaloneWindows64",
                 "DemoMac": "StandaloneOSX", "DemoWindows": "StandaloneWindows64"}
    return command + ["-quit", "-buildTarget", platforms[job], "-executeMethod",
                      "Shiosai.Editor.DesktopBuild." + job]


def run_editor(editor, project, logs, target, job):
    print("Running", job, flush=True)
    environment = {k: v for k, v in os.environ.items() if not k.startswith("NSJ_")}
    environment["NSJ_BUILD_ROOT"] = str(target)
    subprocess.run(editor_command(editor, project, logs, target, job), cwd=release.ROOT, env=environment, check=True)


def package(folder, mode):
    print("Checking", folder, flush=True)
    packages = folder / "Packages"
    tool = [sys.executable, "-B", "Tools/steam_release.py"]
    subprocess.run(tool + [mode, "--builds", folder, "--out", packages], cwd=release.ROOT, check=True)
    subprocess.run(tool + ["verify", "--out", packages], cwd=release.ROOT, check=True)
    app = packages / "content" / "macOS" / (release.GAME + ".app")
    subprocess.run(["codesign", "--verify", "--deep", "--strict", app], check=True)
    subprocess.run([sys.executable, "-B", "Tools/check_windows.py", "--packages", packages,
                    "--kit", folder / "WindowsQA", "--report", folder / "Verification/WindowsPackage.json"],
                   cwd=release.ROOT, check=True)
    # Keep a convenient launcher next to Packages as well as the ones inside the ZIPs.
    launcher = folder / "Start-silent.command"
    binary = (app / "Contents/MacOS" / release.MAC_EXECUTABLE).relative_to(folder)
    launcher.write_text('#!/bin/zsh\nset -eu\nexec "${0:A:h}/' + binary.as_posix() +
                        '" -noaudio -nsj-offline\n', encoding="utf-8")
    launcher.chmod(0o755)
    return {f.name: release.checksum(f) for f in sorted(packages.glob("*.zip"))}


def build(output, editor, lab, *, work_dir=None):
    # Keep existing build evidence
    # untouched on every run, including failures midway through the second target.
    release.require(not output.is_symlink(), "Choose a new output folder, not a link")
    output = output.resolve()
    parents = [p for p in (output, *output.parents) if p.exists()]
    for path in ("Assets", "Packages", "ProjectSettings", "Tools", "Docs", "Licenses"):
        source = release.ROOT / path
        # APFS can resolve a different spelling or case to the same folder.
        release.require(not source.exists() or not any(p.samefile(source) for p in parents),
                        "Choose an output outside " + path)
    work_dir = release.build_work_directory(work_dir)
    output.mkdir(parents=True, exist_ok=False)
    logs = output / "Logs"
    logs.mkdir()
    fingerprint = release.source_fingerprint()
    # The pinned editor migrates .meta files and service settings on first
    # import and adds package settings during BuildPlayer. Those writes must
    # never affect the source checkout or mask an edit made during this run.
    with tempfile.TemporaryDirectory(prefix="nsj-local-", dir=work_dir) as temp:
        project = Path(temp).resolve()
        for name in ("Assets", "Packages", "ProjectSettings", "Licenses"):
            shutil.copytree(release.ROOT / name, project / name, ignore=shutil.ignore_patterns(".DS_Store"))
        (project / "Docs").mkdir()
        for guide in ("First", "Demo", "Playtest"):
            name = "Docs/" + guide + "-journey.txt"
            shutil.copyfile(release.ROOT / name, project / name)
        release.require(release.source_fingerprint() == fingerprint, "Project changed while copying inputs")
        compile_players(output, editor, lab, project, logs, fingerprint)


def compile_players(output, editor, lab, project, logs, fingerprint):
    full = output / "Test"
    demo = output / "Demo"
    records = full / "Verification"
    records.mkdir(parents=True)
    for suite in release.TESTS:
        run_editor(editor, project, logs, full, suite)
    passed = release.test_records(records)
    release.require(release.source_fingerprint() == fingerprint, "Project changed during tests")
    shutil.copytree(records, demo / "Verification")
    if lab:
        run_editor(editor, project, logs, output / "Lab", "LabMac")
    archives = {}
    for folder, mode, prefix in ((full, "local", ""), (demo, "demo", "Demo")):
        for platform in ("Mac", "Windows"):
            run_editor(editor, project, logs, folder, prefix + platform)
        release.require(release.source_fingerprint() == fingerprint, "Project changed during tests or build")
        archives[mode] = package(folder, mode)
    release.require(release.source_fingerprint() == fingerprint, "Project changed during packaging")
    report = dict(version=release.project_field("ProjectSettings.asset", "bundleVersion"),
                  editor=release.project_field("ProjectVersion.txt", "m_EditorVersion"),
                  sourceSha256=fingerprint, tests=passed, zipSha256=archives, lab=lab)
    (output / "LocalBuild.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("Local builds verified in", output)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, required=True, help="New folder for both editions and logs")
    parser.add_argument("--lab", action="store_true", help="Also build the separate Mac network test player")
    parser.add_argument("--unity", type=Path, help="Path to the pinned editor executable")
    parser.add_argument("--work-dir", type=Path, help="Existing local folder for the temporary Unity project and Library")
    args = parser.parse_args()
    try:
        version = release.project_field("ProjectVersion.txt", "m_EditorVersion")
        editor = args.unity or Path("/Applications/Unity/Hub/Editor") / version / "Unity.app/Contents/MacOS/Unity"
        release.require(sys.platform == "darwin" and editor.is_file(), "Use macOS with Unity " + version)
        build(args.out, editor.resolve(), args.lab, work_dir=args.work_dir)
    except (OSError, subprocess.CalledProcessError, ValueError, ET.ParseError) as exc:
        print("Local build stopped.", exc, file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
