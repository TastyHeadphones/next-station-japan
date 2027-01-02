"""Run all host transfers on one unchanged lab build, silently and without Steam."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import sys
import tempfile

if __package__:
    from .check_journey import rehearse
else:
    from check_journey import rehearse


CASES = ("shiosai-swap", "tokyo-swap", "shiosai", "tokyo", "shiosai-crash", "tokyo-crash")


def fingerprint(exe):
    if sys.platform == "darwin":
        bundle = exe.parents[1]
        data = bundle / "Resources/Data"
        player = bundle / "Frameworks/UnityPlayer.dylib"
    else:
        data = exe.with_name(exe.stem + "_Data")
        player = exe.with_name("UnityPlayer.dll")
    assemblies = ("Shiosai.NetworkLab.dll", "Shiosai.dll", "Mirror.dll", "Mirror.Transports.dll", "kcp2k.dll")
    files = [data / "Managed" / name for name in assemblies]
    files.extend([exe, player, data / "globalgamemanagers"])
    result = {}
    for path in files:
        digest = hashlib.sha256()
        with path.open("rb") as stream:
            for block in iter(lambda: stream.read(1024 * 1024), b""):
                digest.update(block)
        result[path.name] = digest.hexdigest()
    return result


def check_logs(root, case, engine, port):
    roles = ["first", "next"] if case.endswith("-swap") else ["first", "next", "rider", "removed"]
    for role in roles:
        log = (root / (role + ".log")).read_text(encoding="utf-8", errors="replace")
        if re.findall(r"^Initialize engine version: (\S+)", log, re.M) != [engine]:
            raise RuntimeError(f"{case}: expected Unity {engine} in {role} log")
        if f"Shiosai lab port {port}" not in log.splitlines():
            raise RuntimeError(f"{case}: {role} did not confirm UDP port {port}")


def run(exe, out, port, engine):
    if not 1024 <= port <= 65536 - len(CASES):
        raise ValueError("Choose six consecutive unprivileged UDP ports")
    build = fingerprint(exe)
    out.mkdir(parents=True, exist_ok=False)
    results = []
    for offset, case in enumerate(CASES):
        delay = 10 if case.endswith("-crash") else 0
        print(f"Starting {case}", flush=True)
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            steps = rehearse(exe, root, case, port + offset, election_delay=delay)
            check_logs(root, case, engine, port + offset)
        if fingerprint(exe) != build:
            raise RuntimeError(f"Lab build changed during {case}")
        start = steps["elected"]["seconds"]
        end = (max(steps[k]["seconds"] for k in ("first.switched", "next.switched"))
               if case.endswith("-swap") else steps["reunited"]["seconds"])
        result = dict(case=case, port=port + offset, electionDelaySeconds=delay,
                      secondsAfterElection=round(end - start, 2), steps=steps)
        results.append(result)
        (out / (case + ".json")).write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    report = dict(engine=engine, platform=sys.platform, transport="KCP loopback",
                  sha256=build, cases=results)
    (out / "Transfers.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--exe", required=True, type=Path)
    parser.add_argument("--out", required=True, type=Path, metavar="NEW_DIR")
    parser.add_argument("--port", type=int, default=27841, help="First of six UDP ports")
    args = parser.parse_args()
    version = Path(__file__).resolve().parents[1] / "ProjectSettings/ProjectVersion.txt"
    engine = re.search(r"^m_EditorVersion: (\S+)", version.read_text(), re.M).group(1)
    run(args.exe.resolve(strict=True), args.out, args.port, engine)
    print("Passed all six silent loopback transfers")
