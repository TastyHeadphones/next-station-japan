"""One host and one guest on IPv4 loopback, for the disposable KCP companion test."""
from dataclasses import dataclass
import heapq
import select
import socket
import time


LOOPBACK = "127.0.0.1"
GUEST = "guestToHost"
HOST = "hostToGuest"
DELAY_MS = 70
JITTER_MS = 20
DROP_PERIOD = 25
DROP_AT = {GUEST: 22, HOST: 15}
MAX_DATAGRAM = 2048  # KCP's UDP MTU is smaller. Do not truncate larger datagrams.
MAX_PENDING = 256
NS_PER_MS = 1_000_000


@dataclass
class Lane:
    received: int = 0
    dropped: int = 0
    forwarded: int = 0
    total_ns: int = 0
    min_ns: int = None
    max_ns: int = 0

    def delivered(self, elapsed):
        self.forwarded += 1
        self.total_ns += elapsed
        self.min_ns = elapsed if self.min_ns is None else min(self.min_ns, elapsed)
        self.max_ns = max(self.max_ns, elapsed)

    def summary(self):
        return {
            "received": self.received, "forwarded": self.forwarded, "dropped": self.dropped,
            "pendingAtStop": self.received - self.dropped - self.forwarded,
            "observedDelayMs": None if not self.forwarded else {
                "min": round(self.min_ns / NS_PER_MS, 3),
                "mean": round(self.total_ns / self.forwarded / NS_PER_MS, 3),
                "max": round(self.max_ns / NS_PER_MS, 3),
            },
        }


class PacketSchedule:
    """Deterministic per-direction impairment, independent of interleaving or wall clock."""
    def __init__(self):
        self.lanes = {GUEST: Lane(), HOST: Lane()}
        self.pending = []
        self.peak = 0
        self.order = 0

    def enqueue(self, direction, payload, now):
        if not 0 < len(payload) <= MAX_DATAGRAM:
            raise RuntimeError("Invalid KCP lab datagram size")
        lane = self.lanes[direction]
        index = lane.received + 1
        if index % DROP_PERIOD == DROP_AT[direction]:
            lane.received += 1
            lane.dropped += 1
            return
        if len(self.pending) >= MAX_PENDING:
            raise RuntimeError("Companion relay queue full")
        lane.received += 1
        # Visit all 41 integer delays in a fixed permutation. Offset the two
        # directions so replies do not inherit the request's jitter or loss.
        jitter = ((index - 1) * 17 + (13 if direction == HOST else 0)) % (2 * JITTER_MS + 1) - JITTER_MS
        due = now + (DELAY_MS + jitter) * NS_PER_MS
        self.order += 1
        heapq.heappush(self.pending, (due, self.order, direction, payload, now))
        self.peak = max(self.peak, len(self.pending))

    def dispatch(self, now, send):
        while self.pending and self.pending[0][0] <= now:
            _, _, direction, payload, started = self.pending[0]
            send(direction, payload)
            heapq.heappop(self.pending)
            self.lanes[direction].delivered(now - started)


class CompanionRelay:
    """Synchronous, one-shot relay. Only an integer host port can be configured."""
    def __init__(self, host_port):
        if type(host_port) is not int or not 1024 <= host_port <= 65535:
            raise ValueError("Expected an unprivileged local lab port")
        self.host_port = host_port
        self.port = None
        self.guest_port = None
        self.ignored = 0
        self.schedule = PacketSchedule()
        self._socket = None

    def open(self):
        if self.port is not None:
            raise RuntimeError("Companion relay already used")
        sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        try:
            sock.bind((LOOPBACK, 0))
            port = sock.getsockname()[1]
            if port == self.host_port or port < 1024:
                raise RuntimeError("Invalid ephemeral relay port")
            sock.setblocking(False)
            self._socket = sock
            self.port = port
        except BaseException:
            sock.close()
            raise

    def close(self):
        if self._socket is not None:
            self._socket.close()
            self._socket = None
        self.schedule.pending.clear()

    def _receive(self, packet, sender):
        address, port = sender
        if address != LOOPBACK or port < 1024 or port == self.port:
            self.ignored += 1
            return
        if port == self.host_port:
            if self.guest_port is None:
                self.ignored += 1
                return
            direction = HOST
        else:
            if self.guest_port is None:
                self.guest_port = port
            if port != self.guest_port:
                self.ignored += 1
                return
            direction = GUEST
        self.schedule.enqueue(direction, packet, time.monotonic_ns())

    def _send(self, direction, payload):
        port = self.host_port if direction == GUEST else self.guest_port
        if self._socket.sendto(payload, (LOOPBACK, port)) != len(payload):
            raise RuntimeError("Incomplete KCP relay datagram")

    def pump(self, seconds):
        # Replace the harness's polling sleep. No worker can outlive the test.
        if self._socket is None or not 0 < seconds <= 1:
            raise ValueError("Relay must be open for a bounded polling interval")
        until = time.monotonic_ns() + int(seconds * 1_000_000_000)
        while True:
            now = time.monotonic_ns()
            self.schedule.dispatch(now, self._send)
            if now >= until:
                return
            pending = self.schedule.pending
            deadline = min(until, pending[0][0]) if pending else until
            if select.select([self._socket], [], [], (deadline - now) / 1_000_000_000)[0]:
                try:
                    packet, sender = self._socket.recvfrom(65535)
                except BlockingIOError:
                    continue
                self._receive(packet, sender)

    def verify(self):
        for direction, lane in self.schedule.lanes.items():
            if not lane.forwarded or not lane.dropped or lane.min_ns == lane.max_ns:
                raise RuntimeError(f"Insufficient impaired KCP traffic in {direction}")

    def summary(self):
        return {
            "profile": "companion-v1", "address": LOOPBACK, "hostPort": self.host_port,
            "relayPort": self.port, "guestSourcePort": self.guest_port,
            "oneWayDelayMs": DELAY_MS, "jitterMs": JITTER_MS, "dropEvery": DROP_PERIOD,
            "firstDrop": dict(DROP_AT), "maxQueued": MAX_PENDING, "peakQueued": self.schedule.peak,
            "ignored": self.ignored,
            **{name: lane.summary() for name, lane in self.schedule.lanes.items()},
        }
