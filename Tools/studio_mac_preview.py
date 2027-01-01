"""Package a trusted Studio Player.app for local offline Mac QA. Never upload it."""
import argparse
import json
from pathlib import Path
import plistlib
import shutil
import subprocess
import tempfile

if __package__:
    from . import check_mac_start as startup
else:
    import check_mac_start as startup

release = startup.release
APP = release.GAME + ".app"


def localize(app, version):
    """Mirror MacBundle.cs for a direct Unity CLI build on a disposable copy."""
    info = release.mac_info(app, version)
    table = release.ROOT / "Assets/Editor/MacLanguages.txt"
    rows = [line.split("|") for line in table.read_text(encoding="utf-8-sig").splitlines()]
    info.update(CFBundleDevelopmentRegion="en", CFBundleDisplayName=release.GAME,
                LSHasLocalizedDisplayName=True, CFBundleLocalizations=[code for code, _ in rows],
                NSMicrophoneUsageDescription=rows[0][1])
    (app / "Contents/Info.plist").write_bytes(plistlib.dumps(info))
    for code, reason in rows:
        folder = app / "Contents/Resources" / (code + ".lproj")
        folder.mkdir()
        strings = (f'"CFBundleDisplayName" = "{release.GAME}";\n'
                   f'"CFBundleName" = "{release.GAME}";\n'
                   f'"NSMicrophoneUsageDescription" = "{reason}";\n')
        (folder / "InfoPlist.strings").write_bytes(b"\xff\xfe" + strings.encode("utf-16-le"))
    release.check_mac_languages(app, info, False)


def solo_launcher(destination):
    # Keep this optional local shortcut outside the standard ZIP and depot.
    binary = Path(release.MAC) / APP / "Contents/MacOS" / release.MAC_EXECUTABLE
    path = destination / "Start-solo-silent.command"
    path.write_text('#!/bin/zsh\nset -eu\nexec "${0:A:h}/' + binary.as_posix() +
                    '" -noaudio -nsj-offline -nsj-solo\n', encoding="utf-8")
    path.chmod(0o755)
    release.run("/bin/zsh", "-n", path)


def package(source, destination):
    version = release.project_field("ProjectSettings.asset", "bundleVersion")
    engine = release.project_field("ProjectVersion.txt", "m_EditorVersion")
    release.require(source.name == "Player.app" and not source.is_symlink(), "Expected Studio Player.app")
    release.check_tree(source)
    release.check_mac_payload(source, version, engine)
    signature = subprocess.run(["/usr/bin/codesign", "--display", "--verbose=2", source], capture_output=True, check=True)
    release.require(b"Signature=adhoc" in signature.stderr, "Only ad-hoc local builds are accepted")
    release.run("/usr/bin/codesign", "--verify", "--deep", "--strict", source)
    destination.mkdir()
    archive = destination / "Next-Station-Japan-Mac-QA.zip"
    with tempfile.TemporaryDirectory() as temp:
        work = Path(temp)
        folder = work / "content" / release.MAC
        folder.mkdir(parents=True)
        app = folder / APP
        release.run("/usr/bin/ditto", source, app)
        localize(app, version)
        release.run("/usr/bin/codesign", "--force", "--sign", "-", "--timestamp=none",
                    "--preserve-metadata=identifier,entitlements,flags,runtime", app)
        shutil.copytree(release.ROOT / "Licenses", folder / "Licenses", ignore=shutil.ignore_patterns(".DS_Store"))
        shutil.copy2(release.ROOT / "Docs/First-journey.txt", folder)
        release.check_tree(folder)
        release.validate_player(folder, release.MAC, None, None, version)
        files = {f.relative_to(work).as_posix(): release.checksum(f)
                 for f in folder.rglob("*") if f.is_file()}
        release.archive(work, release.MAC, qa=True)
        packed = work / release.archive_name(release.MAC, False)
        release.check_archive(packed, release.MAC, files, True)
        release.run("/usr/bin/ditto", "-x", "-k", packed, destination)
        game = destination / release.MAC
        for name, digest in files.items():
            path = destination / Path(name).relative_to("content")
            release.require(release.checksum(path) == digest, f"Extraction mismatch for {path}")
        release.validate_player(game, release.MAC, None, None, version)
        launcher, script, _ = release.qa_launcher(release.MAC)
        command = destination / launcher
        release.require(command.read_bytes() == script and command.stat().st_mode & 0o100, "Invalid launcher")
        release.run("/bin/sh", "-n", command)
        code = game / APP / "Contents/Resources/Data/Managed/Shiosai.dll"
        release.require("-nsj-solo".encode("utf-16-le") in code.read_bytes(), "Missing solo preview option")
        solo_launcher(destination)
        log = work / "startup.log"
        try:
            startup.start(game / APP / "Contents/MacOS" / release.MAC_EXECUTABLE, log, engine, False, solo=True)
        finally:
            if log.exists():
                shutil.copy2(log, destination)
        shutil.copyfile(packed, archive)
        release.require(release.checksum(packed) == release.checksum(archive), "ZIP copy failed")
    report = dict(version=version, unity=engine, sha256=release.checksum(archive), archive=archive.name,
                  checks=["local full edition", "ad-hoc signature", "localization", "silent offline solo Metal startup"],
                  commercial=False, steam_tested=False)
    (destination / "preview.json").write_text(json.dumps(report, indent=2) + "\n")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("destination", type=Path, help="New directory for extracted game, ZIP and QA record")
    args = parser.parse_args()
    package(args.source.absolute(), args.destination.absolute())
