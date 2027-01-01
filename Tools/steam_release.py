#!/usr/bin/env python3
"""Validate and package Next Station desktop builds locally. Never invokes SteamCMD."""
import argparse
from datetime import datetime, timezone
import hashlib
import json
import mmap
import os
from pathlib import Path
import plistlib
import re
import shutil
import stat
import struct
import subprocess
import sys
import tempfile
import time
import warnings
import xml.etree.ElementTree as ET
import zipfile

ROOT = Path(__file__).resolve().parents[1]
GAME = "Next Station Japan"
PLAYER_BACKUP = GAME + "_BackUpThisFolder_ButDontShipItWithYourGame"
PREFS_PRODUCT = ("Shiosai Works", "Next Station: Japan")
ARCHIVED_058_GUIDE = "cd867d6ab496b46b29b27663dd80d7ff7fa88fd7c64651f9b4ffbbf61636c0e3"
# Words.Names lives in the managed assembly, outside both translation tables.
LANGUAGE_LABELS = ("English", "简体中文", "Русский", "Español", "Português (BR)",
                   "Deutsch", "Français", "日本語", "Polski", "한국어")
DEMO_PREFIX = "OtemachiDemo".encode("utf-16-le")
DEMO_MARKER = "nsj-demo-journal-v1".encode("utf-16-le")
PLAYTEST_PREFIX = "SteamPlaytest.".encode("utf-16-le")
# Preview-only IDs shared by the builder, rehearsal and cross-edition checks.
REHEARSAL_PRODUCTS = {
    "Steam": ("Full game", "steam", "4294967001", "4294967002", "4294967012"),
    "SteamDemo": ("Offline demo", "steam-demo", "4294967003", "4294967004", "4294967014"),
    "SteamPlaytest": ("Steam Playtest", "steam-playtest", "4294967005", "4294967006", "4294967016"),
}
REHEARSAL_IDS = frozenset(value for _, _, *ids in REHEARSAL_PRODUCTS.values() for value in ids)

APP_VARIABLE = {"steam": "NSJ_STEAM_APP_ID", "steam-demo": "NSJ_STEAM_DEMO_APP_ID",
                "steam-playtest": "NSJ_STEAM_PLAYTEST_APP_ID"}
WIN, MAC = "Windows", "macOS"
MAC_EXECUTABLE = "Next Station: Japan"
MAC_NATIVE = ("MacOS/" + MAC_EXECUTABLE, "PlugIns/steam_api.bundle/Contents/MacOS/libsteam_api.dylib",
              "Frameworks/UnityPlayer.dylib", "Frameworks/libmonobdwgc-2.0.dylib",
              "Frameworks/libmono-native.dylib", "Frameworks/libMonoPosixHelper.dylib",
              "PlugIns/lib_burst_generated.bundle")
# SteamRides and FizzySteamworks NextClient/NextServer/NextCommon use these
# after initialization. An SDK mix-up can pass startup and fail at the lobby
# or first packet. Check both the managed imports and their native targets.
STEAM_RIDE_IMPORTS = (
    b"SteamAPI_ISteamMatchmaking_CreateLobby", b"SteamAPI_ISteamMatchmaking_JoinLobby",
    b"SteamAPI_ISteamNetworkingUtils_SetConfigValue", b"SteamAPI_ISteamNetworkingUtils_GetConfigValue",
    b"SteamAPI_ISteamNetworkingSockets_CreateListenSocketP2P", b"SteamAPI_ISteamNetworkingSockets_ConnectP2P",
    b"SteamAPI_ISteamNetworkingSockets_AcceptConnection", b"SteamAPI_ISteamNetworkingSockets_SendMessageToConnection",
    b"SteamAPI_ISteamNetworkingSockets_ReceiveMessagesOnConnection",
)
# Required by SteamRides.InitNetwork, cold invites and the callback pump.
# The pinned SDK includes the same wrappers in each edition. Only the Playtest
# game assembly should actually reference the SteamApps entitlement check.
STEAM_EXPORTS = (
    b"SteamAPI_IsSteamRunning", b"SteamInternal_SteamAPI_Init", b"SteamAPI_Shutdown",
    b"SteamAPI_ISteamUtils_GetAppID", b"SteamAPI_ISteamUser_GetSteamID", b"SteamAPI_ISteamApps_BIsSubscribed",
    b"SteamAPI_ISteamApps_GetCurrentGameLanguage", b"SteamAPI_ISteamApps_GetLaunchCommandLine",
    b"SteamAPI_GetHSteamPipe", b"SteamAPI_ManualDispatch_Init", b"SteamAPI_ManualDispatch_RunFrame",
    b"SteamAPI_ManualDispatch_GetNextCallback", b"SteamAPI_ManualDispatch_GetAPICallResult",
    b"SteamAPI_ManualDispatch_FreeLastCallback",
) + STEAM_RIDE_IMPORTS
DEPOT_VARIABLE = {
    "steam": {WIN: "NSJ_WINDOWS_DEPOT", MAC: "NSJ_MAC_DEPOT"},
    "steam-demo": {WIN: "NSJ_DEMO_WINDOWS_DEPOT", MAC: "NSJ_DEMO_MAC_DEPOT"},
    "steam-playtest": {WIN: "NSJ_STEAM_PLAYTEST_WINDOWS_DEPOT_ID", MAC: "NSJ_STEAM_PLAYTEST_MAC_DEPOT_ID"},
}
# Native files emitted by the pinned Unity Windows x64 Mono build. Keep the
# app-local runtimes even when the builder already has Visual C++ installed.
WINDOWS_NATIVE = {
    GAME + ".exe", "UnityCrashHandler64.exe", "UnityPlayer.dll", "D3D12/D3D12Core.dll",
    "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll", "MonoBleedingEdge/EmbedRuntime/MonoPosixHelper.dll",
    GAME + "_Data/Plugins/x86_64/steam_api64.dll", GAME + "_Data/Plugins/x86_64/lib_burst_generated.dll",
    "dstorage.dll", "dstoragecore.dll", "concrt140.dll", "msvcp140.dll", "msvcp140_1.dll", "msvcp140_2.dll",
    "msvcp140_atomic_wait.dll", "msvcp140_codecvt_ids.dll", "vcruntime140.dll", "vcruntime140_1.dll",
    "vcruntime140_threads.dll",
}
# The pinned Windows player and its portable QA kit use ASCII paths.
WINDOWS_COMPONENT = re.compile(r"[A-Za-z0-9_. -]{1,255}")
WINDOWS_DEVICE = re.compile(r"(?:con|prn|aux|nul|com[0-9]|lpt[0-9])", re.I)
TESTS = {"EditMode": "Shiosai.Edit.dll", "PlayMode": "Shiosai.Play.dll"}
BANNED = {".key", ".pem", ".p12", ".pfx", ".pdb", ".log", ".vdf", ".dmp", ".mdb", ".zip", ".env",
          ".ppk", ".jks", ".kdbx", ".keystore", ".cer", ".csr", ".mobileprovision", ".gpg", ".asc",
          ".bat", ".cmd", ".command", ".ps1", ".sh", ".cs", ".7z", ".tar", ".gz", ".bak", ".db", ".sqlite",
          ".p8", ".keychain", ".keychain-db", ".toml", ".csv", ".yaml", ".yml", ".properties"}
PRIVATE_NAME = re.compile(r"(^|[._-])(credentials?|passwords?|secrets?|tokens?|apikey|api[_-]key|"
                          r"id_rsa|id_ed25519|steamguard|loginusers|accountconfig)([._-]|$)")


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


def stream_checksum(f):
    digest = hashlib.sha256()
    for chunk in iter(lambda: f.read(1024 * 1024), b""):
        digest.update(chunk)
    return digest.hexdigest()


def checksum(path):
    with path.open("rb") as f:
        return stream_checksum(f)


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


def build_work_directory(folder):
    """Choose a parent for a disposable Unity project without changing Unity's own TMPDIR."""
    if folder is None:
        return None
    folder = folder.resolve(strict=True)
    require(folder.is_dir(), "The Unity work directory must be an existing directory")
    # Match the output exclusions, even through a symlink or APFS case alias.
    for name in ("Assets", "Packages", "ProjectSettings", "Licenses", "Docs", "Tools"):
        source = ROOT / name
        require(not source.exists() or not any(p.samefile(source) for p in (folder, *folder.parents)),
                "Choose a Unity work directory outside " + name)
    return folder


PROJECT_TREES = ("Assets", "Packages", "ProjectSettings", "Licenses")
PROJECT_GUIDES = ("Docs/First-journey.txt", "Docs/Demo-journey.txt", "Docs/Playtest-journey.txt")


def input_hashes(project):
    files = {}
    for directory in (*PROJECT_TREES, *PROJECT_GUIDES):
        base = project / directory
        require(base.exists(), f"Missing commercial build input {directory}")
        for path in sorted(base.rglob("*")) if base.is_dir() else [base]:
            require(not path.is_symlink(), f"Unsupported linked input {path}")
            if path.is_file() and path.name != ".DS_Store":
                files[path.relative_to(project).as_posix()] = checksum(path)
    return files


def fingerprint(files):
    # Preserve the original per-directory ordering used in existing reports.
    digest = hashlib.sha256()
    for name, value in files.items():
        digest.update(name.encode("utf-8") + b"\0")
        digest.update(bytes.fromhex(value))
    return digest.hexdigest()


def source_fingerprint():
    return fingerprint(input_hashes(ROOT))


def stable_inputs(files):
    # Only after verifying the entire copy, allow the pinned editor to
    # reserialize import metadata and service settings and generate its
    # ProjectSettings/Packages files. Packages/ itself includes game code.
    return {name: value for name, value in files.items()
            if not (name.endswith(".meta") or name == "ProjectSettings/UnityConnectSettings.asset"
                    or name.startswith("ProjectSettings/Packages/"))}


def copy_build_inputs(project, source):
    """Bind the disposable -projectPath to the recorded checkout before first import."""
    check_source_guides()
    for directory in PROJECT_TREES:
        shutil.copytree(ROOT / directory, project / directory, ignore=shutil.ignore_patterns(".DS_Store"))
    (project / "Docs").mkdir()
    for guide in PROJECT_GUIDES:
        shutil.copyfile(ROOT / guide, project / guide)
    copied = input_hashes(project)
    require(fingerprint(copied) == source, "Temporary project copy differs from the recorded inputs")
    return stable_inputs(copied)


URP_SETTINGS = "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset"


def cleared_runtime_list(original, recorded, actual):
    # Unity 6000.7 empties the generated runtime list on a clean Editor
    # import and repopulates it for a player. Accept just that other byte
    # sequence. Keep every resource, serialized reference and setting bound
    # to the verified source, including the contents of a nonempty list.
    if not recorded or not actual or not original.is_file():
        return False
    data = original.read_bytes()
    if hashlib.sha256(data).hexdigest() != recorded:
        return False
    emptied, count = re.subn(rb"(?m)^    m_RuntimeSettings:\n      m_List:\n(?:      - rid: -?\d+\n)+",
                             b"    m_RuntimeSettings:\n      m_List: []\n", data)
    return count == 1 and hashlib.sha256(emptied).hexdigest() == actual


def check_editor_inputs(project, expected, job):
    current = stable_inputs(input_hashes(project))
    if current.get(URP_SETTINGS) != expected.get(URP_SETTINGS) and cleared_runtime_list(
            ROOT / URP_SETTINGS, expected.get(URP_SETTINGS), current.get(URP_SETTINGS)):
        current[URP_SETTINGS] = expected[URP_SETTINGS]
    if current != expected:
        changed = sorted(name for name in current.keys() | expected.keys() if current.get(name) != expected.get(name))
        raise Invalid(f"Temporary project changed during {job}: " + ", ".join(changed[:5]))


def begin(builds):
    records = builds / "Verification"
    require(not any((builds / platform).exists() for platform in (WIN, MAC)) and
            not records.is_symlink() and (not records.exists() or not any(records.iterdir())),
            "Choose a fresh commercial build root without previous players or verification records")
    check_source_guides()
    records.mkdir(parents=True, exist_ok=True)
    run_info = {"sourceSha256": source_fingerprint(), "started": int(time.time())}
    with (records / "SteamRun.json").open("x", encoding="utf-8") as f:
        json.dump(run_info, f, indent=2)
    print("Recorded commercial inputs. Run both Unity test suites before building.")


def receipt_name(platform, playtest):
    return ("SteamPlaytest" if playtest else "Steam") + platform + ".json"


def digest_field(value):
    return isinstance(value, str) and re.fullmatch("[0-9a-f]{64}", value) is not None


def check_run_info(info):
    # The entire record travels in the package manifest. Reject a different
    # input file or extra local fields before copying it across that boundary.
    require(isinstance(info, dict) and info.keys() == {"started", "sourceSha256"}
            and type(info["started"]) is int and 0 < info["started"] <= time.time()
            and digest_field(info["sourceSha256"]), "Missing or invalid commercial build run record")


def commercial_run(records, platforms, playtest=False):
    marker = records / "SteamRun.json"
    require(marker.is_file() and not marker.is_symlink(), "Run begin before commercial tests and builds")
    info = json.loads(marker.read_text(encoding="utf-8"))
    check_run_info(info)
    require(info["sourceSha256"] == source_fingerprint(),
            "Commercial inputs changed since begin. Start a fresh run.")
    receipts = [records / receipt_name(platform, playtest) for platform in platforms]
    require(all(p.is_file() and not p.is_symlink() for p in receipts), "Missing commercial build receipt")
    return info, min(int(p.stat().st_mtime) for p in receipts)


def test_records(records, window=None):
    results = {}
    require(not records.is_symlink(), "Do not link verification directories")
    for mode, assembly in TESTS.items():
        path = records / f"{mode}.xml"
        require(not path.is_symlink(), f"Do not link test reports: {path}")
        xml = ET.parse(path).getroot()
        suite = xml.find(f".//test-suite[@type='Assembly'][@name='{assembly}']")
        cases = list(suite.iter("test-case")) if suite is not None else []
        declared = xml.findall(".//property[@name='platform']")
        require(xml.tag == "test-run" and xml.get("result") == "Passed" and cases
                and len(xml.findall(".//test-suite[@type='Assembly']")) == 1
                and len(xml.findall(".//test-case")) == len(cases)
                and all(p.get("value") == mode for p in declared)
                and suite.get("result", "Passed") == "Passed"
                and int(suite.get("testcasecount", len(cases))) == len(cases)
                and all(c.get("result") == "Passed" for c in cases)
                and int(xml.get("passed", -1)) == int(xml.get("total", -1)) == len(cases)
                and all(xml.get(k) == "0" for k in ("failed", "skipped", "inconclusive")),
                f"Expected a nonempty passing {assembly} run without skipped cases in {path}")
        if window:
            def stamp(name):
                return datetime.strptime(xml.get(name, ""), "%Y-%m-%d %H:%M:%SZ").replace(tzinfo=timezone.utc).timestamp()
            require(declared and window[0] <= stamp("start-time") <= stamp("end-time") <= min(window[1], time.time()),
                    f"Stale or out-of-order {mode} evidence. Run begin, tests, then commercial builds.")
        results[mode] = {"passed": len(cases), "sha256": checksum(path)}
    return results


def check_tree(root):
    require(root.is_dir() and not root.is_symlink(), f"Invalid source directory {root}")
    for path in root.rglob("*"):
        name = path.name.lower()
        require(not path.is_symlink() and (path.is_dir() or path.is_file()), f"Unexpected link or special file {path}")
        if path.suffix.lower() in {".txt", ".md"}:
            require(path.parent.name == "Licenses" or
                    (name == "steamworks.net.txt" and path.parent.name == "Plugins") or
                    (name == "nsj-steam.txt" and path.parent.name == "StreamingAssets") or
                    (name in {"first-journey.txt", "demo-journey.txt", "playtest-journey.txt"}
                     and path.parent.name in (WIN, MAC)),
                    f"Unexpected depot document {path}")
        require(not name.startswith((".env", ".git", "ssfn", ".ssh", ".aws", ".netrc", ".npmrc", "steam_appid"))
                and not PRIVATE_NAME.search(name) and "backupthisfolder" not in name
                and not (name.startswith("shiosai.") and name != "shiosai.dll" and name.endswith(".dll"))
                and name not in {"networklab", "nunit.framework.dll", "unityeditor.dll", "steamcmd"}
                and (path.suffix.lower() != ".json" or name in {"runtimeinitializeonloads.json", "scriptingassemblies.json"})
                and path.suffix.lower() not in BANNED and not any(ord(c) < 32 for c in name),
                f"Forbidden depot content {path}")


def guide_name(demo, playtest=False):
    return "Playtest-journey.txt" if playtest else "Demo-journey.txt" if demo else "First-journey.txt"


def player_version(version):
    # Use the checked player version, not the checkout, during rollback.
    numeric = re.match(r"[0-9]+(?:\.[0-9]+)*", version)
    require(numeric, f"Cannot check player version {version}")
    return tuple(map(int, numeric[0].split(".")))


def check_guide(path, version, demo, playtest, *, archived_local=False):
    """Validate the guide's own identity even if the checkout and player agree."""
    text = nonempty(path).read_text(encoding="utf-8-sig")
    header, _, instructions = text.partition("\n")
    fields = [part.strip() for part in header.split("/")]
    subject = "Steam Playtest" if playtest else "Ōtemachi offline demo" if demo else "Tokyo, October 1980"
    require(fields[0] in (GAME, "Next Station: Japan") and fields[1:2] == [subject],
            f"Wrong journey guide product in {path.name}. Expected {subject}")
    if demo:
        # Early demo guides carried only the setting. New ones must identify
        # their player so an older preview guide cannot travel with a new build.
        require(fields[2:] == ["October 1980", version] or
                (fields[2:] == ["October 1980"] and player_version(version) < (0, 7, 7)),
                f"Unexpected demo guide heading in {path.name}")
    elif fields[2:] != [version]:
        # Only this archived text is needed for the 0.5.8 -> 0.5.9 rollback
        # rehearsal. Never permit a fresh local or commercial build to ship it.
        if (archived_local and not playtest and version == "0.5.8" and fields[2:] == ["0.5.7"]
                and checksum(path) == ARCHIVED_058_GUIDE):
            warnings.warn("Archived local 0.5.8 player has a 0.5.7 First-journey.txt heading. "
                          "Suitable only for historical QA.", RuntimeWarning, stacklevel=2)
        else:
            raise Invalid(f"Wrong journey guide version in {path.name}. Expected {version} in the heading.")
    # Check the relevant menu actions in the body, independently of the title.
    actions = ("Steam Playtest", "Travel together") if playtest else (
        "Start journey", "demo" if demo else "Travel together")
    body = " ".join(instructions.split()).casefold()
    require("\0" not in text and all(action.casefold() in body for action in actions),
            f"Missing or wrong instructions in {path.name}. Expected {' and '.join(actions)}.")


def check_source_guides():
    """Report all stale editions together before editor import or a commercial run."""
    version = project_field("ProjectSettings.asset", "bundleVersion")
    issues = []
    for demo, playtest in ((False, False), (True, False), (False, True)):
        path = ROOT / "Docs" / guide_name(demo, playtest)
        try:
            check_guide(path, version, demo, playtest)
        except (OSError, ValueError) as error:
            issues.append(f"{path.name} — {error}")
    if issues:
        raise Invalid(f"Check journey guides for bundleVersion {version}\n" + "\n".join(issues))


def check_packaged_guides(content, platforms, edition, version):
    demo, playtest = edition in ("demo", "steam-demo"), edition == "steam-playtest"
    name = guide_name(demo, playtest)
    for platform in platforms:
        base = content / platform
        require({p.name for p in base.iterdir() if p.name.lower().endswith("-journey.txt")} == {name},
                f"Unexpected {platform} guide for {edition}")
    guide = content / WIN / name
    if MAC in platforms:
        require(checksum(nonempty(guide)) == checksum(nonempty(content / MAC / name)),
                f"Windows and macOS contain different {name} instructions")
    check_guide(guide, version, demo, playtest, archived_local=edition == "local")


def copy_player(source, destination, platform, demo=False, playtest=False):
    require(source.is_dir() and not source.is_symlink(), f"Missing build folder {source}")
    destination.mkdir(parents=True)
    common = {guide_name(demo, playtest), "Licenses"}
    allowed = common | ({GAME + ".app"} if platform == MAC else {p.split("/")[0] for p in WINDOWS_NATIVE})
    for item in sorted(source.iterdir()):
        if item.name in {".DS_Store", PLAYER_BACKUP}:
            continue
        require(item.name in allowed and not item.is_symlink(), f"Unrecognized build item {item}")
        target = destination / item.name
        if item.is_dir():
            check_tree(item)
            if platform == WIN:
                # A case-insensitive staging volume could otherwise merge
                # two distinct source paths before we inspect the copy.
                check_windows_paths(p.relative_to(source).as_posix() for p in item.rglob("*") if p.is_file())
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


def win64(path, engine):
    """Check this player's native PE32+ files without loading any executable."""
    with nonempty(path).open("rb") as f, mmap.mmap(f.fileno(), 0, access=mmap.ACCESS_READ) as image:
        def u32(offset):
            return struct.unpack_from("<I", image, offset)[0]

        size = len(image)
        require(size >= 64 and image[:2] == b"MZ", f"Invalid Windows file {path}")
        pe = u32(60)
        require(64 <= pe <= size-24 and image[pe:pe+6] == b"PE\0\0\x64\x86", f"Expected x86-64 binary {path}")
        count, optional, flags = struct.unpack_from("<H12xHH", image, pe+6)
        dll = path.suffix == ".dll"
        header = pe + 24
        table = header + optional
        require(flags & 2 and bool(flags & 0x2000) == dll and 1 <= count <= 96 and optional == 240
                and table + 40*count <= size and image[header:header+2] == b"\x0b\x02"
                and u32(header+108) == 16, f"Invalid Windows PE32+ image or EXE/DLL type in {path}")
        end = u32(header+60)
        require(table + 40*count <= end <= size, f"Incomplete Windows PE headers in {path}")
        entry = u32(header+16)
        # Unity Burst is a library with no initialization routine.
        entry_ok = entry == 0 and path.name == "lib_burst_generated.dll"
        sections = []
        executable = []
        for i in range(count):
            section = table + 40*i
            rva, length, start = struct.unpack_from("<III", image, section+12)
            if not length:
                continue
            require(end <= start and start+length <= size, f"Incomplete or overlapping Windows section in {path}")
            end = start + length
            sections.append((rva, start, length))
            if u32(section+36) & 0x20000000:
                executable.append(range(rva, rva+length))
                if rva <= entry < rva+length:
                    entry_ok = True
        require(entry_ok, f"Missing Windows executable entry point in {path}")
        # Unlike other PE data directories the certificate uses a file offset.
        cert, length = struct.unpack_from("<II", image, header+144)
        require((cert == length == 0) or (end <= cert and length >= 8 and cert+length <= size),
                f"Incomplete Windows certificate table in {path}")

        def mapped(rva, length):
            for address, start, span in sections:
                if address <= rva and rva+length <= address+span:
                    return start + rva - address
            raise Invalid(f"Invalid Windows export directory in {path}")

        if path.name != "UnityCrashHandler64.exe":
            # Match each module's own export name independently of its imports.
            export = mapped(u32(header+112), 40)
            name = mapped(u32(export+12), 1)
            stop = image.find(b"\0", name, name+128)
            require(stop > name, f"Invalid Windows export name in {path}")
            module = image[name:stop].lower()
            if path.name == "lib_burst_generated.dll":
                matches = re.fullmatch(rb"[0-9a-f]{32}\.dll", module)
            else:
                matches = module == (path.name.lower().encode("ascii") if dll else b"windowsplayer.exe")
            require(matches, f"Wrong Windows module in {path}")
            if path.name == "steam_api64.dll":
                # Resolve named PE exports through their ordinal to a code
                # address. Plain strings can survive in an incompatible DLL.
                functions, names, addresses, labels, ordinals = struct.unpack_from("<5I", image, export+20)
                addresses = mapped(addresses, 4*functions)
                labels = mapped(labels, 4*names)
                ordinals = mapped(ordinals, 2*names)
                for symbol in STEAM_EXPORTS:
                    problem = f"Missing Windows Steam export {symbol.decode()} in {path}"
                    lo, hi = 0, names
                    while lo < hi:  # The loader searches a sorted name pointer table.
                        mid = (lo+hi)//2
                        pos = mapped(u32(labels+4*mid), 1)
                        token = image[pos:pos+len(symbol)+1].split(b"\0", 1)[0]
                        if token == symbol and image[pos+len(symbol):pos+len(symbol)+1] == b"\0":
                            index = struct.unpack_from("<H", image, ordinals+2*mid)[0]
                            require(index < functions and any(u32(addresses+4*index) in section
                                                              for section in executable), problem)
                            break
                        if token < symbol:
                            lo = mid+1
                        else:
                            hi = mid
                    else:
                        raise Invalid(problem)
        if not dll or path.name == "UnityPlayer.dll":
            suffix = "_" if path.name == "UnityCrashHandler64.exe" else " ("
            version = ("ProductVersion\0" + engine + suffix).encode("utf-16-le")
            require(image.find(version) >= 0, f"Windows Unity engine mismatch in {path}")


def check_windows_paths(names):
    """Validate slash-separated file names before copying, staging or extracting."""
    root = {}
    for name in names:
        seen = root
        parts = name.split("/")
        unsafe = f"Unsafe Windows path {name!r}"
        conflict = f"Conflicting Windows path {name!r}"
        for i, part in enumerate(parts, 1):
            require(WINDOWS_COMPONENT.fullmatch(part) and not part.endswith((" ", "."))
                    and not WINDOWS_DEVICE.fullmatch(part.split(".")[0].rstrip()), unsafe)
            # Directories may repeat with identical spelling. Files must
            # never alias another file or a directory, in either order.
            key = part.lower()
            if i == len(parts):
                require(key not in seen, conflict)
                seen[key] = (part, None)
            else:
                spelling, seen = seen.setdefault(key, (part, {}))
                require(spelling == part and seen is not None, conflict)


def check_windows(base, engine):
    managed = player_data(base, WIN) / "Managed"
    files = [p for p in base.rglob("*") if p.is_file()]
    check_windows_paths(p.relative_to(base).as_posix() for p in files)
    actual = {p.relative_to(base).as_posix() for p in files
              if p.suffix.lower() in (".dll", ".exe") and p.parent != managed}
    missing, extra = WINDOWS_NATIVE - actual, actual - WINDOWS_NATIVE
    require(not missing, f"Missing Windows native files: {', '.join(sorted(missing))}")
    require(not extra, f"Unexpected Windows native files: {', '.join(sorted(extra))}")
    for name in sorted(WINDOWS_NATIVE):
        win64(base / name, engine)


def check_mac_languages(app, info, demo):
    with (ROOT / "Assets/Resources/Passenger.txt").open(encoding="utf-8-sig") as f:
        languages = f.readline().strip().split("|")[1:]
    table = (ROOT / "Assets/Editor/MacLanguages.txt").read_text(encoding="utf-8-sig").splitlines()
    rows = [line.split("|") for line in table]
    require(len(languages) == len(set(languages)) == 10 and languages[0] == "en"
            and all(len(row) == 2 and re.fullmatch("[A-Za-z-]+", row[0]) and row[1].strip() for row in rows)
            and [r[0] for r in rows] == languages, "Mac language source differs from passenger languages")
    resources = app / "Contents/Resources"
    require(info.get("CFBundleDevelopmentRegion") == "en" and info.get("CFBundleDisplayName") == GAME
            and info.get("LSHasLocalizedDisplayName") is True and info.get("CFBundleLocalizations") == languages
            and {p.name for p in resources.glob("*.lproj")} == {code + ".lproj" for code in languages},
            "Missing or unexpected Mac bundle languages or display name")
    require("NSMicrophoneUsageDescription" not in info if demo else info.get("NSMicrophoneUsageDescription") == rows[0][1],
            "Wrong microphone description for this Mac edition")
    for code, usage in rows:
        folder = resources / (code + ".lproj")
        path = folder / "InfoPlist.strings"
        text = f'"CFBundleDisplayName" = "{GAME}";\n"CFBundleName" = "{GAME}";\n'
        if not demo:
            text += f'"NSMicrophoneUsageDescription" = "{usage}";\n'
        require(folder.is_dir() and not folder.is_symlink() and set(folder.iterdir()) == {path}
                and path.is_file() and not path.is_symlink()
                and path.read_bytes() == b"\xff\xfe" + text.encode("utf-16-le"),
                f"Incorrect or missing Mac localization for {code}")


def mac_info(app, version):
    info = plistlib.loads(nonempty(app / "Contents/Info.plist").read_bytes())
    require(isinstance(info, dict) and info.get("CFBundleIdentifier") == "jp.shiosai.nextstation",
            "Unexpected Mac bundle identifier")
    require(info.get("CFBundleShortVersionString") == version, "Mac version does not match the project")
    require(info.get("CFBundleExecutable") == MAC_EXECUTABLE, "Unexpected Mac executable")
    return info


def check_mac_steam_exports(trie, text_size, path):
    """Follow dyld's compressed name edges within the Apple silicon slice."""
    def value(at, limit):
        # Sizes, child offsets and symbol addresses are unsigned LEB128.
        number = 0
        for shift in range(0, 64, 7):
            require(at < limit, problem)
            byte = trie[at]
            at += 1
            number |= (byte & 127) << shift
            if byte < 128:
                return number, at
        raise Invalid(problem)

    for symbol in STEAM_EXPORTS:
        problem = f"Missing Mac arm64 Steam export {symbol.decode()} in {path}"
        remaining, node = b"_" + symbol, 0
        while True:
            count, at = value(node, len(trie))
            end = at + count
            require(end <= len(trie), problem)
            if not remaining:
                flags, at = value(at, end)
                address, _ = value(at, end)
                # The pinned library exports regular functions in __TEXT.
                require(flags in (0, 4) and 0 < address < text_size, problem)
                break
            require(end < len(trie), problem)
            at = end+1
            for _ in range(trie[end]):
                stop = trie.find(b"\0", at)
                require(stop > at, problem)
                edge = trie[at:stop]
                child, at = value(stop+1, len(trie))
                if remaining.startswith(edge):
                    remaining, node = remaining[len(edge):], child
                    break
            else:
                raise Invalid(problem)


def check_mac_image(path):
    """Check the loadable arm64 slice without running lipo, codesign or the player."""
    problem = f"Invalid or incomplete Mac arm64 image in {path}"
    arm64 = 0x0100000C
    with nonempty(path).open("rb") as f, mmap.mmap(f.fileno(), 0, access=mmap.ACCESS_READ) as image:
        base, size = 0, len(image)
        # Universal binaries (currently the Steam plug-in) use big-endian
        # slice tables. Segment offsets below are relative to the slice.
        if image[:4] in (b"\xca\xfe\xba\xbe", b"\xca\xfe\xba\xbf"):
            entry = struct.Struct(">IIIII" if image[3] == 0xbe else ">IIQQII")
            require(size >= 8, problem)
            count = struct.unpack_from(">I", image, 4)[0]
            table = 8 + count * entry.size
            require(0 < count <= 64 and table <= size, problem)
            found = []
            for i in range(count):
                cpu, _, offset, length, *_ = entry.unpack_from(image, 8 + i * entry.size)
                require(table <= offset and length > 0 and offset + length <= size, problem)
                if cpu == arm64:
                    found.append((offset, length))
            require(len(found) == 1, problem)
            base, size = found[0]

        require(size >= 32, problem)
        magic, cpu, _, kind, count, length = struct.unpack_from("<6I", image, base)
        main = path.name == MAC_EXECUTABLE
        require(magic == 0xfeedfacf and cpu == arm64 and kind == (2 if main else 6)
                and 8 * count <= length <= size - 32, problem)
        cursor, end = base + 32, base + 32 + length
        text = link = identity = mac = False
        player_links = []
        exports, text_size = None, 0
        for _ in range(count):
            require(cursor + 8 <= end, problem)
            command, span = struct.unpack_from("<II", image, cursor)
            require(span >= 8 and span % 8 == 0 and cursor + span <= end, problem)
            if command == 0x19:  # LC_SEGMENT_64
                require(span >= 72, problem)
                name = image[cursor+8:cursor+24].rstrip(b"\0")
                start, length = struct.unpack_from("<QQ", image, cursor + 40)
                require(start + length <= size, problem)
                if name == b"__TEXT":
                    text = start == 0 and length >= end - base
                    text_size = length
                if name == b"__LINKEDIT":
                    link = start >= end - base and length > 0
            elif command in (0x80000022, 0x80000033) and path.name == "libsteam_api.dylib":
                # LC_DYLD_INFO_ONLY or LC_DYLD_EXPORTS_TRIE.
                field = 40 if command == 0x80000022 else 8
                require(span >= field+8 and exports is None, problem)
                start, length = struct.unpack_from("<II", image, cursor+field)
                require(0 < length and start+length <= size, problem)
                exports = image[base+start:base+start+length]
            elif command == 0x32:  # LC_BUILD_VERSION, PLATFORM_MACOS
                mac = span >= 24 and struct.unpack_from("<I", image, cursor + 8)[0] == 1
            elif main and command == 0x80000028:  # LC_MAIN
                identity = span >= 24 and 0 < struct.unpack_from("<Q", image, cursor + 8)[0] < size
            elif command == (0x0c if main else 0x0d):  # LC_LOAD_DYLIB or LC_ID_DYLIB
                require(span >= 24, problem)
                offset = struct.unpack_from("<I", image, cursor + 8)[0]
                require(24 <= offset < span, problem)
                install, terminator, _ = image[cursor+offset:cursor+span].partition(b"\0")
                require(install and terminator, problem)
                name = install.split(b"/")[-1]
                if main:
                    if name == b"UnityPlayer.dylib":
                        player_links.append(install)
                else:
                    # Burst embeds a generated temporary filename in its install name.
                    identity = name.endswith(b".bundle") if path.suffix == ".bundle" else name == path.name.encode()
            cursor += span
        require(cursor == end and text and link and mac and identity, problem)
        if main:
            # The launcher must find the shipped engine after the app moves
            # from the build machine to the customer's Steam library.
            require(player_links == [b"@executable_path/../Frameworks/UnityPlayer.dylib"],
                    f"Mac launcher must load the bundled UnityPlayer.dylib in {path}")
        if path.name == "libsteam_api.dylib":
            check_mac_steam_exports(exports or b"", text_size, path)


def check_mac_payload(app, version, engine):
    """Portable verification for a reviewed preview or an archived rollback."""
    info = mac_info(app, version)
    require(info.get("CFBundlePackageType") == "APPL" and
            str(info.get("CFBundleGetInfoString", "")).startswith(f"Unity Player version {engine} ("),
            "Mac app type or Unity engine mismatch")
    for relative in MAC_NATIVE:
        check_mac_image(app / "Contents" / relative)


def check_mac(app, commercial, version, demo=False):
    info = mac_info(app, version)
    check_mac_languages(app, info, demo)
    binary = nonempty(app / "Contents/MacOS" / info["CFBundleExecutable"])
    require(os.access(binary, os.X_OK), "Missing Mac executable bit")
    for relative in MAC_NATIVE:
        file = app / "Contents" / relative
        require("arm64" in run("/usr/bin/lipo", "-archs", nonempty(file)).decode().split(),
                f"Apple silicon support missing in {file}")
    run("/usr/bin/codesign", "--verify", "--deep", "--strict", app)
    if commercial:
        run("/usr/bin/codesign", "--verify", "--strict", "-R=anchor apple generic and "
            "certificate leaf[field.1.2.840.113635.100.6.1.13] exists", app)
        # The Steam overlay exceptions don't enable JIT for the Mono player.
        # Inspect the signed app rather than trusting the input plist.
        ent = plistlib.loads(run("/usr/bin/codesign", "--display", "--entitlements", "-", "--xml", app))
        require(isinstance(ent, dict), "Invalid Mac app entitlements")
        require(not ent.get("com.apple.security.app-sandbox") and not ent.get("com.apple.security.get-task-allow"),
                "Steam requires a non-sandboxed distribution build")
        for key in ("cs.allow-jit", "cs.allow-dyld-environment-variables", "cs.disable-library-validation",
                    "device.audio-input"):
            name = "com.apple.security." + key
            require(ent.get(name) is True, f"Missing or disabled Mac entitlement {name} on {app}")
        run("/usr/bin/xcrun", "stapler", "validate", app)
        run("/usr/sbin/spctl", "--assess", "--type", "execute", app)


SHARED_ASSETS = ("globalgamemanagers.assets", "sharedassets0.assets", "resources.assets")


def check_shared_assets(players):
    """Compare verified manifests for the pinned desktop content layout."""
    seen = {}
    for label, platform, files in players:
        base = player_data(Path("content") / platform, platform)
        for asset in SHARED_ASSETS:
            # Serialized headers and object data vary by target. The three
            # streamed texture payloads are identical across desktop targets.
            for name, scope in ((asset, platform), (asset + ".resS", "desktop")):
                key = (base / name).as_posix()
                digest = files.get(key)
                require(digest_field(digest), f"Missing shared asset digest for {label} {key}")
                prior, expected = seen.setdefault((scope, name), (label, digest))
                require(expected == digest,
                        f"Different shared asset {name} in {prior} and {label}. Rebuild from the same inputs.")


def check_unity_files(data, platform, engine):
    """Pinned Unity 6000.7 Mono, one scene, serialized file format 26."""
    target = 19 if platform == WIN else 2
    identity = engine + b"\0" + struct.pack("<I", target)
    for name in ("globalgamemanagers", "level0", "Resources/unity default resources",
                 "Resources/unity_builtin_extra", *SHARED_ASSETS):
        path = nonempty(data / name)
        with path.open("rb") as f:
            header = f.read(100)
            require(len(header) >= 64 and struct.unpack_from(">I", header, 8)[0] == 26
                    and struct.unpack_from(">Q", header, 24)[0] == os.fstat(f.fileno()).st_size,
                    f"Incomplete or unexpected Unity serialized file {path}")
            # The editor supplies unity default resources with its own build
            # target and engine stamp, even when the game is cross-compiled.
            if name != "Resources/unity default resources":
                require(header[48:].startswith(identity), f"Unexpected Unity version or build target in {path}")
            if path.suffix != ".assets":
                continue
            sidecar = nonempty(data / (name + ".resS"))
            size = sidecar.stat().st_size
            # Each StreamingInfo ends with uint64 offset, uint32 byte count
            # and a length-prefixed file name. Never open a path from the file.
            label = sidecar.name.encode("ascii")
            marker = struct.pack("<I", len(label)) + label
            spans = []
            with mmap.mmap(f.fileno(), 0, access=mmap.ACCESS_READ) as raw:
                pos = raw.find(marker, 48)
                while pos >= 0:
                    spans.append(struct.unpack_from("<QI", raw, pos - 12))
                    pos = raw.find(marker, pos + len(marker))
            # This build packs its texture blocks consecutively, padding each
            # to 16 bytes. Derive the expected size from this particular build.
            end = 0
            for offset, length in sorted(spans):
                require(offset == end and 0 < length <= size - offset, f"Invalid Unity stream range in {sidecar}")
                end = (offset + length + 15) & ~15
            require(end == size, f"Unity stream size differs from asset references in {sidecar}")


def check_assemblies(data, platform):
    index = json.loads(nonempty(data / "ScriptingAssemblies.json").read_text(encoding="utf-8"))
    names = index.get("names") if isinstance(index, dict) else None
    require(isinstance(names, list) and all(isinstance(n, str) for n in names)
            and "Shiosai.dll" in names and not any(n.lower().startswith("shiosai.") and n != "Shiosai.dll" for n in names),
            f"Unexpected Shiosai test or lab assembly registered for {platform}")
    types = index.get("types")
    require(isinstance(types, list) and len(types) == len(names) == len({n.casefold() for n in names}),
            f"Invalid {platform} Unity assembly index")
    registered = set(names)
    required = {"UnityEngine.CoreModule.dll", "Unity.Cinemachine.dll", "Mirror.dll",
                "FizzySteamworks.dll", STEAM_BINDING}
    require(required <= registered, f"Unregistered {platform} dependencies: {', '.join(sorted(required - registered))}")
    managed = set()
    for path in (data / "Managed").iterdir():
        require(path.is_file() and path.suffix.lower() == ".dll" and path.stat().st_size,
                f"Empty or unexpected file in {platform} managed assemblies: {path.name}")
        managed.add(path.name)
    # Mono framework libraries are loaded without a Unity registration.
    missing = (registered | {"mscorlib.dll", "System.dll", "System.Core.dll", "netstandard.dll"}) - managed
    require(not missing, f"Missing {platform} managed assemblies: {', '.join(sorted(missing))}")
    check_steam_binding(data / "Managed" / STEAM_BINDING, platform)
    init = json.loads(nonempty(data / "RuntimeInitializeOnLoads.json").read_text(encoding="utf-8"))
    methods = init.get("root") if isinstance(init, dict) else None
    require(isinstance(methods, list) and methods and all(
            isinstance(m, dict) and f"{m.get('assemblyName')}.dll" in registered and
            all(isinstance(m.get(k), str) and m[k] for k in ("className", "methodName")) for m in methods),
            f"Missing or unregistered {platform} runtime initialization methods")
    require(any((m["assemblyName"], m.get("nameSpace"), m["className"], m["methodName"]) ==
                ("Shiosai", "Mirror", "GeneratedNetworkCode", "InitReadWriters") for m in methods),
            f"Missing {platform} Mirror startup registration")


# These Mono assemblies implement the same gameplay, messages and transports
# on both desktop targets. Steamworks.NET and the Unity modules have native
# platform conditionals and deliberately do not belong to this set.
LOCAL_TRANSPORT = ("Mirror.Transports.dll", "kcp2k.dll")
SHARED_MANAGED = ("Shiosai.dll", "Mirror.dll", "FizzySteamworks.dll") + LOCAL_TRANSPORT
STEAM_BINDING = "com.rlabrecque.steamworks.net.dll"


def managed_image(path):
    """Read the pinned Unity Mono PE32 method bodies and metadata without loading code."""
    raw = nonempty(path).read_bytes()
    problem = f"Invalid Steamworks.NET assembly {path}" if path.name == STEAM_BINDING else f"Invalid shared Mono assembly {path}"
    try:
        def word(pos):
            return struct.unpack_from("<I", raw, pos)[0]

        pe = word(60)
        opt = pe + 24
        # PE32 CLI header and metadata both live in the first (.text) section.
        require(raw[:2] == b"MZ" and raw[pe:pe+6] == b"PE\0\0L\x01" and
                raw[opt:opt+2] == b"\x0b\x01" and word(opt+92) >= 15, problem)
        text = opt + struct.unpack_from("<H", raw, pe+20)[0]
        count = struct.unpack_from("<H", raw, pe+6)[0]
        require(1 <= count <= 96 and raw[text:text+8] == b".text\0\0\0", problem)
        # A short copy may contain intact IL but only part of the resources
        # or relocations. Every declared on-disk section needs to be present.
        table_end = text + 40*count
        end = table_end
        for section in range(text, table_end, 40):
            length, offset = struct.unpack_from("<II", raw, section+16)
            if length:
                require(end <= offset <= len(raw)-length, problem)
                end = offset + length
        rva, size, start = struct.unpack_from("<III", raw, text+12)
        cli = start + word(opt+96+14*8) - rva
        require(text+40 <= start <= cli <= start+size-72 and start+size <= len(raw)
                and word(cli) == 72 and word(cli+16) & 1, problem)
        meta = start + word(cli+8) - rva
        end = meta + word(cli+12)
        require(cli+72 <= meta <= end-20 and end <= start+size and raw[meta:meta+4] == b"BSJB", problem)
        flags = meta + 16 + word(meta+12)
        require(flags+4 <= end and struct.unpack_from("<H", raw, flags+2)[0] == 5, problem)
        cursor = flags + 4
        streams = {}
        for _ in range(5):
            at, length = struct.unpack_from("<II", raw, cursor)
            name = cursor+8
            stop = raw.find(b"\0", name, min(name+32, end))
            require(stop >= name, problem)
            cursor = (stop+4) & ~3
            streams[raw[name:stop]] = (meta+at, meta+at+length)
        require(set(streams) == {b"#~", b"#Strings", b"#US", b"#GUID", b"#Blob"}, problem)
        for lo, hi in sorted(streams.values()):
            require(cursor <= lo <= hi <= end, problem)
            cursor = hi
        lo, hi = streams[b"#Strings"]
        require(b"\0" + path.name.encode("ascii") + b"\0" in raw[lo:hi], problem)
        lo, hi = streams[b"#GUID"]
        require(hi-lo == 16, problem)
        return raw, start, end, streams
    except struct.error as exc:
        raise Invalid(problem) from exc


def managed_payload(path):
    # Ignore the PE timestamp, module version GUID and trailing debug/PDB
    # records. Keep executable IL, signatures, constants and user strings.
    raw, start, end, streams = managed_image(path)
    lo, hi = streams[b"#GUID"]
    return raw[start:lo] + raw[hi:end]


def metadata_layout(tables, problem):
    # ECMA-335 II.24.2.6. The heap flags and row counts determine the
    # widths of indexes in the compressed metadata tables.
    require(len(tables) >= 24, problem)
    heaps = tables[6]
    mask = struct.unpack_from("<Q", tables, 8)[0]
    rows = [0] * 64
    cursor = 24
    for i in range(64):
        if mask & (1 << i):
            require(cursor + 4 <= len(tables), problem)
            rows[i] = struct.unpack_from("<I", tables, cursor)[0]
            cursor += 4

    def width(bits, *indexes):
        return 4 if max(rows[i] for i in indexes) >= 1 << (16 - bits) else 2

    s, guid, blob = (4 if heaps & flag else 2 for flag in (1, 2, 4))
    idx = [width(0, i) for i in range(64)]
    type_ref = width(2, 2, 1, 27)
    has_attr = width(5, 6, 4, 1, 2, 8, 9, 10, 0, 14, 23, 20, 17, 26, 27, 32, 35, 38, 39, 40, 42, 44, 43)
    # ECMA-335 II.22, physical table order 0x00..0x1c through ImplMap.
    sizes = (
        2+s+3*guid, width(2, 0, 26, 35, 1)+2*s, 4+2*s+type_ref+idx[4]+idx[6],
        idx[4], 2+s+blob, idx[6], 8+s+blob+idx[8], idx[8], 4+s, idx[2]+type_ref,
        width(3, 2, 1, 26, 6, 27)+s+blob, 2+width(2, 4, 8, 23)+blob, has_attr+width(3, 6, 10)+blob,
        width(1, 4, 8)+blob, 2+width(2, 2, 6, 32)+blob, 6+idx[2], 4+idx[4], blob,
        idx[2]+idx[20], idx[20], 2+s+type_ref, idx[2]+idx[23], idx[23], 2+s+blob,
        2+idx[6]+width(1, 20, 23), idx[2]+2*width(1, 6, 10),
        s, blob, 2+width(1, 4, 6)+s+idx[26])
    offsets = []
    for count, size in zip(rows, sizes):
        offsets.append(cursor)
        cursor += count * size
    require(cursor <= len(tables), problem)
    return rows, offsets, sizes, s, blob, idx


def check_steam_binding(path, platform):
    """Resolve Steamworks.NET's startup and shared ride imports to the native module."""
    expected = b"steam_api64" if platform == WIN else b"steam_api"
    problem = f"Invalid {platform} Steamworks.NET binding in {path}. Expected {expected.decode()} for Steam startup and rides."
    raw, _, _, streams = managed_image(path)
    tables = raw[slice(*streams[b"#~"])]
    strings = raw[slice(*streams[b"#Strings"])]
    rows, offsets, sizes, s, _, idx = metadata_layout(tables, problem)
    modules, mapping, stride = offsets[26], offsets[28], sizes[28]
    member = stride - 2 - s - idx[26]
    require(rows[26] and rows[28], problem)

    def read(pos, size):
        return int.from_bytes(tables[pos:pos+size], "little")

    # Searching the file for the expected DLL name can match a constant or
    # unrelated module. Check each required ImplMap row, not just initialization.
    required = set(STEAM_EXPORTS)
    seen = set()
    for i in range(rows[28]):
        at = mapping + i * stride + 2
        start = read(at + member, s)
        stop = strings.find(b"\0", start)
        require(stop > start, problem)
        symbol = strings[start:stop]
        if symbol not in required:
            continue
        method = read(at, member)
        module = read(at + member + s, idx[26])
        require(symbol not in seen and method & 1 and 1 <= method >> 1 <= rows[6] and 1 <= module <= rows[26],
                problem)
        name = read(modules + (module - 1) * s, s)
        require(strings.startswith(expected + b"\0", name), f"{problem} Check {symbol.decode()}.")
        seen.add(symbol)
    require(seen == required, f"{problem} Missing {', '.join(s.decode() for s in sorted(required - seen))}")


def check_playtest_entitlement(code, streams, platform, playtest):
    """Verify the compiled game references SteamApps.BIsSubscribed only for Playtest."""
    problem = f"{platform} Shiosai.dll SteamApps.BIsSubscribed reference must match NSJ_STEAM_PLAYTEST"
    tables = code[slice(*streams[b"#~"])]
    strings = code[slice(*streams[b"#Strings"])]
    rows, offsets, sizes, s, blob, _ = metadata_layout(tables, problem)

    def named(at, value):
        return strings.startswith(value + b"\0", int.from_bytes(tables[at:at+s], "little"))

    # Follow MemberRef (10) to its TypeRef (1). An SDK wrapper, unrelated
    # method, debug string or unused name in the heap does not qualify.
    owner_size = sizes[10] - s - blob
    found = False
    for i in range(rows[10]):
        at = offsets[10] + i * sizes[10]
        if not named(at + owner_size, b"BIsSubscribed"):
            continue
        owner = int.from_bytes(tables[at:at + owner_size], "little")
        if owner & 7 != 1 or not 1 <= owner >> 3 <= rows[1]:
            continue
        name = offsets[1] + (owner >> 3) * sizes[1] - 2*s
        if named(name, b"SteamApps") and named(name+s, b"Steamworks"):
            found = True
            break
    require(found == playtest, problem)


def managed_modules(data):
    """Validate each player independently, including Windows-only and portable QA."""
    directory = data / "Managed"
    return {name: managed_payload(directory / name) for name in SHARED_MANAGED
            if name not in LOCAL_TRANSPORT or (directory / name).exists()}


def check_paired_players(content, modules=None):
    if modules is None:
        modules = {p: managed_modules(player_data(content / p, p)) for p in (WIN, MAC)}
    windows, mac = modules[WIN], modules[MAC]
    for name in SHARED_MANAGED:
        # KCP is compiled out of Steam and demo launch paths. Allow stripping
        # on both sides. Full local QA always requires it in check_edition.
        require((name in windows) == (name in mac), f"Missing or empty shared transport {name} in one desktop player")
        require(windows.get(name) == mac.get(name),
                f"Windows and macOS have different {name} gameplay or network code. Rebuild both targets together.")


def font_characters(font, name):
    """Read the exact TrueType subset produced by Tools/fonts.py without OS fallback."""
    def valid(condition):
        require(condition, f"Invalid or unsupported {name} font. Rebuild with Tools/fonts.py.")

    def word(data, offset):
        return struct.unpack_from(">H", data, offset)[0]

    try:
        valid(font[:4] == b"\x00\x01\x00\x00")
        tables = {}
        for i in range(word(font, 4)):
            tag, _, start, size = struct.unpack_from(">4sIII", font, 12 + 16*i)
            valid(start + size <= len(font) and tag not in tables)
            tables[tag] = font[start:start+size]

        # FontBuilder shares one BMP format-4 subtable between Unicode and
        # Windows. Refuse a new layout until both maps have been reviewed.
        cmap = tables[b"cmap"]
        valid(struct.unpack_from(">4H", cmap) == (0, 2, 0, 3))
        offset = struct.unpack_from(">I", cmap, 8)[0]
        valid(offset >= 20 and struct.unpack_from(">2HI", cmap, 12) == (3, 1, offset))
        sub = cmap[offset:]
        valid(word(sub, 0) == 4 and word(sub, 2) == len(sub))
        n = word(sub, 6) // 2
        valid(n and word(sub, 6) == 2*n and 16 + 8*n <= len(sub) and word(sub, 12 + 2*n) == 0xffff)
        # A mapping to glyph zero (.notdef) or an empty outline provides no
        # visible character. Ignore blank spacing glyphs when checking text.
        total = word(tables[b"maxp"], 4)
        mode = word(tables[b"head"], 50)
        valid(mode in (0, 1))
        loca = struct.unpack(">" + str(total+1) + ("I" if mode else "H"), tables[b"loca"])
        if not mode:
            loca = [v*2 for v in loca]
        glyf = tables[b"glyf"]
        result = set()
        previous = -1
        for i in range(n):
            end = word(sub, 14 + 2*i)
            start = word(sub, 16 + 2*n + 2*i)
            delta = word(sub, 16 + 4*n + 2*i)
            field = 16 + 6*n + 2*i
            distance = word(sub, field)
            valid(previous < start <= end)
            valid(not distance or (distance % 2 == 0 and field + distance >= 16 + 8*n))
            previous = end
            for cp in range(start, end+1):
                value = word(sub, field + distance + 2*(cp-start)) if distance else cp
                if distance and not value:
                    continue
                glyph = (value + delta) & 0xffff
                valid(glyph < total)
                start_byte, end_byte = loca[glyph:glyph+2]
                valid(start_byte <= end_byte <= len(glyf))
                if glyph and end_byte >= start_byte+10 and word(glyf, start_byte):
                    result.add(chr(cp))
        return result
    except (KeyError, struct.error) as error:
        raise Invalid(f"Missing or truncated TrueType data in {name}") from error


def check_preview_photos(index, assets, path):
    # The 0.7.7 fourth page is drawn in code. Check both Resources.Load
    # keys and the actual Texture2D headers in our pinned Unity 6000.7 format.
    for name in (b"Local", b"Crossing", b"Rapid", b"Together"):
        key = b"journey11/" + name.lower()
        marker = struct.pack("<I", len(name)) + name
        count = 0 if name == b"Together" else 1
        require(index.count(struct.pack("<I", len(key)) + key) == count and assets.count(marker) == count,
                f"Unexpected preview photo inventory for {key.decode()} in {path}")
        if count:
            # Four-byte aligned name, four bytes of texture flags, width/height.
            size = assets.index(marker) + ((len(marker) + 3) & ~3) + 4
            require(assets[size:size+8] == struct.pack("<II", 1920, 1080),
                    f"Expected 1920x1080 preview photo {key.decode()} in {path}")


def check_player_fonts(path, packaged=False, *, preview_index=None):
    # In these Unity 6000.7 players the four names occupy 16 bytes. TextAsset
    # data follows immediately, dynamic Font data follows 64 bytes later.
    raw = path.read_bytes()
    if preview_index is not None:
        check_preview_photos(preview_index, raw, path)

    def asset(name):
        stem = Path(name).stem.encode("ascii")
        marker = struct.pack("<I", len(stem)) + stem
        pos = raw.find(marker)
        require(pos >= 0 and raw.find(marker, pos+1) < 0, f"Missing or duplicate {name} in {path}")
        at = pos + (80 if name.endswith(".ttf") else 16)
        require(at+4 <= len(raw), f"Missing size of {name} in {path}")
        size = struct.unpack_from("<I", raw, at)[0]
        content = raw[at+4:at+4+size]
        require(size and len(content) == size, f"Incomplete {name} in {path}")
        if not packaged:
            require(content == (ROOT / "Assets/Resources" / name).read_bytes(), f"Outdated {name} in {path}")
        return content

    text = set("".join(LANGUAGE_LABELS).replace(" ", ""))
    for name in ("Passenger.txt", "Tokyo1980.txt"):
        table = asset(name).decode("utf-8-sig")
        require(table.strip(), f"Empty {name} in {path}")
        text.update(c for c in table if not c.isspace())
    for name in ("Shiosai550.ttf", "Shiosai800.ttf"):
        missing = sorted(text - font_characters(asset(name), name))
        require(not missing, f"{name} missing glyphs {''.join(missing)} in {path}. Regenerate fonts and rebuild.")


def player_identity(data, platform, version, *, packaged=False):
    require((data / "app.info").read_text(encoding="utf-8").splitlines() == list(PREFS_PRODUCT),
            f"Unexpected {platform} product or company")
    # A consistency check for the pinned Unity 6000.7 Mono serialization. The
    # header contains the engine string and BuildTarget. The PlayerSettings
    # version is a length-prefixed UTF-8 string near the product name.
    with nonempty(data / "globalgamemanagers").open("rb") as game:
        header = game.read(4096)
    # A package remains verifiable independently of the current checkout.
    engine = header[48:80].partition(b"\0")[0] if packaged else project_field("ProjectVersion.txt", "m_EditorVersion").encode()
    require(engine, f"Missing Unity version for {platform}")
    check_unity_files(data, platform, engine)
    # app.info is a separate file. The serialized company and product must
    # also identify the same PlayerPrefs domain across installs and editions.
    names = b"".join(struct.pack("<I", len(s)) + s + bytes(-len(s) % 4)
                     for s in (name.encode("utf-8") for name in PREFS_PRODUCT))
    require(header.count(names) == 1, f"Unexpected {platform} serialized company or product in globalgamemanagers")
    tag = version.encode()
    require(struct.pack("<I", len(tag)) + tag in header, f"{platform} version does not match {version}")
    check_assemblies(data, platform)
    index = (data / "globalgamemanagers").read_bytes() if player_version(version) >= (0, 7, 7) else None
    check_player_fonts(data / "resources.assets", packaged, preview_index=index)
    return engine.decode("ascii")


def player_data(base, platform):
    return base / (GAME + ("_Data" if platform == WIN else ".app/Contents/Resources/Data"))


def check_receipt(data, platform, app_id, records, version, engine, playtest):
    path = records / receipt_name(platform, playtest)
    receipt = json.loads(path.read_text(encoding="utf-8-sig"))
    expected = {"appId": app_id, "platform": platform, "version": version, "unity": engine,
                "assemblySha256": checksum(data / "Managed/Shiosai.dll")}
    if playtest:
        expected["playtest"] = True
    require(receipt == expected and (not playtest or receipt["playtest"] is True),
            f"Commercial {platform} build receipt mismatch. Rebuild from this checkout.")


def validate_player(base, platform, app_id, records, version, demo=False, playtest=False):
    expected = {p.name for p in (ROOT / "Licenses").iterdir() if p.is_file() and not p.name.startswith(".")}
    licenses = base / "Licenses"
    require(licenses.is_dir() and {p.name for p in licenses.iterdir()} == expected, "Unexpected license directory contents")
    for name in expected:
        require(checksum(nonempty(licenses / name)) == checksum(ROOT / "Licenses" / name), f"Outdated license {name}")
    guide = nonempty(base / guide_name(demo, playtest))
    data = player_data(base, platform)
    engine = player_identity(data, platform, version)
    if platform == WIN:
        check_windows(base, engine)
    boot = (data / "boot.config").read_text()
    require(not re.search(r"^\s*(?:wait-for-native-debugger|player-connection-debug|player-connection-enable|"
                          r"wait-for-managed-debugger|connect-to-profiler)\s*=\s*(?:[1-9]|true)", boot, re.M | re.I),
            "Unexpected player debugger or development connection")
    check_edition(data, platform, app_id, demo, playtest, version)
    if app_id:
        check_receipt(data, platform, app_id, records, version, engine, playtest)
    require(checksum(guide) == checksum(ROOT / "Docs" / guide.name), "Outdated player guide")
    check_guide(guide, version, demo, playtest)
    if platform == MAC:
        check_mac(base / (GAME + ".app"), bool(app_id), version, demo=demo)


def check_save_keys(strings, platform, demo, playtest):
    # For these short ASCII literals, the CLI #US record has a one-byte
    # length, UTF-16LE contents and a zero flag. A substring is insufficient:
    # OtemachiDemoTokyoJournal1 can survive even if TokyoJournal1 was renamed.
    keys = ["Stamps", "Journeys", "TokyoJournal1", "TokyoJournal1."]
    if demo:
        keys.append("OtemachiDemo")
    else:
        keys.extend(("shiosai-passport-v1.bin", "tokyo-journal-v1.txt"))
        if playtest:
            keys.extend(("SteamPlaytest.", "SteamPlaytest.Guest."))
        else:
            keys.extend(("Steam.", "SteamTest.", "OtemachiDemoStamps", "OtemachiDemoTokyoJournal1"))
    for key in keys:
        text = key.encode("utf-16-le")
        require(bytes([len(text)+1]) + text + b"\0" in strings,
                f"Missing {platform} save key {key} in Shiosai.dll. Check compatibility before changing profiles.")


def check_edition(data, platform, app_id, demo, playtest, version):
    require(not playtest or (app_id and not demo), "Playtest requires a separate Steam player")
    marker = data / "StreamingAssets/nsj-steam.txt"
    if marker.parent.exists():
        require(set(marker.parent.iterdir()) == ({marker} if app_id else set()),
                f"Unexpected {platform} StreamingAssets contents or Steam identity")
    # Starting with 0.7.5 the full game also reads the demo's PlayerPrefs.
    # Use the verified player version, never the checkout's version, for rollback.
    modules = managed_modules(data)
    code, _, _, streams = managed_image(data / "Managed/Shiosai.dll")
    can_import = player_version(version) >= (0, 7, 5)
    require((DEMO_PREFIX in code) == (not playtest if can_import else demo),
            f"{platform} NSJ_OTEMACHI_DEMO save prefix mismatch for {version}")
    require((DEMO_MARKER in code) == (demo and can_import),
            f"{platform} NSJ_OTEMACHI_DEMO journal marker mismatch for {version}")
    require((PLAYTEST_PREFIX in code) == playtest, f"{platform} NSJ_STEAM_PLAYTEST mismatch")
    runtime_marker = "nsj-steam.txt".encode("utf-16-le")
    local_markers = [flag.encode("utf-16-le") for flag in ("-nsj-host", "-nsj-client", "-nsj-tokyo")]
    study_markers = [flag.encode("utf-16-le") for flag in ("-nsj-otemachi-solo", "-nsj-otemachi-pair")]
    require(all((flag in code) == playtest for flag in study_markers),
            f"{platform} NSJ_STEAM_PLAYTEST study switches mismatch")
    runtime_steam_check = runtime_marker in code
    local_flags = [flag in code for flag in local_markers]
    require("-nsj-lab".encode("utf-16-le") not in code, "Network lab driver in player")
    require(not (app_id or demo) or "-nsj-retry-file".encode("utf-16-le") not in code,
            "Unexpected local transport retry switch")
    if app_id:
        require(nonempty(marker).read_bytes() == app_id.encode("ascii"), f"{platform} Steam App ID mismatch")
        # SteamRides.InitNetwork returns before SteamAPI.Init in both demos.
        # The Steam demo's release identity is in StreamingAssets and its build receipt.
        require(runtime_steam_check == (not demo) and not any(local_flags),
                f"{platform} must match the NSJ_STEAM_RELEASE edition and have no local transport flags")
    else:
        require(not runtime_steam_check and (not any(local_flags) if demo else all(local_flags)),
                "Expected an offline demo or a full local QA build with the matching transport flags")
        if not demo:
            registered = json.loads((data / "ScriptingAssemblies.json").read_text(encoding="utf-8"))["names"]
            require(set(LOCAL_TRANSPORT).issubset(registered),
                    f"Missing {platform} local multiplayer transport registration")
    # Keep rejecting forbidden literals anywhere in the file. A required
    # marker must also occur in the loaded IL or metadata, not just a trailer.
    require(all(tag not in code or tag in modules["Shiosai.dll"]
                for tag in (DEMO_PREFIX, DEMO_MARKER, PLAYTEST_PREFIX, runtime_marker, *local_markers, *study_markers)),
            f"{platform} edition marker outside managed gameplay payload")
    if can_import:
        check_save_keys(code[slice(*streams[b"#US"])], platform, demo, playtest)
    check_playtest_entitlement(code, streams, platform, playtest)
    return modules


def check_upload_ids(app, depots, full_app=None, demo_app=None):
    """Synthetic IDs may appear in offline previews only, including linked products."""
    for value in (app, *depots.values(), full_app, demo_app):
        if value is not None:
            require(number(value) not in REHEARSAL_IDS,
                    "Cannot prepare an upload with a rehearsal ID. Use assigned App and Depot IDs.")


def steam_scripts(folder, app_id, depots, version, upload=False, demo=False, playtest=False):
    """Generate SteamPipe VDFs only. Each depot maps one complete OS-specific tree."""
    if upload:
        check_upload_ids(app_id, depots)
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
    "Desc" "{GAME}{' Playtest' if playtest else ' Demo' if demo else ''} {version}"
    "Preview" "{int(mode == 'preview')}"
    "ContentRoot" "../content"
    "BuildOutput" "../output"
    "Depots"
    {{
{os.linesep.join(mappings)}
    }}
}}
''', encoding="utf-8")


def archive_name(platform, demo, playtest=False):
    prefix = "Next-Station-Japan-" + ("Playtest-" if playtest else "Demo-" if demo else "")
    return prefix + ("Windows-x64" if platform == WIN else "macOS") + ".zip"


def qa_launcher(platform):
    # Generate these from constants only, never from the player or a user-supplied
    # path. Finder and Explorer may start the script in an unrelated directory.
    if platform == MAC:
        text = ('#!/bin/sh\nset -eu\nCDPATH=\ncd -- "$(/usr/bin/dirname "$0")"\n'
                f'exec /usr/bin/open -n "./{GAME}.app" --args -noaudio -nsj-offline\n')
        return "macOS/Start-silent.command", text.encode("ascii"), 0o755
    require(platform == WIN, "Unexpected launcher platform")
    text = ('@echo off\r\nsetlocal DisableDelayedExpansion\r\n'
            f'start "" /D "%~dp0." "%~dp0{GAME}.exe" -noaudio -nsj-offline\r\n')
    return "Windows/Start-silent.cmd", text.encode("ascii"), 0o644


def check_qa_launcher(z, platform):
    name, script, mode = qa_launcher(platform)
    launchers = [entry for entry in z.infolist()
                 if entry.filename.lower().rstrip(" .").endswith((".command", ".cmd"))]
    require(len(launchers) == 1 and launchers[0].filename == name,
            f"Missing or unexpected QA launcher for {platform}")
    entry = launchers[0]
    require(entry.create_system == 3 and (entry.external_attr >> 16) == (stat.S_IFREG | mode)
            and entry.file_size == len(script) and z.read(entry) == script,
            f"QA launcher content or permissions changed for {platform}")


def archive(folder, platform, demo=False, playtest=False, *, qa=False):
    root = folder / "content"
    path = folder / archive_name(platform, demo, playtest)
    if platform == MAC:
        run("/usr/bin/ditto", "-c", "-k", "--sequesterRsrc", "--keepParent", root / platform, path)
    else:
        with zipfile.ZipFile(path, "w", compression=zipfile.ZIP_DEFLATED) as z:
            for entry in sorted((root / platform).rglob("*")):
                if entry.is_file():
                    z.write(entry, entry.relative_to(root).as_posix())
    if qa:
        # Keep scripts out of the source, app bundle and staged depot trees.
        name, script, mode = qa_launcher(platform)
        entry = zipfile.ZipInfo(name)
        entry.create_system = 3
        entry.external_attr = (stat.S_IFREG | mode) << 16
        with zipfile.ZipFile(path, "a") as z:
            z.writestr(entry, script)


def check_archive(path, platform, files, qa):
    """Compare the ZIP against the independently verified depot without extracting it."""
    root = path.parent / "content"
    expected = {name.removeprefix("content/"): digest for name, digest in files.items()
                if name.startswith(f"content/{platform}/")}
    directories = {platform} | {p.relative_to(root).as_posix()
                                for p in (root / platform).rglob("*") if p.is_dir()}
    # ditto stores resource forks and extended attributes as AppleDouble
    # sidecars. Allow these only for paths that belong to this Mac depot.
    sidecars = set()
    if platform == MAC:
        for name in directories | expected.keys():
            prefix, _, leaf = name.rpartition("/")
            sidecars.add(f"__MACOSX/{prefix}/._{leaf}" if prefix else f"__MACOSX/._{leaf}")
        directories |= {"__MACOSX"} | {"__MACOSX/" + name for name in directories}
    seen = set()
    with zipfile.ZipFile(path) as z:
        if qa:
            check_qa_launcher(z, platform)
        for entry in z.infolist():
            name = entry.filename
            mode = entry.external_attr >> 16
            require(name == entry.orig_filename and name not in seen and not entry.flag_bits & 1
                    and stat.S_IFMT(mode) in (0, stat.S_IFDIR if entry.is_dir() else stat.S_IFREG),
                    f"Duplicate, linked or invalid ZIP entry {name}")
            seen.add(name)
            if entry.is_dir():
                require(name[:-1] in directories and not entry.file_size, f"Unexpected ZIP directory {name}")
                with z.open(entry) as f:
                    f.read(1)  # Also require a matching local header and valid CRC.
            elif name in sidecars:
                with z.open(entry) as f:
                    require(f.read(8) == b"\x00\x05\x16\x07\x00\x02\x00\x00", f"Invalid AppleDouble entry {name}")
                    stream_checksum(f)  # Finish the CRC check, including the metadata.
            elif qa and name == qa_launcher(platform)[0]:
                continue
            else:
                require(name in expected, f"Unexpected ZIP file {name}")
                source = root / name
                require(entry.file_size == source.stat().st_size, f"ZIP size differs from depot for {name}")
                if platform == MAC:
                    if os.name == "posix":
                        require(mode & 0o111 == source.stat().st_mode & 0o111,
                                f"ZIP executable bits differ from depot for {name}")
                    if name == f"macOS/{GAME}.app/Contents/MacOS/{MAC_EXECUTABLE}":
                        require(mode & stat.S_IXUSR, "Mac player lost execute permission")
                with z.open(entry) as f:
                    require(stream_checksum(f) == expected[name], f"ZIP data differs from depot for {name}")
    missing = expected.keys() - seen
    require(not missing, f"Missing {platform} ZIP file {min(missing, default='')}")


def hashes(folder):
    return {p.relative_to(folder).as_posix(): checksum(p)
            for name in ("content", "scripts") for p in sorted((folder / name).rglob("*")) if p.is_file()}


def player_hashes(base):
    """Hash the retained player, excluding Unity's backup tree and Finder metadata."""
    require(base.is_dir() and not base.is_symlink(), f"Missing or linked player {base}")
    files = {}
    for item in base.iterdir():
        if item.name in {PLAYER_BACKUP, ".DS_Store"}:
            continue
        require(not item.is_symlink(), f"Unexpected player link {item}")
        for path in item.rglob("*") if item.is_dir() else [item]:
            if path.name == ".DS_Store":
                continue
            require(not path.is_symlink() and (path.is_dir() or path.is_file()), f"Invalid player file {path}")
            if path.is_file():
                files[path.relative_to(base).as_posix()] = checksum(path)
    require(files, f"Empty player {base}")
    return files


def depot_hashes(files, platform):
    prefix = f"content/{platform}/"
    return {k[len(prefix):]: v for k, v in files.items() if k.startswith(prefix) and not k.endswith("/.DS_Store")}


def check_retained_player(builds, platform, files):
    # The Unity receipt binds Shiosai.dll only. An internally consistent ZIP
    # and manifest can still have stale textures, native files or assemblies.
    built = player_hashes(builds / platform)
    staged = depot_hashes(files, platform)
    if staged != built:
        changed = sorted(k for k in built.keys() | staged.keys() if built.get(k) != staged.get(k))
        raise Invalid(f"Depot differs from retained {platform} player: " + ", ".join(changed[:5]))


def check_demo_ids(full_app, demo_app, depots):
    require(number(full_app) != number(demo_app), "Use a distinct App ID for the Steam demo")
    require(full_app not in depots.values(), "Do not use the full game App ID as a demo Depot ID")


def check_playtest_ids(full_app, app, demo_app, depots):
    ids = [number(full_app), number(app)]
    if demo_app is not None:
        ids.append(number(demo_app))
    require(len(ids) == len(set(ids)), "Use distinct App IDs for the full game, demo and Steam Playtest")
    require(set(ids).isdisjoint(depots.values()), "Do not use any App ID as a Playtest Depot ID")


def check_exported_ids(edition, app, depots):
    """Catch cross-product or swapped OS settings before a preview can approve them.

    Compare only within each ID type. Depot variables can be shell-local, so
    CLI values still suffice when the publisher hasn't exported them.
    """
    def match(option, selected, variable, peers, required=False):
        configured = os.getenv(variable)
        if required or configured:
            require(selected == configured, f"{edition} {option} must match {variable}")
        for other in peers:
            if other != variable and os.getenv(other) == selected:
                raise Invalid(f"{edition} {option} reuses {other}. Use a distinct ID for {variable}.")

    match("--app-id", app, APP_VARIABLE[edition], APP_VARIABLE.values(), required=edition != "steam")
    variables = [v for pair in DEPOT_VARIABLE.values() for v in pair.values()]
    for platform, depot in depots.items():
        option = "--windows-depot" if platform == WIN else "--mac-depot"
        match(option, depot, DEPOT_VARIABLE[edition][platform], variables)


def payload_digest(metadata):
    """Commit to the exact SteamPipe inputs and test run, omitting the extra upload VDF.

    ZIP containers can have different timestamps or Mac metadata on restaging.
    Their payloads are checked separately against the same depot files.
    """
    payload = {k: metadata[k] for k in ("version", "edition", "appId", "depots", "tests", "verification")}
    payload["fullAppId"] = metadata.get("fullAppId")
    payload["files"] = {k: v for k, v in metadata["files"].items() if k != "scripts/app_upload.vdf"}
    return hashlib.sha256(json.dumps(payload, sort_keys=True, separators=(",", ":")).encode()).hexdigest()


def review_preview(path):
    manifest = path / "manifest.json"
    require(manifest.is_file() and not manifest.is_symlink(),
            f"Missing reviewed preview in {path}. Stage a preview first or supply --reviewed-preview.")
    digest = checksum(manifest)
    preview = verify(path)
    require(preview["edition"] in APP_VARIABLE and preview.get("uploadScript") is False
            and checksum(manifest) == digest, "Use an unchanged preview-only Steam package")
    return {"manifestSha256": digest, "payloadSha256": payload_digest(preview)}


def check_commercial_evidence(metadata, platforms, records):
    """A portable summary can be checked for completeness, but only the
    retained builder records can establish that its counts and hashes match."""
    require(type(metadata.get("uploadScript")) is bool, "Missing or invalid Steam upload mode")
    check_run_info(metadata.get("verification"))
    tests = metadata.get("tests")
    require(isinstance(tests, dict) and tests.keys() == TESTS.keys(),
            "Expected both EditMode and PlayMode commercial test summaries")
    for suite, result in tests.items():
        require(isinstance(result, dict) and result.keys() == {"passed", "sha256"}
                and type(result["passed"]) is int and result["passed"] > 0 and digest_field(result["sha256"]),
                f"Missing or invalid commercial test summary for {suite}")
    require(len({r["sha256"] for r in tests.values()}) == len(TESTS), "Repeated commercial test report")
    if records is not None:
        info, last = commercial_run(records, platforms, metadata["edition"] == "steam-playtest")
        require(info == metadata["verification"] and
                metadata["version"] == project_field("ProjectSettings.asset", "bundleVersion"),
                "Package does not match the retained commercial run")
        require(test_records(records, (info["started"], last)) == tests,
                "Commercial test counts or XML digests differ from the retained reports")


def verify(out, reviewed_preview=None, builds=None):
    return verify_with_engine(out, reviewed_preview, builds)[0]


def verify_with_engine(out, reviewed_preview=None, builds=None):
    """Return the verified manifest and the Unity version embedded in every player."""
    metadata = json.loads((out / "manifest.json").read_text(encoding="utf-8"))
    edition, app, depots = metadata["edition"], metadata["appId"], metadata["depots"]
    content, scripts = out / "content", out / "scripts"
    check_tree(content)
    platforms = {p.name for p in content.iterdir()}
    require(platforms in ({WIN}, {WIN, MAC}) and all((content / p).is_dir() for p in platforms),
            "Unexpected platform directories")
    demo = edition in ("demo", "steam-demo")
    playtest = edition == "steam-playtest"
    records = builds / "Verification" if builds is not None else None
    if edition in APP_VARIABLE:
        check_commercial_evidence(metadata, platforms, records)
        if metadata["uploadScript"]:
            check_upload_ids(app, depots, metadata.get("fullAppId"), metadata.get("demoAppId"))
        if demo:
            check_demo_ids(metadata["fullAppId"], app, depots)
        if playtest:
            check_playtest_ids(metadata["fullAppId"], app, metadata["demoAppId"], depots)
        require(set(depots) == platforms, "Manifest depots do not match staged platforms")
        require(scripts.is_dir() and not scripts.is_symlink() and (scripts / "app_preview.vdf").is_file()
                and all(p.suffix == ".vdf" and p.is_file() and not p.is_symlink() for p in scripts.iterdir()),
                "Unexpected SteamPipe script directory contents")
        with tempfile.TemporaryDirectory() as tmp:
            expected = Path(tmp) / "scripts"
            steam_scripts(expected, app, {p: depots[p] for p in (WIN, MAC) if p in platforms},
                          metadata["version"], metadata.get("uploadScript") is True, demo, playtest)
            require({p.name: p.read_text() for p in expected.iterdir()} == {p.name: p.read_text() for p in scripts.iterdir()},
                    "SteamPipe instructions do not match the intended IDs, build or preview mode")
    else:
        require(records is None, "verify --builds requires a commercial Steam package")
        require(edition in ("demo", "local") and app is None and not depots and not scripts.exists()
                and not scripts.is_symlink(), "Unexpected Steam configuration in a QA package")
    require(metadata["files"] == hashes(out), "Staged content or SteamPipe scripts changed")
    check_packaged_guides(content, platforms, edition, metadata["version"])
    # Recheck the runtime against the declared edition even if someone
    # recomputed the file hashes after copying a different player.
    modules = {}
    engines = set()
    for platform in platforms:
        base = content / platform
        data = player_data(base, platform)
        engine = player_identity(data, platform, metadata["version"], packaged=True)
        engines.add(engine)
        require(len(engines) == 1, "Different Unity versions in the same desktop package")
        if records is not None:
            require(engine == project_field("ProjectVersion.txt", "m_EditorVersion"),
                    f"Packaged {platform} engine differs from the builder checkout")
            check_receipt(data, platform, app, records, metadata["version"], engine, playtest)
            check_retained_player(builds, platform, metadata["files"])
        if platform == WIN:
            check_windows(base, engine)
        else:
            check_mac_payload(base / (GAME + ".app"), metadata["version"], engine)
        modules[platform] = check_edition(data, platform, app, demo, playtest, metadata["version"])
    if MAC in platforms:
        check_paired_players(content, modules)
        check_shared_assets((p, p, metadata["files"]) for p in (WIN, MAC))
    archives = {archive_name(p, demo, playtest) for p in platforms}
    require(archives == set(metadata["archives"]) == {p.name for p in out.glob("*.zip")},
            "Wrong, missing or unexpected ZIP archives")
    sums = "".join(f"{digest}  {name}\n" for name, digest in sorted(metadata["archives"].items()))
    require((out / "SHA256SUMS").read_text(encoding="utf-8") == sums, "Archive checksum list changed")
    for name, digest in metadata["archives"].items():
        require(not (out / name).is_symlink() and checksum(out / name) == digest, f"Archive changed {name}")
    for platform in platforms:
        check_archive(out / archive_name(platform, demo, playtest), platform, metadata["files"],
                      edition in ("demo", "local"))
    if edition in APP_VARIABLE and metadata.get("uploadScript") is True:
        review = metadata.get("reviewedPreview")
        require(isinstance(review, dict) and digest_field(review.get("manifestSha256"))
                and review.get("payloadSha256") == payload_digest(metadata),
                "Candidate differs from reviewed preview. Check IDs, version, test run and depot files.")
        if reviewed_preview is not None:
            require(review == review_preview(reviewed_preview), "Candidate is bound to a different preview manifest")
    else:
        require(reviewed_preview is None and "reviewedPreview" not in metadata,
                "--reviewed-preview applies only to an upload candidate")
    return metadata, engines.pop()


def stage(args):
    commercial = args.command in APP_VARIABLE
    demo = args.command in ("demo", "steam-demo")
    playtest = args.command == "steam-playtest"
    platforms = [WIN] if args.windows_only else [WIN, MAC]
    app = number(args.app_id) if commercial else None
    depots = {}
    if commercial:
        depots[WIN] = number(args.windows_depot)
        if MAC in platforms:
            depots[MAC] = number(args.mac_depot)
        else:
            require(not args.mac_depot, "Remove --mac-depot when staging only Windows")
        if demo or playtest:
            full_app = number(os.getenv("NSJ_STEAM_APP_ID"))
        if demo:
            check_demo_ids(full_app, app, depots)
        if playtest:
            demo_app = os.getenv("NSJ_STEAM_DEMO_APP_ID")
            check_playtest_ids(full_app, app, demo_app, depots)
        if args.upload_script:
            check_upload_ids(app, depots, full_app if demo or playtest else None,
                             demo_app if playtest else None)
        check_exported_ids(args.command, app, depots)
    builds, out = args.builds.resolve(), args.out.resolve()
    require(not out.exists(), f"Choose a new output folder. Already exists at {out}")
    require(not any(builds / p in out.parents for p in platforms), "Output must be outside the player folders")
    preview = getattr(args, "reviewed_preview", None)
    require(preview is None or (commercial and args.upload_script), "--reviewed-preview requires --upload-script")
    if commercial and args.upload_script:
        preview = (preview or builds / "Preview").resolve()
        require(preview not in out.parents, "Do not put the candidate inside the reviewed preview")
        review = review_preview(preview)
    if MAC in platforms:
        require(sys.platform == "darwin", "Use macOS to preserve and assess the app bundle")
    version = project_field("ProjectSettings.asset", "bundleVersion")
    records = builds / "Verification"
    if commercial:
        run_info, last = commercial_run(records, platforms, playtest)
        tests = test_records(records, (run_info["started"], last))
    else:
        tests = test_records(records)
    out.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix=".stage-", dir=out.parent) as tmp:
        package = Path(tmp) / "package"
        for platform in platforms:
            base = package / "content" / platform
            copy_player(builds / platform, base, platform, demo, playtest)
            validate_player(base, platform, app, records, version, demo, playtest)
            archive(package, platform, demo, playtest, qa=args.command in ("demo", "local"))
        if commercial:
            steam_scripts(package / "scripts", app, depots, version, args.upload_script, demo, playtest)
            (package / "output").mkdir()
        archives = {p.name: checksum(p) for p in sorted(package.glob("*.zip"))}
        metadata = {"version": version, "edition": args.command, "appId": app, "depots": depots, "tests": tests,
                    "archives": archives, "files": hashes(package)}
        if commercial:
            metadata.update(verification=run_info, uploadScript=args.upload_script)
            if args.upload_script:
                metadata["reviewedPreview"] = review
            if demo or playtest:
                metadata["fullAppId"] = full_app
            if playtest:
                metadata["demoAppId"] = demo_app
        (package / "manifest.json").write_text(json.dumps(metadata, indent=2, sort_keys=True) + "\n", encoding="utf-8")
        (package / "SHA256SUMS").write_text("".join(f"{v}  {k}\n" for k, v in archives.items()), encoding="utf-8")
        verify(package, builds=builds if commercial else None)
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
    start = commands.add_parser("begin", help="Record commercial input fingerprint before running Unity tests")
    start.add_argument("--builds", type=Path, required=True)
    for name in ("local", "demo", *APP_VARIABLE, "verify"):
        # A partial flag such as --u must never opt in to writing an upload script.
        cmd = commands.add_parser(name, allow_abbrev=name in ("local", "demo"))
        cmd.add_argument("--out", type=Path, required=True)
        if name in APP_VARIABLE or name == "verify":
            cmd.add_argument("--reviewed-preview", type=Path,
                             help="Match an upload candidate to this preview package. Staging defaults to BUILDS/Preview.")
        if name == "verify":
            cmd.add_argument("--builds", type=Path,
                             help="Recheck Steam run, test XML, receipts and player files on the original builder checkout")
            continue
        cmd.add_argument("--builds", type=Path, required=True)
        cmd.add_argument("--windows-only", action="store_true")
        if name in APP_VARIABLE:
            variable = APP_VARIABLE[name]
            cmd.add_argument("--app-id", default=os.getenv(variable),
                             help=f"Defaults to {variable}. Must match the exported value.")
            cmd.add_argument("--windows-depot", required=True,
                             help=f"Must match {DEPOT_VARIABLE[name][WIN]} if exported.")
            cmd.add_argument("--mac-depot", help=f"Must match {DEPOT_VARIABLE[name][MAC]} if exported.")
            cmd.add_argument("--upload-script", action="store_true",
                             help="Also write app_upload.vdf after matching the preview. SteamCMD is separate.")
    args = parser.parse_args()
    try:
        if args.command == "begin":
            begin(args.builds.resolve())
        elif args.command == "verify":
            verify(args.out, args.reviewed_preview, args.builds)
            print("Content, scripts, archive checksums and ZIP contents match.")
            if args.builds is not None:
                print("Original commercial run, test reports, player receipts and depot files match.")
        else:
            stage(args)
    except (ValueError, OSError, ET.ParseError, KeyError, struct.error, zipfile.BadZipFile, plistlib.InvalidFileException) as e:
        parser.error(str(e))


if __name__ == "__main__":
    main()
