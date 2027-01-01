"""Start both trusted local Mac QA ZIPs silently and check Metal startup and shutdown."""
import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import time
import zipfile

if __package__:
    from . import check_windows as qa
else:
    import check_windows as qa

release = qa.release
require = release.require
FLAGS = ("-noaudio", "-nsj-offline", "-batchmode", "-screen-width", "1280", "-screen-height", "720")
DEMO = "[NSJ] nsj-demo-journal-v1"
STOP = "Input System module state changed to: Shutdown."


def check_log(log, engine, demo, *, finished=False):
    for category, pattern in qa.FAILURES.items():
        require(not re.search(pattern, log, re.M | re.I), "Player log fault: " + category)
    require(not re.search(r"AudioClip.SetData failed|Metal command buffer error|Steam group route", log, re.I),
            "Player reported an audio, Metal or online fault")
    require(re.findall(r"^Initialize engine version: (\S+)", log, re.M) == [engine], "Wrong engine in player log")
    require(re.search(r"^Initializing Metal device caps: Apple \S+", log, re.M), "Apple Metal device missing")
    require(log.count(DEMO) == int(demo), "Unexpected demo profile marker")
    require("ThreadLog initialized." in log, "Player did not finish initialization")
    require((STOP in log) == finished, "Unexpected player shutdown state")


def start(binary, log, engine, demo, *, solo=False):
    flags = (*FLAGS, "-nsj-solo") if solo else FLAGS
    env = {k: os.environ[k] for k in ("HOME", "USER", "LOGNAME", "LANG", "PATH", "TMPDIR") if k in os.environ}
    proc = subprocess.Popen([binary, *flags, "-logFile", log], cwd=log.parent, env=env,
                            stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.STDOUT)
    try:
        deadline = time.monotonic() + 45
        while time.monotonic() < deadline:
            require(proc.poll() is None, "Player exited during startup")
            if log.exists() and "Initializing Metal device caps:" in log.read_text(errors="replace"):
                break
            time.sleep(.2)
        else:
            raise release.Invalid("Timed out waiting for Metal")
        time.sleep(7)
        require(proc.poll() is None, "Player exited before startup check")
        check_log(log.read_text(errors="replace"), engine, demo)
    finally:
        if proc.poll() is None:
            proc.terminate()
        try:
            proc.wait(timeout=10)
        except subprocess.TimeoutExpired:
            proc.kill()
            proc.wait()
            raise release.Invalid("Player did not shut down after termination")
    check_log(log.read_text(errors="replace"), engine, demo, finished=True)
    require(proc.returncode == 0, f"Unexpected exit after termination: {proc.returncode}")
    return proc.returncode


def prepare(builds, work, record, role, edition):
    packages = builds / role / "Packages"
    meta, engine = release.verify_with_engine(packages)
    demo = edition == "demo"
    name = release.archive_name(release.MAC, demo)
    require(meta["edition"] == edition and meta["version"] == record["version"]
            and engine == record["editor"] and meta["tests"] == record["tests"]
            and name in meta["archives"] and meta["archives"] == record["zipSha256"][edition],
            f"{role} does not match the desktop build record")
    dest = work / role
    subprocess.run(["/usr/bin/ditto", "-x", "-k", packages / name, dest], check=True)
    base = dest / release.MAC
    launcher, script, _ = release.qa_launcher(release.MAC)
    path = dest / launcher
    require(not path.is_symlink() and path.read_bytes() == script and os.access(path, os.X_OK),
            "Invalid silent launcher after extraction")
    subprocess.run(["/bin/sh", "-n", path], check=True)
    files = release.player_hashes(base)
    del files[path.name]
    require(files == release.depot_hashes(meta["files"], release.MAC), "Mac extraction differs from staged files")
    app = base / (release.GAME + ".app")
    release.check_mac(app, False, meta["version"], demo=demo)
    return app / "Contents/MacOS" / release.MAC_EXECUTABLE, name, meta["archives"][name]


def check(builds):
    require(sys.platform == "darwin", "Run on an Apple silicon Mac")
    record = json.loads((builds / "LocalBuild.json").read_bytes())
    results = {}
    with tempfile.TemporaryDirectory(prefix="NSJ startup & QA ") as folder:
        work = Path(folder)
        jobs = [(role, edition, *prepare(builds, work, record, role, edition))
                for role, edition in (("Test", "local"), ("Demo", "demo"))]
        for role, edition, binary, name, digest in jobs:
            code = start(binary, work / (role + ".log"), record["editor"], edition == "demo")
            results[edition] = dict(archive=name, sha256=digest, exitAfterTermination=code)
            print(role, "passed silent Metal startup and shutdown", flush=True)
    return dict(mode="mac-batch-startup", version=record["version"], editor=record["editor"],
                flags=FLAGS, secondsAfterMetal=7, editions=results, gameplayVerified=False)


def main():
    p = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    p.add_argument("--builds", type=Path, required=True, help="Trusted local_build.py output")
    p.add_argument("--report", type=Path, required=True)
    args = p.parse_args()
    try:
        require(not args.report.exists() and not args.report.is_symlink(), "Choose a new report path")
        result = check(args.builds.resolve())
        with args.report.open("x", encoding="utf-8") as out:
            json.dump(result, out, indent=2)
            out.write("\n")
    except (OSError, ValueError, TypeError, KeyError, subprocess.SubprocessError, zipfile.BadZipFile) as exc:
        p.error(str(exc))


if __name__ == "__main__":
    main()
