"""Check exact visible passengers via a local Mirror host and headless QA players.

No Steam, microphone, playback or rendering. The temporary logs stay local.
"""
import argparse
import json
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import time


ROOT = Path(__file__).resolve().parents[1]
CAPACITY = 16
ROSTER = re.compile(r'Shiosai roster • (Tokyo|Shiosai) self=(-?\d+) peers=(-|-?\d+(?:,-?\d+)*)$')
DENIAL = re.compile(r'Shiosai denied • full id=(-?\d+)$')
REFUSAL = re.compile(r'Shiosai refused • roomFull (\d+) (.+)$')
INVALID = re.compile(r'RawSend invalid connectionId=(-?\d+)')
HEARTBEAT_LIMIT = 3.5  # Expect one roster/second. Fail before the four-second avatar expiry.


def translations():
    source = ROOT / 'Assets/Resources/Passenger.txt'
    rows = [line.split('|') for line in source.read_text(encoding='utf-8-sig').splitlines()]
    notices = [fields[1:] for fields in rows if fields[0] == 'roomFull']
    if (len(notices) != 1 or len(notices[0]) != len(rows[0])-1
            or any(not s.strip() or s == 'roomFull' for s in notices[0])):
        raise RuntimeError('Missing or incomplete roomFull translations in Passenger.txt')
    return notices[0]


class Observer:
    """One continuous player log, including both attempts by the overflow guest."""

    def __init__(self, role, mode, notices=None):
        self.role, self.mode, self.notices = role, mode, notices
        self.host = role == 'host'
        self.identity = self.peers = self.last_seen = None
        self.joined = False
        self.introduced = self.synced = self.changes = self.samples = 0
        self.allow_denial = self.allow_retry = self.retried = False
        self.denied_id = self.refusal = None
        self.invalid = []
        self.offset = 0

    def fail(self, reason):
        raise RuntimeError(f'{self.role}: {reason}')

    def read(self, log, now):
        # A log line can span polls, including the middle of a UTF-8 glyph.
        if not log.exists():
            return
        with log.open('rb') as stream:
            stream.seek(self.offset)
            chunk = stream.read()
        end = chunk.rfind(b'\n') + 1
        self.offset += end
        for line in chunk[:end].decode('utf-8', errors='replace').splitlines():
            self.event(line.strip(), now)

    def event(self, line, now):
        if 'Exception:' in line or 'Assertion failed' in line or 'Server full, client connectionId=' in line:
            self.fail(line)
        if 'RawSend invalid connectionId' in line:
            match = INVALID.search(line)
            self.invalid.append(int(match[1]) if match else None)
        if 'Shiosai prejoin •' in line:
            self.fail('unaccepted client received session data: ' + line)
        if 'Shiosai denied •' in line:
            denial = DENIAL.search(line)
            if not denial or not self.host or not self.allow_denial or self.denied_id is not None:
                self.fail('unexpected refusal: ' + line)
            self.denied_id = int(denial[1])
        if 'Shiosai refused •' in line:
            notice = REFUSAL.search(line)
            if not notice or self.notices is None or self.refusal is not None:
                self.fail('unexpected client notice: ' + line)
            language = int(notice[1])
            if language >= len(self.notices) or notice[2] != self.notices[language]:
                self.fail('incorrect localized roomFull text: ' + line)
            self.refusal = {'language': language, 'message': notice[2]}
        if 'Shiosai retry •' in line:
            if not (line.endswith('Shiosai retry • guest') and self.allow_retry
                    and self.refusal and not self.retried):
                self.fail('unexpected retry: ' + line)
            self.retried = True

        joined = 'Shiosai joined •' in line
        introduced = 'Shiosai peer joined •' in line
        synced = 'Shiosai avatar synchronized' in line
        roster = 'Shiosai roster •' in line
        if not (joined or introduced or synced or roster or 'Shiosai visible •' in line):
            return
        if self.notices is not None and not self.retried:
            self.fail('session activity before authorized retry: ' + line)
        if joined:
            role = 'host' if self.host else 'guest'
            if self.joined or not line.endswith('Shiosai joined • ' + role):
                self.fail('duplicate or incorrect role: ' + line)
            self.joined = True
        if not self.joined:
            self.fail('activity before Welcome: ' + line)
        self.introduced += introduced
        self.synced += synced
        if not roster:
            self.changes += 1
            return

        match = ROSTER.search(line)
        if not match or match[1] != self.mode:
            self.fail('invalid roster or wrong world: ' + line)
        identity = int(match[2])
        others = [] if match[3] == '-' else list(map(int, match[3].split(',')))
        peers = frozenset(others)
        if ((identity == 0) != self.host or self.identity not in (None, identity)
                or len(peers) != len(others) or identity in peers or len(peers) >= CAPACITY
                or any(x < -2147483648 or x > 2147483647 for x in others+[identity])):
            self.fail('invalid, duplicate or changing identity: ' + line)
        if self.peers != peers:
            self.changes += 1
        self.identity, self.peers, self.last_seen = identity, peers, now
        self.samples += 1


def pending(observers, now, departed=None):
    """Compare each observer to the independently logged identities of all others."""
    ids = set()
    waiting = []
    for observer in observers:
        if observer.identity is None:
            waiting.append(observer.role + ' has no roster')
            continue
        if observer.identity in ids or observer.identity == departed:
            observer.fail('duplicate or departed ID ' + str(observer.identity))
        ids.add(observer.identity)
    if waiting:
        return waiting
    for observer in observers:
        expected = ids - {observer.identity}
        # Counters are cumulative. Survivors have also met the departed guest.
        total = len(expected) + int(departed is not None and not observer.retried)
        if observer.peers != expected:
            waiting.append(f'{observer.role} missing {sorted(expected-observer.peers)}, '
                           f'unexpected {sorted(observer.peers-expected)}')
        elif (observer.introduced, observer.synced) != (total, total):
            waiting.append(f'{observer.role} introductions/avatars '
                           f'{observer.introduced}/{observer.synced}, expected {total}/{total}')
        elif now-observer.last_seen > HEARTBEAT_LIMIT:
            waiting.append(observer.role + ' stale roster')
    return waiting


def check_sends(observers, denied):
    warnings = [value for obs in observers for value in obs.invalid]
    refused = warnings.count(denied) if denied is not None else 0
    if warnings:
        raise RuntimeError(f'KCP RawSend invalid connectionId warnings: {len(warnings)} '
                           f'({refused} refused ID, {len(warnings)-refused} other or unknown), expected 0')


def rehearse(exe, folder, mode, count, hold, capacity):
    started = time.monotonic()
    processes = {}
    admitted = []
    stages = []
    departed = None
    retry_file = folder / 'retry.request'
    notices = translations() if capacity else None

    def report(message):
        print(f'{mode}  {time.monotonic()-started:5.1f}s  {message}', flush=True)

    def launch(index, overflow=False):
        role = 'host' if not index else f'guest{index:02d}'
        observer = Observer(role, mode, notices if overflow else None)
        flags = ['-nsj-host'] if not index else ['-nsj-client', '127.0.0.1']
        if mode == 'Tokyo':
            flags.append('-nsj-tokyo')
        if overflow:
            flags += ['-nsj-retry-file', str(retry_file)]
        log = folder / (role+'.log')
        proc = subprocess.Popen([
            str(exe.resolve()), '-batchmode', '-noaudio', '-nographics', '-nsj-offline',
            '-logFile', str(log), *flags], stdout=subprocess.DEVNULL, stderr=subprocess.STDOUT)
        processes[observer] = (proc, log)
        if not overflow:
            admitted.append(observer)
        return observer

    def poll():
        now = time.monotonic()
        for observer, (proc, log) in processes.items():
            observer.read(log, now)
            if proc.poll() is not None:
                observer.fail('player exited early.\n' + log.read_text(encoding='utf-8', errors='replace')[-1800:]
                              if log.exists() else 'player exited with no log')
        return now

    def record(stage):
        players = [{'role': o.role, 'pid': processes[o][0].pid, 'self': o.identity,
                    'visible': sorted(o.peers), 'samples': o.samples} for o in admitted]
        links = sum(len(p['visible']) for p in players)
        stages.append(dict(stage=stage, seconds=round(time.monotonic()-started, 2),
                           players=players, relationships=links))
        report(f'{stage}: {len(players)} players  {links} exact visible peer relationships')
        if capacity and len(players) == CAPACITY and sys.platform in ('darwin', 'linux'):
            pids = ','.join(str(p.pid) for p, _ in processes.values())
            sample = subprocess.run(['ps', '-o', 'rss=', '-p', pids], text=True, capture_output=True)
            values = sample.stdout.split()
            if sample.returncode == 0 and len(values) == len(processes) and all(v.isdigit() for v in values):
                report(f'{len(values)} processes, summed RSS {sum(map(int, values))/1024:.0f} MiB (includes shared pages)')

    def verify(stage, seconds=0):
        deadline = time.monotonic() + 55 + seconds
        stable = changes = None
        while True:
            now = poll()
            missing = pending(admitted, now, departed)
            current = [o.changes for o in admitted]
            if missing or current != changes:
                stable = None
            changes = current
            if not missing:
                if stable is None:
                    stable = now
                if now-stable >= seconds:
                    record(stage)
                    return
            if now >= deadline:
                raise RuntimeError(f'{stage}: ' + ('; '.join(missing) or 'membership did not stabilize'))
            time.sleep(.18)

    def reject_extra():
        host.allow_denial = True
        baseline = [o.changes for o in admitted]
        extra = launch(CAPACITY, overflow=True)
        deadline = time.monotonic() + 30 + hold
        confirmed = None
        while True:
            now = poll()
            if pending(admitted, now) or baseline != [o.changes for o in admitted]:
                raise RuntimeError('An admitted roster changed or went stale during overflow')
            if host.denied_id in {o.identity for o in admitted}:
                raise RuntimeError('Host reported refusing an admitted identity')
            if host.denied_id is not None and extra.refusal:
                if confirmed is None:
                    confirmed = now
                if now-confirmed >= hold:
                    record('refused')
                    pid = processes[extra][0].pid
                    report(f'Host refused player 17, PID {pid} received {extra.refusal["message"]!r}, '
                           f'no join or peer changes for {hold}s')
                    return extra, pid
            if now >= deadline:
                raise RuntimeError(f'No confirmed capacity refusal: host={host.denied_id}, client={extra.refusal}')
            time.sleep(.18)

    try:
        host = launch(0)
        verify('host')
        while len(admitted) < count:
            for _ in range(min(3, count-len(admitted))):
                launch(len(admitted))
            full = len(admitted) == count
            verify('steady' if full else 'wave', hold if full else 0)
        if capacity:
            extra, pid = reject_extra()
        if count > 2:
            leaving = admitted.pop()
            departed = leaving.identity
            proc, log = processes.pop(leaving)
            proc.terminate()
            try:
                proc.wait(5)
            except subprocess.TimeoutExpired:
                proc.kill()
                proc.wait()
            leaving.read(log, time.monotonic())
            check_sends([leaving], host.denied_id)
            verify('departure', 1)

        result = dict(mode=mode, transport='KCP loopback', stages=stages, hold=hold, departed=departed)
        if capacity:
            # The refused process has remained under observation throughout the
            # departure. Only now may it request a new connection to the host.
            extra.allow_retry = True
            retry_file.touch(exist_ok=False)
            admitted.append(extra)
            verify('restored', hold)
            if not extra.retried or processes[extra][0].pid != pid:
                raise RuntimeError('The rejected player did not retry in the same process')
            result.update(denied=host.denied_id, refusal=extra.refusal, retry_pid=pid, retry_id=extra.identity)
            report(f'Refused guest retried in PID {pid}, now {extra.identity}, all 15 survivors synchronized')
        poll()
        check_sends(processes, host.denied_id)
        result['invalid_sends'] = 0
        report('KCP RawSend invalid connectionId warnings: 0')
        return result
    finally:
        for proc, _ in reversed(list(processes.values())):
            if proc.poll() is None:
                proc.terminate()
        for proc, _ in processes.values():
            try:
                proc.wait(5)
            except subprocess.TimeoutExpired:
                proc.kill()
                proc.wait()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--exe', type=Path, help='Path to the local QA player executable')
    parser.add_argument('--tokyo', action='store_true', help='Start at Ōtemachi')
    size = parser.add_mutually_exclusive_group()
    size.add_argument('--players', type=int, default=2, choices=range(2, CAPACITY+1))
    size.add_argument('--capacity', action='store_true', help='Fill 16 slots, refuse a 17th guest and retry in place')
    parser.add_argument('--hold', type=int, default=3, help='Seconds all players must remain together')
    parser.add_argument('--report', type=Path, help='Write a JSON report after all checks pass')
    args = parser.parse_args()
    root = ROOT / 'Builds'
    exe = args.exe or (next((root/'macOS'/'Next Station Japan.app'/'Contents'/'MacOS').glob('Next Station*'), None)
                       if sys.platform == 'darwin' else root/'Windows'/'Next Station Japan.exe')
    if not exe or not exe.is_file():
        parser.error('Build the player or specify --exe')
    if args.hold < 1:
        parser.error('--hold must be positive')
    if args.capacity:
        args.players, args.hold = CAPACITY, max(args.hold, 5)
    with tempfile.TemporaryDirectory() as temp:
        result = rehearse(exe, Path(temp), 'Tokyo' if args.tokyo else 'Shiosai',
                          args.players, args.hold, args.capacity)
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(json.dumps(result, indent=2, ensure_ascii=False)+'\n', encoding='utf-8')


if __name__ == '__main__':
    try:
        main()
    except RuntimeError as error:
        sys.exit(str(error))
