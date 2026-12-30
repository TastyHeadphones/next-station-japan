"""Filesystem and recorded evidence only, without starting a player or opening sockets."""
import json
from pathlib import Path
import plistlib
import tempfile
import unittest
from unittest.mock import patch

if __package__:
    from . import check_ticket_expiry as expiry
else:
    import check_ticket_expiry as expiry


def evidence(relay):
    relay.gap_start = 1
    for direction in relay.gap_drops:
        relay.gap_drops[direction] = 3
        relay.resumed.add(direction)
    relay.observed_ms = {expiry.REJECTED: 1600, expiry.ACCEPTED: 6100}
    stale = "offered=0/11 expired=True left=False ready=False shown=False reviews=0"
    live = "offered=11/11 expired=False left=False ready=True shown=True"
    steps = {
        "host.pair.offer": dict(seconds=10),
        expiry.REJECTED: dict(seconds=12, value=f"ticket-de frame=45 seq=145 age=1.521 priorAge=1.521 {stale}"),
        "host.pair.confirm": dict(seconds=17),
        expiry.ACCEPTED: dict(seconds=17, value="first=True second=False confirm frame=115 seq=215 "
                              f"age=0.035 priorAge=0.045 {live} reviews=1"),
        "host.pair.platform": dict(seconds=18),
    }
    frames = [f"{expiry.LOG_PREFIX}{phase} frame={n*10} seq={100+n*10} age=0.070 priorAge=0.104 "
              f"{live} reviews={int(n > 4)}" for n, phase in enumerate(expiry.PHASES, 1)]
    return steps, frames


class ReviewEvidence(unittest.TestCase):
    def setUp(self):
        self.relay = expiry.TicketGap(Path("."), 34548)
        self.steps, self.frames = evidence(self.relay)

    def verify(self):
        expiry.verify_review(self.steps, self.relay, self.frames)

    def test_exactly_one_expiry_and_one_fresh_acceptance(self):
        self.verify()
        self.steps[expiry.REJECTED]["value"] = self.steps[expiry.REJECTED]["value"].replace(".", ",").replace(
            "seq=145", "seq=4294967294")
        self.verify()  # decimal comma and unsigned rollover

    def test_expiry_during_final_readback_still_requires_new_consent(self):
        self.frames = [s.replace("reviews=1", "reviews=0") for s in self.frames]
        rejected = self.steps[expiry.REJECTED]
        rejected["value"] = rejected["value"].replace("ticket-de frame=45 seq=145", "confirm frame=105 seq=202")
        self.verify()
        with self.assertRaises(RuntimeError):
            self.steps[expiry.ACCEPTED]["value"] = self.steps[expiry.ACCEPTED]["value"].replace("seq=215", "seq=202")
            self.verify()

    def test_invalid_claims_are_rejected(self):
        for event, before, after in (
                (expiry.REJECTED, "priorAge=1.521", "priorAge=1.499"),
                (expiry.REJECTED, "age=1.521", "age=0.012"),
                (expiry.REJECTED, "shown=False", "shown=True"),
                (expiry.REJECTED, "offered=0/11", "offered=11/11"),
                (expiry.REJECTED, "left=False", "left=True"),
                (expiry.ACCEPTED, "first=True", "first=False"),
                (expiry.ACCEPTED, "second=False", "second=True"),
                (expiry.ACCEPTED, "confirm", "ticket-de"),
                (expiry.ACCEPTED, "age=0.035", "age=0.351"),
                (expiry.ACCEPTED, "seq=215", "seq=200"),
                (expiry.ACCEPTED, "seq=215", "seq=145"),
                (expiry.ACCEPTED, "frame=115", "frame=100"),
                (expiry.ACCEPTED, "reviews=1", "reviews=0")):
            with self.subTest(before=before, after=after):
                marker = self.steps[event]
                with patch.dict(marker, value=marker["value"].replace(before, after)), self.assertRaises(RuntimeError):
                    self.verify()

    def test_readbacks_must_be_live_ordered_and_show_current_review(self):
        for frames in (self.frames[:-1], self.frames[::-1], [self.frames[0]] + self.frames,
                       [s.replace("reviews=1", "reviews=0") for s in self.frames],
                       [s.replace("ready=True", "ready=False") for s in self.frames]):
            with self.assertRaises(RuntimeError):
                expiry.verify_review(self.steps, self.relay, frames)

    def test_no_credit_for_early_or_repeated_confirmation(self):
        with patch.dict(self.steps, {"host.review.rejected2": {}}), self.assertRaises(RuntimeError):
            self.verify()
        with patch.dict(self.steps["host.pair.platform"], seconds=13), self.assertRaises(RuntimeError):
            self.verify()
        for key, time in ((expiry.REJECTED, expiry.GAP_MS), (expiry.ACCEPTED, expiry.GAP_MS-1)):
            with patch.dict(self.relay.observed_ms, {key: time}), self.assertRaises(RuntimeError):
                self.verify()
        self.relay.resumed.pop()
        with self.assertRaises(RuntimeError):
            self.verify()


class ExpiryRunner(unittest.TestCase):
    def setUp(self):
        # The simulated rehearsal must not print a real-player success claim.
        output = patch.object(expiry, "print", create=True)
        output.start()
        self.addCleanup(output.stop)
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name).resolve()
        self.relay = expiry.TicketGap(self.root, 34548)
        self.app = self.root / "Trial.app"
        self.exe = self.app / "Contents/MacOS/Trial"
        self.report = self.root / "Verification/Expiry.json"
        self.exe.parent.mkdir(parents=True)
        self.exe.touch(mode=0o700)
        (self.app / "Contents/Info.plist").write_bytes(plistlib.dumps(
            dict(CFBundleIdentifier=expiry.journey.COMPANION_ID, CFBundleExecutable=self.exe.name)))
        self.lab = self.app / "Contents/Resources/Data/Managed/Shiosai.NetworkLab.dll"
        self.lab.parent.mkdir(parents=True)
        self.lab.touch()
        for target, name, value in ((expiry.sys, "platform", "darwin"), (expiry.journey, "rehearse", None),
                                    (expiry.journey, "save_views", None), (expiry.CompanionRelay, "pump", None)):
            mocked = patch.object(target, name, value) if value else patch.object(target, name, autospec=True)
            self.addCleanup(mocked.stop)
            mocked.start()

    def run_check(self, port=34548, report=None):
        expiry.main(["--exe", str(self.exe), "--port", str(port), "--report", str(report or self.report)])

    def test_only_first_live_preview_triggers(self):
        (self.root / "views").mkdir()
        (self.root / "views/ticket-zh-Hans-host.png").touch()
        with patch.object(self.relay, "interrupt") as interrupt:
            self.relay.pump(.12)
            interrupt.assert_not_called()
            (self.root / "guest.pair.confirm").touch()
            (self.root / expiry.REJECTED).touch()
            with self.assertRaises(RuntimeError):
                self.relay.pump(.12)
            (self.root / expiry.REJECTED).unlink()
            interrupt.side_effect = lambda: setattr(self.relay, "gap_start", 1)
            self.relay.pump(.12)
            (self.root / expiry.REJECTED).touch()
            self.relay.pump(.12)
            self.assertIn(expiry.REJECTED, self.relay.observed_ms)
            interrupt.assert_called_once()

    def test_report_includes_actual_markers_and_hashes(self):
        def rehearsal(exe, root, case, port, *, views, bench, relay):
            self.assertEqual((exe, case, port, views, bench), (self.exe, "companion", 34549, True, True))
            self.assertEqual(relay.host_port, port)
            steps, frames = evidence(relay)
            (root / "host.log").write_text("unrelated\n" + "\n".join(frames), encoding="utf-8")
            return steps
        expiry.journey.rehearse.side_effect = rehearsal
        expiry.journey.save_views.return_value = {"confirm-host.png": "abc"}
        self.run_check(34549)
        result = json.loads(self.report.read_text(encoding="utf-8"))
        self.assertFalse(result["audio"])
        self.assertEqual(result["relay"]["profile"], "ticket-preview-gap-v1")
        self.assertIn(expiry.REJECTED, result["steps"])
        self.assertEqual(len(result["ticketReviewFrames"]), 10)
        self.assertEqual(result["captureSha256"]["confirm-host.png"], "abc")
        with self.assertRaises(FileExistsError):
            self.run_check()
        expiry.journey.rehearse.assert_called_once()

    def test_invalid_targets_fail_before_launch(self):
        alias = self.root / "unsafe"
        alias.symlink_to(self.app)
        dangling = self.root / "dangling.json"
        dangling.symlink_to(self.report)
        for target in (self.exe, dangling, alias / "wrong.json", self.root / "wrong.txt"):
            with self.assertRaises((FileExistsError, ValueError)):
                self.run_check(report=target)
        with self.assertRaises(ValueError):
            self.run_check(80)
        self.lab.unlink()
        with self.assertRaises(RuntimeError):
            self.run_check()
        expiry.journey.rehearse.assert_not_called()


if __name__ == "__main__":
    unittest.main()
