#!/usr/bin/env python3
"""Validate and package Next Station desktop builds locally. Never invokes SteamCMD."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import plistlib
import re
import shutil
import struct
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET
import zipfile

ROOT = Path(__file__).resolve().parents[1]
GAME = "Next Station Japan"
DEMO_PREFIX = "OtemachiDemo".encode("utf-16-le")
WIN, MAC = "Windows", "macOS"
TESTS = {"EditMode": "Shiosai.Edit.dll", "PlayMode": "Shiosai.Play.dll"}
BANNED = {".key", ".pem", ".p12", ".pfx", ".pdb", ".log", ".vdf", ".dmp", ".mdb", ".zip"}


class Invalid(ValueError):
    pass


def require(condition, message):
    if not condition:
        raise Invalid(message)


def number(value):
    require(isinstance(value, str) and re.fullmatch(r"[1-9][0-9]{0,9}", value)
            and int(value) <= 4294967295 and value != "480",
            "Use a real, positive Steamworks ID in decimal. Spacewar (480) is for development.")
    return value


def checksum(path):
    digest = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def run(*args):
    p = subprocess.run(args, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    require(p.returncode == 0, f"{args[0]} failed for {args[-1]}\n" +
            (p.stderr or p.stdout).decode(errors="replace").strip())
    return p.stdout


def project_field(filename, field):
    text = (ROOT / "ProjectSettings" / filename).read_text(encoding="utf-8")
    match = re.search(r"^ *" + field + r": *([\w.-]+) *$", text, re.M)
    require(match, f"Could not read {field} in {filename}")
    return match[1]


def test_records(records):
    results = {}
    for mode, assembly in TESTS.items():
        path = records / f"{mode}.xml"
        xml = ET.parse(path).getroot()
        suite = xml.find(f".//test-suite[@type='Assembly'][@name='{assembly}']")
        cases = list(suite.iter("test-case")) if suite is not None else []
        require(xml.tag == "test-run" and xml.get("result") == "Passed" and cases
                and all(c.get("result") == "Passed" for c in cases)
                and int(xml.get("passed", -1)) == int(xml.get("total", -1)) == len(cases)
                and all(xml.get(k) == "0" for k in ("failed", "skipped", "inconclusive")),
                f"Expected a nonempty passing {assembly} run without skipped cases in {path}")
        results[mode] = {"passed": len(cases), "sha256": checksum(path)}
    return results


def check_tree(root):
    require(root.is_dir() and not root.is_symlink(), f"Invalid source directory {root}")
    for path in root.rglob("*"):
        name = path.name.lower()
        require(not path.is_symlink() and (path.is_dir() or path.is_file()), f"Unexpected link or special file {path}")
        require(not name.startswith((".env", ".git", "ssfn")) and "backupthisfolder" not in name
                and name not in {"steam_appid.txt", "config.vdf", "player-prev.log"}
                and path.suffix.lower() not in BANNED and not any(ord(c) < 32 for c in name),
                f"Forbidden depot content {path}")


def guide_name(demo):
    return "Demo-journey.txt" if demo else "First-journey.txt"


def copy_player(source, destination, platform, demo=False):
    require(source.is_dir() and not source.is_symlink(), f"Missing build folder {source}")
    destination.mkdir(parents=True)
    common = {guide_name(demo), "Licenses"}
    allowed = common | ({GAME + ".app"} if platform == MAC else
                        {GAME + ".exe", GAME + "_Data", "MonoBleedingEdge", "D3D12",
                         "UnityCrashHandler64.exe", "UnityPlayer.dll"})
    for item in sorted(source.iterdir()):
        if item.name in {".DS_Store", GAME + "_BackUpThisFolder_ButDontShipItWithYourGame"}:
            continue
        dll = platform == WIN and re.fullmatch(r"(?:concrt140|dstorage(?:core)?|msvcp140(?:_\w+)?|vcruntime140(?:_\w+)?)\.dll", item.name)
        require((item.name in allowed or dll) and not item.is_symlink(), f"Unrecognized build item {item}")
        target = destination / item.name
        if item.is_dir():
            check_tree(item)
            if platform == MAC and item.suffix == ".app":
                run("/usr/bin/ditto", item, target)
            else:
                shutil.copytree(item, target, ignore=shutil.ignore_patterns(".DS_Store"))
        else:
            require(item.is_file(), f"Expected a regular file {item}")
            shutil.copy2(item, target)
    check_tree(destination)


def nonempty(path):
    require(path.is_file() and path.stat().st_size > 0, f"Missing or empty file {path}")
    return path


def win64(path):
    with nonempty(path).open("rb") as f:
        require(f.read(2) == b"MZ", f"Invalid Windows file {path}")
        f.seek(60)
        f.seek(struct.unpack("<I", f.read(4))[0])
        require(f.read(6) == b"PE\0\0\x64\x86", f"Expected x86-64 binary {path}")


def check_mac(app, commercial, version):
    info = plistlib.loads((app / "Contents/Info.plist").read_bytes())
    require(info.get("NSMicrophoneUsageDescription"), "Missing macOS microphone description")
    require(info.get("CFBundleIdentifier") == "jp.shiosai.nextstation", "Unexpected Mac bundle identifier")
    binary = nonempty(app / "Contents/MacOS" / info["CFBundleExecutable"])
    require(os.access(binary, os.X_OK), "Missing Mac executable bit")
    for file in [binary, app / "Contents/PlugIns/steam_api.bundle/Contents/MacOS/libsteam_api.dylib",
                 app / "Contents/Frameworks/UnityPlayer.dylib"]:
        require("arm64" in run("/usr/bin/lipo", "-archs", nonempty(file)).decode().split(),
                f"Apple silicon support missing in {file}")
    run("/usr/bin/codesign", "--verify", "--deep", "--strict", app)
    if commercial:
        require(info.get("CFBundleShortVersionString") == version, "Mac version does not match the project")
        run("/usr/bin/codesign", "--verify", "--strict", "-R=anchor apple generic and "
            "certificate leaf[field.1.2.840.113635.100.6.1.13] exists", app)
        ent = plistlib.loads(run("/usr/bin/codesign", "--display", "--entitlements", "-", "--xml", app))
        require(not ent.get("com.apple.security.app-sandbox") and not ent.get("com.apple.security.get-task-allow"),
                "Steam requires a non-sandboxed distribution build")
        for key in ("cs.allow-dyld-environment-variables", "cs.disable-library-validation", "device.audio-input"):
            require(ent.get("com.apple.security." + key) is True, "Missing Mac entitlement " + key)
        run("/usr/bin/xcrun", "stapler", "validate", app)
        run("/usr/sbin/spctl", "--assess", "--type", "execute", app)


def validate_player(base, platform, app_id, records, version, demo=False):
    require(not (app_id and demo), "Offline demo cannot be staged for Steam")
    for source in (ROOT / "Licenses").iterdir():
        if source.is_file() and not source.name.startswith("."):
            target = nonempty(base / "Licenses" / source.name)
            require(checksum(target) == checksum(source), f"Outdated license {source.name}")
    guide = nonempty(base / guide_name(demo))
    if platform == WIN:
        data = base / (GAME + "_Data")
        for path in [base / (GAME + ".exe"), base / "UnityPlayer.dll", data / "Plugins/x86_64/steam_api64.dll"]:
            win64(path)
    else:
        data = base / (GAME + ".app/Contents/Resources/Data")
    for filename in ["Managed/Shiosai.dll", "Managed/Mirror.dll", "Managed/FizzySteamworks.dll",
                     "Managed/com.rlabrecque.steamworks.net.dll", "globalgamemanagers", "level0", "resources.assets"]:
        nonempty(data / filename)
    require(not any((data / "Managed").glob("Shiosai.*.dll")), "Test assembly found in player")
    boot = (data / "boot.config").read_text()
    require(not re.search(r"^(?:wait-for-native-debugger|player-connection-debug|player-connection-enable)=[1-9]", boot, re.M),
            "Unexpected player debugger or development connection")
    marker = data / "StreamingAssets/nsj-steam.txt"
    # In Mono builds the demo-only PlayerPrefs prefix is a UTF-16 literal.
    # Check the runtime even if someone copied a guide and ID from another build.
    assembly = data / "Managed/Shiosai.dll"
    code = assembly.read_bytes()
    require((DEMO_PREFIX in code) == demo, f"{platform} NSJ_OTEMACHI_DEMO mismatch")
    release_identity = "nsj-steam.txt".encode("utf-16-le") in code
    local_transport = any(flag.encode("utf-16-le") in code for flag in ("-nsj-host", "-nsj-client"))
    if app_id:
        require(nonempty(marker).read_bytes() == app_id.encode("ascii"), f"{platform} Steam App ID mismatch")
        require(release_identity and not local_transport,
                f"{platform} must be compiled with NSJ_STEAM_RELEASE and no local transport flags")
        receipt = json.loads((records / ("Steam" + platform + ".json")).read_text(encoding="utf-8-sig"))
        require(receipt == {"appId": app_id, "platform": platform, "version": version,
                           "unity": project_field("ProjectVersion.txt", "m_EditorVersion"),
                           "assemblySha256": checksum(assembly)},
                f"Commercial {platform} build receipt mismatch. Rebuild from this checkout.")
    else:
        require(not marker.exists(), "Commercial build supplied to local QA command")
        if demo:
            require(not release_identity and not local_transport, "Demo must be offline without local transport flags")
    if app_id or demo:
        require(checksum(guide) == checksum(ROOT / "Docs" / guide.name), "Outdated player guide")
    if platform == MAC:
        check_mac(base / (GAME + ".app"), bool(app_id), version)


def steam_scripts(folder, app_id, depots, version, upload=False):
    """Generate SteamPipe VDFs only. Each depot maps one complete OS-specific tree."""
    ids = [number(app_id)] + [number(value) for value in depots.values()]
    require(len(set(ids)) == len(ids), "Use distinct App and Depot IDs")
    require(set(depots) in ({WIN}, {WIN, MAC}) and re.fullmatch(r"[\w.-]+", version), "Invalid build metadata")
    folder.mkdir()
    mappings = []
    for platform, depot in depots.items():
        filename = f"depot_{depot}.vdf"
        mappings.append(f'        "{depot}" "{filename}"')
        (folder / filename).write_text(f'''"DepotBuild"
{{
    "DepotID" "{depot}"
    "ContentRoot" "../content/{platform}"
    "FileMapping"
    {{
        "LocalPath" "*"
        "DepotPath" "."
        "Recursive" "1"
    }}
    "FileExclusion" "steam_appid.txt"
    "FileExclusion" "*.pdb"
    "FileExclusion" ".DS_Store"
}}
''', encoding="utf-8")
    for mode in (["preview", "upload"] if upload else ["preview"]):
        (folder / f"app_{mode}.vdf").write_text(f'''"AppBuild"
{{
    "AppID" "{app_id}"
    "Desc" "Next Station Japan {version}"
    "Preview" "{int(mode == 'preview')}"
    "ContentRoot" "../content"
    "BuildOutput" "../output"
    "Depots"
    {{
{os.linesep.join(mappings)}
    }}
}}
''', encoding="utf-8")


def archive(folder, platform, demo=False):
    prefix = "Next-Station-Japan-Demo-" if demo else "Next-Station-Japan-"
    name = prefix + ("Windows-x64" if platform == WIN else "macOS") + ".zip"
    root = folder / "content"
    path = folder / name
    if platform == MAC:
        run("/usr/bin/ditto", "-c", "-k", "--sequesterRsrc", "--keepParent", root / platform, path)
    else:
        with zipfile.ZipFile(path, "w", compression=zipfile.ZIP_DEFLATED) as z:
            for entry in sorted((root / platform).rglob("*")):
                if entry.is_file():
                    z.write(entry, entry.relative_to(root).as_posix())
    with zipfile.ZipFile(path) as z:
        require(z.testzip() is None, f"Archive integrity failure {path}")


def hashes(folder):
    return {p.relative_to(folder).as_posix(): checksum(p)
            for name in ("content", "scripts") for p in sorted((folder / name).rglob("*")) if p.is_file()}


def verify(out):
    metadata = json.loads((out / "manifest.json").read_text(encoding="utf-8"))
    check_tree(out / "content")
    if metadata["appId"]:
        scripts = out / "scripts"
        require(scripts.is_dir() and not scripts.is_symlink() and (scripts / "app_preview.vdf").is_file()
                and all(p.suffix == ".vdf" and p.is_file() and not p.is_symlink() for p in scripts.iterdir()),
                "Unexpected SteamPipe script directory contents")
    require(metadata["files"] == hashes(out), "Staged content or SteamPipe scripts changed")
    for name, digest in metadata["archives"].items():
        require(checksum(out / name) == digest, f"Archive changed {name}")


def stage(args):
    commercial = args.command == "steam"
    demo = args.command == "demo"
    platforms = [WIN] if args.windows_only else [WIN, MAC]
    app = number(args.app_id) if commercial else None
    depots = {}
    if commercial:
        depots[WIN] = number(args.windows_depot)
        if MAC in platforms:
            depots[MAC] = number(args.mac_depot)
        else:
            require(not args.mac_depot, "Remove --mac-depot when staging only Windows")
    builds, out = args.builds.resolve(), args.out.resolve()
    require(not out.exists(), f"Choose a new output folder. Already exists at {out}")
    require(not any(builds / p in out.parents for p in platforms), "Output must be outside the player folders")
    if MAC in platforms:
        require(sys.platform == "darwin", "Use macOS to preserve and assess the app bundle")
    version = project_field("ProjectSettings.asset", "bundleVersion")
    records = builds / "Verification"
    tests = test_records(records)
    out.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix=".stage-", dir=out.parent) as tmp:
        package = Path(tmp) / "package"
        for platform in platforms:
            base = package / "content" / platform
            copy_player(builds / platform, base, platform, demo)
            validate_player(base, platform, app, records, version, demo)
            archive(package, platform, demo)
        if commercial:
            steam_scripts(package / "scripts", app, depots, version, args.upload_script)
            (package / "output").mkdir()
        archives = {p.name: checksum(p) for p in sorted(package.glob("*.zip"))}
        metadata = {"version": version, "edition": args.command, "appId": app, "depots": depots, "tests": tests,
                    "archives": archives, "files": hashes(package)}
        (package / "manifest.json").write_text(json.dumps(metadata, indent=2, sort_keys=True) + "\n", encoding="utf-8")
        (package / "SHA256SUMS").write_text("".join(f"{v}  {k}\n" for k, v in archives.items()), encoding="utf-8")
        verify(package)
        package.rename(out)
    print("Validated", ", ".join(platforms), "in", out)
    print(" ".join(f"{name}={s['passed']}" for name, s in tests.items()))
    if commercial:
        print("SteamPipe preview script", out / "scripts/app_preview.vdf")
    else:
        print("Local test packages only. No SteamPipe scripts generated.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    for name in ("local", "demo", "steam", "verify"):
        cmd = commands.add_parser(name)
        cmd.add_argument("--out", type=Path, required=True)
        if name == "verify":
            continue
        cmd.add_argument("--builds", type=Path, required=True)
        cmd.add_argument("--windows-only", action="store_true")
        if name == "steam":
            cmd.add_argument("--app-id", default=os.getenv("NSJ_STEAM_APP_ID"))
            cmd.add_argument("--windows-depot", required=True)
            cmd.add_argument("--mac-depot")
            cmd.add_argument("--upload-script", action="store_true",
                             help="Also write app_upload.vdf. You must run SteamCMD separately.")
    args = parser.parse_args()
    try:
        if args.command == "verify":
            verify(args.out)
            print("Content, scripts and archive checksums match.")
        else:
            stage(args)
    except (ValueError, OSError, ET.ParseError, KeyError, struct.error, zipfile.BadZipFile, plistlib.InvalidFileException) as e:
        parser.error(str(e))


if __name__ == "__main__":
    main()
