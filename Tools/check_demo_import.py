"""Rehearse local stamp copying across native demo and full Mac players, with audio disabled."""
import argparse
import json
import os
from pathlib import Path
import plistlib
import re
import shutil
import subprocess
import sys
import tempfile
import uuid

if __package__:
    from . import check_mac_window as window
    from .check_journey import TICKET_LANGUAGES, verify_png
else:
    import check_mac_window as window
    from check_journey import TICKET_LANGUAGES, verify_png


# Separate processes ensure even the cancellation is checked after a cold start.
STAGES = {
    "seed": ("DemoMac", 1920, ()),
    "cancel": ("Mac", 1440, ("en-Confirm-4x3",)),
    "copy": ("Mac", 1920, ("Before", *(lang + "-Confirm" for lang in ("en", *TICKET_LANGUAGES)),
                           "Empty", "Selected", "Partial", "Remaining", "Copied")),
    "restore": ("Mac", 1920, ("Restored",)),
    "demo": ("DemoMac", 1920, ("Demo",)),
}


def configure(work):
    """Prepare a fresh project. A private cached Library may be copied in before run()."""
    work = Path(work).resolve()
    window.configure(work)
    scripts = work / "Assets/Scripts"
    for name in ("CounterProbe", "PostcardProbe", "WindowProbe"):
        (scripts / (name + ".cs")).unlink()
    token = uuid.uuid4().hex
    settings = work / "ProjectSettings/ProjectSettings.asset"
    text = settings.read_text()
    for original, unique in (("NSJ Tests", "import" + token), ("NSJ Window Probe", "journal" + token),
                             (window.IDENTITY, f"com.import{token}.journal{token}")):
        if text.count(original) != 1:
            raise RuntimeError("Unexpected probe project settings")
        text = text.replace(original, unique)
    settings.write_text(text)
    source = Path(__file__).with_name("DemoImportProbe.cs").read_text()
    (scripts / "DemoImportProbe.cs").write_text(source.replace("__IMPORT_TRIAL__", token))
    return _identity(work)


def _identity(work):
    text = (work / "ProjectSettings/ProjectSettings.asset").read_text()
    match = re.search(r"^  companyName: import([0-9a-f]{32})$", text, re.M)
    if not match or work == window.ROOT:
        raise RuntimeError("Expected a private import trial")
    token = match.group(1)
    domain = f"com.import{token}.journal{token}"
    audio = (work / "ProjectSettings/AudioManager.asset").read_text().splitlines()
    probe = (work / "Assets/Scripts/DemoImportProbe.cs").read_text()
    if (f"  productName: journal{token}" not in text.splitlines() or
            f"    Standalone: {domain}" not in text.splitlines() or
            f'const string token="{token}";' not in probe or
            "  m_DisableAudio: 1" not in audio or "  m_Volume: 0" not in audio):
        raise RuntimeError("Wrong trial namespace or active audio mixer")
    return domain


def build(work, editor, method):
    if method not in ("DemoMac", "Mac"):
        raise ValueError(method)
    domain = _identity(work)
    root = work / "Builds" / method
    root.mkdir(parents=True)
    subprocess.run([editor, "-batchmode", "-noaudio", "-nsj-offline", "-quit", "-projectPath", work,
                    "-buildTarget", "StandaloneOSX", "-executeMethod", "Shiosai.Editor.DesktopBuild." + method,
                    "-logFile", work / (method + ".log")],
                   env=dict(os.environ, NSJ_BUILD_ROOT=str(root)), check=True)
    app = root / "macOS/Next Station Japan.app"
    info = plistlib.loads((app / "Contents/Info.plist").read_bytes())
    if (info.get("CFBundleIdentifier") != domain or
            ("NSMicrophoneUsageDescription" in info) != (method == "Mac")):
        raise RuntimeError("Incorrect edition or unsafe preference domain")
    return app


def verify(work):
    views = work / "ImportViews"
    hashes = {}
    version = None
    for stage, (_, width, names) in STAGES.items():
        records = [s for s in (work / (stage + ".log")).read_text(errors="replace").splitlines()
                   if s.startswith("[WindowTest]")]
        prefix = "[WindowTest] PASS-Import " + stage + " "
        if (not records or not records[-1].startswith(prefix) or
                records[:-1] != ["[WindowTest] Import " + name for name in names]):
            raise RuntimeError("Incomplete trial at " + stage)
        current = records[-1][len(prefix):]
        if not current or version and version != current:
            raise RuntimeError("Mixed demo and full versions")
        version = current
        for name in names:
            hashes[name] = verify_png(views / (name + ".png"), True, dimensions=(width, 1080))
    if (set(views.glob("*.png")) != {views / (name + ".png") for name in hashes} or
            len(set(hashes.values())) != len(hashes)):
        raise RuntimeError("Unexpected or duplicate journal captures")
    return {"version": version, "renderer": "Metal", "offline": True, "audio": False,
            "stages": list(STAGES), "confirmations": ["en", *TICKET_LANGUAGES],
            "checks": ["demo save", "cancel persisted", "merge with overlapping stamps",
                       "default empty in ten languages", "cancel discards previous choices",
                       "no empty copy", "keyboard focus and toggle", "individual selection",
                       "remaining stamps require fresh consent",
                       "keep future slot", "keep full journey count", "no repeat offer",
                       "full save restored", "original demo unchanged"],
            "sha256": hashes}


def run(work, editor, out):
    work, out = Path(work).resolve(), Path(out)
    if sys.platform != "darwin" or out.exists() or out.is_symlink():
        raise RuntimeError("Use macOS and a fresh output directory")
    domain = _identity(work)
    views = work / "ImportViews"
    views.mkdir()
    # Unity Editor itself creates a graphics preference during the first
    # build. Establish ownership before launching either Editor or player.
    domains = (domain, "unity." + domain[4:])
    def exists(name):
        return subprocess.run(["/usr/bin/defaults", "read", name],
                              stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL).returncode == 0
    if any(exists(name) for name in domains):
        raise RuntimeError("Trial preference domain already in use")
    try:
        apps = {method: build(work, editor, method) for method in ("DemoMac", "Mac")}
        for stage, (method, width, _) in STAGES.items():
            window.check(apps[method], work / (stage + ".log"),
                         ["-screen-fullscreen", "0", "-screen-width", str(width), "-screen-height", "1080",
                          "-nsj-import-trial", str(views), stage], "PASS-Import " + stage + " ")
        report = verify(work)
    finally:
        for name in domains:
            if exists(name):
                subprocess.run(["/usr/bin/defaults", "delete", name], check=True)
    (views / "report.json").write_text(json.dumps(report, indent=2) + "\n")
    shutil.copytree(views, out)
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--captures", required=True, type=Path)
    parser.add_argument("--unity", type=Path)
    args = parser.parse_args()
    version = (window.ROOT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
    editor = args.unity or Path("/Applications/Unity/Hub/Editor") / version / "Unity.app/Contents/MacOS/Unity"
    if sys.platform != "darwin" or not editor.is_file() or args.captures.exists() or args.captures.is_symlink():
        parser.error("Use a Mac desktop session, installed Unity executable and new capture directory")
    with tempfile.TemporaryDirectory(prefix="nsj-import-") as temp:
        configure(temp)
        run(temp, editor, args.captures)


if __name__ == "__main__":
    main()
