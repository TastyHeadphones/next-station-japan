"""Exercise a full mesh of visible passenger avatars via a local Mirror host.

Runs only local QA builds. Does not start Steam, use microphones or enable playback.
"""
from pathlib import Path
import argparse
import re
import subprocess
import sys
import tempfile
import time

root = Path(__file__).resolve().parents[1] / 'Builds'
parser = argparse.ArgumentParser()
parser.add_argument('--exe', type=Path, help='Path to the player executable')
parser.add_argument('--tokyo', action='store_true', help='Start at Ōtemachi')
size = parser.add_mutually_exclusive_group()
size.add_argument('--players', type=int, default=2, choices=range(2, 17))
size.add_argument('--capacity', action='store_true',
                  help='Fill all 16 slots, check rejection of a 17th player, then replace one guest')
parser.add_argument('--hold', type=int, default=3, help='Seconds all players must remain together')
args = parser.parse_args()
exe = args.exe
if not exe:
    exe = (next((root/'macOS'/'Next Station Japan.app'/'Contents'/'MacOS').glob('Next Station*'), None)
           if sys.platform == 'darwin' else root/'Windows'/'Next Station Japan.exe')
if not exe or not exe.is_file():
    sys.exit('Build the player or specify --exe')
if args.hold < 1:
    sys.exit('--hold must be positive')
if args.capacity:
    args.players = 16
    args.hold = max(args.hold, 5)  # One full four-second stale-avatar window.
mode = 'Tokyo' if args.tokyo else 'Shiosai'
started = time.monotonic()
def report(message):
    print(f'{mode}  {time.monotonic()-started:5.1f}s  {message}', flush=True)

with tempfile.TemporaryDirectory() as temp:
    processes = {}
    def launch(n):
        log = Path(temp) / ('host.log' if n == 0 else f'guest{n:02d}.log')
        flags = ['-nsj-host'] if n == 0 else ['-nsj-client', '127.0.0.1']
        if args.tokyo:
            flags.append('-nsj-tokyo')
        processes[log] = subprocess.Popen([
            str(exe.resolve()), '-batchmode', '-noaudio', '-nographics', '-nsj-offline',
            '-logFile', str(log), *flags], stdout=subprocess.DEVNULL, stderr=subprocess.STDOUT)
        return log

    def stop(log):
        proc = processes[log]
        proc.terminate()
        try:
            proc.wait(5)
        except subprocess.TimeoutExpired:
            proc.kill()
            proc.wait()
        del processes[log]

    def read(log):
        data = log.read_text(errors='replace') if log.exists() else ''
        if 'Exception:' in data or 'Assertion failed' in data or processes[log].poll() is not None:
            sys.exit(f'{log.stem} failed.\n' + data[-2400:])
        return data

    def memory():
        if not args.capacity or sys.platform not in ('darwin', 'linux'):
            return
        pids = ','.join(str(p.pid) for p in processes.values())
        sample = subprocess.run(['ps', '-o', 'rss=', '-p', pids], text=True, capture_output=True)
        values = sample.stdout.split()
        if sample.returncode == 0 and len(values) == len(processes) and all(v.isdigit() for v in values):
            report(f'{len(values)} processes, summed RSS {sum(map(int, values))/1024:.0f} MiB (includes shared pages)')

    def verify(count, hold=0, new_peers=None):
        deadline = time.monotonic() + 55 + hold
        stable = None
        while time.monotonic() < deadline:
            pending = []
            for index, log in enumerate(processes):
                data = read(log)
                role = 'host' if index == 0 else 'guest'
                view = re.findall(r'Shiosai visible • (\w+) (\d+)', data)
                arrivals = data[new_peers.get(log, 0):] if new_peers is not None else ''
                replacement_missing = new_peers is not None and log in new_peers and (
                    'Shiosai peer joined • count 15' not in arrivals or
                    'Shiosai avatar synchronized' not in arrivals or
                    f'Shiosai visible • {mode} 15' not in arrivals)
                if (data.count(f'Shiosai joined • {role}') != 1 or
                    (count > 1 and (not view or view[-1] != (mode, str(count-1)))) or
                    data.count('Shiosai avatar synchronized') < count-1 or replacement_missing):
                    pending.append(log)
            if pending:
                stable = None
            else:
                stable = stable or time.monotonic()
                if time.monotonic() - stable >= hold:
                    report(f'{count} players  {count*(count-1)} visible peer relationships')
                    if count == 16:
                        memory()
                    return
            time.sleep(.18)
        log = (pending or list(processes))[0]
        sys.exit(f'Unstable session at {count} players. Check {log.stem}.\n' +
                 (log.read_text(errors='replace')[-1800:] if log.exists() else 'No player log'))

    def reject_extra():
        # Mirror logs its capacity decision on the host. A guest timeout alone
        # is not proof that the connection reached a full server.
        host = next(iter(processes))
        marks = {log: len(read(log)) for log in processes}
        events = ('Shiosai joined', 'Shiosai peer joined', 'Shiosai visible', 'Shiosai avatar synchronized')
        extra = launch(16)
        deadline = time.monotonic() + 30 + args.hold
        rejected = None
        while time.monotonic() < deadline:
            data = read(extra)
            if any(s in data for s in events):
                sys.exit('The 17th player was admitted to the full room')
            for log, mark in marks.items():
                changes = read(log)[mark:]
                if any(s in changes for s in events):
                    sys.exit(f'{log.stem} changed membership or visibility during overflow')
                if log == host and re.search(r'Server full, client connectionId=-?\d+ with address=127\.0\.0\.1 will be kicked', changes):
                    rejected = rejected or time.monotonic()
            if rejected is not None and time.monotonic() - rejected >= args.hold:
                report(f'Host refused player 17, no join, all 16 unchanged for {args.hold}s')
                memory()
                stop(extra)
                return
            time.sleep(.18)
        sys.exit('No confirmed server-side capacity refusal. Check the QA player and Mirror log markers.')

    try:
        launch(0)
        verify(1)
        while len(processes) < args.players:
            for _ in range(min(3, args.players-len(processes))):
                launch(len(processes))
            verify(len(processes), args.hold if len(processes) == args.players else 0)
        # Confirm lost avatars also leave surviving rosters.
        if args.capacity:
            reject_extra()
        if args.players > 2:
            stop(next(reversed(processes)))
            verify(len(processes), 1)
        if args.capacity:
            marks = {log: len(read(log)) for log in processes}
            launch(17)
            verify(16, args.hold, marks)
            host = read(next(iter(processes)))
            ids = re.findall(r'Server full, client connectionId=(-?\d+)', host)
            invalid = re.findall(r'RawSend invalid connectionId=(-?\d+)', host)
            if len(ids) != 1 or set(invalid) - set(ids):
                sys.exit('Unexpected extra capacity refusal or send to an invalid connection')
            if invalid:
                report(f'KCP warnings for refused connection only: {len(invalid)} invalid sends')
            report('Fresh guest admitted and synchronized with all 15 survivors')
    finally:
        for proc in reversed(list(processes.values())):
            if proc.poll() is None:
                proc.terminate()
        for proc in processes.values():
            try:
                proc.wait(5)
            except subprocess.TimeoutExpired:
                proc.kill()
                proc.wait()
