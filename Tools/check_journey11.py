"""Check localized previews and virtual gamepad controls in an isolated, silent macOS demo."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import plistlib
import shutil
import subprocess
import sys
import tempfile

import check_mac_window as window
from check_journey import verify_png, TICKET_LANGUAGES

PHOTOS = ("Local", "Crossing", "Rapid")
VIEWS = [("selector", 0)]
for lang in ("en", *TICKET_LANGUAGES):
    VIEWS.extend((lang + "-" + photo, page) for page, photo in enumerate((*PHOTOS, "Transfers"), 1))
    # Page four has two printed sides, both with the same details overlay.
    VIEWS.append((lang + "-Alternates", 4))
    VIEWS.append((lang + "-Details", 4))
    VIEWS.append((lang + "-Enlarged", 4))
VIEWS.extend((("en-PadSelector", 0), ("en-PadLocal", 1), ("en-PadTransfers", 4), ("en-PadEnlarged", 4)))


def configure(work):
    window.configure(work)
    scripts = work / "Assets/Scripts"
    # This window never takes focus. Only the virtual test device can
    # exercise the normal ticket controls while the player is hidden.
    menu = scripts / "MenuPad.cs"
    source = menu.read_text()
    anchor = "                TicketPadTick(Application.isFocused && !overlayActive?pad:null);"
    if source.count(anchor) != 1:
        raise RuntimeError("Ticket input dispatch changed")
    menu.write_text(source.replace(anchor, """
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
                TicketPadTick(!overlayActive && pad==trialPad?pad:null);
#else
""" + anchor + """
#endif"""))
    for name in ("CounterProbe", "PostcardProbe", "WindowProbe"):
        (scripts / (name + ".cs")).unlink()
    shutil.copyfile(Path(__file__).with_name("Journey11Probe.cs"), scripts / "Journey11Probe.cs")


def build(work, editor):
    log = work / "editor.log"
    subprocess.run([editor, "-batchmode", "-noaudio", "-nsj-offline", "-quit",
                    "-projectPath", work, "-buildTarget", "StandaloneOSX",
                    "-executeMethod", "Shiosai.Editor.DesktopBuild.DemoMac", "-logFile", log],
                   env=dict(os.environ, NSJ_BUILD_ROOT=str(work / "Builds")), check=True)
    return work / "Builds/macOS/Next Station Japan.app"


def verify(work):
    folder = work / "Journey11Views"
    records = [s for s in (work / "journey11.log").read_text(errors="replace").splitlines()
               if s.startswith("[WindowTest]")]
    wanted = [f"[WindowTest] Card {name} page={page}" for name, page in VIEWS]
    if records[:-1] != wanted or not records[-1].startswith("[WindowTest] PASS-Journey11 "):
        raise RuntimeError("Incomplete demo preview trial")
    if set(folder.glob("*.png")) != {folder / (name + ".png") for name, _ in VIEWS}:
        raise RuntimeError("Missing or unexpected preview frames")
    hashes = {name: verify_png(folder / (name + ".png"), True, dimensions=(1920, 1080))
              for name, _ in VIEWS}
    sources = {}
    for name in PHOTOS:
        data = (work / "Assets/Resources/Journey11" / (name + ".jpg")).read_bytes()
        if not data.startswith(b"\xff\xd8") or not data.endswith(b"\xff\xd9"):
            raise RuntimeError(f"Invalid JPEG {name}")
        sources[name] = hashlib.sha256(data).hexdigest()
    if len(set(sources.values())) != len(PHOTOS) or len(set(hashes.values())) != len(VIEWS):
        raise RuntimeError("Duplicate photo or capture")
    return {"version": records[-1].split()[-1], "edition": "Offline demo", "renderer": "Metal",
            "resolution": "1920 × 1080", "checks": ["empty journal", "one temporary stamp",
            "localized pages and details", "first photo and five-transfer guide details", "no active Steam session",
            "keyboard navigation and wraparound", "Back and Escape", "both sides of transfer guide",
            "ten localized walking cues per language", "ten enlarged routes by keyboard, Escape and pad Back",
            "virtual pad ticket selector, flip, details and return", "D-pad and both sticks",
            "row focus on both sides, A opens focus, B restores focus, no reticle",
            "enlarged LB/RB wraparound and keyboard handoff", "guide closed on exit", "unchanged trip and journal",
            "active ticket exclusion", "eight-ticket limit"], "jpeg_sha256": sources, "sha256": hashes}


def capture(work, app, output):
    info = plistlib.loads((app / "Contents/Info.plist").read_bytes())
    if info.get("CFBundleIdentifier") != window.IDENTITY or "NSMicrophoneUsageDescription" in info:
        raise RuntimeError("Expected isolated demo preference domain and no microphone permission")
    folder = work / "Journey11Views"
    folder.mkdir()
    window.check(app, work / "journey11.log",
                 ["-screen-fullscreen", "0", "-screen-width", "1920", "-screen-height", "1080",
                  "-nsj-journey11", str(folder)], "PASS-Journey11 ")
    report = verify(work)
    (folder / "report.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n")
    shutil.copytree(folder, output)
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--captures", required=True, type=Path)
    parser.add_argument("--unity", type=Path)
    args = parser.parse_args()
    if sys.platform != "darwin" or args.captures.exists() or args.captures.is_symlink():
        parser.error("Choose a new capture directory in a macOS desktop session")
    version = (window.ROOT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
    editor = args.unity or Path("/Applications/Unity/Hub/Editor") / version / "Unity.app/Contents/MacOS/Unity"
    if not editor.is_file():
        parser.error("Pass --unity with the installed editor executable")
    with tempfile.TemporaryDirectory(prefix="nsj-journey11-") as temp:
        work = Path(temp)
        configure(work)
        capture(work, build(work, editor), args.captures)


if __name__ == "__main__":
    main()
