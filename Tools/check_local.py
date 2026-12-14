"""Check Mirror host/guest avatar exchange on loopback without Steam or an editor."""
from pathlib import Path
import argparse
import subprocess
import sys
import tempfile
import time

root = Path(__file__).resolve().parents[1]/'Builds'
parser = argparse.ArgumentParser()
parser.add_argument('--exe',type=Path,help='Path to the player executable')
args = parser.parse_args()
exe = args.exe
if not exe:
    exe = (next((root/'macOS'/'Next Station Japan.app'/'Contents'/'MacOS').iterdir())
           if sys.platform=='darwin' else root/'Windows'/'Next Station Japan.exe')
if not exe.exists():
    sys.exit('Build the player or specify --exe')
with tempfile.TemporaryDirectory() as temp:
    processes = []
    def launch(name,flags):
        log = Path(temp)/(name+'.log')
        proc = subprocess.Popen([str(exe),'-batchmode','-noaudio','-nographics','-logFile',str(log),*flags],
                                stdout=subprocess.DEVNULL,stderr=subprocess.STDOUT)
        processes.append(proc)
        return log

    def wait_for(log,marker):
        deadline=time.monotonic()+40
        while time.monotonic()<deadline:
            text=log.read_text(errors='replace') if log.exists() else ''
            if 'Exception:' in text or any(p.poll() is not None for p in processes):
                sys.exit('Player failed.\n'+text[-2500:])
            if marker in text:
                print(log.stem,marker)
                return
            time.sleep(.25)
        sys.exit('Timed out.\n'+text[-2500:])

    try:
        host=launch('host',['-nsj-host'])
        wait_for(host,'Shiosai joined • host')
        guest=launch('guest',['-nsj-client','127.0.0.1'])
        wait_for(guest,'Shiosai joined • guest')
        for log in (host,guest):
            wait_for(log,'Shiosai avatar synchronized')
    finally:
        for proc in reversed(processes):
            if proc.poll() is None:
                proc.terminate()
                try:
                    proc.wait(5)
                except subprocess.TimeoutExpired:
                    proc.kill()
                    proc.wait()
