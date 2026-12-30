"""One host and one guest on IPv4 loopback, for the disposable KCP companion test."""
from dataclasses import dataclass
import heapq
import select
import socket
import threading
import time


LOOPBACK = "127.0.0.1"
GUEST = "guestToHost"
HOST = "hostToGuest"
DELAY_MS = 70
JITTER_MS = 20
DROP_PERIOD = 25
GAP_MS = 5400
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
    """One-shot loopback relay. The controller polls logs separately from UDP."""
    def __init__(self, host_port):
        if type(host_port) is not int or not 1024 <= host_port <= 65535:
            raise ValueError("Expected an unprivileged local lab port")
        self.host_port = host_port
        self.port = None
        self.guest_port = None
        self.ignored = 0
        self.schedule = PacketSchedule()
        self.gap_start = None
        self.gap_drops = {GUEST: 0, HOST: 0}
        self.resumed = set()
        self._socket = None
        self._stop = threading.Event()
        self._lock = threading.Lock()
        self._thread = None
        self._failure = None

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
        self._stop.set()
        if self._thread is not None:
            self._thread.join()
            self._thread = None
        if self._socket is not None:
            self._socket.close()
            self._socket = None
        self.schedule.pending.clear()

    def interrupt(self):
        """One loss burst. Do not release old queued movement when it ends."""
        # Make clearing the queued movement atomic with both receive and send.
        with self._lock:
            self._check_worker()
            if self.gap_start is not None or self.guest_port is None or self._socket is None:
                raise RuntimeError("Expected a live companion relay with no prior interruption")
            self.gap_start = time.monotonic_ns()
            for _, _, direction, _, _ in self.schedule.pending:
                self.schedule.lanes[direction].dropped += 1
                self.gap_drops[direction] += 1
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
        now = time.monotonic_ns()
        if self.gap_start is not None and now - self.gap_start < GAP_MS * NS_PER_MS:
            lane = self.schedule.lanes[direction]
            lane.received += 1
            lane.dropped += 1
            self.gap_drops[direction] += 1
            return
        self.schedule.enqueue(direction, packet, now)

    def _send(self, direction, payload):
        port = self.host_port if direction == GUEST else self.guest_port
        if self._socket.sendto(payload, (LOOPBACK, port)) != len(payload):
            raise RuntimeError("Incomplete KCP relay datagram")
        if self.gap_start is not None:
            self.resumed.add(direction)

    def pump(self, seconds):
        # The directory walker and console can block for longer than a
        # greeting. Keep the original impairment profile running while the
        # controller is reading logs, publishing evidence or waiting here.
        if self._socket is None or not 0 < seconds <= 1:
            raise ValueError("Relay must be open for a bounded polling interval")
        if self._thread is None:
            worker = threading.Thread(target=self._forward, name="CompanionLoopback")
            worker.start()
            self._thread = worker
        self._stop.wait(seconds)
        self._check_worker()

    def _check_worker(self):
        if self._failure is not None:
            raise RuntimeError("Companion relay forwarding failed") from self._failure

    def _forward(self):
        try:
            while not self._stop.is_set():
                with self._lock:
                    now = time.monotonic_ns()
                    self.schedule.dispatch(now, self._send)
                    pending = self.schedule.pending
                    # Bounded idle wait also bounds shutdown with no traffic.
                    wait = min(.05, (pending[0][0] - now) / 1_000_000_000) if pending else .05
                if not select.select([self._socket], [], [], wait)[0]:
                    continue
                try:
                    packet, sender = self._socket.recvfrom(65535)
                except BlockingIOError:
                    continue
                with self._lock:
                    self._receive(packet, sender)
        except BaseException as error:
            self._failure = error
            self._stop.set()

    def verify_interruption(self):
        with self._lock:
            self._check_worker()
            if self.gap_start is None or not all(self.gap_drops.values()) or self.resumed != {GUEST, HOST}:
                raise RuntimeError("Expected loss and subsequent delivery in both directions")

    def verify(self):
        with self._lock:
            self._check_worker()
            for direction, lane in self.schedule.lanes.items():
                if not lane.forwarded or not lane.dropped or lane.min_ns == lane.max_ns:
                    raise RuntimeError(f"Insufficient impaired KCP traffic in {direction}")

    def summary(self):
        with self._lock:
            return self._summary()

    def _summary(self):
        return {
            "profile": "companion-v1" if self.gap_start is None else "boarding-gap-v1",
            **({} if self.gap_start is None else {
                "gapMs": GAP_MS, "gapDrops": dict(self.gap_drops), "resumed": sorted(self.resumed)}),
            "address": LOOPBACK, "hostPort": self.host_port,
            "relayPort": self.port, "guestSourcePort": self.guest_port,
            "oneWayDelayMs": DELAY_MS, "jitterMs": JITTER_MS, "dropEvery": DROP_PERIOD,
            "firstDrop": dict(DROP_AT), "maxQueued": MAX_PENDING, "peakQueued": self.schedule.peak,
            "ignored": self.ignored,
            **{name: lane.summary() for name, lane in self.schedule.lanes.items()},
        }
