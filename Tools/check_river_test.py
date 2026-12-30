"""Offline checks for the two views of Ōchanomizu on a live timetable."""
import tempfile
import unittest
from pathlib import Path

if __package__:
    from .check_journey import capture_pipeline, verify_river
else:
    from check_journey import capture_pipeline, verify_river


class CapturePipelineTests(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name)
        self.host = self.root / "host.log"
        self.guest = self.root / "guest.log"
        self.host_line = "Journey lab • host captures=2 peak=2 maxCompletionMs=842.5 asyncGPU=True\n"
        self.guest_line = "Journey lab • guest captures=1 peak=1 maxCompletionMs=94,0 asyncGPU=False\n"
        self.views = {"a-host.png": "", "b-host.png": "", "a-guest.png": ""}

    def test_native_and_fallback_timings_follow_actual_roles(self):
        self.host.write_text(self.host_line, encoding="utf-8")
        self.guest.write_text(self.guest_line, encoding="utf-8")
        result = capture_pipeline(self.root, self.views)
        self.assertEqual(result["host"]["peakOutstanding"], 2)
        self.assertEqual(result["guest"]["maxCompletionMs"], 94)
        self.assertTrue(result["host"]["asyncGPU"])
        self.assertFalse(result["guest"]["asyncGPU"])

    def test_prints_bypass_queue_but_translated_arrival_screens_do_not(self):
        self.host.write_text(self.host_line, encoding="utf-8")
        self.guest.write_text(self.guest_line, encoding="utf-8")
        for role in ("host", "guest"):
            for phase in ("portrait", "arrival"):
                self.views[f"{phase}-{role}.png"] = ""
        self.assertEqual(capture_pipeline(self.root, self.views)["host"]["saved"], 2)
        self.views["arrival-ja-host.png"] = ""
        with self.assertRaisesRegex(RuntimeError, "saved 2, expected 3"):
            capture_pipeline(self.root, self.views)

    def test_missing_data_is_not_zero_latency(self):
        self.assertEqual(capture_pipeline(self.root, self.views), {})
        self.guest.write_text(self.guest_line, encoding="utf-8")
        with self.assertRaises(RuntimeError):
            capture_pipeline(self.root, self.views)

    def test_inconsistent_writer_summaries_cannot_pass(self):
        self.guest.write_text(self.guest_line, encoding="utf-8")
        for line in (self.host_line * 2, self.host_line.replace("peak=2", "peak=3"),
                     self.host_line.replace("captures=2", "captures=3"),
                     self.host_line.replace("842.5", "NaN")):
            with self.subTest(line=line), self.assertRaises(RuntimeError):
                self.host.write_text(line, encoding="utf-8")
                capture_pipeline(self.root, self.views)


def observations():
    # Synthetic records in the same station frame, sampled on different ticks.
    steps = {}
    for phase, host, guest in (
        ("banks", "JB 3 x=-5.00 z=2.00 yaw=-90 viewZ=-2.00 viewYaw=90",
         "JC 4 x=-11.50 z=2.00 yaw=90 viewZ=2.00 viewYaw=90"),
        ("meeting", "JB 3 x=-7.72 z=2.00 yaw=-90 viewZ=-2.00 viewYaw=90",
         "JC 4 x=-8.80 z=2.00 yaw=90 viewZ=2.00 viewYaw=90"),
        ("cross", "JC 4 x=-10.32 z=2.00 yaw=-90 viewZ=2.00 viewYaw=-90",
         "JB 3 x=-6.20 z=2.00 yaw=90 viewZ=-2.00 viewYaw=-90"),
        ("across", "JC 4 x=-11.50 z=2.00 yaw=-90 viewZ=2.00 viewYaw=-90",
         "JB 3 x=-5.00 z=2.00 yaw=90 viewZ=-2.00 viewYaw=-90"),
        ("JB.open", "walker 11 2.1 -11.5 3 0 .5 .53", "walker 10 2.2 -5 3 0 .5 .53"),
        ("JB.inside", "walker 26 3.6 -11.5 3 0 .5 .54", "rider 25 3.7 -2.12 3 1.42 .5 .54"),
        ("JB.outside", "walker 44 5 -11.5 3 0 .5 .53", "walker 43 5 -4.61 3 1.41 .5 .53"),
        ("JC.open", "walker 90 2.1 -11.5 3 0 .5 .53", "walker 89 2.1 -4.61 3 0 .5 .53"),
        ("JC.inside", "rider 109 3.7 -14.4 3 1.4 .5 .53", "walker 108 3.7 -4.61 3 0 .5 .53"),
        ("JC.moving", "rider 510 36 -14.4 4.922 0 .61 .54 1.922",
         "walker 511 36.1 -4.61 3 0 .62 .54 2.039"),
        ("JC.next", "hidden 1402 101 -182.6", "hidden 1400 101.1 0"),
    ):
        steps["host.river." + phase] = dict(value=host)
        steps["guest.river." + phase] = dict(value=guest)
    steps["service.river.JB.open"] = dict(value="951.443")
    steps["service.river.JC.open"] = dict(value="1021.153")
    return steps


class RiverReports(unittest.TestCase):
    def test_reciprocal_checks_can_sample_different_instants(self):
        verify_river(observations())

    def test_both_observers_and_both_services_are_required(self):
        for missing in observations():
            steps = observations()
            del steps[missing]
            with self.subTest(missing=missing), self.assertRaises(RuntimeError):
                verify_river(steps)

    def test_disagreement_in_either_camera_or_train_displacement_fails(self):
        for key, value in (
            ("host.river.JC.moving", "rider 510 36 -14.4 14.875 0 1.201 .54 11.875"),
            ("host.river.JC.moving", "rider 510 36 -14.4 4.922 0 1.201 .54 1.922"),
            ("guest.river.JC.moving", "walker 511 36.1 -4.61 3 0 .62 .54 1.922"),
            ("guest.river.JC.moving", "walker 511 36.1 -4.61 3 0 .62 .54 nan"),
            ("guest.river.JC.moving", "walker 511 36.1"),
            ("host.river.JC.moving", "rider 510 36 -14.4 3 0 .61 .54 1.922"),
        ):
            with self.subTest(value=value), self.assertRaises(RuntimeError):
                verify_river({**observations(), key: dict(value=value)})

    def test_rejects_instant_jumps_stale_disappearance_and_wrong_service(self):
        for key, value in (
            ("guest.river.JB.inside", "rider 25 3.7 -2.12 3 0 .5 .54"),
            ("guest.river.JB.outside", "walker 43 5 -4.61 3 0 .5 .53"),
            ("host.river.JC.inside", "rider 109 3.7 -14.4 3 0 .5 .53"),
            ("guest.river.JC.next", "hidden 511 101.1 0"),
            ("host.river.JC.next", "hidden 1402 101 0"),
            ("host.river.JC.next", "rider 1402 101 -14.4 -182.6 0 .5 .53"),
            ("service.river.JC.open", "951.443"),
            ("service.river.JC.open", "missing"),
        ):
            with self.subTest(value=value), self.assertRaises(RuntimeError):
                verify_river({**observations(), key: dict(value=value)})


if __name__ == "__main__":
    unittest.main()
