"""Rehearse verified desktop depots and their managed save code in a disposable install."""
import argparse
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
import unicodedata
import zipfile

if __package__:
    from . import steam_release as release
else:
    import steam_release as release

WIN, MAC = release.WIN, release.MAC
require = release.require
PROBE = Path(__file__).with_name("SaveRehearsal.cs").resolve()
PASSPORT, JOURNAL = "shiosai-passport-v1.bin", "tokyo-journal-v1.txt"
NOTE = "Passenger notes 乗車記録.txt"


def engine_revision(version):
    match = re.fullmatch(r"([0-9]+)\.([0-9]+)\.([0-9]+)f([0-9]+)", version)
    require(match, f"Expected a final Unity editor version, got {version}")
    return tuple(map(int, match.groups()))


def compatible(old, new, *, engine_patch=None, qa_revisions=None):
    for key in ("edition", "appId", "fullAppId", "depots"):
        require(old.get(key) == new.get(key), f"Different {key}. Compare releases of one product and depot set.")
    if qa_revisions is not None:
        require(engine_patch is None and old["edition"] in ("local", "demo") and old["appId"] is None
                and old["version"] == new["version"] and qa_revisions[0] == qa_revisions[1],
                "QA revisions require one local edition, game version and editor")
        engine_revision(qa_revisions[0])
        return
    if engine_patch is not None:
        require(old["version"] == new["version"], "Engine patch comparison requires the same game version")
        before, after = map(engine_revision, engine_patch)
        require(before[:2] == after[:2] and before < after,
                "Supply a strictly newer Unity patch in the same release series")
        return
    require(tuple(map(int, old["version"].split("."))) < tuple(map(int, new["version"].split("."))),
            "Supply the earlier numeric version as --previous and the upgrade as --current")


def mono_home(path):
    if path:
        paths = [Path(path)]
    else:
        version = release.project_field("ProjectVersion.txt", "m_EditorVersion")
        editor = Path(os.environ.get("ProgramFiles", "C:/Program Files"), "Unity/Hub/Editor", version, "Editor/Data")
        paths = [Path("/Applications/Unity/Hub/Editor", version, "Unity.app/Contents/Resources/Scripting"),
                 editor, editor / "Resources/Scripting"]
        paths = [p / "MonoBleedingEdge" for p in paths]
    for home in paths:
        mono = home / "bin" / ("mono.exe" if os.name == "nt" else "mono")
        lib = home / "lib/mono/4.5"
        if mono.is_file() and (lib / "mcs.exe").is_file() and (lib / "Facades/netstandard.dll").is_file():
            return mono.resolve(), lib.resolve()
    raise release.Invalid("Set --mono-home to MonoBleedingEdge with bin/mono and lib/mono/4.5/mcs.exe")


def inventory(root):
    return {p.relative_to(root).as_posix(): (release.checksum(p), p.stat().st_mode & 0o111)
            for p in root.rglob("*") if p.is_file()}


def depot(package, platform, metadata):
    prefix = "content/" + platform + "/"
    root = package / "content" / platform
    files = {}
    for key, sha in metadata["files"].items():
        if key.startswith(prefix):
            name = key[len(prefix):]
            files[name] = (sha, (root / name).stat().st_mode & 0o111)
    require(files and NOTE not in files, "Unexpected or empty depot for " + platform)
    names = {unicodedata.normalize("NFD", n).casefold() for n in files}
    require(len(names) == len(files), "Depot contains names that collide on case-insensitive volumes")
    if platform == MAC:
        exe = release.GAME + ".app/Contents/MacOS/Next Station: Japan"
        require(exe in files and files[exe][1] & 0o100, "Mac player lost owner execute permission")
        info = plistlib.loads((root / (release.GAME + ".app/Contents/Info.plist")).read_bytes())
        require(info.get("CFBundleIdentifier") == "jp.shiosai.nextstation", "Mac preference domain changed")
    return root, files


def install(root, target, before, after):
    # Only remove obsolete files owned by the previous manifest. Empty parent
    # folders can be retired but never recursively remove an install tree.
    removed = before.keys() - after.keys()
    for name in sorted(removed):
        path = target / name
        path.unlink()
        parent = path.parent
        while parent != target and not any(parent.iterdir()):
            parent.rmdir()
            parent = parent.parent
    changed = {name for name in after if before.get(name) != after[name]}
    for name in sorted(changed):
        path = target / name
        path.parent.mkdir(parents=True, exist_ok=True)
        require(name in before or not path.exists(), "Update would overwrite an unowned file: " + name)
        shutil.copy2(root / name, path)
    return {"added": len(after.keys() - before.keys()), "removed": len(removed),
            "replaced": len(changed & before.keys()), "kept": len(after) - len(changed)}


def probe(toolchain, data, saves, phase, edition):
    mono, lib = toolchain
    code = (data / "Managed/Shiosai.dll").read_bytes()
    profile = {"demo": "OtemachiDemo", "steam-demo": "OtemachiDemo",
               "steam-playtest": "SteamPlaytest."}.get(edition, "Steam.")
    for key in (profile, "TokyoJournal1.", "Journeys", "Stamps"):
        require(key.encode("utf-16-le") in code, "Missing expected save key or profile marker " + key)
    raw = (data / "resources.assets").read_bytes()
    marker = struct.pack("<I", 9) + b"Tokyo1980"
    at = raw.find(marker)
    require(at >= 0 and raw.count(marker) == 1, "Missing route table")
    size = struct.unpack_from("<I", raw, at+16)[0]
    with tempfile.TemporaryDirectory(dir=saves.parent) as tmp:
        work = Path(tmp)
        (work / "Tokyo1980.txt").write_bytes(raw[at+20:at+20+size])
        for name in ("Shiosai.dll", "UnityEngine.CoreModule.dll", "UnityEngine.ScriptingModule.dll"):
            shutil.copyfile(data / "Managed" / name, work / name)

        def run(*args):
            result = subprocess.run([str(mono), *map(str, args)], cwd=work, capture_output=True, timeout=45)
            output = (result.stdout + result.stderr).decode("utf-8", "replace").strip()
            require(result.returncode == 0, "Save probe failed during " + phase + "\n" + output[-2000:])
            return output

        run(lib / "mcs.exe", "-r:" + str(lib / "Facades/netstandard.dll"),
            "-r:Shiosai.dll", "-r:UnityEngine.CoreModule.dll", "-out:Probe.exe", PROBE)
        result = run("Probe.exe", phase, saves)
        require(result.startswith("SAVE|") and result.count("|") == 5, "Unexpected probe output: " + result[-1000:])
        _, catalog, slot, state, prior, exported = result.split("|")
        return catalog.split(","), int(slot), state, prior, exported


def check_save(phase, saves, result, previous, demo):
    catalog, slot, state, prior, exported = result
    tokens = set(catalog)
    require({"M", "T", "C", "I", "@O"} <= tokens and any(t.startswith("@T") for t in tokens),
            "Incomplete route or ticket catalog")
    if demo:
        require(len(tokens - {"@P"}) == 13 and len([x for x in tokens if x.startswith("@T")]) == 8, "Unexpected demo scope")
    else:
        require("G" in tokens and "JO" in tokens and "S" in tokens, "Unexpected full-game scope")
    if phase == "clean":
        expected = {"M", "T", "@O", next(t for t in catalog if t.startswith("@T"))}
        before = set()
    else:
        old_tokens, before = previous
        if phase == "update":
            require(old_tokens <= tokens, "Upgrade removed a persisted route or ticket ID")
        expected = tokens - {"C"} if phase == "update" else tokens
    require(set(prior.split(",")) - {""} == before & tokens, "Local journal lost progress on " + phase)
    require(set(exported.split(",")) == expected, "Unexpected journal export on " + phase)
    opaque = phase == "rollback" and bool(before - tokens)
    require(slot == int(opaque) and state == ("Unverified" if opaque else "Current"),
            "Unsafe writable slot or Cloud state on " + phase)
    local = saves / ("TokyoJournal1.1" if slot else "TokyoJournal1")
    require(local.read_text("ascii") == exported, "Local journal differs on " + phase)
    remote = (saves / JOURNAL).read_bytes()
    require(0 < len(remote) <= 512 and set(remote.decode("ascii").split(",")) == (before if opaque else expected),
            "Remote journal lost progress on " + phase)
    if opaque:
        require((saves / "TokyoJournal1").read_bytes() == remote, "Unknown rollback tokens overwritten")
    marks, count = {"clean": (3, 7), "update": (7, 8), "rollback": (7, 9), "restore": (7, 9),
                    "reinstall": (7, 9), "recover": (7, 9)}[phase]
    require((saves / PASSPORT).read_bytes() == struct.pack("<ii", marks, count) and
            int((saves / "Stamps").read_text()) == marks and int((saves / "Journeys").read_text()) == count,
            "Passport lost stamps or journeys on " + phase)
    return (tokens, expected | before), {"journalBytes": len(remote), "writableSlot": slot, "tokens": len(expected),
                                         "paperInLocalExport": "@P" in expected,
                                         "paperInCloudFixture": "@P" in remote.decode("ascii").split(","),
                                         "syntheticSync": state, "stampBits": marks, "journeys": count}


def recover_profile(toolchain, data, saves, progress, edition):
    """Exercise the installed code on a fresh PC with only simulated remote data."""
    require(edition in ("local", "steam", "steam-playtest"), "The offline demo has no Cloud profile")
    with tempfile.TemporaryDirectory(dir=saves.parent) as tmp:
        fresh = Path(tmp)
        remote = {name: (saves / name).read_bytes() for name in (PASSPORT, JOURNAL)}
        for name, contents in remote.items():
            (fresh / name).write_bytes(contents)
        result = probe(toolchain, data, fresh, "recover", edition)
        require(all((fresh / name).read_bytes() == contents for name, contents in remote.items()),
                "Fresh profile recovery changed the remote files")
        require(set(result[0]) == progress[1], "Changed catalog during fresh profile recovery")
        _, record = check_save("recover", fresh, result, (progress[0], set()), False)
        return dict(record, remoteWrites=0)


def gameplay_pair(inputs):
    def digest(files):
        matches = [sha for name, (sha, _) in files.items() if name.endswith("/Managed/Shiosai.dll")]
        require(len(matches) == 1, "Expected one gameplay assembly per depot")
        return matches[0]
    hashes = [digest(files) for _, files in inputs]
    require(hashes[0] != hashes[1], "QA revisions require distinct gameplay assemblies")
    return hashes


def rehearse(old, new, toolchain, selected=None, *, engine_patch=False, qa_revisions=False):
    packages = [old, new]
    metadata, engines = zip(*(release.verify_with_engine(p) for p in packages))
    compatible(*metadata, engine_patch=engines if engine_patch else None,
               qa_revisions=engines if qa_revisions else None)
    versions = [m["version"] for m in metadata]
    report = {"versions": versions, "unity": list(engines), "enginePatch": engine_patch, "edition": metadata[0]["edition"], "offline": True,
              "manifests": [release.checksum(p / "manifest.json") for p in packages], "platforms": {}}
    demo = report["edition"] in ("demo", "steam-demo")
    available = [{p.name for p in (package / "content").iterdir()} for package in packages]
    require(available[0] == available[1], "Different platform sets")
    require(not selected or selected in available[0], "Requested platform missing from package")
    snapshots = {}
    for platform in ([selected] if selected else sorted(available[0])):
        inputs = [depot(p, platform, m) for p, m in zip(packages, metadata)]
        if qa_revisions:
            report.setdefault("qaGameplaySha256", {})[platform] = gameplay_pair(inputs)
        with tempfile.TemporaryDirectory(prefix="nsj-update-") as tmp:
            target, saves = Path(tmp) / "Local Library 旅", Path(tmp) / "Synthetic profile"
            target.mkdir()
            saves.mkdir()
            steps, before, progress = [], {}, None
            for phase, index in (("clean", 0), ("update", 1), ("rollback", 0), ("restore", 1), ("reinstall", 1)):
                root, after = inputs[index]
                if phase == "reinstall":
                    install(root, target, before, {})
                    require(inventory(target) == {NOTE: note}, "Uninstall damaged notes or left stale files")
                    before = {}
                changes = install(root, target, before, after)
                if phase == "clean":
                    (target / NOTE).write_bytes(b"unmanaged")
                    note = (release.checksum(target / NOTE), (target / NOTE).stat().st_mode & 0o111)
                expected = {**after, NOTE: note}
                require(inventory(target) == expected, f"{platform} installed files differ after {phase}")
                data = release.player_data(target, platform)
                result = probe(toolchain, data, saves, phase, report["edition"])
                progress, record = check_save(phase, saves, result, progress, demo)
                snapshot = {p.name: release.checksum(p) for p in saves.iterdir()}
                require(snapshots.setdefault(phase, snapshot) == snapshot,
                        "Windows and Mac produced different save bytes on " + phase)
                steps.append(dict(phase=phase, version=versions[index], unity=engines[index], files=changes, save=record))
                if phase == "reinstall" and not demo:
                    steps[-1]["remoteOnlyRecovery"] = recover_profile(
                        toolchain, data, saves, progress, report["edition"])
                before = after
                print(platform, phase, versions[index], engines[index], changes, record, flush=True)
                if "remoteOnlyRecovery" in steps[-1]:
                    print(platform, "remoteOnlyRecovery", steps[-1]["remoteOnlyRecovery"], flush=True)
            report["platforms"][platform] = steps
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--previous", type=Path, required=True)
    parser.add_argument("--current", type=Path, required=True)
    comparison = parser.add_mutually_exclusive_group()
    comparison.add_argument("--qa-revisions", action="store_true",
                            help="Compare local QA builds with different gameplay assemblies at one version")
    comparison.add_argument("--engine-patch", action="store_true",
                            help="Compare the same game version across a forward Unity patch update")
    parser.add_argument("--platform", choices=(WIN, MAC), help="Default is every packaged platform")
    parser.add_argument("--mono-home", type=Path, help="MonoBleedingEdge folder in the installed editor")
    parser.add_argument("--report", type=Path, help="Write a new JSON evidence file outside packages")
    args = parser.parse_args()
    try:
        packages = [args.previous.resolve(), args.current.resolve()]
        if args.report:
            require(not args.report.exists() and not any(p in args.report.resolve().parents for p in packages),
                    "Choose a new report path outside both package folders")
        report = rehearse(*packages, mono_home(args.mono_home), args.platform, engine_patch=args.engine_patch,
                          qa_revisions=args.qa_revisions)
        if args.report:
            with args.report.open("x", encoding="utf-8") as f:
                json.dump(report, f, indent=2)
                f.write("\n")
    except (OSError, ValueError, KeyError, struct.error, zipfile.BadZipFile, subprocess.TimeoutExpired) as e:
        parser.error(str(e))


if __name__ == "__main__":
    main()
