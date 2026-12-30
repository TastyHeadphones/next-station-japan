"""Verify that the offline carriage report fails closed without running a player."""
from pathlib import Path
import json
import tempfile
import unittest
from unittest.mock import patch

if __package__:
    from . import check_platforms as platforms
else:
    import check_platforms as platforms


class CarriageReport(unittest.TestCase):
    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        base = Path(work.name)
        self.source, self.log, self.dest = base / "frames", base / "player.log", base / "result"
        self.source.mkdir()
        records = ["Carriage Receipt", "Carriage Pad", "Carriage Book"]
        for line in "MTCI":
            for i, name in enumerate(("low", "mid", "high"), start=1):
                records.extend([f"Carriage {line}-{name}", f"Anchors {line} car=2 limit={i*12} grips={i}"])
            records.extend([f"Carriage {line}-left", f"Carriage {line}-face",
                            f"Moving {line} hands=3 range=-0.10..0.10 gap=0.0000004"])
        for record in records:
            if record.startswith("Carriage "):
                (self.source / (record.split()[1] + ".png")).touch()
        records.append("PASS-Rail 0.10.2")
        self.text = "".join("[WindowTest] " + r + "\n" for r in records)

    def run_report(self, text):
        self.log.write_text(text)
        with patch.object(platforms, "verify_png", side_effect=lambda p, **kw: p.name):
            platforms.publish_rail(self.source, self.log, self.dest)

    def test_three_anchors_and_all_views(self):
        self.run_report(self.text)
        report = json.loads((self.dest / "report.json").read_text())
        self.assertEqual(len(report["sha256"]), 23)
        self.assertFalse(report["audio"])

    def test_wrong_car_and_missing_rider(self):
        for field in ("car=4 limit=24 grips=2", "car=2 limit=24 grips=1"):
            with self.subTest(field=field), self.assertRaisesRegex(RuntimeError, "crowd progression"):
                self.run_report(self.text.replace("car=2 limit=24 grips=2", field, 1))

    def test_motion_requires_both_directions_and_submillimetre_contact(self):
        for key, bad in [("-0.10", "0.01"), ("..0.10", "..0.02"), ("0.0000004", "0.001")]:
            with self.subTest(key=key), self.assertRaisesRegex(RuntimeError, "moving grip"):
                self.run_report(self.text.replace(key, bad, 1))

    def test_missing_frame(self):
        (self.source / "C-face.png").unlink()
        with self.assertRaisesRegex(RuntimeError, "Incomplete"):
            self.run_report(self.text)
