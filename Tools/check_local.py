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
parser.add_argument('--players', type=int, default=2, choices=range(2, 17))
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
mode = 'Tokyo' if args.tokyo else 'Shiosai'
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

    def verify(count, hold=0):
        deadline = time.monotonic() + 55 + hold
        stable = None
        while time.monotonic() < deadline:
            pending = []
            for index, (log, proc) in enumerate(processes.items()):
                data = log.read_text(errors='replace') if log.exists() else ''
                if 'Exception:' in data or 'Assertion failed' in data or proc.poll() is not None:
                    sys.exit(f'{log.stem} failed.\n' + data[-2400:])
                role = 'host' if index == 0 else 'guest'
                view = re.findall(r'Shiosai visible • (\w+) (\d+)', data)
                if (f'Shiosai joined • {role}' not in data or
                    (count > 1 and (not view or view[-1] != (mode, str(count-1)))) or
                    data.count('Shiosai avatar synchronized') < count-1):
                    pending.append(log)
            if pending:
                stable = None
            else:
                stable = stable or time.monotonic()
                if time.monotonic() - stable >= hold:
                    print(f'{mode}  {count} players  {count*(count-1)} visible peer relationships', flush=True)
                    return
            time.sleep(.18)
        log = (pending or list(processes))[0]
        sys.exit(f'Unstable session at {count} players. Check {log.stem}.\n' +
                 (log.read_text(errors='replace')[-1800:] if log.exists() else 'No player log'))

    try:
        launch(0)
        verify(1)
        while len(processes) < args.players:
            for _ in range(min(3, args.players-len(processes))):
                launch(len(processes))
            verify(len(processes), args.hold if len(processes) == args.players else 0)
        # Confirm lost avatars also leave surviving rosters.
        if args.players > 2:
            log, proc = processes.popitem()
            proc.terminate()
            try:
                proc.wait(5)
            except subprocess.TimeoutExpired:
                proc.kill()
                proc.wait()
            verify(len(processes), 1)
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
