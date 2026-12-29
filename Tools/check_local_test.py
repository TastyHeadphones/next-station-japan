"""Deterministic saturation rehearsal tests. No process or network is started."""
from contextlib import redirect_stdout
import io
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

import check_local as qa


def player(identity, visible, now=0, old=0):
    role = 'host' if identity == 0 else 'guest'
    obs = qa.Observer(role, 'Tokyo')
    obs.event('Shiosai joined • ' + role, now)
    for i in range(1, len(visible)+old+1):
        obs.event(f'Shiosai peer joined • count {i}', now)
        obs.event('Shiosai avatar synchronized', now)
    obs.event(f'Shiosai roster • Tokyo self={identity} peers=' + (','.join(map(str, visible)) or '-'), now)
    return obs


class EvidenceTests(unittest.TestCase):
    def test_wrong_id_at_same_count(self):
        group = [player(0, [-912, 18]), player(-912, [0, 18]), player(18, [-912, 0])]
        self.assertFalse(qa.pending(group, 0))
        group[0].event('Shiosai roster • Tokyo self=0 peers=-912,19', 1)
        self.assertIn('missing [18], unexpected [19]', qa.pending(group, 1)[0])

    def test_departed_survivor_and_duplicate_connection(self):
        self.assertRaisesRegex(RuntimeError, 'departed', qa.pending, [player(0, [9]), player(9, [0])], 0, 9)
        self.assertRaisesRegex(RuntimeError, 'duplicate', qa.pending, [player(8, []), player(8, [])], 0)

    def test_empty_host_roster_and_stale_heartbeat(self):
        host = player(0, [])
        self.assertFalse(qa.pending([host], 0))
        self.assertIn('stale', qa.pending([host], 4)[0])
        host.event('Shiosai roster • Tokyo self=0 peers=-', 4)
        self.assertFalse(qa.pending([host], 4))

    def test_invalid_roster(self):
        for line in ['Tokyo self=0 peers=0', 'Tokyo self=0 peers=9,9', 'Tokyo self=0 peers=',
                     'Tokyo self=0 peers=3000000000', 'Shiosai self=0 peers=-', 'Tokyo self=12 peers=0']:
            with self.subTest(line=line), self.assertRaises(RuntimeError):
                player(0, []).event('Shiosai roster • ' + line, 2)

    def test_notice_utf8_split_and_exact_localization(self):
        with tempfile.TemporaryDirectory() as tmp:
            log = Path(tmp) / 'guest16.log'
            data = 'Shiosai refused • roomFull 1 満員です\r\n'.encode()
            guest = qa.Observer('guest16', 'Tokyo', ['Full', '満員です'])
            for i in range(1, len(data)+1):
                log.write_bytes(data[:i])
                guest.read(log, 1)
                self.assertEqual(guest.refusal is not None, i == len(data))
            self.assertEqual(guest.refusal, {'language': 1, 'message': '満員です'})
        for line in ['1 Full', '0 満員です', '2 Full', '0 roomFull', '0 Full (fallback)']:
            with self.subTest(line=line), self.assertRaises(RuntimeError):
                qa.Observer('guest16', 'Tokyo', ['Full', '満員です']).event('Shiosai refused • roomFull ' + line, 2)

    def test_unaccepted_client_must_stay_isolated_until_retry_authorized(self):
        for event in ['joined • guest', 'peer joined • count 1', 'avatar synchronized', 'visible • Tokyo 1',
                      'roster • Tokyo self=8 peers=0', 'prejoin • Schedule', 'prejoin • Pose', 'retry • guest']:
            with self.subTest(event=event), self.assertRaises(RuntimeError):
                guest = qa.Observer('guest16', 'Tokyo', ['Full'])
                guest.event('Shiosai refused • roomFull 0 Full', 0)
                guest.event('Shiosai '+event, 1)

    def test_duplicate_refusal_or_retry(self):
        host = player(0, [])
        host.allow_denial = True
        host.event('Shiosai denied • full id=-67', 2)
        self.assertRaises(RuntimeError, host.event, 'Shiosai denied • full id=-68', 2)
        guest = qa.Observer('guest16', 'Tokyo', ['Full'])
        guest.event('Shiosai refused • roomFull 0 Full', 2)
        self.assertRaises(RuntimeError, guest.event, 'Shiosai refused • roomFull 0 Full', 2)
        guest.allow_retry = True
        guest.event('Shiosai retry • guest', 3)
        self.assertRaises(RuntimeError, guest.event, 'Shiosai retry • guest', 4)

    def test_kcp_warnings_include_refused_and_unknown_ids(self):
        host, guest = player(0, [7]), player(7, [0])
        qa.check_sends([host, guest], -62)
        host.event('[KCP] Server: RawSend invalid connectionId=-62', 0)
        self.assertRaisesRegex(RuntimeError, '1 refused ID, 0 other', qa.check_sends, [host, guest], -62)
        guest.event('RawSend invalid connectionId=8', 1)
        self.assertRaisesRegex(RuntimeError, '1 refused ID, 1 other', qa.check_sends, [host, guest], -62)


class Room:
    """Fake player logs and clock, including a re-used transport ID for the 17th process."""
    def __init__(self, fault):
        self.now = 0.0
        self.started, self.live = [], []
        self.fault = fault

    def start(self, args, **kwargs):
        assert {'-noaudio', '-batchmode', '-nsj-offline', '-nographics'}.issubset(args)
        p = self.Player(self, args, len(self.started))
        self.started.append(p)
        if len(self.live) == 16:
            assert len(self.started) == 17
            if self.fault != 'no host denial':
                self.live[0].say('denied • full id=' + str(p.identity))
            if self.fault != 'no notice':
                p.say('refused • roomFull 1 満員です')
            if self.fault == 'churn':
                self.live[0].say('roster • Tokyo self=0 peers=-')
                self.live[0].roster()
            if self.fault == 'invalid send':
                self.live[0].say('RawSend invalid connectionId=' + str(p.identity))
        else:
            self.join(p)
        return p

    def join(self, p):
        p.say('joined • ' + ('host' if not self.live else 'guest'))
        for i, other in enumerate(self.live):
            p.say(f'peer joined • count {i+1}')
            p.say('avatar synchronized')
            other.say(f'peer joined • count {len(self.live)}')
            other.say('avatar synchronized')
        self.live.append(p)
        for other in self.live:
            other.roster()

    def sleep(self, dt):
        previous = self.now
        self.now += dt
        if len(self.started) == 17 and len(self.live) == 15:
            p = self.started[-1]
            if p.retry.exists():
                if self.fault != 'no retry':
                    p.say('retry • guest')
                self.join(p)
        if int(previous) != int(self.now):
            for p in self.live:
                p.roster()

    class Player:
        def __init__(self, room, args, index):
            self.room, self.pid, self.identity = room, 4500+index, index * -71
            self.log = Path(args[args.index('-logFile')+1])
            self.mode = 'Tokyo' if '-nsj-tokyo' in args else 'Shiosai'
            self.closed = False
            if index == 16:
                self.retry = Path(args[args.index('-nsj-retry-file')+1])

        def say(self, value):
            with self.log.open('a', encoding='utf-8') as out:
                out.write('Shiosai ' + value + '\n')

        def roster(self):
            ids = sorted(p.identity for p in self.room.live if p is not self)
            if self.room.fault == 'ghost' and len(self.room.started) == 17 and not self.identity and -1136 in ids:
                ids[0] = -1065  # Expected count, with the removed guest in place of the retry.
            self.say(f'roster • {self.mode} self={self.identity} peers=' + (','.join(map(str, ids)) or '-'))

        def poll(self):
            return 0 if self.closed else None

        def wait(self, timeout):
            assert self.closed

        def terminate(self):
            self.closed = True
            if self in self.room.live:
                self.room.live.remove(self)
                for other in self.room.live:
                    other.roster()


class RehearsalTests(unittest.TestCase):
    def run_room(self, mode='Tokyo', fault=None, count=16):
        room = Room(fault)
        with tempfile.TemporaryDirectory() as tmp, redirect_stdout(io.StringIO()), \
                patch.object(qa.subprocess, 'Popen', room.start), \
                patch.object(qa.subprocess, 'run', side_effect=AssertionError('unexpected process')), \
                patch.object(qa.sys, 'platform', 'win32'), patch.object(qa.time, 'monotonic', lambda: room.now), \
                patch.object(qa.time, 'sleep', room.sleep), patch.object(qa, 'translations', lambda: ['Full', '満員です']):
            try:
                return qa.rehearse(Path('unused'), Path(tmp), mode, count, 5, count == 16)
            finally:
                self.assertTrue(all(p.closed for p in room.started))
                self.assertLessEqual(len(room.started), 17)

    def test_all_directed_edges_refusal_and_same_process_retry(self):
        for mode in ['Tokyo', 'Shiosai']:
            result = self.run_room(mode)
            stages = result['stages'][-4:]
            self.assertEqual([s['relationships'] for s in stages], [240, 240, 210, 240])
            self.assertEqual([s['stage'] for s in stages], ['steady', 'refused', 'departure', 'restored'])
            self.assertEqual(result['retry_pid'], 4516)
            self.assertEqual(result['retry_id'], result['denied'])
            self.assertEqual(result['invalid_sends'], 0)
            for stage in stages:
                players = stage['players']
                for observer in players:
                    self.assertEqual(set(observer['visible']), {p['self'] for p in players if p is not observer})

    def test_small_room_has_no_refusal(self):
        self.assertEqual(self.run_room(count=2)['stages'][-1]['relationships'], 2)
        self.assertEqual(self.run_room(count=4)['stages'][-1]['relationships'], 6)

    def test_negative_paths(self):
        for fault in ['ghost', 'churn', 'no notice', 'no host denial', 'no retry', 'invalid send']:
            with self.subTest(fault=fault), self.assertRaises(RuntimeError):
                self.run_room(fault=fault)


if __name__ == '__main__':
    unittest.main()
