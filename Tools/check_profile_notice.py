"""Verify the restart notice with a simulated account change in a silent offline Mac player."""
import argparse
import json
from pathlib import Path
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

LANGUAGES = ("en", *TICKET_LANGUAGES)


def configure(work):
    window.configure(work)
    scripts = work / "Assets/Scripts"
    for name in ("CounterProbe", "PostcardProbe", "WindowProbe"):
        (scripts / (name + ".cs")).unlink()
    # Use a unique namespace even when other window trials run concurrently.
    company = "nsjprofile" + uuid.uuid4().hex
    domain = "com." + company + ".restart"
    settings = work / "ProjectSettings/ProjectSettings.asset"
    text = settings.read_text()
    for original, new in ((window.IDENTITY, domain), ("NSJ Tests", company), ("NSJ Window Probe", "restart")):
        if text.count(original) != 1:
            raise RuntimeError("Expected a private window trial")
        text = text.replace(original, new)
    settings.write_text(text)
    audio = (work / "ProjectSettings/AudioManager.asset").read_text().splitlines()
    if "  m_DisableAudio: 1" not in audio or "  m_Volume: 0" not in audio:
        raise RuntimeError("Audio mixer is not disabled")
    probe = Path(__file__).with_name("ProfileProbe.cs").read_text()
    (scripts / "ProfileProbe.cs").write_text(probe.replace("__TRIAL_ID__", domain))
    return domain


def verify(folder, log):
    lines = log.read_text(errors="replace").splitlines()
    records = [s for s in lines if s.startswith("[WindowTest]")]
    expected = ["[WindowTest] Profile " + lang for lang in LANGUAGES]
    if (records[:-1] != expected or not re.fullmatch(r"\[WindowTest\] PASS-Profile [\w.-]+", records[-1])
            or lines.count("Steam profile unavailable or changed. Restart required.") != 1):
        raise RuntimeError("Missing lock or incomplete restart trial")
    if set(folder.glob("*.png")) != {folder / (lang + ".png") for lang in LANGUAGES}:
        raise RuntimeError("Incomplete profile captures")
    hashes = {lang: verify_png(folder / (lang + ".png"), True, dimensions=(1600, 900))
              for lang in LANGUAGES}
    if len(set(hashes.values())) != len(LANGUAGES):
        raise RuntimeError("Duplicate profile screen")
    return {"version": records[-1].split()[-1], "renderer": "Metal", "resolution": "1600 × 900",
            "method": "Hidden Mac player with the mixer disabled. Synthetic local account change. "
                      "No Steam session, account access, live lobby or Cloud verification.",
            "checks": ["active ticket 02 advancing", "account change detected", "restart lock",
                       "original ID cannot restore callbacks", "clock, passenger, ticket and journal frozen",
                       "ten localized notices"], "sha256": hashes}


def run(work, editor, out):
    if sys.platform != "darwin" or out.exists() or out.is_symlink():
        raise RuntimeError("Use macOS with a fresh output directory")
    settings = (work / "ProjectSettings/ProjectSettings.asset").read_text()
    match = re.search(r"^    Standalone: (com\.nsjprofile[0-9a-f]{32}\.restart)$", settings, re.M)
    if not match:
        raise RuntimeError("Expected an isolated preference domain")
    domain = match.group(1)
    original = window.IDENTITY
    try:
        window.IDENTITY = domain
        app = window.build(work, editor)
    finally:
        window.IDENTITY = original
    folder = work / "Notices"
    folder.mkdir()
    log = work / "profile.log"
    prefs = ["/usr/bin/defaults", "read", domain]
    def present():
        return subprocess.run(prefs, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL).returncode == 0
    if present():
        raise RuntimeError("Profile trial preferences already exist")
    try:
        window.check(app, log, ["-screen-fullscreen", "0", "-screen-width", "1600", "-screen-height", "900",
                                "-nsj-profile-notice", str(folder)], "PASS-Profile ")
        report = verify(folder, log)
    finally:
        if present():
            subprocess.run(["/usr/bin/defaults", "delete", domain], check=True)
    (folder / "report.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n")
    shutil.copytree(folder, out)
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--captures", required=True, type=Path)
    parser.add_argument("--unity", type=Path)
    args = parser.parse_args()
    version = (window.ROOT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
    editor = args.unity or Path("/Applications/Unity/Hub/Editor") / version / "Unity.app/Contents/MacOS/Unity"
    if sys.platform != "darwin" or not editor.is_file() or args.captures.exists() or args.captures.is_symlink():
        parser.error("Use a Mac desktop session, installed editor and new capture directory")
    with tempfile.TemporaryDirectory(prefix="nsj-profile-") as temp:
        work = Path(temp)
        configure(work)
        run(work, editor, args.captures)


if __name__ == "__main__":
    main()
