"""Interrupt ticket consent during the silent companion bench trial on macOS."""
import argparse
from dataclasses import dataclass
import json
import math
import os
from pathlib import Path
import re
import sys
import tempfile
import time

if __package__:
    from . import check_journey as journey
    from .companion_relay import CompanionRelay, GAP_MS, NS_PER_MS
else:
    import check_journey as journey
    from companion_relay import CompanionRelay, GAP_MS, NS_PER_MS


REJECTED = "host.review.rejected1"
ACCEPTED = "host.review.accepted"
LOG_PREFIX = "Journey lab • ticket review "
PHASES = tuple(f"ticket-{code}" for code in journey.TICKET_LANGUAGES) + ("confirm",)


class TicketGap(CompanionRelay):
    """Only interrupt while the guest waits and the original ticket is on screen."""
    def __init__(self, root, port):
        super().__init__(port)
        self.root = root
        self.observed_ms = {}

    def pump(self, seconds):
        if (self.gap_start is None and (self.root / "views" / f"{PHASES[0]}-host.png").is_file()
                and (self.root / "guest.pair.confirm").is_file()):
            if (self.root / "host.pair.confirm").exists() or (self.root / REJECTED).exists():
                raise RuntimeError("Missed the original ticket preview")
            self.interrupt()
            print("Interrupted both loopback directions during host ticket review", flush=True)
        if self.gap_start is not None:
            for event in (REJECTED, ACCEPTED):
                if event not in self.observed_ms and (self.root / event).is_file():
                    self.observed_ms[event] = round((time.monotonic_ns() - self.gap_start) / NS_PER_MS, 2)
        super().pump(seconds)

    def summary(self):
        result = super().summary()
        if self.gap_start is not None:
            result.update(profile="ticket-preview-gap-v1", markerObservedMsAfterInterruption=self.observed_ms)
        return result


@dataclass(frozen=True)
class Review:
    phase: str
    frame: int
    sequence: int
    age: float
    previous: float
    reviews: int


def read_review(line, *, expired=False, accepted=False):
    """Parse BenchTicketReview's capture, stale rejection or single acceptance."""
    prefix = "first=True second=False " if accepted else "" if expired else LOG_PREFIX
    state = ("offered=0/11 expired=True left=False ready=False shown=False" if expired else
             "offered=11/11 expired=False left=False ready=True shown=True")
    match = re.fullmatch(prefix + r"([\w-]+) frame=(\d+) seq=(\d+) age=(\d+[.,]\d{3}) "
                         r"priorAge=(\d+[.,]\d{3}) " + state + r" reviews=([01])", line)
    if not match:
        raise RuntimeError(f"Invalid ticket review evidence: {line}")
    phase, frame, seq, age, prior, reviews = match.groups()
    result = Review(phase, int(frame), int(seq), float(age.replace(",", ".")),
                    float(prior.replace(",", ".")), int(reviews))
    if (phase not in PHASES or result.frame <= 0 or result.sequence >= 2**32 or
            not math.isfinite(result.age) or not math.isfinite(result.previous)):
        raise RuntimeError(f"Invalid ticket review timing: {line}")
    return result


def verify_review(steps, relay, frames):
    relay.verify_interruption()
    events = {key for key in steps if key.startswith("host.review.")}
    if events != {REJECTED, ACCEPTED}:
        raise RuntimeError(f"Expected one expiry and one confirmation, got {events}")
    observed = relay.observed_ms
    if not (0 < observed.get(REJECTED, -1) < GAP_MS <= observed.get(ACCEPTED, -1)):
        raise RuntimeError(f"Rejection and acceptance must straddle the relay restart, got {observed}")
    # Polling can give consecutive markers the same timestamp.
    order = ("host.pair.offer", REJECTED, "host.pair.confirm", ACCEPTED, "host.pair.platform")
    times = [steps.get(key, {}).get("seconds", -1) for key in order]
    if not all(math.isfinite(t) and t >= 0 for t in times) or times != sorted(times):
        raise RuntimeError("Preview expiry did not precede the host's move")
    old = read_review(steps[REJECTED]["value"], expired=True)
    new = read_review(steps[ACCEPTED]["value"], accepted=True)
    if old.reviews != 0 or min(old.age, old.previous) < 1.5:
        raise RuntimeError(f"Expected an uninterrupted stale interval of at least 1.5 seconds, got {old}")
    # The player prints to three decimal places. Match the unsigned sequence
    # rollover comparison in RideSession.Newer.
    if (new.reviews != 1 or new.phase != "confirm" or new.age > .350 or
            not 0 < (new.sequence - old.sequence) % (1 << 32) < (1 << 31)):
        raise RuntimeError(f"Expected a fresh explicit confirmation after expiry, got {new}")
    captures = [read_review(line) for line in frames]
    if tuple(c.phase for c in captures) != PHASES:
        raise RuntimeError("Expected one ordered live readback per ticket language")
    previous = 0
    for c in captures:
        if not (previous < c.frame < new.frame and c.frame != old.frame and
                c.reviews == int(c.frame > old.frame) and max(c.age, c.previous) <= 1.5):
            raise RuntimeError(f"Out-of-order or stale translated capture: {c}")
        previous = c.frame
    # The final PNG can itself stall, so the rejection can follow all readbacks.
    # Even then, the actual opt-in has to use a new post-readback packet.
    if (captures[0].frame >= old.frame or
            not 0 < (new.sequence - captures[-1].sequence) % (1 << 32) < (1 << 31)):
        raise RuntimeError("Missing live preview before expiry or new pose after the last readback")


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--exe", type=Path, required=True, help="Executable inside the isolated companion trial .app")
    parser.add_argument("--port", type=int, default=34548, help="Host loopback UDP port (default 34548)")
    parser.add_argument("--report", type=Path, required=True, help="New JSON file outside any app bundle")
    args = parser.parse_args(argv)
    exe = args.exe.resolve(strict=True)
    if not exe.is_file() or not os.access(exe, os.X_OK) or len(exe.parents) < 3:
        raise ValueError("Expected an executable companion trial player")
    journey.companion_app(exe)
    if args.report.exists() or args.report.is_symlink():
        raise FileExistsError(f"Preserve the previous report at {args.report}")
    report = args.report.resolve()
    if report.suffix.lower() != ".json" or any(p.suffix.lower() == ".app" for p in report.parents):
        raise ValueError("Choose a .json file outside application bundles")

    with tempfile.TemporaryDirectory(prefix="nsj-review-gap-") as folder:
        root = Path(folder)
        relay = TicketGap(root, args.port)
        report.parent.mkdir(parents=True, exist_ok=True)
        # Reuse the native -noaudio -nsj-offline runner and all normal bench
        # checks. Leave its separate boarding interruption mode switched off.
        steps = journey.rehearse(exe, root, "companion", args.port, views=True, bench=True, relay=relay)
        frames = [line for line in (root / "host.log").read_text(encoding="utf-8", errors="replace").splitlines()
                  if line.startswith(LOG_PREFIX)]
        verify_review(steps, relay, frames)
        hashes = journey.save_views(root, root / "validated", "companion", bench=True)
        result = dict(case="companion", bench=True, platform=sys.platform, transport="KCP loopback",
                      port=args.port, audio=False, relay=relay.summary(), ticketReviewFrames=frames,
                      method=f"Drop both directions for {GAP_MS} ms during ticket 11 review. Check stale rejection, "
                             "fresh consent exactly once, then paired boarding and seating. "
                             "Marker times are observations by the polling process.",
                      steps=steps, captureSha256=hashes, capturePipeline=journey.capture_pipeline(root, hashes))
    payload = json.dumps(result, indent=2, ensure_ascii=False, allow_nan=False)
    with report.open("x", encoding="utf-8") as output:
        output.write(payload + "\n")
    print("Verified one forced expiry, fresh consent and", len(hashes), "views. Saved", report)


if __name__ == "__main__":
    main()
