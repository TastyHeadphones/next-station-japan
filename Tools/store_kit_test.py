"""Synthetic fixtures for store packaging. No players, renderers or downloads."""
import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

if __package__:
    from . import store_kit as kit
else:
    import store_kit as kit


class StoreKit(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.build, self.out = Path(temp.name) / "sources", Path(temp.name) / "review"
        for name in ("Boarding", "Press", "Walk"):
            (self.build / name).mkdir(parents=True)
        (self.build / kit.MOVIE).write_bytes(b"silent fixture")
        (self.build / "Walk/path.csv").write_text("sample")
        version = "0.10.15"
        board = dict(version=version, records=["[WindowTest] PASS-Boarding 0.10.15 720"],
                     sha256=kit.digest(self.build / kit.MOVIE))
        walk = dict(version=version, points=["station"], sha256={"path.csv": kit.digest(self.build / "Walk/path.csv")})
        press = dict(version=version, audio=False, platform=[1920, 1080], library=[3840, 1240],
                     captures=[f"[WindowTest] {kind} eye=pose" for kind in ("Press T-62", "Press M-86", "Library M-86")],
                     sha256={})
        for name in (*kit.SCREENSHOTS, kit.HERO):
            path = self.build / name
            if path.suffix == ".jpg":
                path.write_bytes(b"\xff\xd8\xff\xc0\x00\x11\x08\x04\x38\x07\x80" + name.encode() + b"\xff\xd9")
                walk["sha256"][path.name] = kit.digest(path)
            else:
                path.write_bytes(name.encode())
                press["sha256"][path.stem] = kit.digest(path)
        for group, report in [("Boarding", board), ("Walk", walk), ("Press", press)]:
            (self.build / group / "report.json").write_text(json.dumps(report))

    def prepare(self, renderer=None):
        def mock_render(directory, video, ffmpeg):
            for names in kit.ART.values():
                for name in names:
                    path = directory / name
                    path.parent.mkdir(exist_ok=True, parents=True)
                    path.write_text(name)
            (directory / "extra.png").touch()
            return "0.10.15"
        with patch.object(kit.check_station_walk, "inspect", return_value={"points": ["station"]}), \
                patch.object(kit, "verify_png", side_effect=lambda p, **opts: kit.digest(p)), \
                patch.object(kit, "render", side_effect=renderer or mock_render):
            return kit.pack(self.build, Path(sys.executable), self.out)

    def test_original_capture_order_hero_and_explicit_groups(self):
        report = self.prepare()
        self.assertEqual(report, json.loads((self.out / "report.json").read_text()))
        self.assertEqual(set(report["groups"]), {"Store", "Icons", "Screenshots", "Library"})
        ordered = sorted((self.out / "Screenshots").iterdir())
        self.assertEqual([p.read_bytes() for p in ordered],
                         [(self.build / name).read_bytes() for name in kit.SCREENSHOTS])
        self.assertEqual((self.out / "Library/library_hero.png").read_bytes(), b"Press/Library-86.png")
        self.assertTrue((self.out / "Proof/Layout.png").exists())
        self.assertEqual(len(report["files"]), 20)
        self.assertFalse(list(self.out.rglob("extra.png")))
        for name, entry in report["files"].items():
            self.assertEqual(entry["sha256"], kit.digest(self.out / name))
        with self.assertRaises(FileExistsError):
            self.prepare()

    def test_swapped_sources_never_published(self):
        for name, other in [("Press/M-86.png", "Press/T-62.png"), (kit.HERO, "Press/M-86.png"),
                            ("Walk/09.jpg", "Walk/11.jpg"), (kit.MOVIE, "Press/T-62.png"),
                            ("Walk/path.csv", "Walk/09.jpg")]:
            with self.subTest(name=name):
                file = self.build / name
                original = file.read_bytes()
                file.write_bytes((self.build / other).read_bytes())
                with self.assertRaisesRegex(ValueError, "capture"):
                    self.prepare()
                self.assertFalse(self.out.exists())
                file.write_bytes(original)

    def test_stale_report_or_changed_camera(self):
        path = self.build / "Press/report.json"
        original = path.read_text()
        for old, new in [("0.10.15", "0.10.14"), ("Library M-86 eye=pose", "Library M-86 eye=other")]:
            path.write_text(original.replace(old, new))
            with self.assertRaises(ValueError):
                self.prepare()
            self.assertFalse(self.out.exists())

    def test_failed_frame_verification_never_leaves_an_output(self):
        with self.assertRaisesRegex(ValueError, "Source still"):
            self.prepare(ValueError("Source still differs from frame 266"))
        self.assertFalse(self.out.exists())
        self.assertEqual(list(self.build.parent.iterdir()), [self.build])


if __name__ == "__main__":
    unittest.main()
