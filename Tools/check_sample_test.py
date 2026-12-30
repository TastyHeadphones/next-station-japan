"""Offline checks for the four launch profiles and pair ticket evidence."""
from pathlib import Path
import shutil
import struct
import tempfile
import unittest
from unittest.mock import patch
import zlib

if __package__:
    from . import check_journey as journey
    from . import check_local
    from . import check_companion_window as trial
else:
    import check_journey as journey
    import check_local
    import check_companion_window as trial


def observations():
    steps = {}
    def mark(t, key, value="ok"):
        steps[key] = {"seconds": t, "value": value}
    mark(1, "host.ready", "0")
    mark(3, "standard.passed", "disconnected")
    mark(5, "guest.ready", "-53")
    mark(6, "guest.sample.opted", "02")
    mark(9, "overflow.passed", "roomFull")
    mark(10, "sample.doors")
    for role, peer in (("host", -53), ("guest", 0)):
        mark(6, role+".sample.scope", "M T C I tickets=8 capacity=2 TokyoOnly")
        mark(7, role+".sample.platform", f"peer={peer} M 東京 BoardFirst ticket=2")
        mark(10, role+".sample.service", "2095.111")
        mark(44, role+".sample.moving", f"peer={peer} M 東京 RideFirst ticket=2")
        mark(107, role+".sample.change", f"peer={peer} M 大手町 Walk ticket=2")
        mark(108, role+".sample.next", "C 5 日比谷")
        mark(108, role+".passed")
    return steps


class PlanHoldTests(unittest.TestCase):
    guard = ("        bool ViewingPlan=>!hidden && (Application.isFocused || Application.isBatchMode) &&\n"
             "            (Down(Key.N) || Gamepad.current?.dpad.down.isPressed==true);\n")

    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.work = Path(temp.name)
        self.source = self.work / "Assets/Scripts/Tokyo/StationPlan.cs"
        self.source.parent.mkdir(parents=True)
        self.source.write_text(self.guard)

    def test_hold_bypasses_only_focus_and_key_in_copy(self):
        trial.install_plan_hold(self.work)
        installed = self.source.read_text()
        self.assertIn("public bool ProbePlan;", installed)
        self.assertIn("!hidden && (ProbePlan || Application.isFocused || Application.isBatchMode)", installed)
        self.assertIn("(ProbePlan || Down(Key.N) || Gamepad.current?.dpad.down.isPressed==true)", installed)
        with self.assertRaises(RuntimeError):
            trial.install_plan_hold(self.work)
        self.assertEqual(self.source.read_text(), installed)

    def test_trip_restores_wrong_size_before_capturing_only_in_private_lab(self):
        root = trial.check_mac_window.ROOT
        relative = Path("Assets/Tests/NetworkLab")
        lab = self.work / relative
        lab.mkdir(parents=True)
        for name in ("CompanionLab.cs", "NetworkJourney.cs", "SampleJourney.cs"):
            shutil.copyfile(root / relative / name, lab / name)
        trial.install_sample_trip(self.work)
        frame = (lab / "CompanionLab.cs").read_text().split(
            "IEnumerator CompanionFrame(string phase,Page page)", 1)[1]
        self.assertTrue(frame.lstrip().startswith(
            "{\n            if(Screen.width!=1280 || Screen.height!=720 || Screen.fullScreen)\n"
            "                yield return RestoreSampleWindow(phase);"))
        self.assertEqual((lab / "SampleTripProbe.cs").read_bytes(),
                         (root / "Tools/SampleTripProbe.cs").read_bytes())
        self.assertNotIn("RestoreSampleWindow", (root / relative / "CompanionLab.cs").read_text())

    def test_unknown_guard_or_source_tree_never_patched(self):
        with patch.object(trial.check_mac_window, "ROOT", self.work), self.assertRaises(RuntimeError):
            trial.install_plan_hold(self.work)
        self.assertEqual(self.source.read_text(), self.guard)
        unknown = self.guard.replace("Key.N", "Key.F")
        self.source.write_text(unknown)
        with self.assertRaises(RuntimeError):
            trial.install_plan_hold(self.work)
        self.assertEqual(self.source.read_text(), unknown)


class SampleTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.steps = observations()
        for role in ("host", "standard", "guest", "overflow"):
            lines = ["Shiosai lab port 28400"]
            if role in ("host", "guest"):
                roster = "self=0 peers=-53" if role == "host" else "self=-53 peers=0"
                lines += ["Shiosai joined • "+role, "Shiosai peer joined • count 1",
                          "Shiosai avatar synchronized", "Shiosai roster • Tokyo "+roster]
            if role == "host":
                lines.insert(2, "Shiosai denied • incompatible sample")
                lines.append("Shiosai denied • full id=851")
            if role == "overflow":
                lines.append("Shiosai refused • roomFull 7 "+check_local.translations()[7])
            (self.root / f"{role}.log").write_text("\n".join(lines)+"\n", encoding="utf-8")

    def test_snapshot_does_not_time_sort_order_as_event_order(self):
        for key in ("guest.sample.next", "guest.passed"):
            (self.root / key).write_text(self.steps.pop(key)["value"])
        with patch.object(journey.time, "monotonic", side_effect=[208, 208.93]):
            journey.observe_markers(self.root, self.steps, 100)
            (self.root / "host.done").write_text("ok")
            journey.observe_markers(self.root, self.steps, 100)
        self.assertEqual(108, self.steps["guest.passed"]["seconds"])
        self.assertEqual(108, self.steps["guest.sample.next"]["seconds"])
        self.assertEqual(108.93, self.steps["host.done"]["seconds"])
        journey.verify_sample(self.steps, self.root)
        self.steps["guest.sample.next"]["seconds"] = 108.93
        with self.assertRaisesRegex(RuntimeError, "Invalid sample order at guest.passed"):
            journey.verify_sample(self.steps, self.root)

    def test_ordered_launch_and_offline_arguments_without_running_players(self):
        roles = []
        def launch(args, **kwargs):
            role = args[args.index("-nsj-role")+1]
            roles.append(role)
            for flag in ("-batchmode", "-nographics", "-noaudio", "-nsj-tokyo", "-nsj-offline", "-nsj-sample"):
                self.assertIn(flag, args)
            self.assertEqual("-nsj-otemachi-pair" in args, role != "standard")
            self.assertEqual("-nsj-host" in args, role == "host")
            if role != "host":
                self.assertEqual(args[args.index("-nsj-client")+1], "127.0.0.1")
            if role == "host":
                keys = ["host.ready"]
            elif role == "standard":
                keys = ["standard.passed"]
            elif role == "guest":
                keys = [k for k, v in self.steps.items() if 5 <= v["seconds"] <= 7]
            else:
                keys = [k for k, v in self.steps.items() if v["seconds"] >= 9]
            for key in keys:
                (self.root / key).write_text(self.steps[key]["value"], encoding="utf-8")
            class Process:
                returncode = 0
                def wait(self, timeout):
                    return 0
                def poll(process):
                    return 0 if role in ("standard", "overflow") or (self.root/"all.passed").exists() else None
            return Process()
        with patch.object(journey.subprocess, "Popen", side_effect=launch), patch.object(journey.time, "sleep"):
            with patch("builtins.print"):
                result = journey.rehearse(Path("fake"), self.root, "sample", 28400)
        self.assertEqual(roles, ["host", "standard", "guest", "overflow"])
        evidence = result["sample.admission"]["value"]
        self.assertEqual(evidence["notice"]["language"], 7)
        self.assertEqual(evidence["overflowId"], 851)

    def test_native_visibility_requires_exact_peer_evidence_without_a_batch_roster(self):
        for role in ("host", "guest"):
            path = self.root / (role + ".log")
            lines = [line for line in path.read_text().splitlines() if "Shiosai roster" not in line]
            lines.append("Shiosai visible • Tokyo 1")
            for phase in ("ready", "sample.platform", "sample.moving", "sample.change"):
                key = role + "." + phase
                lines.append(f"Journey lab • {key} {self.steps[key]['value']}")
            path.write_text("\n".join(lines))
        self.assertTrue(journey.verify_sample(self.steps, self.root, native=True)["standardRefused"])
        with self.assertRaises(RuntimeError):
            journey.verify_sample(self.steps, self.root)
        original = path.read_text()
        for bad in (original.replace("Tokyo 1", "Tokyo 0"), original.replace("Tokyo 1", "Tokyo 2"),
                    original.replace("peer=0", "peer=43"), original+"\n"+lines[-1]):
            path.write_text(bad)
            with self.assertRaises(RuntimeError):
                journey.verify_sample(self.steps, self.root, native=True)

    def arrival(self):
        self.steps["study.doors"] = {"seconds": 340, "value": "ok"}
        labels = ["Meet your companion at", "会合地点", "Место встречи", "Punto de encuentro",
                  "Ponto de encontro", "Treffpunkt", "Point de rencontre", "待ち合わせ場所",
                  "Miejsce spotkania", "만날 곳"]
        for role in ("host", "guest"):
            host = role == "host"
            language = "en" if host else "ja"
            dep = "Departs in" if host else "発車まで"
            arr = "Arrives in" if host else "到着まで"
            for i, code in enumerate("en zh-Hans ru es-ES pt-BR de fr ja pl ko".split()):
                if host or code == language:
                    self.steps[role+".study.hall."+code] = dict(seconds=175+i*.25, value=labels[i])
            start = 2350.343 + 43 + 543/17.5 + 17.5/.68
            for phase, elapsed, text, remaining, label in (
                    ("early", 5.26, "00:26", 25.74, dep), ("later", 10.28, "00:21", 20.72, dep),
                    ("last", 30.21, "00:01", .79, dep), ("departed", 31.03, "01:11", 70.56244, arr)):
                self.steps[role+".study.clock."+phase] = dict(seconds=438+elapsed,
                    value=f"{language} {text} {start:.5f} {start+elapsed:.5f} 31 {remaining} 70.59244 {label}")
            for key, when, value in (
                    ("study.language", 179, language),
                    ("study.plan", 179.5, language+" B1 C 5 released"),
                    ("study.hall", 180, "M 大手町 Walk stamps=0"),
                    ("study.platform", 300, "C 大手町 BoardSecond stamps=0"),
                    ("study.leaving", 300.1, language+" 5 Departing 0 78.6"),
                    ("study.wait", 300.25, language+" 5 Wait 0 37.988"),
                    ("study.incoming", 316, language+" 5 Arriving 0 23.74"),
                    ("study.ready", 340, "2350.343 2350.343 0.07500000"),
                    ("study.open", 340.75, language+" 5 Board 1 40.488"),
                    ("study.one", 340.85, "pairOutside" if role == "host" else "pairOnTrain"),
                    ("study.both", 340.98, "pairAboard"),
                    ("study.service", 341, "2350.343"),
                    ("study.train", 390, "C 大手町 RideSecond stamps=0"),
                    ("study.through", 444, "C 二重橋前 RideSecond stamps=0"),
                    ("study.arrival", 542, "C 日比谷 Complete stamps=1"),
                    ("study.saved", 542, role + " tokyo-hibiya 1"), ("passed", 543, "ok")):
                self.steps[role+"."+key] = {"seconds": when, "value": value}

    def test_hibiya_requires_the_same_train_and_one_saved_stamp_each(self):
        with self.assertRaises(RuntimeError):
            journey.verify_sample_arrival(self.steps)
        self.arrival()
        journey.verify_sample_arrival(self.steps)
        for key, bad in (("study.service", "2630.343"), ("study.service", "nan"),
                         ("study.hall", "M 大手町 Walk stamps=1"), ("study.through", "C 日比谷 Complete stamps=1"),
                         ("study.arrival", "C 日比谷 Complete stamps=0"), ("study.saved", "guest tokyo-hibiya 1")):
            steps = dict(self.steps)
            steps["host."+key] = dict(steps["host."+key], value=bad)
            with self.subTest(key=key), self.assertRaises(RuntimeError):
                journey.verify_sample_arrival(steps)

    def test_wait_and_open_require_each_passengers_track_intent_prompt_and_countdown(self):
        self.arrival()
        for role, code, other in (("host", "en", "ja"), ("guest", "ja", "en")):
            for phase, intent, prompt, invalid_times in (
                    ("leaving", "Departing", "0", ("64.999", "84.101")),
                    ("wait", "Wait", "0", ("31.999", "46.001")),
                    ("incoming", "Arriving", "0", ("13.999", "24.001")),
                    ("open", "Board", "1", ("9.999", "43.001"))):
                key = role+".study."+phase
                original = self.steps[key]
                with self.subTest(missing=key), self.assertRaises(RuntimeError):
                    journey.verify_sample_arrival({k: v for k, v in self.steps.items() if k != key})
                prefix = f"{code} 5 {intent} {prompt}"
                wrong = (f"{other} 5 {intent} {prompt} 30", f"{code} 6 {intent} {prompt} 30",
                         f"{code} 5 {intent} {1-int(prompt)} 30", f"{code} 5 {intent.lower()} {prompt} 30",
                         self.steps[role+".study."+("wait" if phase == "open" else "open")]["value"],
                         prefix, prefix+" 30 extra", prefix+"  30", None)
                timers = (*invalid_times, "-0.01", "nan", "inf", "1_0", "10,000", "3e1")
                for value in (*wrong, *(prefix+" "+t for t in timers)):
                    with self.subTest(key=key, value=value), self.assertRaises(RuntimeError):
                        journey.verify_sample_arrival({**self.steps, key: dict(original, value=value)})

    def test_track_five_requires_fresh_poses_on_the_service_both_board(self):
        self.arrival()
        for role in ("host", "guest"):
            key = role+".study.ready"
            with self.subTest(missing=key), self.assertRaisesRegex(RuntimeError, key):
                journey.verify_sample_arrival({k: v for k, v in self.steps.items() if k != key})
            for value in ("2350.343 2224.000 0.00000000", "2224.000 2224.000 0.00000000",
                          "2350.343 2350.343 1.50000000", "2350.343 2350.343 -0.10000000",
                          "2350.343 2350.343 nan", "2350.343 2350.343", "2350.343"):
                with self.subTest(key=key, value=value), self.assertRaisesRegex(RuntimeError, "track 5"):
                    journey.verify_sample_arrival({**self.steps, key: dict(self.steps[key], value=value)})
            for when in (338, 342):
                with self.subTest(key=key, seconds=when), self.assertRaisesRegex(RuntimeError, "timing"):
                    journey.verify_sample_arrival({**self.steps, key: dict(self.steps[key], seconds=when)})
            self.steps[key]["value"] = "2350.343 2350.343 1.49999999"
        journey.verify_sample_arrival(self.steps)

    def test_track_five_cues_bracket_the_shared_door_signal_before_boarding(self):
        self.arrival()
        for role in ("host", "guest"):
            for phase, when in (("wait", 299), ("wait", 341), ("open", 339), ("open", 342),
                                ("open", float("nan")), ("wait", True)):
                key = role+".study."+phase
                with self.subTest(key=key, when=when), self.assertRaises(RuntimeError):
                    journey.verify_sample_arrival({**self.steps, key: dict(self.steps[key], seconds=when)})
        # Adjacent files can be seen in the same poll or in the next one.
        for role, delay, dwell in (("host", "32.000", "10.000"), ("guest", "46.000", "43.000")):
            for phase, seconds, text in (("wait", 300, delay), ("open", 339.89, dwell)):
                mark = self.steps[role+".study."+phase]
                mark.update(seconds=seconds, value=mark["value"].rsplit(" ", 1)[0]+" "+text)
        journey.verify_sample_arrival(self.steps)

    def test_dwell_decreases_on_one_train_and_switches_to_arrival_only_after_departure(self):
        self.arrival()
        for key, before, after in (
            ("early", "00:26", "0:26"), ("early", "25.74", "nan"), ("early", " 31 ", " 43 "),
            ("later", "00:21", "00:26"), ("later", "20.72", "25.74"), ("later", "ja ", "en "),
            ("later", "発車まで", "到着まで"), ("last", "00:01", "00:00"),
            ("departed", "到着まで", "発車まで"), ("departed", "70.56244", "0.5"),
        ):
            name = "guest.study.clock."+key
            event = self.steps[name]
            mutated = dict(event, value=event["value"].replace(before, after))
            with self.subTest(key=name, change=after), self.assertRaises(RuntimeError):
                journey.verify_sample_arrival({**self.steps, name: mutated})
        for key, offset in (("host.study.clock.later", 2), ("guest.study.clock.last", -2),
                            ("guest.study.clock.departed", 2), ("guest.study.clock.early", -2)):
            event = self.steps[key]
            with self.subTest(key=key), self.assertRaises(RuntimeError):
                journey.verify_sample_arrival({**self.steps, key: dict(event, seconds=event["seconds"]+offset)})
        # Both players could agree while the shared clock skips most of the stop.
        for role in ("host", "guest"):
            for phase in ("last", "departed"):
                self.steps[f"{role}.study.clock.{phase}"]["seconds"] -= 12
        with self.assertRaisesRegex(RuntimeError, "real-time dwell"):
            journey.verify_sample_arrival(self.steps)

    def test_all_translated_meeting_labels_and_both_passenger_languages_required(self):
        self.arrival()
        for key in self.steps:
            if any(item in key for item in (".study.hall.", ".study.language", ".study.clock.", ".study.plan")):
                bad = self.steps.copy()
                del bad[key]
                with self.subTest(key=key), self.assertRaises(RuntimeError):
                    journey.verify_sample_arrival(bad)
        bad = dict(self.steps["host.study.hall.ko"], value="Meet your companion at")
        with self.assertRaises(RuntimeError):
            journey.verify_sample_arrival({**self.steps, "host.study.hall.ko": bad})

    def test_doorway_wait_requires_complementary_then_matching_status(self):
        self.arrival()
        for role, invalid in (("guest", "pairOutside"), ("host", "pairOnTrain")):
            for phase, value in (("one", invalid), ("both", "pairReady")):
                key = role+".study."+phase
                with self.subTest(key=key), self.assertRaises(RuntimeError):
                    journey.verify_sample_arrival({**self.steps, key: dict(self.steps[key], value=value)})

    def test_sample_requires_39_unique_native_frames(self):
        def chunk(kind, data):
            return struct.pack(">I", len(data))+kind+data+struct.pack(">I", zlib.crc32(kind+data))
        def png(n, w=1280):
            header = struct.pack(">IIBBBBB", w, 720, 8, 2, 0, 0, 0)
            rows = (b"\0"+bytes([n, 10, 20])*w)*720
            return (b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR", header)+chunk(b"IDAT", zlib.compress(rows, 1))
                    +chunk(b"IEND", b""))
        views = self.root / "views"
        views.mkdir()
        phases = ("platform", "moving", "change", "second-hall", "second-hall-plan", "second-platform",
                  "second-empty", "second-incoming",
                  "second-open", "second-one", "second-both", "second-train", "second-through", "second-through-later", "second-arrival")
        names = {f"{phase}-{role}.png" for phase in phases for role in ("host", "guest")}
        names.update(f"second-hall-{code}-host.png" for code in journey.TICKET_LANGUAGES)
        for n, name in enumerate(sorted(names)):
            (views/name).write_bytes(png(n))
        saved = journey.save_views(self.root, self.root/"captures", "sample")
        self.assertEqual(set(saved), names)
        self.assertEqual(len(set(saved.values())), 39)
        for role in ("host", "guest"):
            path = views/f"second-open-{role}.png"
            content = path.read_bytes()
            path.unlink()
            with self.assertRaisesRegex(RuntimeError, "39"):
                journey.save_views(self.root, self.root/"bad", "sample")
            path.write_bytes(content)
        later = views/"second-through-later-guest.png"
        later.write_bytes((views/"second-through-guest.png").read_bytes())
        with self.assertRaisesRegex(RuntimeError, "Duplicate"):
            journey.save_views(self.root, self.root/"bad", "sample")
        later.write_bytes(png(55, 1279))
        with self.assertRaisesRegex(RuntimeError, "format"):
            journey.save_views(self.root, self.root/"bad", "sample")
        (views/"second-hall-zh-Hans-host.png").unlink()
        with self.assertRaisesRegex(RuntimeError, "39"):
            journey.save_views(self.root, self.root/"bad", "sample")

    def test_two_matching_passengers_on_same_service_and_correct_transfer(self):
        for key, value in (("guest.ready", "0"), ("guest.sample.service", "2095.151"),
                           ("host.sample.service", "nan"), ("host.sample.scope", "all"),
                           ("guest.sample.opted", "01"), ("host.sample.platform", "peer=851"),
                           ("guest.sample.moving", "peer=0 M 東京 RideFirst ticket=1"),
                           ("host.sample.next", "C 6 日比谷"), ("guest.sample.change", "Walk")):
            steps = observations()
            steps[key]["value"] = value
            with self.subTest(key=key), self.assertRaises(RuntimeError):
                journey.verify_sample(steps, self.root)

    def test_refusals_are_separate_from_a_missing_or_early_disconnect(self):
        for key in ("standard.passed", "overflow.passed", "guest.passed", "host.sample.scope"):
            steps = observations()
            del steps[key]
            with self.subTest(key=key), self.assertRaises(RuntimeError):
                journey.verify_sample(steps, self.root)
        self.steps["overflow.passed"]["seconds"] = 3
        with self.assertRaisesRegex(RuntimeError, "order"):
            journey.verify_sample(self.steps, self.root)

    def test_both_clients_denied_before_state_and_room_full_localized(self):
        for role, before, after in (
            ("standard", "", "Shiosai prejoin • Pose"),
            ("overflow", "", "Shiosai joined • guest"),
            ("overflow", "roomFull 7", "roomFull 3"),
            ("guest", "peers=0", "peers=851"),
            ("host", "incompatible sample", "other"),
            ("host", "full id=851", "full id=-53"),
            ("host", "", "RawSend invalid connectionId=851"),
        ):
            path = self.root/f"{role}.log"
            original = path.read_text(encoding="utf-8")
            path.write_text(original.replace(before, after) if before else original+after, encoding="utf-8")
            with self.subTest(role=role, mutation=after), self.assertRaises(RuntimeError):
                journey.verify_sample(self.steps, self.root)
            path.write_text(original, encoding="utf-8")


if __name__ == "__main__":
    unittest.main()
