import hashlib
import json
from pathlib import Path
import struct
import tempfile
import unittest
import zlib

if __package__:
    from .platform_pixels import _unfilter, compare_aisles, compare_straps, compare_walkers, compare_carriages, compare_liveries, compare_platforms, inspect_floor
else:
    from platform_pixels import _unfilter, compare_aisles, compare_straps, compare_walkers, compare_carriages, compare_liveries, compare_platforms, inspect_floor


def frame(rgb, *, alpha=None, ceiling=0, ceiling_rows=800, speck=False, coat=None):
    """Unfiltered frame with a flat floor starting at row 960 and independent ceiling."""
    def chunk(kind, payload):
        return (struct.pack(">I", len(payload)) + kind + payload +
                struct.pack(">I", zlib.crc32(kind + payload)))

    a = b"" if alpha is None else bytes([alpha])
    header = struct.pack(">IIBBBBB", 1920, 1080, 8, 6 if a else 2, 0, 0, 0)
    top = b"\x00" + (bytes([ceiling]*3) + a)*1920
    middle = b"\x00" + (bytes(3) + a)*1920
    bottom = b"\x00" + (bytes(rgb) + a)*1920
    rows = bytearray(top*ceiling_rows + middle*(960-ceiling_rows) + bottom*120)
    if coat:
        for y in range(315, 390):
            start = y*len(top) + 1 + 816*(3+len(a))
            rows[start:start+30*(3+len(a))] = (bytes(coat) + a)*30
    if speck:
        rows[1000*len(bottom) + 1 + 1000*(3+len(a))] ^= 255
    stream = zlib.compress(rows, 1)
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", stream[:10]) +
            chunk(b"IDAT", stream[10:]) + chunk(b"IEND", b""))


class PlatformPixelsTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        for key, rgb in (("2", (20, 30, 40)), ("off", (20, 30, 37)),
                         ("plain", (15, 40, 60)), ("lit", (17, 42, 62))):
            (self.root / f"T{key}.png").write_bytes(frame(rgb))

    def test_independent_pairs_ignore_alpha_and_measure_only_the_strip(self):
        (self.root / "T2.png").write_bytes(frame((20, 30, 40), alpha=255, ceiling=250))
        report = inspect_floor(self.root, "T")
        self.assertEqual(json.loads(json.dumps(report)), report)
        self.assertEqual(report["pixels"], 640*224)
        self.assertEqual(report["reflections"]["changed_pixels"], 640*96)
        self.assertAlmostEqual(report["reflections"]["mean_abs_rgb"], 96/224)
        self.assertAlmostEqual(report["detail"]["changed_fraction"], 96/224)
        self.assertAlmostEqual(report["detail"]["mean_abs_rgb"], 2*96/224)

    def test_identical_detail_pair_fails_even_if_reflections_work(self):
        (self.root / "Tlit.png").write_bytes((self.root / "Tplain.png").read_bytes())
        with self.assertRaisesRegex(RuntimeError, "unchanged for detail"):
            inspect_floor(self.root, "T")

    def test_no_reflection_or_only_unrelated_changes_fail(self):
        for image in (frame((20, 30, 37)), frame((20, 30, 37), alpha=80, ceiling=255),
                      frame((21, 31, 38), speck=True)):
            (self.root / "T2.png").write_bytes(image)
            with self.assertRaisesRegex(RuntimeError, "unchanged for reflections"):
                inspect_floor(self.root, "T")

    def test_damaged_or_absent_frame_is_not_a_visual_difference(self):
        path = self.root / "T2.png"
        damaged = bytearray(path.read_bytes())
        damaged[42] ^= 1
        path.write_bytes(damaged)
        with self.assertRaisesRegex(RuntimeError, "Corrupt PNG chunk"):
            inspect_floor(self.root, "T")
        path.unlink()
        with self.assertRaisesRegex(RuntimeError, "Missing"):
            inspect_floor(self.root, "T")

    def carriage_pair(self):
        before, after = (self.root / name for name in ("before", "after"))
        keys = [line + str(i) for line in "MTCI" for i in (0, 1)]
        for folder, rgb in [(before, (20, 30, 40)), (after, (20, 30, 35))]:
            folder.mkdir()
            data = frame(rgb)
            for key in keys:
                (folder / (key + ".png")).write_bytes(data)
            report = {"version": folder.name, "resolution": "1920 × 1080", "renderer": "Metal",
                      "method": "Ultra", "views": [f"[WindowTest] {k} doors=4 eye=(0,0,0)" for k in keys],
                      "sha256": dict.fromkeys(keys, hashlib.sha256(data).hexdigest())}
            (folder / "report.json").write_text(json.dumps(report))
        return before, after

    def test_walkers_need_matching_commuters_and_both_regions(self):
        before, after = self.carriage_pair()
        with self.assertRaisesRegex(RuntimeError, "walkers"):
            compare_walkers(before, after)
        for folder in (before, after):
            report = folder / "report.json"
            report.write_text(report.read_text().replace("doors=", "commuter="))
        report = after / "report.json"
        meta = json.loads(report.read_text())
        for limit in (435, 690):
            updated = frame((20, 30, 35), ceiling=70, ceiling_rows=limit)
            for key in meta["sha256"]:
                (after / (key + ".png")).write_bytes(updated)
                meta["sha256"][key] = hashlib.sha256(updated).hexdigest()
            report.write_text(json.dumps(meta))
            if limit == 435:
                with self.assertRaisesRegex(RuntimeError, "unchanged for collar"):
                    compare_walkers(before, after)
            else:
                result = compare_walkers(before, after)
                self.assertEqual(len(result["walkers"]), 8)
                for patches in result["walkers"].values():
                    self.assertEqual(set(patches), {"eyes", "collar"})
                    self.assertEqual(patches["eyes"]["changed_fraction"], 1)
        report.write_text(report.read_text().replace("commuter=4", "commuter=5"))
        with self.assertRaisesRegex(RuntimeError, "Mismatched"):
            compare_walkers(before, after)

    def test_hair_and_collar_alone_do_not_count_as_a_sleeve_change(self):
        before, after = self.carriage_pair()
        for folder in (before, after):
            report = folder / "report.json"
            report.write_text(report.read_text().replace("doors=", "commuter="))
        meta = json.loads(report.read_text())
        for limit in (520, 750):
            cloth = frame((20, 30, 35), ceiling=51, ceiling_rows=limit)
            for key in meta["sha256"]:
                (after / (key + ".png")).write_bytes(cloth)
                meta["sha256"][key] = hashlib.sha256(cloth).hexdigest()
            report.write_text(json.dumps(meta))
            if limit == 520:
                with self.assertRaisesRegex(RuntimeError, "M0 sleeve unchanged"):
                    compare_walkers(before, after, tailoring=True)
            else:
                result = compare_walkers(before, after, tailoring=True)
                self.assertEqual(len(result["walkers"]), 8)
                for key, regions in result["walkers"].items():
                    self.assertEqual(set(regions), {"hair", "collar", "sleeve"})
                    self.assertEqual(regions["sleeve"]["changed_fraction"], 1, key)

    def test_shoulder_and_upper_sleeve_each_need_a_change_below_the_head(self):
        before, after = self.carriage_pair()
        for folder in (before, after):
            report = folder / "report.json"
            report.write_text(report.read_text().replace("doors=", "commuter="))
        meta = json.loads(report.read_text())
        for limit, unchanged in ((460, "shoulder"), (555, "sleeve"), (900, None)):
            image = frame((20, 30, 35), ceiling=51, ceiling_rows=limit)
            for key in meta["sha256"]:
                (after / (key + ".png")).write_bytes(image)
                meta["sha256"][key] = hashlib.sha256(image).hexdigest()
            report.write_text(json.dumps(meta))
            if unchanged:
                with self.assertRaisesRegex(RuntimeError, f"M0 {unchanged} unchanged"):
                    compare_walkers(before, after, shoulders=True)
                continue
            views = compare_walkers(before, after, shoulders=True)["walkers"]
            self.assertEqual(len(views), 8)
            for view, regions in views.items():
                self.assertEqual(set(regions), {"shoulder", "sleeve"})
                self.assertLessEqual(regions["shoulder"]["rect_px"][3], regions["sleeve"]["rect_px"][1], view)
                for region in regions.values():
                    self.assertEqual(region["changed_fraction"], 1, view)

    def test_portrait_requires_lower_face_as_well_as_eyes_and_hair(self):
        before, after = self.carriage_pair()
        for folder in (before, after):
            report = folder / "report.json"
            report.write_text(report.read_text().replace("doors=", "commuter="))
        report = after / "report.json"
        meta = json.loads(report.read_text())
        for limit in (419, 601):
            updated = frame((20, 30, 35), ceiling=70, ceiling_rows=limit)
            for key in meta["sha256"]:
                (after / (key + ".png")).write_bytes(updated)
                meta["sha256"][key] = hashlib.sha256(updated).hexdigest()
            report.write_text(json.dumps(meta))
            if limit == 419:
                with self.assertRaisesRegex(RuntimeError, "unchanged for mouth"):
                    compare_walkers(before, after, portrait=True)
            else:
                views = compare_walkers(before, after, portrait=True)["walkers"]
                self.assertEqual(len(views), 8)
                for regions in views.values():
                    self.assertEqual(set(regions), {"hair", "eyes", "mouth"})

    def test_no_credit_for_a_new_floor_or_ad_alone(self):
        before, after = self.carriage_pair()
        with self.assertRaisesRegex(RuntimeError, "unchanged for hanging"):
            compare_aisles(before, after)
        report = after / "report.json"
        meta = json.loads(report.read_text())
        # Change only rows in the upper strip, then both strips. Keep the
        # images and recorded digests in sync for both comparisons.
        for limit in (260, 720):
            updated = frame((20, 30, 35), ceiling=70, ceiling_rows=limit)
            for key in meta["sha256"]:
                (after / (key + ".png")).write_bytes(updated)
                meta["sha256"][key] = hashlib.sha256(updated).hexdigest()
            report.write_text(json.dumps(meta))
            if limit == 260:
                with self.assertRaisesRegex(RuntimeError, "unchanged for benches"):
                    compare_aisles(before, after)
            else:
                result = compare_aisles(before, after)
                self.assertEqual(set(result["aisles"]), {"M0", "T0", "C0", "I0"})
                for patches in result["aisles"].values():
                    self.assertEqual(set(patches), {"hanging", "benches"})
                    self.assertEqual(patches["benches"]["changed_fraction"], 1)

    def test_straps_require_evidence_above_and_below_the_rings(self):
        before, after = self.carriage_pair()
        with self.assertRaisesRegex(RuntimeError, "unchanged for rings"):
            compare_straps(before, after)
        report = after / "report.json"
        meta = json.loads(report.read_text())
        for y in (360, 760):
            updated = frame((20, 30, 35), ceiling=70, ceiling_rows=y)
            for key in meta["sha256"]:
                (after / (key + ".png")).write_bytes(updated)
                meta["sha256"][key] = hashlib.sha256(updated).hexdigest()
            report.write_text(json.dumps(meta))
            if y == 360:
                with self.assertRaisesRegex(RuntimeError, "unchanged for riders"):
                    compare_straps(before, after)
            else:
                pairs = compare_straps(before, after)["aisles"]
                self.assertEqual(set(pairs), {"M0", "T0", "C0", "I0"})
                for regions in pairs.values():
                    self.assertEqual(set(regions), {"rings", "riders"})
                    for patch in regions.values():
                        self.assertEqual(patch["changed_fraction"], 1)

    def test_both_door_orientations_and_all_aisles(self):
        result = compare_carriages(*self.carriage_pair())
        self.assertEqual(len(result["floor"]), 8)
        self.assertLess(result["floor"]["M1"]["rect_px"][2], 960)
        self.assertGreater(result["floor"]["I1"]["rect_px"][0], 960)
        for view in result["floor"].values():
            self.assertAlmostEqual(view["changed_fraction"], 96/216)
            self.assertEqual(view["brightness"]["before"], {"p05": 0, "p50": 0, "p95": 29})
            self.assertEqual(view["brightness"]["after"], {"p05": 0, "p50": 0, "p95": 28.5})

    def test_reject_carriage_camera_or_image_substitution(self):
        before, after = self.carriage_pair()
        records = after / "report.json"
        original = records.read_text()
        data = json.loads(original)
        data["views"][2] += " changed"
        records.write_text(json.dumps(data))
        with self.assertRaisesRegex(RuntimeError, "Mismatched carriage views"):
            compare_carriages(before, after)
        records.write_text(original)
        (after / "M0.png").write_bytes(frame((99, 99, 99)))
        with self.assertRaisesRegex(RuntimeError, "Wrong capture digest"):
            compare_carriages(before, after)

    def test_platform_pairs_reject_door_cameras_and_identical_fixtures(self):
        before, after = self.carriage_pair()
        with self.assertRaisesRegex(RuntimeError, "Expected --edge"):
            compare_platforms(before, after)
        for folder in (before, after):
            report = folder / "report.json"
            report.write_text(report.read_text().replace("doors=4", "edge=1"))
        with self.assertRaisesRegex(RuntimeError, "M0 platform unchanged"):
            compare_platforms(before, after)

    def test_check_threshold_and_both_ceiling_orientations(self):
        before, after = self.carriage_pair()
        for folder, code in [(before, 80), (after, 100)]:
            data = frame((10, 20, 30), ceiling=code)
            report = folder / "report.json"
            meta = json.loads(report.read_text().replace("doors=4", "edge=1"))
            for key in meta["sha256"]:
                (folder / (key + ".png")).write_bytes(data)
                meta["sha256"][key] = hashlib.sha256(data).hexdigest()
            report.write_text(json.dumps(meta))
        views = compare_platforms(before, after)["platform"]
        self.assertEqual(len(views), 8)
        self.assertGreater(views["M1"]["rect_px"][0], views["T1"]["rect_px"][2])
        for key, result in views.items():
            self.assertEqual(result["changed_fraction"], 1)
            self.assertEqual(result["mean_abs_rgb"], 20)
            self.assertEqual(result["rect_px"][1] > 480, key.endswith("0"))

    def test_livery_checks_the_body_on_both_sides(self):
        before, after = self.carriage_pair()
        with self.assertRaisesRegex(RuntimeError, "Expected --livery"):
            compare_liveries(before, after)
        for folder, code in [(before, 80), (after, 100)]:
            data = frame((code, code, code), ceiling=code)
            report = folder / "report.json"
            meta = json.loads(report.read_text().replace("doors=4", "livery=1"))
            for key in meta["sha256"]:
                pixels = frame((100, 100, 100), ceiling=100, coat=(97, 104, 100)) if (
                    folder == after and key == "T0") else data
                (folder / (key + ".png")).write_bytes(pixels)
                meta["sha256"][key] = hashlib.sha256(pixels).hexdigest()
            report.write_text(json.dumps(meta))
        report = compare_liveries(before, after)
        views = report["livery"]
        self.assertEqual(set(report["headers"]), {"M1", "C1", "T1", "I1"})
        self.assertEqual(report["glass"]["before"]["rgb_distance"], 0)
        self.assertEqual(report["glass"]["after"]["rgb_distance"], 5)
        for patch in report["headers"].values():
            self.assertEqual(patch["before"]["brightness"]["p50"], 80)
            self.assertEqual(patch["after"]["brightness"]["p50"], 100)
            self.assertEqual(patch["after"]["mean_horizontal_step"], 0)
            self.assertEqual(patch["before"]["steps_ge_5"], 0)
        self.assertEqual(len(views), 8)
        self.assertGreater(views["M1"]["rect_px"][0], 960)
        self.assertLess(views["C1"]["rect_px"][2], 960)
        for result in views.values():
            self.assertGreater(result["changed_fraction"], .25)
        with self.assertRaisesRegex(RuntimeError, "M0 livery unchanged"):
            compare_liveries(before, before)

    def test_identical_cabins_fail(self):
        before, _ = self.carriage_pair()
        with self.assertRaisesRegex(RuntimeError, "unchanged for carriage"):
            compare_carriages(before, before)

    def test_filter_reconstruction_and_unsigned_wrap(self):
        above = bytes([10, 50, 80, 30, 48, 70])
        expected = bytes([20, 53, 100, 14, 61, 23])
        # Paeth picks above, upper-left, then left (on a tie) for pixel two.
        for mode, predictor in enumerate(([0]*6, [0, 0, 0, 20, 53, 100], above,
                                          [5, 25, 40, 25, 50, 85], [10, 50, 80, 30, 50, 100])):
            row = bytearray((x-y) % 256 for x, y in zip(expected, predictor))
            _unfilter(row, above, mode)
            self.assertEqual(row, expected, mode)


if __name__ == "__main__":
    unittest.main()
