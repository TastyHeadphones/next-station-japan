import hashlib
import json
from pathlib import Path
import shutil
import tempfile
import unittest

if __package__:
    from . import check_polish as polish
    from .platform_pixels_test import frame
else:
    import check_polish as polish
    from platform_pixels_test import frame


def store(folder, report):
    (folder / "report.json").write_text(json.dumps(report))


def put(folder, report, key, level, ceiling):
    data = frame((level, level, level), ceiling=ceiling)
    (folder / (key + ".png")).write_bytes(data)
    report["sha256"][key] = hashlib.sha256(data).hexdigest()


class PolishTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        work = tempfile.TemporaryDirectory()
        cls.addClassCleanup(work.cleanup)
        cls.root = Path(work.name)
        for version, high in (("0.8.5", 100), ("0.8.6", 94)):
            folder = cls.root / version
            folder.mkdir()
            report = {
                "version": version, "renderer": "Metal", "resolution": "1920 × 1080",
                "method": "still camera, stopped simulation, normal crowd, no HUD",
                "custom": polish.CUSTOM, "views": polish.VIEWS, "sha256": {}, "floor": {},
                "measurements": [{"view": name, "preset": quality, "cameraRenders": 120,
                                  "intervalsUs": [16000]*120}
                                 for name in polish.LINES.values()
                                 for quality in ("Low", "Balanced", "High", "Ultra")],
            }
            for code in polish.LINES:
                # The top rows are unique. Only the bottom 96 of the 224
                # sampled rows respond to the selected settings.
                for suffix, level in zip(polish.SCALES, (35, 55, high, 125, 90, 60, 68)):
                    put(folder, report, code + suffix, level, 1 + len(report["sha256"]))
                report["floor"][code] = polish.inspect_floor(folder, code)
            store(folder, report)

    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        self.before = self.root / "0.8.5"
        self.after = Path(work.name) / "0.8.6"
        shutil.copytree(self.root / "0.8.6", self.after)
        self.doc = json.loads((self.after / "report.json").read_text())

    def test_reduced_strength_even_when_same_fraction_of_floor_changes(self):
        result = polish.compare(self.before, self.after)
        self.assertEqual(json.loads(json.dumps(result)), result)
        self.assertFalse(result["mita"]["camera_moved"])
        self.assertEqual(set(result["floor"]), set("MTCI"))
        for row in result["floor"].values():
            self.assertAlmostEqual(row["reduction_percent"], 60.0)
            self.assertAlmostEqual(row["after"]["reflections"]["changed_fraction"], 96/224)
            self.assertAlmostEqual(row["after"]["detail"]["mean_abs_rgb"], 8*96/224)

    def test_mita_camera_movement_and_width_disclosed(self):
        self.doc["views"]["I"] = "(-30.680, 0.000, -116.000) yaw=-18 pitch=4"
        store(self.after, self.doc)
        result = polish.compare(self.before, self.after)
        self.assertTrue(result["mita"]["camera_moved"])
        self.assertEqual(result["mita"]["site_delta_xz_m"], [.25, 0])
        self.assertEqual(result["mita"]["island"]["0.8.5"]["width_m"], 9.5)
        self.assertEqual(result["mita"]["island"]["0.8.6"]["width_m"], 9)

    def test_rejects_unrelated_camera_change_and_invalid_settings(self):
        for key, field, value in (
            ("views", "I", "(-30.679, 0.000, -116.000) yaw=-18 pitch=4"),
            ("views", "I", "(-30.930, 0.000, -116.000) yaw=-19 pitch=4"),
            ("views", "M", "(219.420, 0.000, 210.500) yaw=14 pitch=3"),
            ("views", "C", "unknown"), ("views", "T", None),
            ("custom", "off", "Low without reflections"),
        ):
            with self.subTest(field=field, value=value):
                change = {**self.doc, key: {**self.doc[key], field: value}}
                store(self.after, change)
                with self.assertRaises(RuntimeError):
                    polish._metadata(self.after, "0.8.6")
        for key, value in (("renderer", "Vulkan"), ("method", "moving"), ("version", "0.8.5"),
                           ("measurements", self.doc["measurements"][::-1]), ("resolution", "1280 × 720")):
            store(self.after, {**self.doc, key: value})
            with self.assertRaises(RuntimeError):
                polish._metadata(self.after, "0.8.6")

    def test_rechecks_hash_even_outside_measured_pair(self):
        (self.after / "M0.png").write_bytes(frame((100, 100, 100), ceiling=91))
        with self.assertRaisesRegex(RuntimeError, "digest for M0.png"):
            polish._metadata(self.after, "0.8.6")

    def test_rejects_stale_metrics_on_valid_files(self):
        self.doc["floor"]["M"]["reflections"]["mean_abs_rgb"] = .1
        store(self.after, self.doc)
        with self.assertRaisesRegex(RuntimeError, "disagree"):
            polish.compare(self.before, self.after)

    def test_cannot_pass_by_switching_off_reflections_or_detail(self):
        for key, level, label in (("M2", 90, "reflections"), ("Mlit", 60, "detail")):
            with self.subTest(pair=label):
                put(self.after, self.doc, "M2", 94, 88)
                put(self.after, self.doc, key, level, 95)
                store(self.after, self.doc)
                with self.assertRaisesRegex(RuntimeError, "unchanged for " + label):
                    polish.compare(self.before, self.after)

    def test_higher_response_fails_despite_valid_report_and_images(self):
        put(self.after, self.doc, "M2", 105, 182)
        self.doc["floor"]["M"] = polish.inspect_floor(self.after, "M")
        store(self.after, self.doc)
        with self.assertRaisesRegex(RuntimeError, "Marunouchi .*did not decrease"):
            polish.compare(self.before, self.after)


if __name__ == "__main__":
    unittest.main()
