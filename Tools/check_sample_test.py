"""Offline checks for the four launch profiles and pair ticket evidence."""
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

if __package__:
    from . import check_journey as journey
    from . import check_local
else:
    import check_journey as journey
    import check_local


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

    def test_hibiya_requires_the_same_train_and_one_saved_stamp_each(self):
        with self.assertRaises(RuntimeError):
            journey.verify_sample_arrival(self.steps)
        self.steps["study.doors"] = {"seconds": 340, "value": "ok"}
        for role in ("host", "guest"):
            for key, when, value in (
                    ("study.hall", 180, "M 大手町 Walk stamps=0"),
                    ("study.platform", 300, "C 大手町 BoardSecond stamps=0"),
                    ("study.service", 341, "2350.343"),
                    ("study.train", 363, "C 大手町 RideSecond stamps=0"),
                    ("study.through", 444, "C 二重橋前 RideSecond stamps=0"),
                    ("study.arrival", 522, "C 日比谷 Complete stamps=1"),
                    ("study.saved", 522, role + " tokyo-hibiya 1"), ("passed", 523, "ok")):
                self.steps[role+"."+key] = {"seconds": when, "value": value}
        journey.verify_sample_arrival(self.steps)
        for key, bad in (("study.service", "2630.343"), ("study.service", "nan"),
                         ("study.hall", "M 大手町 Walk stamps=1"), ("study.through", "C 日比谷 Complete stamps=1"),
                         ("study.arrival", "C 日比谷 Complete stamps=0"), ("study.saved", "guest tokyo-hibiya 1")):
            steps = dict(self.steps)
            steps["host."+key] = dict(steps["host."+key], value=bad)
            with self.subTest(key=key), self.assertRaises(RuntimeError):
                journey.verify_sample_arrival(steps)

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
