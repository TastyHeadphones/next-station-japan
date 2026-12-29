"""Exercise shared journeys in the separate LabMac or LabWindows player."""
import argparse
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import time


def verify_river(steps):
    # Check the opposite passenger in each observer's coordinate frame.
    # The two lines face opposite ways, so both projected Z and yaw flip.
    for phase, host_x, guest_x, crossed in (
        ("banks", -11.50, -5.00, False),
        ("meeting", -8.80, -7.72, False),
        ("cross", -6.20, -10.32, True),
        ("across", -5.00, -11.50, True),
    ):
        for observer, x, yaw, on_rapid in (
            ("host", guest_x, -90, not crossed),
            ("guest", host_x, 90, crossed),
        ):
            key = f"{observer}.river.{phase}"
            track = "JB 3" if on_rapid else "JC 4"
            expected = (f"{track} x={x:.2f} z=2.00 yaw={yaw} "
                        f"viewZ={-2 if on_rapid else 2:.2f} viewYaw={-yaw if on_rapid else yaw}")
            observed = steps.get(key, {}).get("value")
            if observed != expected:
                raise RuntimeError(f"Unexpected {key}: {observed!r}, expected {expected}")


def rehearse(exe, root, case, port=27831):
    original = case in ("journey", "tickets", "west", "river")
    first = "host" if original else "first"
    departed = False
    crash = case.endswith("-crash")
    started = time.monotonic()
    processes = {}
    steps = {}

    def launch(role):
        transport = ["-nsj-host"] if role == first else ["-nsj-client", "127.0.0.1"]
        flags = [] if case.startswith("shiosai") else ["-nsj-tokyo"]
        if case in ("tickets", "west", "river"):
            flags.append(f"-nsj-{case}")
        if case == "shiosai-swap":
            flags.append("-nsj-swap")
        if crash:
            flags.append("-nsj-abrupt")
        processes[role] = subprocess.Popen([
            str(exe), "-batchmode", "-noaudio", "-nographics", "-nsj-offline", *flags,
            "-nsj-lab" if original else "-nsj-handoff", str(root), "-nsj-role", role, "-logFile", str(root / f"{role}.log"),
            "-nsj-lab-port", str(port), *transport], stdout=subprocess.DEVNULL, stderr=subprocess.STDOUT)

    def check(role, proc, finishing=False):
        log = root / f"{role}.log"
        data = log.read_text(errors="replace") if log.exists() else ""
        if finishing and port != 27831 and f"Shiosai lab port {port}" not in data.splitlines():
            raise RuntimeError(f"{role} did not confirm UDP port {port}")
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
                    # Each observer reports the other passenger's verified
                    # remote pose, head mesh and jacket, never its own choices.
                    for observer, initial, changed in (
                        ("host", "guest style 2 coat 3", "guest style 5 coat 4"),
                        ("guest", "host style 0 coat 1", "host style 4 coat 5"),
                    ):
                        for phase, expected in (("firstLook", initial), ("changedLook", changed), ("gateLook", changed)):
                            key = f"{observer}.{phase}"
                            if steps.get(key, {}).get("value") != expected:
                                raise RuntimeError(f"Missing or unexpected {key}, expected {expected}")
                if done and case == "river":
                    verify_river(steps)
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
    parser.add_argument("--port", type=int, default=27831, help="Use a distinct UDP port for each concurrent case")
    parser.add_argument("--case", choices=("journey", "tickets", "west", "river", "tokyo", "tokyo-crash", "shiosai", "shiosai-crash", "shiosai-swap"),
                        default="journey")
    args = parser.parse_args()
    if not 1024 <= args.port <= 65535:
        parser.error("Lab port must be between 1024 and 65535")
    exe = args.exe.resolve(strict=True)
    data = exe.parents[1] / "Resources/Data" if sys.platform == "darwin" else exe.with_name(exe.stem + "_Data")
    if not (data / "Managed/Shiosai.NetworkLab.dll").is_file():
        sys.exit("This test requires the dedicated LabMac or LabWindows build.")
    with tempfile.TemporaryDirectory() as temp:
        result = rehearse(exe, Path(temp), args.case, args.port)
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(json.dumps({"case": args.case, "platform": sys.platform, "transport": "KCP loopback",
                                          "port": args.port, "steps": result}, indent=2, ensure_ascii=False) + "\n")
    print(f"Passed {args.case}")


if __name__ == "__main__":
    main()
