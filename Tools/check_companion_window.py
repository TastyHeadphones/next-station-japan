"""Build a temporary, audio-disabled macOS companion lab and verify both players' real IMGUI views."""
import argparse
import os
from pathlib import Path
import plistlib
import shutil
import subprocess
import sys
import tempfile

if __package__:
    from . import check_mac_window, check_journey
else:
    import check_mac_window
    import check_journey


def configure(work):
    # Reuse the isolated NSJ Tests project and disabled audio configuration.
    # Its graphics-settings test component must never start in this player.
    check_mac_window.configure(work)
    (work / "Assets/Scripts/WindowProbe.cs").unlink()
    (work / "Assets/Scripts/PostcardProbe.cs").unlink()
    (work / "Assets/Scripts/CounterProbe.cs").unlink()
    settings = work / "ProjectSettings/ProjectSettings.asset"
    text = settings.read_text()
    for before, after in ((check_mac_window.IDENTITY, check_journey.COMPANION_ID),
                          ("NSJ Window Probe", "NSJ Companion Trial")):
        if text.count(before) != 1:
            raise RuntimeError("Expected a fresh window trial project")
        text = text.replace(before, after)
    settings.write_text(text)
    audio = (work / "ProjectSettings/AudioManager.asset").read_text().splitlines()
    if "  m_DisableAudio: 1" not in audio or "  m_Volume: 0" not in audio or "  companyName: NSJ Tests" not in text:
        raise RuntimeError("Temporary project lacks the required offline capture settings")


def install_full_trip(work):
    # Extend only the temporary network lab. The product assemblies and
    # project under test stay untouched. Refuse to patch an unknown harness.
    folder = work / "Assets/Tests/NetworkLab"
    source = folder / "CompanionLab.cs"
    text = source.read_text()
    for marker, addition in (
            ("            yield return PairTrip(id);", "\n            yield return FinishPairTrip(id);"),
            ("        IEnumerator Companions()\n        {", "\n            FreshJournal();")):
        if text.count(marker) != 1:
            raise RuntimeError("Unknown companion rehearsal")
        text = text.replace(marker, marker + addition)
    marker = '            yield return Barrier("doors",true);'
    if text.count(marker) != 1:
        raise RuntimeError("Unexpected boarding checkpoint")
    text = text.replace(marker, marker + "\n            if(MissDeparture){yield return SeparateLocals();yield break;}")
    if text.count("Time.realtimeSinceStartupAsDouble>225") != 1:
        raise RuntimeError("Unexpected companion trial duration")
    source.write_text(text.replace("Time.realtimeSinceStartupAsDouble>225", "Time.realtimeSinceStartupAsDouble>820"))
    shutil.copyfile(check_mac_window.ROOT / "Tools/PairTripProbe.cs", folder / "PairTripProbe.cs")


def install_plan_hold(work):
    """Simulate holding N during an unfocused screenshot in the disposable lab only."""
    path = work / "Assets/Scripts/Tokyo/StationPlan.cs"
    if (work.resolve() == check_mac_window.ROOT.resolve() or
            work.resolve() not in path.resolve().parents or path.is_symlink() or path.stat().st_nlink != 1):
        raise RuntimeError("Station plan instrumentation requires a private project copy")
    text = path.read_text(encoding="utf-8")
    marker = "        bool ViewingPlan=>"
    focus = "Application.isFocused || Application.isBatchMode"
    key = "(Down(Key.N) || Gamepad.current?.dpad.down.isPressed==true)"
    if "ProbePlan" in text or any(text.count(token) != 1 for token in (marker, focus, key)):
        raise RuntimeError("Unknown station plan hold guard")
    text = text.replace(marker, "        public bool ProbePlan;\n" + marker)
    text = text.replace(focus, "ProbePlan || " + focus).replace(key, "(ProbePlan || " + key[1:])
    path.write_text(text, encoding="utf-8")


def install_sample_trip(work):
    """Use the ordinary four-process admission test and continue to Hibiya."""
    install_plan_hold(work)
    lab = work / "Assets/Tests/NetworkLab"
    # Only the two real passengers render. Both refusal clients stay headless.
    for name, before, after in (
            ("CompanionLab", "Time.realtimeSinceStartupAsDouble>225", "Time.realtimeSinceStartupAsDouble>900"),
            ("CompanionLab", "IEnumerator CompanionFrame(string phase,Page page)\n        {",
             "IEnumerator CompanionFrame(string phase,Page page)\n        {\n"
             "            if(Screen.width!=1280 || Screen.height!=720 || Screen.fullScreen)\n"
             "                yield return RestoreSampleWindow(phase);"),
            ("NetworkJourney", "sample && (views || companions ||", "sample && (views ||"),
            ("SampleJourney", '                Mark(role+".sample."+phase,',
             '                yield return CompanionFrame(phase,Page.Ride);\n'
             '                Mark(role+".sample."+phase,'),
            ("SampleJourney", "ticket.NextLine.Stops[ticket.NextIndex].Name);",
             "ticket.NextLine.Stops[ticket.NextIndex].Name);\n"
             "            yield return WholeStudy(id,ticket,journal,Partner);")):
        path = lab / (name + ".cs")
        text = path.read_text()
        if text.count(before) != 1:
            raise RuntimeError("Unknown sample rehearsal, check " + name)
        path.write_text(text.replace(before, after))
    shutil.copyfile(check_mac_window.ROOT / "Tools/SampleTripProbe.cs", lab / "SampleTripProbe.cs")


def build(work, unity):
    log = work / "editor.log"
    result = subprocess.run([unity, "-batchmode", "-noaudio", "-nsj-offline", "-quit",
                             "-projectPath", work, "-buildTarget", "StandaloneOSX",
                             "-executeMethod", "Shiosai.Editor.DesktopBuild.LabMac", "-logFile", log],
                            timeout=1200, env=dict(os.environ, NSJ_BUILD_ROOT=str(work / "Builds")))
    if result.returncode:
        if log.is_file():
            for line in log.read_text(errors="replace").splitlines():
                if "error" in line.lower():
                    print(line[:300], file=sys.stderr)
        raise RuntimeError("Companion trial build failed")
    app = work / "Builds/macOS/Next Station Japan.app"
    info = plistlib.loads((app / "Contents/Info.plist").read_bytes())
    exe = (app / "Contents/MacOS" / info["CFBundleExecutable"]).resolve(strict=True)
    check_journey.companion_app(exe)
    return exe


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--unity", type=Path, help="Path to the Unity Editor executable")
    parser.add_argument("--complete", action="store_true", help="Travel to Kanda and verify both saved stamps")
    parser.add_argument("--port", type=int, default=28432, help="Dedicated KCP loopback UDP port")
    parser.add_argument("--captures", type=Path, help="New directory to retain the paired views and translated ticket previews")
    parser.add_argument("--report", type=Path, help="New JSON report with state observations and image checksums")
    parser.add_argument("--missed", action="store_true", help="Take consecutive locals and meet on track 4")
    parser.add_argument("--sample", action="store_true", help="Rehearse ticket 02 through Hibiya in a private pair")
    interruption = parser.add_mutually_exclusive_group()
    interruption.add_argument("--gap", action="store_true", help="Verify stalled and recovered boarding guidance")
    interruption.add_argument("--board-gap", action="store_true", help="Host boards during the outage, guest joins after recovery")
    interruption.add_argument("--bench", action="store_true", help="Walk up to the adjacent seat and sit together on ticket 11")
    args = parser.parse_args()
    if (args.gap or args.board_gap or args.bench) and (args.sample or args.complete or args.missed):
        parser.error("Use --gap, --board-gap or --bench on the standard two-player trip")
    if args.sample and (args.complete or args.missed):
        parser.error("Choose either the Ōtemachi sample or the full-game companion journey")
    if args.missed:
        args.complete = True
    if sys.platform != "darwin":
        parser.error("Run in a Mac desktop session")
    if not 1024 <= args.port <= 65535:
        parser.error("Choose a port between 1024 and 65535")
    for path in (args.captures, args.report):
        if path and (path.exists() or path.is_symlink()):
            parser.error("Choose fresh capture and report paths")
    if args.captures and args.report:
        folder, report = args.captures.resolve(), args.report.resolve()
        if folder == report or folder in report.parents or report in folder.parents:
            parser.error("Keep the report and captures separate")
    root = check_mac_window.ROOT
    version = (root / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
    unity = args.unity or Path("/Applications/Unity/Hub/Editor") / version / "Unity.app/Contents/MacOS/Unity"
    if not unity.is_file():
        parser.error("Pass --unity with the installed Unity Editor executable")
    with tempfile.TemporaryDirectory(prefix="nsj-companion-") as folder:
        work = Path(folder)
        configure(work)
        if args.sample:
            install_sample_trip(work)
        elif args.complete:
            install_full_trip(work)
        exe = build(work, unity)
        command = [sys.executable, "-B", root / "Tools/check_journey.py", "--case", "sample" if args.sample else "companion",
                   "--exe", exe, "--port", str(args.port), "--captures", args.captures or work / "Captures"]
        if args.gap:
            command.append("--gap")
        if args.board_gap:
            command.append("--board-gap")
        if args.bench:
            command.append("--bench")
        if args.complete:
            command.append("--complete")
        if args.missed:
            command.append("--missed")
        if args.report:
            command.extend(["--report", args.report])
        subprocess.run(command, check=True, timeout=995 if args.sample else 865 if args.complete else 270)


if __name__ == "__main__":
    main()
