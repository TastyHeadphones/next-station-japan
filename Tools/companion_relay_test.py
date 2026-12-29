"""Companion impairment checks with synthetic data only. No player or editor launches."""
from contextlib import closing, redirect_stderr, redirect_stdout
import io
import json
from pathlib import Path
import socket
import sys
import tempfile
import unittest
from unittest.mock import Mock, patch

if __package__:
    from . import check_journey as journey
    from . import companion_relay as net
else:
    import check_journey as journey
    import companion_relay as net


class ScheduleTests(unittest.TestCase):
    def test_per_direction_pattern_is_repeatable_independent_of_interleaving(self):
        first = net.PacketSchedule()
        second = net.PacketSchedule()
        for i in range(1, 101):
            for direction in (net.HOST, net.GUEST):
                first.enqueue(direction, bytes([i]), 0)
        for direction in (net.GUEST, net.HOST):
            for i in range(1, 101):
                second.enqueue(direction, bytes([i]), 0)
        for direction, loss in ((net.GUEST, {22, 47, 72, 97}), (net.HOST, {15, 40, 65, 90})):
            def samples(schedule):
                return {p[0]: due // net.NS_PER_MS for due, _, lane, p, _ in schedule.pending if lane == direction}
            values = samples(first)
            self.assertEqual(values, samples(second))
            self.assertEqual(set(range(1, 101)) - values.keys(), loss)
            self.assertEqual((min(values.values()), max(values.values())), (50, 90))
            self.assertEqual(first.lanes[direction].dropped, 4)
            self.assertEqual(first.lanes[direction].received, 100)

    def test_due_order_ties_and_failed_forwarding(self):
        schedule = net.PacketSchedule()
        for index in range(1, 43):
            schedule.enqueue(net.GUEST, bytes([index]), 100)
        calls = []
        schedule.dispatch(50_000_099, lambda d, p: calls.append(p[0]))
        self.assertFalse(calls)
        with self.assertRaises(OSError):
            schedule.dispatch(50_000_100, Mock(side_effect=OSError()))
        self.assertEqual(schedule.lanes[net.GUEST].forwarded, 0)
        schedule.dispatch(50_000_100, lambda d, p: calls.append(p[0]))
        self.assertEqual(calls, [1, 42])
        schedule.dispatch(90_000_100, lambda d, p: calls.append(p[0]))
        self.assertEqual(len(calls), 41)
        self.assertFalse(schedule.pending)
        self.assertEqual(schedule.lanes[net.GUEST].summary()["pendingAtStop"], 0)

    def test_payload_and_queue_bounds(self):
        schedule = net.PacketSchedule()
        for size in (0, net.MAX_DATAGRAM + 1):
            self.assertRaises(RuntimeError, schedule.enqueue, net.HOST, bytes(size), 0)
        with self.assertRaisesRegex(RuntimeError, "queue full"):
            for _ in range(net.MAX_PENDING * 2):
                schedule.enqueue(net.GUEST, b"fixture", 0)
        self.assertEqual(len(schedule.pending), net.MAX_PENDING)

    def test_unprivileged_numeric_target_only_and_no_empty_pass(self):
        for port in (0, 1023, -1, 65536, "127.0.0.1", "9876", 1234.5, True):
            self.assertRaises(ValueError, net.CompanionRelay, port)
        relay = net.CompanionRelay(28441)
        self.assertRaises(RuntimeError, relay.verify)
        for _ in range(25):
            relay.schedule.enqueue(net.GUEST, b"one-way", 0)
        relay.schedule.dispatch(51_000_000, lambda d, p: None)
        relay.schedule.dispatch(95_000_000, lambda d, p: None)
        with self.assertRaisesRegex(RuntimeError, net.HOST):
            relay.verify()


def udp():
    sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    sock.bind((net.LOOPBACK, 0))
    sock.settimeout(1)
    return sock


class RelayTests(unittest.TestCase):
    def test_pinned_guest_and_host_only(self):
        with udp() as host, closing(net.CompanionRelay(host.getsockname()[1])) as relay:
            relay.open()
            self.assertEqual(relay._socket.getsockname(), (net.LOOPBACK, relay.port))
            relay._receive(b"a", host.getsockname())  # no guest yet
            relay._receive(b"b", ("127.0.0.2", 32123))  # synthetic input, never sent
            relay._receive(b"c", (net.LOOPBACK, relay.port))
            self.assertIsNone(relay.guest_port)
            with udp() as a, udp() as b:
                relay._receive(b"valid", a.getsockname())
                relay._receive(b"wrong guest", b.getsockname())
                self.assertEqual(relay.guest_port, a.getsockname()[1])
            self.assertEqual(relay.ignored, 4)
            self.assertEqual(len(relay.schedule.pending), 1)
        self.assertEqual(relay.summary()[net.GUEST]["pendingAtStop"], 1)
        self.assertFalse(relay.schedule.pending)
        relay.close()
        self.assertRaises(RuntimeError, relay.open)

    def test_local_udp_roundtrip_and_socket_release(self):
        with udp() as host, udp() as guest:
            with closing(net.CompanionRelay(host.getsockname()[1])) as relay:
                relay.open()
                address = (net.LOOPBACK, relay.port)
                bound = relay._socket
                self.assertNotEqual(relay.port, relay.host_port)
                for src, dst, lost in ((guest, host, 22), (host, guest, 15)):
                    for i in range(1, 26):
                        src.sendto(bytes([i]), address)
                    relay.pump(.18)
                    packets = [dst.recvfrom(2048) for _ in range(24)]
                    self.assertEqual({sender for _, sender in packets}, {address})
                    self.assertEqual({p[0] for p, _ in packets}, set(range(1, 26)) - {lost})
                relay.verify()
                report = relay.summary()
                for lane in (net.HOST, net.GUEST):
                    self.assertEqual(report[lane]["forwarded"], 24)
                    self.assertEqual(report[lane]["dropped"], 1)
                    self.assertGreaterEqual(report[lane]["observedDelayMs"]["min"], 50)
            self.assertEqual(bound.fileno(), -1)

    def test_only_guest_is_rerouted_and_failed_start_releases_socket(self):
        with tempfile.TemporaryDirectory() as temp, udp() as host:
            root = Path(temp)
            port = host.getsockname()[1]
            (root / "host.ready").write_text("0")
            relay = net.CompanionRelay(port)
            player = Mock()
            player.poll.return_value = None
            with patch.object(journey.subprocess, "Popen", side_effect=[player, OSError("fixture")]) as launch, \
                    redirect_stdout(io.StringIO()), self.assertRaisesRegex(OSError, "fixture"):
                journey.rehearse(root / "unused", root, "companion", port, relay=relay)
            for invocation, expected in zip(launch.call_args_list, [port, relay.port]):
                args = invocation.args[0]
                self.assertEqual(args[args.index("-nsj-lab-port") + 1], str(expected))
                for flag in ("-noaudio", "-nsj-offline", "-nographics", "-batchmode", "-nsj-companion"):
                    self.assertIn(flag, args)
            self.assertEqual(launch.call_count, 2)
            player.terminate.assert_called_once()
            with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as check:
                check.bind((net.LOOPBACK, relay.port))

    def test_cli_rejects_other_cases_and_invalid_ports_before_launch(self):
        for options in ([], ["--case", "tickets"], ["--case", "platform"],
                        ["--case", "companion", "--port", "1023"], ["--case", "companion", "--port", "65536"]):
            with patch.object(sys, "argv", ["journey", "--exe", "unused", "--impaired", *options]), \
                    patch.object(journey.subprocess, "Popen") as launch, redirect_stderr(io.StringIO()):
                with self.assertRaises(SystemExit) as error:
                    journey.main()
                self.assertEqual(error.exception.code, 2)
                launch.assert_not_called()

    def test_cli_keeps_baseline_and_reports_opt_in_conditions(self):
        with tempfile.TemporaryDirectory() as temp, redirect_stdout(io.StringIO()):
            root = Path(temp)
            exe = root / "Mock.app/Contents/MacOS/Lab"
            exe.parent.mkdir(parents=True)
            exe.touch()
            data = exe.parents[1] / "Resources/Data" if sys.platform == "darwin" else exe.with_name("Lab_Data")
            (data / "Managed").mkdir(parents=True)
            (data / "Managed/Shiosai.NetworkLab.dll").touch()
            out = root / "evidence.json"
            for enabled in (False, True):
                argv = ["journey", "--exe", str(exe), "--case", "companion", "--report", str(out)]
                if enabled:
                    argv.append("--impaired")
                with patch.object(sys, "argv", argv), patch.object(journey, "rehearse", return_value={}) as run:
                    journey.main()
                evidence = json.loads(out.read_text())
                self.assertEqual(run.call_args.kwargs["relay"] is not None, enabled)
                self.assertEqual("relay" in evidence, enabled)
                if enabled:
                    self.assertEqual(evidence["relay"]["address"], "127.0.0.1")
                    self.assertEqual(evidence["relay"]["dropEvery"], 25)


if __name__ == "__main__":
    unittest.main()
