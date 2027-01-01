"""Compile the actual launch policy for each player type. No editor, Steam or network required."""
import argparse
import json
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


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("sdk", type=Path, help="Unity Contents/Resources/Scripting/DotNetSdk folder")
    verify(cli.parse_args().sdk.resolve())
