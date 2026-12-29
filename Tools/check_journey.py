"""Exercise shared journeys in the separate LabMac or LabWindows player."""
import argparse
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import time


def rehearse(exe, root, case):
    original = case in ("journey", "tickets", "west")
    first = "host" if original else "first"
    departed = False
    crash = case.endswith("-crash")
    started = time.monotonic()
    processes = {}
    steps = {}

    def launch(role):
        transport = ["-nsj-host"] if role == first else ["-nsj-client", "127.0.0.1"]
        flags = [] if case.startswith("shiosai") else ["-nsj-tokyo"]
        if case in ("tickets", "west"):
            flags.append(f"-nsj-{case}")
        if case == "shiosai-swap":
            flags.append("-nsj-swap")
        if crash:
            flags.append("-nsj-abrupt")
        processes[role] = subprocess.Popen([
            str(exe), "-batchmode", "-noaudio", "-nographics", "-nsj-offline", *flags,
            "-nsj-lab" if original else "-nsj-handoff", str(root), "-nsj-role", role, "-logFile", str(root / f"{role}.log"),
            *transport], stdout=subprocess.DEVNULL, stderr=subprocess.STDOUT)

    def check(role, proc, finishing=False):
        log = root / f"{role}.log"
        data = log.read_text(errors="replace") if log.exists() else ""
        if ("Exception:" in data or "Assertion failed" in data or
                (proc.poll() is not None and (not finishing or proc.returncode))):
            raise RuntimeError(f"{role} failed\n{data[-2500:]}")

    try:
        launch(first)
        while time.monotonic() - started < 180:
            for role, proc in processes.items():
                check(role, proc)
            for mark in sorted(root.iterdir()):
                if mark.name in steps or mark.suffix in (".log", ".tmp"):
                    continue
                elapsed = round(time.monotonic() - started, 2)
                steps[mark.name] = dict(seconds=elapsed, value=mark.read_text())
                print(f"{elapsed:6.2f}  {mark.name}  {steps[mark.name]['value']}", flush=True)
            if "host.ready" in steps and "guest" not in processes:
                launch("guest")
            if "moving" in steps and "late" not in processes:
                launch("late")
            if original:
                riders = ("host", "guest", "late") if case == "journey" else ("host", "guest")
                done = all(f"{role}.passed" in steps for role in riders)
                if done and case == "west":
                    required = {"plaza.pair", "west.rebased", "gate.pair", "west.platform", "west.arrived"}
                    if required.difference(steps):
                        raise RuntimeError(f"Missing west passage checks: {sorted(required.difference(steps))}")
            elif case == "shiosai-swap":
                if "first.id" in steps and "next" not in processes:
                    launch("next")
                done = all(r+".finished" in steps for r in ("first", "next"))
            else:
                for before, after in (("first", "next"), ("next", "rider"), ("rider", "removed")):
                    if before+".id" in steps and after not in processes:
                        launch(after)
                if crash and "kill" in steps and not departed:
                    # Interrupt the real host without a goodbye. Only the election
                    # result is provided externally, as Steam would do online.
                    host = processes.pop(first)
                    host.kill()
                    host.wait(timeout=10)
                    departed = True
                    (root / "elected").touch()
                done = all(role+".finished" in steps for role in ("next", "rider", "removed"))
                done = done and (departed if crash else "first.finished" in steps)
            if done:
                (root / ("all.passed" if original else "finished")).touch()
                for role, proc in processes.items():
                    proc.wait(timeout=12)
                    check(role, proc, True)
                return steps
            time.sleep(.12)
        raise RuntimeError("Timed out waiting for the journey rehearsal")
    finally:
        for proc in reversed(list(processes.values())):
            if proc.poll() is None:
                proc.terminate()
        for proc in processes.values():
            try:
                proc.wait(timeout=5)
            except subprocess.TimeoutExpired:
                proc.kill()
                proc.wait()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--exe", type=Path, required=True, help="Standalone lab player executable")
    parser.add_argument("--report", type=Path)
    parser.add_argument("--case", choices=("journey", "tickets", "west", "tokyo", "tokyo-crash", "shiosai", "shiosai-crash", "shiosai-swap"),
                        default="journey")
    args = parser.parse_args()
    exe = args.exe.resolve(strict=True)
    data = exe.parents[1] / "Resources/Data" if sys.platform == "darwin" else exe.with_name(exe.stem + "_Data")
    if not (data / "Managed/Shiosai.NetworkLab.dll").is_file():
        sys.exit("This test requires the dedicated LabMac or LabWindows build.")
    with tempfile.TemporaryDirectory() as temp:
        result = rehearse(exe, Path(temp), args.case)
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(json.dumps({"case": args.case, "platform": sys.platform, "transport": "KCP loopback",
                                          "steps": result}, indent=2, ensure_ascii=False) + "\n")
    print(f"Passed {args.case}")


if __name__ == "__main__":
    main()
