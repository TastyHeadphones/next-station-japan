"""Compile the actual launch policy for each player type. No editor, Steam or network required."""
import argparse
import json
import shutil
from pathlib import Path
import subprocess
import tempfile

SOURCE = Path(__file__).resolve().parents[1] / "Assets/Scripts/SampleTrip.cs"
PLAYER = """
using System;
using Shiosai;
class CheckModes {
    static void Main() {
        Console.WriteLine($"{SampleTrip.Current} {SampleTrip.GroupRides} {SampleTrip.Active}");
    }
}
"""
RELEASE = "NSJ_STEAM_RELEASE"
DEMO = "NSJ_OTEMACHI_DEMO"
PLAYTEST = "NSJ_STEAM_PLAYTEST"
LAB = "NSJ_NETWORK_LAB"
LOCAL_SOLO = "-nsj-solo"
PAIR = "-nsj-otemachi-pair"
ALONE = "-nsj-otemachi-solo"
LAUNCH = ("+connect_lobby", "123", "-nsj-host", "-nsj-client", "localhost")
STANDARD = "Standard True False"
RETAIL = "Standard False False"
MODES = {
    (): [((), STANDARD), ((LOCAL_SOLO,), RETAIL), ((LOCAL_SOLO, *LAUNCH), RETAIL),
         ((LOCAL_SOLO+"=1", PAIR), STANDARD)],
    (DEMO,): [((), RETAIL), ((PAIR, *LAUNCH), RETAIL)],
    (RELEASE,): [((), RETAIL), (LAUNCH, RETAIL), ((ALONE,), RETAIL), ((PAIR,), RETAIL)],
    (RELEASE, DEMO): [((), RETAIL), ((PAIR, *LAUNCH), RETAIL)],
}
for build in ((RELEASE, PLAYTEST), (LAB,)):
    MODES[build] = [((), STANDARD), ((PAIR,), "Together True True"),
                    ((ALONE,), "Alone False True"), ((ALONE, PAIR, *LAUNCH), "Alone False True"),
                    ((PAIR, ALONE), "Alone False True"), ((LOCAL_SOLO, PAIR), "Together True True")]


def verify(sdk):
    runtime, = (sdk / "shared/Microsoft.NETCore.App").glob("*")
    compiler, = (sdk / "sdk").glob("*/Roslyn/bincore/csc.dll")
    dotnet = sdk / "dotnet"
    with tempfile.TemporaryDirectory() as tmp:
        work = Path(tmp)
        (work / "Check.cs").write_text(PLAYER)
        (work / "Check.runtimeconfig.json").write_text(json.dumps({
            "runtimeOptions": {"framework": {"name": "Microsoft.NETCore.App", "version": runtime.name}}
        }))
        for symbols, cases in MODES.items():
            names = ",".join(symbols) or "LOCAL_QA"
            subprocess.run([dotnet, compiler, "-nologo", "-noconfig", "-nostdlib", "-out:Check.dll",
                            "-define:" + names, *["-r:" + str(runtime / (lib + ".dll"))
                            for lib in ("System.Private.CoreLib", "System.Console", "System.Runtime")],
                            SOURCE, "Check.cs"], cwd=work, check=True)
            for flags, expected in cases:
                result = subprocess.check_output([dotnet, "Check.dll", *flags], cwd=work, text=True).strip()
                if result != expected:
                    raise RuntimeError(f"{names} {flags} returned {result}, expected {expected}")
            print(f"{names} passed {len(cases)} launches")


def check_players(out, sdk):
    """Only run against a trusted local synthetic-ID rehearsal from this checkout."""
    if __package__:
        from . import check_install, steam_rehearsal as rehearsal
    else:
        import check_install
        import steam_rehearsal as rehearsal
    release = rehearsal.release
    expected = json.loads(release.nonempty(out / "Preview.json").read_text())
    release.require(expected == rehearsal.inspect(out), "Rehearsal data changed before mode checks")
    mono, lib = check_install.mono_home(sdk.parent / "MonoBleedingEdge")
    symbols = {"Steam": (RELEASE,), "SteamDemo": (RELEASE, DEMO), "SteamPlaytest": (RELEASE, PLAYTEST)}
    for folder, defines in symbols.items():
        label = rehearsal.PRODUCTS[folder][0]
        for platform in rehearsal.TARGETS:
            digest = expected["editions"][label]["media"][platform]["assemblySha256"]
            data = release.player_data(out / folder / platform, platform)
            with tempfile.TemporaryDirectory() as tmp:
                work = Path(tmp)
                shutil.copyfile(data / "Managed/Shiosai.dll", work / "Shiosai.dll")
                release.require(release.checksum(work / "Shiosai.dll") == digest, "Assembly changed during copy")
                (work / "Check.cs").write_text(PLAYER)
                subprocess.run([mono, lib / "mcs.exe", "-r:" + str(lib / "Facades/netstandard.dll"),
                                "-r:Shiosai.dll", "-out:Check.exe", "Check.cs"], cwd=work, check=True, timeout=30)
                for flags, wanted in MODES[defines]:
                    result = subprocess.check_output([mono, "Check.exe", *flags], cwd=work, text=True,
                                                     timeout=15).strip()
                    release.require(result == wanted, f"{label} {platform} {flags} returned {result}, expected {wanted}")
                print(f"{label} {platform} {digest} passed {len(MODES[defines])} mode checks")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("sdk", type=Path, help="Unity Contents/Resources/Scripting/DotNetSdk folder")
    cli.add_argument("--rehearsal", type=Path, help="Also execute the policy from six trusted local QA assemblies")
    args = cli.parse_args()
    verify(args.sdk.resolve())
    if args.rehearsal:
        check_players(args.rehearsal.resolve(), args.sdk.resolve())
