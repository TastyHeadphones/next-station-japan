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


class RoadTiming(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        base = Path(tmp.name)
        self.raw, self.log, self.out = base / "raw", base / "log", base / "out"
        self.raw.mkdir()
        records = []
        for level in range(4):
            for part in (0, 1):
                data = "0,16667\n"*20 if not part else "1,33000\n"*10+"2,49000\n"*10
                (self.raw / f"ride-{level}-{part}.csv").write_text("phase,microseconds\n"+data)
                records.append(f"[WindowTest] RideTiming {level} {part} 20 24")
        self.log.write_text("\n".join(records + ["[WindowTest] PASS-RideTiming 0.10.30"]))

    def test_includes_long_frames_and_separates_station(self):
        summary = platforms.frame_metrics([10000]*98 + [50000, 120000])
        self.assertEqual((summary["p95ms"], summary["p99ms"], summary["worstMs"]), (10, 50, 120))
        self.assertEqual((summary["over33ms"], summary["over50ms"], summary["worstFrame"]), (2, 1, 100))
        result = platforms.publish_road_timing(self.raw, self.log, self.out)
        self.assertEqual(result["presets"]["High"]["station"]["over33ms"], 10)
        self.assertEqual(result["presets"]["Low"]["cruise"]["meanFps"], 60)
        self.assertEqual(len(result["sha256"]), 8)

    def test_bad_phase_or_missing_frames_do_not_publish(self):
        file = self.raw / "ride-2-1.csv"
        original = file.read_text()
        for text in (original.replace("2,49000", "1,49000"), original.replace("1,33000", "2,33000", 1),
                     original.replace("2,49000", "2,0"), original[:-4], original+"2,10000\n"):
            file.write_text(text)
            with self.assertRaises(RuntimeError):
                platforms.publish_road_timing(self.raw, self.log, self.out)
            self.assertFalse(self.out.exists())

    def rewrite(self, level, data):
        """Replace one arrival capture and its matching log count."""
        (self.raw / f"ride-{level}-1.csv").write_bytes(b"phase,microseconds\n" + data)
        count = data.count(b"\n")
        self.log.write_text(self.log.read_text().replace(
            f"RideTiming {level} 1 20 24", f"RideTiming {level} 1 {count} 24"))

    def test_reports_arrival_frame_separately(self):
        self.rewrite(1, b"1,16667\n"*10 + b"2,250000\n" + b"2,16667\n"*9)
        station = platforms.publish_road_timing(self.raw, self.log, self.out)["presets"]["Balanced"]["station"]
        self.assertEqual((station["arrivalMs"], station["worstMs"], station["worstFrame"]), (250, 250, 1))
        self.assertEqual((station["over33ms"], station["over50ms"]), (1, 1))
        report = json.loads((self.out / "report.json").read_text())
        self.assertEqual(report["presets"]["Low"]["station"]["arrivalMs"], 49)
        self.assertEqual(set(report["presets"]["Low"]), {"cruise", "approach", "station"})

    def test_long_arrival_stall_is_published_not_rejected(self):
        # A 1.5 s stall leaves only a few frames in the two-second station window.
        self.rewrite(3, b"1,16667\n"*10 + b"2,1500000\n2,300000\n2,300000\n")
        station = platforms.publish_road_timing(self.raw, self.log, self.out)["presets"]["Ultra"]["station"]
        self.assertEqual((station["frames"], station["arrivalMs"], station["worstFrame"]), (3, 1500, 1))
        with self.assertRaises(RuntimeError):
            platforms.frame_metrics([], minimum=1)
        with self.assertRaises(RuntimeError):
            platforms.frame_metrics([16667]*9)

    def test_malformed_encoding_or_separators_do_not_publish(self):
        file = self.raw / "ride-0-0.csv"
        original = file.read_bytes()
        for data in (b"\xef\xbb\xbf" + original, original.replace(b"\n", b"\r\n"),
                     original.replace(b"16667", b"1\xd9\xa06667", 1),
                     original.replace(b"0,16667\n", b"0,16667\n\n", 1)[:-len(b"0,16667\n")]):
            with self.subTest(data=data[:24]):
                file.write_bytes(data)
                with self.assertRaises(RuntimeError):
                    platforms.publish_road_timing(self.raw, self.log, self.out)
                self.assertFalse(self.out.exists())

    def test_rejects_lost_traffic(self):
        self.log.write_text(self.log.read_text().replace("20 24", "20 23", 1))
        with self.assertRaises(RuntimeError):
            platforms.publish_road_timing(self.raw, self.log, self.out)


class RoadReport(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        root = Path(temp.name)
        self.folder, self.log, self.out = root / "raw", root / "log", root / "checked"
        self.folder.mkdir()
        self.rows = []
        for i, key in enumerate(platforms.ROAD_VIEWS):
            (self.folder / (key + ".png")).touch()
            self.rows.append(f"[WindowTest] Road {key} travel={650 if i < 4 else 669}.000")
        self.rows.append("[WindowTest] PASS-Road 0.10.30")
        self.proof = ["[Trackside] Matched 1006 directed links on 29 lines, 114 shared-clock resumes",
                      "[Trackside] Shibuya street=0.0000 car=-0.3800"]

    def publish(self, duplicate=False, encoder=None, cab_close=False, night=False):
        self.log.write_text("\n".join([self.proof[0], *self.rows[:-1], self.proof[1], self.rows[-1]]))
        def verify(path, **kwargs):
            self.assertEqual(kwargs["dimensions"], (1920, 1080))
            return "duplicate" if duplicate else path.stem
        with patch.object(platforms, "verify_png", verify):
            platforms.publish_road(self.folder, self.log, self.out, encoder, cab_close=cab_close, night=night)

    def test_rejects_skipped_links_and_teleporting_traffic(self):
        for old, new in (("1006", "1005"), ("114", "113"), ("29 lines", "28 lines"),
                         ("0.0000", "0.1200"), ("-0.3800", "0.0000"), ("-0.3800", "20.1200")):
            with self.subTest(new=new):
                self.log.write_text("\n".join(self.proof).replace(old, new))
                with self.assertRaises(RuntimeError):
                    platforms.road_continuity(self.log)
        self.log.write_text("\n".join(self.proof + self.proof))
        with self.assertRaises(RuntimeError):
            platforms.road_continuity(self.log)

    def test_film_requires_continuous_frames_and_disables_sound(self):
        folder = self.folder / "Ride"
        folder.mkdir()
        with self.assertRaisesRegex(RuntimeError, "360-frame"):
            self.publish(encoder="ffmpeg")
        for i in range(360):
            (folder / f"{i:04d}.jpg").write_text(str(max(1, i)))
        with self.assertRaisesRegex(RuntimeError, "Repeated frame"):
            self.publish(encoder="ffmpeg")
        (folder / "0000.jpg").write_text("0")
        def encode(args, check):
            self.assertTrue(check)
            self.assertIn("-an", args)
            self.assertEqual(args[args.index("-framerate")+1], "30")
            args[-1].write_bytes(b"silent example")
        with patch.object(platforms.subprocess, "run", encode):
            self.publish(encoder="ffmpeg")
        self.assertFalse((self.out / "Ride").exists())
        self.assertTrue((self.out / "Yamanote.mp4").exists())

    def test_night_view_identified(self):
        self.publish(night=True)
        result = json.loads((self.out / "report.json").read_text())
        self.assertEqual(result["roadLighting"], "night")
        self.assertNotIn("trainView", result)

    def test_cab_close_up_identified(self):
        self.publish(cab_close=True)
        result = json.loads((self.out / "report.json").read_text())
        self.assertEqual(result["trainView"], "cab-close")
        self.assertIn("Train", result["external"])

    def test_exterior_and_windows(self):
        self.publish()
        result = json.loads((self.out / "report.json").read_text())
        self.assertEqual(result["oneSecondMetres"], 19)
        self.assertEqual(result["external"], ["Bogie", "Train", "Road"])
        self.assertEqual(result["windows"], ["Left", "LeftLater", "Right"])

    def test_missing_signal_frozen_frames_and_clock_discontinuity(self):
        with self.assertRaises(RuntimeError):
            self.publish(duplicate=True)
        for i, value in [(0, "Train"), (2, "651.000"), (4, "650.000"), (5, "719.000"), (6, "FAIL")]:
            old = self.rows[i]
            self.rows[i] = old.split("=")[0]+"="+value if i in (2,4,5) else value
            with self.assertRaises(RuntimeError):
                self.publish()
            self.rows[i] = old
        (self.folder / "Bogie.png").unlink()
        with self.assertRaises(RuntimeError):
            self.publish()
        self.assertFalse(self.out.exists())


class StrideReport(unittest.TestCase):
    def samples(self, side=1):
        return [f"[WindowTest] Stride {key} {frame} travel={speed*frame/30:.5f} "
                f"yaw={yaw*side:.2f} pitch={pitch:.2f}"
                for key, speed, yaw, pitch in ((0, 1.24, 23, 14), (4, .92, -41, 20))
                for frame in (0, 15, 30, 45, 60, 75, 89)] + ["[WindowTest] PASS-Stride 0.10.29"]

    def test_fixed_lens_from_either_platform_side(self):
        for side in (-1, 1):
            self.assertEqual(platforms.check_stride(self.samples(side)), "0.10.29")

    def test_rejects_incomplete_or_mismatched_takes(self):
        with self.assertRaises(RuntimeError):
            platforms.check_stride(self.samples()[1:])
        for index, before, after in ((1, "0.62000", "0.92000"), (9, "-41.00", "41.00"),
                                     (2, "14.00", "14.01"), (6, "89", "88"), (-1, "Stride", "Glance")):
            rows = self.samples()
            rows[index] = rows[index].replace(before, after)
            with self.assertRaises(RuntimeError):
                platforms.check_stride(rows)


class FixationReport(unittest.TestCase):
    def samples(self):
        return [f"[WindowTest] Close {profile} {frame} {start+frame/30:.5f} seed={71+profile} pitch=-2.3400"
                for profile, start in ((1, 1.5), (6, 1.82)) for frame in (0, 30, 60, 90, 120, 150, 179)
                ] + ["[WindowTest] PASS-Glance 0.10.28"]

    def test_both_clock_origins(self):
        self.assertEqual(platforms.check_fixations(self.samples()), "0.10.28")

    def test_missing_shifted_or_wrong_person(self):
        for before, after in (("90 ", "89 "), ("4.82000", "5.82000"),
                              ("seed=77", "seed=72"), ("-2.3400", "0.0000")):
            records = self.samples()
            records[10] = records[10].replace(before, after)
            with self.assertRaises(RuntimeError):
                platforms.check_fixations(records)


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


class PressReport(unittest.TestCase):
    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        root = Path(work.name)
        self.log, self.source, self.output = root / "test.log", root / "raw", root / "verified"
        self.source.mkdir()
        self.rows = []
        for line in "TMCIM":
            for number in (24, 62, 86, 114):
                mode = "Press" if len(self.rows) < 16 else "Library"
                key = f"{line}-{number}"
                self.rows.append(f"[WindowTest] {mode} {key} eye=(3.84, 1.61, -18.14) time={10+(13+number)/30:.3f}")
                name = key if mode == "Press" else f"Library-{number}"
                (self.source / f"{name}.png").touch()
        self.rows.append("[WindowTest] PASS-Press 0.10.15 720")

    def publish(self):
        self.log.write_text("\n".join(self.rows))

        def inspect(path, *, companion, dimensions):
            self.assertTrue(companion)
            self.assertEqual((3840, 1240) if path.name.startswith("Library") else (1920, 1080), dimensions)
            return path.stem

        with patch.object(platforms, "verify_png", side_effect=inspect):
            platforms.publish_press(self.source, self.log, self.output)

    def test_matches_library_to_the_actual_marunouchi_trip(self):
        self.publish()
        self.assertEqual(20, len(json.loads((self.output / "report.json").read_text())["sha256"]))

    def test_rejects_mismatched_library_image_before_export(self):
        for change in ("earlier", "wrong platform", "wrong eye", "different version"):
            old = self.rows[18]
            if change == "different version":
                self.rows[-1] = "[WindowTest] PASS-Press 720"
            else:
                self.rows[18] = old.replace("13.300", "12.500") if change == "earlier" else (
                    old.replace("M-86", "C-86") if change == "wrong platform" else old.replace("3.84", "3.92"))
            with self.subTest(change=change), self.assertRaises(RuntimeError):
                self.publish()
            self.assertFalse(self.output.exists())
            self.rows[18] = old


class FirstTripReport(unittest.TestCase):
    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        root = Path(work.name)
        self.log, self.source, self.output = root / "player.log", root / "frames", root / "result"
        self.source.mkdir()
        locales = "en zh-Hans ru es-ES pt-BR de fr ja pl ko".split()
        self.keys = [*locales, "Ticket01", *("Ticket01-" + k for k in locales[1:]),
                     *(k + "-return" for k in locales), "Ticket13", *("Ticket13-" + k for k in locales[1:])]
        for key in self.keys:
            (self.source / (key + ".png")).touch()
        self.rows = [f"[WindowTest] FirstTrip {key}" for key in self.keys] + ["[WindowTest] PASS-FirstTrip 0.10.12"]
        self.log.write_text("\n".join(self.rows))

    def test_cli_selects_matching_build_and_marker(self):
        for option, demo, marker in (("--first-trip", False, "PASS-FirstTrip"),
                                     ("--demo-first-trip", True, "PASS-DemoFirstTrip")):
            argv = ["check_platforms.py", option, "--captures", str(self.output), "--unity", __file__]
            with patch.object(platforms.sys, "argv", argv), patch.object(platforms.sys, "platform", "darwin"), \
                    patch.object(platforms, "configure"), patch.object(platforms.window, "build") as build, \
                    patch.object(platforms.window, "check") as check, patch.object(platforms, "publish_first_trip") as publish, \
                    patch("builtins.print"):
                platforms.main()
            self.assertEqual(build.call_args.kwargs, {"demo": demo})
            work = build.call_args.args[0]
            app, log, options, expected = check.call_args.args
            self.assertIs(app, build.return_value)
            self.assertEqual(expected, marker)
            self.assertIn("-nsj-firsttrip", options)
            publish.assert_called_once_with(work / "Presets", log, self.output, demo=demo)

    def test_full_and_demo_check_first_and_returning_views(self):
        for demo, edition in ((False, "full"), (True, "demo")):
            output = self.output / edition
            if demo:
                self.log.write_text(self.log.read_text().replace("FirstTrip", "DemoFirstTrip").replace("Ticket13", "Ticket02"))
                for path in self.source.glob("Ticket13*.png"):
                    path.rename(path.with_name(path.name.replace("Ticket13", "Ticket02")))
                self.keys = [key.replace("Ticket13", "Ticket02") for key in self.keys]
            with patch.object(platforms, "verify_png", side_effect=lambda p, **kw: p.name) as verify:
                platforms.publish_first_trip(self.source, self.log, output, demo=demo)
                self.assertEqual(verify.call_count, 40)
                for key in self.keys:
                    verify.assert_any_call(self.source / (key + ".png"), companion=True, dimensions=(1920, 1080))
            report = json.loads((output / "report.json").read_text())
            self.assertEqual(report["edition"], edition)
            self.assertEqual(report["version"], "0.10.12")
            self.assertFalse(report["audio"])
            self.assertEqual(list(report["sha256"]), self.keys)
            self.assertIn("Ticket01-ja", report["sha256"])
            self.assertIn("Ticket02-zh-Hans" if demo else "Ticket13-zh-Hans", report["sha256"])
            self.assertNotIn("Ticket01-en", report["sha256"])

    def test_all_translated_tickets_required_in_order(self):
        swapped = self.rows[:]
        i = self.keys.index("Ticket13-ja")
        swapped[i], swapped[i+1] = swapped[i+1], swapped[i]
        old = [s for s in self.rows if "Ticket01-" not in s and "Ticket13-" not in s]
        for rows in (old, swapped):
            self.log.write_text("\n".join(rows))
            with self.assertRaisesRegex(RuntimeError, "Incomplete"):
                platforms.publish_first_trip(self.source, self.log, self.output)
        self.log.write_text("\n".join(self.rows))
        (self.source / "Ticket01-ja.png").unlink()
        with self.assertRaisesRegex(RuntimeError, "Incomplete"):
            platforms.publish_first_trip(self.source, self.log, self.output)
        self.assertFalse(self.output.exists())

    def test_rejects_full_game_suggestion_in_demo_even_if_markers_changed(self):
        self.log.write_text(self.log.read_text().replace("FirstTrip", "DemoFirstTrip"))
        with self.assertRaisesRegex(RuntimeError, "Incomplete"):
            platforms.publish_first_trip(self.source, self.log, self.output, demo=True)
        self.assertFalse(self.output.exists())

    def test_order_edition_and_final_marker_required(self):
        rows = self.rows
        for bad in ([], rows[:-1], rows[:-2] + rows[-1:], [rows[1], rows[0]] + rows[2:],
                    rows[:-1] + ["[WindowTest] PASS-DemoFirstTrip 0.10.12"],
                    rows[:-1] + ["[WindowTest] PASS-FirstTrip unknown"]):
            self.log.write_text("\n".join(bad))
            with self.subTest(bad=bad), self.assertRaisesRegex(RuntimeError, "Incomplete"):
                platforms.publish_first_trip(self.source, self.log, self.output)
        # Relabelling only the final marker must not turn full captures into a demo.
        self.log.write_text("\n".join(rows).replace("PASS-FirstTrip", "PASS-DemoFirstTrip"))
        with self.assertRaisesRegex(RuntimeError, "Incomplete"):
            platforms.publish_first_trip(self.source, self.log, self.output, demo=True)
        self.assertFalse(self.output.exists())

    def test_reject_extra_missing_invalid_and_repeated_images(self):
        extra = self.source / "extra.png"
        extra.touch()
        with self.assertRaisesRegex(RuntimeError, "Incomplete"):
            platforms.publish_first_trip(self.source, self.log, self.output)
        extra.unlink()
        with patch.object(platforms, "verify_png", return_value="same"):
            with self.assertRaisesRegex(RuntimeError, "Repeated"):
                platforms.publish_first_trip(self.source, self.log, self.output)
        with self.assertRaises(RuntimeError):
            platforms.publish_first_trip(self.source, self.log, self.output)
        (self.source / "Ticket01.png").unlink()
        with self.assertRaisesRegex(RuntimeError, "Incomplete"):
            platforms.publish_first_trip(self.source, self.log, self.output)
        self.assertFalse(self.output.exists())


class ReplayReport(unittest.TestCase):
    def test_both_controls_must_return_the_original_stamp(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            images, log = root / "images", root / "player.log"
            images.mkdir()
            names = ("Offer", "Depart", "Signs", "Help", "Return")
            for name in names:
                (images / (name + ".png")).touch()
            rows = ["Carriage " + name for name in names[:-1]]
            rows += ["Replay L help=R3 stamps=1", "Replay R3 help=none stamps=1", "Carriage Return",
                     "PASS-Signs 0.10.18"]
            good = "".join("[WindowTest] " + row + "\n" for row in rows)
            for bad in ("", good.replace("stamps=1", "stamps=2"), good.replace("help=none", "help=L"),
                        good.replace("Carriage Signs", "Carriage Help"), good.replace("PASS-Signs", "PASS-DemoSigns")):
                log.write_text(bad)
                with self.assertRaisesRegex(RuntimeError, "Incomplete"):
                    platforms.publish_signs(images, log, root / "full")
            log.write_text(good)
            with patch.object(platforms, "verify_png", return_value="same"):
                with self.assertRaisesRegex(RuntimeError, "Repeated"):
                    platforms.publish_signs(images, log, root / "full")
            for edition in ("full", "demo"):
                demo = edition == "demo"
                log.write_text(good.replace("PASS-Signs", "PASS-DemoSigns") if demo else good)
                with patch.object(platforms, "verify_png", side_effect=lambda p, **kw: p.name):
                    platforms.publish_signs(images, log, root / edition, demo=demo)
                report = json.loads((root / edition / "report.json").read_text())
                self.assertEqual(report["edition"], edition)
                self.assertEqual(list(report["sha256"]), list(names))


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
            self.assertEqual(report["edition"], "full")
            other = root / "demo"
            with self.assertRaisesRegex(RuntimeError, "Incomplete"):
                platforms.publish_onward(images, log, other, demo=True)
            log.write_text(log.read_text().replace("PASS-Onward", "PASS-DemoOnward"))
            with self.assertRaisesRegex(RuntimeError, "Incomplete"):
                platforms.publish_onward(images, log, other)
            # Changing the marker on a 42-frame full run must never be
            # enough to publish it as a passing demo.
            with self.assertRaisesRegex(RuntimeError, "Incomplete"):
                platforms.publish_onward(images, log, other, demo=True)
            self.assertFalse(other.exists())

    def test_demo_requires_preview_and_example_in_every_language(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            log, images, output = root / "player.log", root / "images", root / "output"
            images.mkdir()
            keys = [f"{code}-{phase}" for code in "en zh-Hans ru es-ES pt-BR de fr ja pl ko".split()
                    for phase in ("stamp", "platform", "guide", "preview", "example", "transfer3", "transfer4", "transfer1", "keyboard", "book")]
            keys += [f"Case{index}-{step}" for index in range(4) for step in range(3)]
            for key in keys:
                (images / (key + ".png")).touch()
            rows = [f"[WindowTest] Carriage {key}" for key in keys] + ["[WindowTest] PASS-DemoOnward 0.10.5"]
            log.write_text("\n".join(rows))
            for key in ("en-guide", "ko-preview", "ja-example", "ja-transfer3", "fr-transfer4", "zh-Hans-transfer1", "de-keyboard"):
                with self.subTest(key=key):
                    path = images / (key + ".png")
                    path.unlink()
                    with self.assertRaisesRegex(RuntimeError, "Incomplete"):
                        platforms.publish_onward(images, log, output, demo=True)
                    path.touch()
            log.write_text("\n".join(rows[:2] + [rows[3], rows[2]] + rows[4:]))
            with self.assertRaisesRegex(RuntimeError, "Incomplete"):
                platforms.publish_onward(images, log, output, demo=True)
            log.write_text("\n".join(rows))
            with patch.object(platforms, "verify_png",
                              side_effect=lambda p, **kw: p.name.replace("en-example", "en-preview")):
                with self.assertRaisesRegex(RuntimeError, "Repeated"):
                    platforms.publish_onward(images, log, output, demo=True)
            self.assertFalse(output.exists())
            with patch.object(platforms, "verify_png", side_effect=lambda p, **kw: p.name):
                platforms.publish_onward(images, log, output, demo=True)
            report = json.loads((output / "report.json").read_text())
            self.assertEqual(report["edition"], "demo")
            self.assertEqual(list(report["sha256"]), keys)
            self.assertEqual(len(report["sha256"]), 112)
            self.assertFalse(report["audio"])

    def test_virtual_input_is_limited_to_the_isolated_mac_probe(self):
        with tempfile.TemporaryDirectory() as folder:
            work = Path(folder)
            scripts = work / "Assets/Scripts"
            scripts.mkdir(parents=True)
            for probe in ("Window", "Counter", "Postcard"):
                (scripts / (probe + "Probe.cs")).touch()
            menu = scripts / "MenuPad.cs"
            originals = Path(__file__).resolve().parent.parent / "Assets/Scripts"
            menu.write_text((originals / "MenuPad.cs").read_text())
            ticket = scripts / "Tokyo/TicketPanel.cs"
            ticket.parent.mkdir()
            ticket.write_text((originals / "Tokyo/TicketPanel.cs").read_text())
            self.assertNotIn("onwardvirtual", ticket.read_text())
            with patch.object(platforms.window, "configure"):
                platforms.configure(work)
            self.assertIn("#if NSJ_OTEMACHI_DEMO && UNITY_STANDALONE_OSX && !UNITY_EDITOR", menu.read_text())
            self.assertIn('!overlayActive && pad?.name=="onwardvirtual"', menu.read_text())
            self.assertIn("TicketPadTick(Application.isFocused && !overlayActive?pad:null);", menu.read_text())
            self.assertIn('Application.isBatchMode || Gamepad.current?.name=="onwardvirtual"', ticket.read_text())
            self.assertIn('InputSystem.AddDevice<Gamepad>("onwardvirtual")', (scripts / "PlatformProbe.cs").read_text())


class ProfilesReport(unittest.TestCase):
    mode, angles = "Profiles", (0, 43, 82)

    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        root = Path(work.name)
        self.frames, self.log, self.out = root / "views", root / "run.log", root / "out"
        self.frames.mkdir()
        rows = []
        for face in range(12):
            for angle in self.angles:
                k = f"Face{face}-{angle}"
                (self.frames / (k + ".png")).touch()
                rows.append(f"[WindowTest] {k} seed={71+face} feet=(3.980, 0.000, -8.102)")
        self.text = "\n".join([*rows, f"[WindowTest] PASS-{self.mode} 0.10.6"])

    def publish(self, text, *, repeat=False):
        self.log.write_text(text)
        def digest(p, **kwargs):
            self.assertEqual(kwargs["dimensions"], (1920, 1080))
            return "same" if repeat else p.name
        with patch.object(platforms, "verify_png", side_effect=digest):
            platforms.publish_views(self.frames, self.log, self.out,
                                    profiles=self.mode == "Profiles", hair=self.mode == "Hair",
                                    tailoring=self.mode == "Tailoring")

    def test_angles_from_both_sheets(self):
        self.publish(self.text)
        report = json.loads((self.out / "report.json").read_text())
        self.assertEqual(len(report["views"]), 36)
        self.assertEqual(list(report["sha256"]), [f"Face{i}-{a}" for i in range(12) for a in self.angles])

    def test_valid_end_marker_cannot_hide_wrong_seed_placement_or_angle(self):
        for field, replacement in [("seed=82", "seed=81"), ("-8.102", "-8.201"),
                                   (f"Face6-{self.angles[-1]}", f"Face6-{self.angles[0]}")]:
            with self.subTest(field=field), self.assertRaises(RuntimeError):
                self.publish(self.text.replace(field, replacement, 1))
            self.assertFalse(self.out.exists())
        with self.assertRaisesRegex(RuntimeError, "Duplicate"):
            self.publish(self.text, repeat=True)


class TailoringReport(ProfilesReport):
    mode, angles = "Tailoring", (0, 32, 156)

    def test_coat_report_requires_the_dedicated_camera(self):
        with self.assertRaisesRegex(RuntimeError, "Incomplete Tailoring"):
            self.publish(self.text.replace("PASS-Tailoring", "PASS-Profiles"))
        with self.assertRaisesRegex(RuntimeError, "Bad camera key"):
            self.publish(self.text.replace("Face0-32", "Face0-43"))


class HairReport(ProfilesReport):
    mode, angles = "Hair", (133, 180, 307)

    def test_front_profiles_cannot_replace_rear_views(self):
        with self.assertRaisesRegex(RuntimeError, "Incomplete Hair"):
            self.publish(self.text.replace("PASS-Hair", "PASS-Profiles"))
        with self.assertRaisesRegex(RuntimeError, "Bad camera key"):
            self.publish(self.text.replace("Face0-133", "Face0-43"))
        (self.frames / "Face1-180.png").rename(self.frames / "Face1-82.png")
        with self.assertRaisesRegex(RuntimeError, "Incomplete Hair"):
            self.publish(self.text)
        self.assertFalse(self.out.exists())

    def test_cli_uses_hair_check_and_publisher(self):
        args = ["check_platforms.py", "--hair", "--unity", __file__, "--captures", str(self.out)]
        with patch.object(platforms.sys, "argv", args), patch.object(platforms.sys, "platform", "darwin"), \
                patch.object(platforms, "configure"), patch.object(platforms.window, "build"), \
                patch.object(platforms.window, "check") as check, patch.object(platforms, "publish_views") as publish, \
                patch("builtins.print"):
            platforms.main()
        self.assertEqual(check.call_args.args[2][-1], "-nsj-hair")
        self.assertEqual(check.call_args.args[3], "PASS-Hair")
        self.assertTrue(publish.call_args.kwargs["hair"])
        self.assertFalse(publish.call_args.kwargs["profiles"])


class BenchViewsReport(unittest.TestCase):
    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        root = Path(work.name)
        self.frames, self.log, self.out = root / "views", root / "run.log", root / "out"
        self.frames.mkdir()
        rows = []
        for line, z in zip("MTCI", (-46.8, -73.467, -93.467, -53.467)):
            for pose in range(3):
                for camera, eye in enumerate((f"(0.244, 1.170, {z:.3f})", f"(-0.356, 0.867, {z-.19:.3f})")):
                    key = f"{line}{pose}-{camera}"
                    (self.frames / (key + ".png")).touch()
                    rows.append(f"[WindowTest] {key} profile={len(rows)//2} eye={eye}")
        self.text = "\n".join([*rows, "[WindowTest] PASS-BenchViews 0.10.5"])

    def publish(self, text, *, repeat=False):
        self.log.write_text(text)
        def digest(p, **kwargs):
            self.assertEqual(kwargs, dict(dimensions=(1920, 1080), companion=True))
            return "same" if repeat else p.name
        with patch.object(platforms, "verify_png", side_effect=digest):
            platforms.publish_views(self.frames, self.log, self.out, bench_views=True)

    def test_two_views_of_three_profiles_per_line(self):
        self.publish(self.text)
        result = json.loads((self.out / "report.json").read_text())
        self.assertEqual(len(result["views"]), 24)
        self.assertEqual(len(result["sha256"]), 24)
        self.assertIn("I2-1", result["sha256"])
        self.assertEqual(result["version"], "0.10.5")
        self.assertFalse(result["audio"])

    def test_missing_frame_wrong_profile_camera_or_duplicate_cannot_pass(self):
        for key, bad in [("PASS-BenchViews", "PASS-Profiles"), ("profile=10", "profile=11"),
                         ("T0-1", "T1-1"), ("1.170", "NaN"), ("-93.467", "-93.121"),
                         ("(-0.356, 0.867, -46.990)", "(0.244, 1.170, -46.800)")]:
            with self.subTest(key=key), self.assertRaises(RuntimeError):
                self.publish(self.text.replace(key, bad, 1))
        with self.assertRaisesRegex(RuntimeError, "Duplicate"):
            self.publish(self.text, repeat=True)
        (self.frames / "M1-0.png").unlink()
        with self.assertRaisesRegex(RuntimeError, "Incomplete"):
            self.publish(self.text)
        self.assertFalse(self.out.exists())

    def test_cli_selects_stills_instead_of_bench_movie(self):
        args = ["check_platforms.py", "--bench-views", "--unity", __file__, "--captures", str(self.out)]
        with patch.object(platforms.sys, "argv", args), patch.object(platforms.sys, "platform", "darwin"), \
                patch.object(platforms, "configure"), patch.object(platforms.window, "build"), \
                patch.object(platforms.window, "check") as check, patch.object(platforms, "publish_views") as publish, \
                patch.object(platforms, "publish_reel") as reel, patch("builtins.print"):
            platforms.main()
        reel.assert_not_called()
        self.assertEqual(check.call_args.args[2][-1], "-nsj-benchviews")
        self.assertEqual(check.call_args.args[3], "PASS-BenchViews")
        self.assertTrue(publish.call_args.kwargs["bench_views"])


class SeatTurnReport(unittest.TestCase):
    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        root = Path(work.name)
        self.frames, self.out = root / "frames", root / "result"
        self.frames.mkdir()
        for frame in range(150):
            (self.frames / f"{frame:04d}.jpg").write_bytes(b"fixture")
        self.records = [
            f"[WindowTest] SeatTurn {frame} side={side} seated={frame in (37, 112)} eye=({x}, 1.070, -45.100)"
            for side, x, samples in ((-1, "0.610", (0, 12, 37, 52, 74)), (1, "-0.610", (75, 87, 112, 127, 149)))
            for frame in samples
        ] + ["[WindowTest] PASS-SeatTurn 0.10.7 150"]

    def publish(self, rows, out):
        with patch.object(platforms.window, "check", return_value=rows) as check, \
                patch.object(platforms.subprocess, "run") as encode:
            encode.side_effect = lambda cmd, **kwargs: cmd[-1].write_bytes(b"movie")
            platforms.publish_reel("app", self.frames, "log", [], "encoder", out, seat_turn=True)
        self.assertEqual(check.call_args.args[2:], (["-nsj-seatturn"], "PASS-SeatTurn"))
        cmd = encode.call_args.args[0]
        self.assertIn("-an", cmd)
        self.assertEqual(cmd[cmd.index("-framerate") + 1], "30")

    def test_fixed_cameras_and_two_releases(self):
        for version in ("0.10.6", "0.10.7"):
            out = self.out / version
            rows = self.records[:-1] + [f"[WindowTest] PASS-SeatTurn {version} 150"]
            self.publish(rows, out)
            report = json.loads((out / "report.json").read_text())
            self.assertEqual(report["records"], rows)
            self.assertEqual(report["version"], version)
            self.assertEqual((report["fps"], report["frames"], report["audio"]), (30, 150, False))
            self.assertEqual((out / "SeatTurn.mp4").read_bytes(), b"movie")
            (self.frames / "SeatTurn.mp4").unlink()

    def test_wrong_side_seat_timing_eye_or_count(self):
        for before, after in (("side=-1", "side=1"), ("37 side", "36 side"), ("True", "False"),
                              ("False", "True"), ("1.070", "NaN"), ("1.070", "1.072"), ("150", "149")):
            rows = "\n".join(self.records).replace(before, after, 1).splitlines()
            with self.subTest(before=before), self.assertRaises(RuntimeError):
                self.publish(rows, self.out)
        with self.assertRaisesRegex(RuntimeError, "repeated"):
            self.publish([row.replace("-0.610", "0.610") for row in self.records], self.out)
        with self.assertRaisesRegex(RuntimeError, "samples"):
            self.publish(self.records[1:], self.out)
        (self.frames / "0149.jpg").unlink()
        with self.assertRaisesRegex(RuntimeError, "Incomplete"):
            self.publish(self.records, self.out)
        self.assertFalse(self.out.exists())

    def test_cli_selects_seat_turn(self):
        args = ["check_platforms.py", "--seat-turn", "ffmpeg", "--unity", __file__, "--captures", str(self.out)]
        with patch.object(platforms.sys, "argv", args), patch.object(platforms.sys, "platform", "darwin"), \
                patch.object(platforms, "configure"), patch.object(platforms.window, "build"), \
                patch.object(platforms, "publish_reel") as reel, patch("builtins.print") as printed:
            platforms.main()
        self.assertTrue(reel.call_args.kwargs["seat_turn"])
        self.assertEqual(reel.call_args.args[4], Path("ffmpeg"))
        printed.assert_called_once_with(self.out / "SeatTurn.mp4")


class SeatedLoadReport(unittest.TestCase):
    @staticmethod
    def take():
        rows = []
        for shot in range(2):
            for step in (0, 30, 59, 60, 90, 119):
                sign = {30: 1, 90: -1}.get(step, 0)
                z = -.045*shot*sign
                rows.append(f"[WindowTest] Sway {shot*120+step} baseline={shot==0} step={step} "
                            f"head=(0.16, 1.16, {z:.3f}) load=({.108*sign:.3f}, 0.0)")
        return rows + ["[WindowTest] PASS-Sway 0.10.20 240"]

    def test_sleeper_settles_and_responds_to_the_same_train(self):
        rows = self.take()
        platforms.check_sway(rows)
        for index, before, after in ((7, "-0.045", "0.045"), (10, "0.045", "0.000"),
                                     (1, "0.108", "0.010"), (11, "1.16", "1.18"),
                                     (4, "0.16", "nan"), (7, "step=30", "step=60")):
            bad = rows.copy()
            bad[index] = bad[index].replace(before, after)
            with self.assertRaises(RuntimeError):
                platforms.check_sway(bad)

    def test_an_incomplete_take_cannot_pass(self):
        with self.assertRaisesRegex(RuntimeError, "Missing"):
            platforms.check_sway(self.take()[1:])


class DoorWalkReport(unittest.TestCase):
    def test_both_crossings_require_their_own_opening_and_buffered_stride(self):
        rows = [
            "[WindowTest] DoorWalk 0 board=True step=False opening=0 feet=(2.180, 0.000, -8.857)",
            "[WindowTest] DoorWalk 14 board=True step=True opening=0 feet=(2.180, 0.000, -8.777)",
            "[WindowTest] DoorWalk 119 board=True step=False opening=14 feet=(0.280, 0.000, -7.667)",
            "[WindowTest] DoorWalk 120 board=False step=False opening=0 feet=(0.430, 0.000, -8.857)",
            "[WindowTest] DoorWalk 134 board=False step=True opening=0 feet=(0.430, 0.000, -8.777)",
            "[WindowTest] DoorWalk 239 board=False step=False opening=13 feet=(2.770, 0.000, -7.667)",
            "[WindowTest] PASS-DoorWalk 0.10.22 240",
        ]
        platforms.check_door_walk(rows)
        for index, source, replacement in [(1, "2.180", "2.140"), (2, "opening=14", "opening=4"),
                                           (1, "-8.777", "-8.697"), (4, "-8.777", "-8.857"),
                                           (4, "step=True", "step=False"), (5, "2.770", "0.280"),
                                           (5, "-7.667", "-7.967"), (5, "239", "119")]:
            bad = rows.copy()
            bad[index] = bad[index].replace(source, replacement)
            with self.assertRaises(RuntimeError):
                platforms.check_door_walk(bad)

    def test_cli_selects_door_walk(self):
        with tempfile.TemporaryDirectory() as tmp:
            out = Path(tmp) / "reel"
            args = ["check_platforms.py", "--door-walk", "ffmpeg", "--unity", __file__, "--captures", str(out)]
            with patch.object(platforms.sys, "argv", args), patch.object(platforms.sys, "platform", "darwin"), \
                    patch.object(platforms, "configure"), patch.object(platforms.window, "build"), \
                    patch.object(platforms, "publish_reel") as reel, patch("builtins.print") as printed:
                platforms.main()
            self.assertTrue(reel.call_args.kwargs["door_walk"])
            printed.assert_called_once_with(out / "DoorWalk.mp4")


class SpectacleReport(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        root = Path(tmp.name)
        self.frames, self.log, self.dest = root / "frames", root / "probe.log", root / "report"
        self.frames.mkdir()
        self.rows = []
        for style in (0, 3, 7, 11):
            for angle in (0, 43, 60):
                key = f"Glass{style}-{angle}"
                self.rows.append(f"[WindowTest] {key} changed=230 noise=150 peak=34")
                for suffix in ("-off.png", "-on.png"):
                    (self.frames / (key + suffix)).touch()
        self.rows.append("[WindowTest] PASS-Glass 0.10.10")

    def publish(self, duplicate=False):
        self.log.write_text("\n".join(self.rows))

        def digest(path, companion, dimensions):
            self.assertTrue(companion)
            self.assertEqual(dimensions, (1920, 1080))
            return "same" if duplicate else path.name

        with patch.object(platforms, "verify_png", side_effect=digest), patch("builtins.print"):
            platforms.publish_glass(self.frames, self.log, self.dest)

    def test_all_four_pairs_in_front_and_both_oblique_views(self):
        self.publish()
        report = json.loads((self.dest / "report.json").read_text())
        self.assertEqual(len(report["sha256"]), 24)
        self.assertEqual(len(report["measurements"]), 12)
        self.assertEqual(report["measurements"]["Glass11-60"]["noise"], 150)
        self.assertFalse(report["audio"])

    def test_one_view_cannot_borrow_a_stronger_result(self):
        first = self.rows[0]
        for field, bad in (("noise=150", "noise=151"), ("peak=34", "peak=256"),
                           ("Glass0-0", "Glass3-0"), ("peak=34", "peak=7")):
            with self.subTest(bad=bad), self.assertRaises(RuntimeError):
                self.rows[0] = first.replace(field, bad)
                self.publish()
        self.assertFalse(self.dest.exists())

    def test_duplicate_or_missing_control_stops_publication(self):
        with self.assertRaisesRegex(RuntimeError, "Duplicate"):
            self.publish(duplicate=True)
        (self.frames / "Glass3-43-off.png").unlink()
        with self.assertRaisesRegex(RuntimeError, "Incomplete"):
            self.publish()
        self.assertFalse(self.dest.exists())
