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


class OnwardReport(unittest.TestCase):
    def test_controller_sequence_needs_all_languages_and_distinct_views(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            log, images, output = root / "player.log", root / "images", root / "output"
            images.mkdir()
            keys = [f"{code}-{phase}" for code in "en zh-Hans ru es-ES pt-BR de fr ja pl ko".split()
                    for phase in ("stamp", "platform", "book")]
            keys += [f"Case{index}-{step}" for index in range(4) for step in range(3)]
            for key in keys:
                (images / (key + ".png")).touch()
            lines = [f"[WindowTest] Carriage {k}" for k in keys] + ["[WindowTest] PASS-Onward 0.10.3"]
            for bad in (lines[:-1], lines[:7] + lines[8:], [lines[1], lines[0]] + lines[2:]):
                log.write_text("\n".join(bad))
                with self.assertRaisesRegex(RuntimeError, "Incomplete"):
                    platforms.publish_onward(images, log, output)
            log.write_text("\n".join(lines))
            with patch.object(platforms, "verify_png", return_value="identical"):
                with self.assertRaisesRegex(RuntimeError, "Repeated"):
                    platforms.publish_onward(images, log, output)
            self.assertFalse(output.exists())
            with patch.object(platforms, "verify_png", side_effect=lambda p, **kw: p.name):
                platforms.publish_onward(images, log, output)
            report = json.loads((output / "report.json").read_text())
            self.assertEqual(len(report["sha256"]), 42)
            self.assertEqual(report["version"], "0.10.3")
