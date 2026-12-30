"""Offline regression tests for the ticket 11 missed-departure report."""
import struct
import tempfile
import unittest
import zlib
from pathlib import Path

if __package__:
    from . import check_journey as journey
else:
    import check_journey as journey


def observations():
    # Synthetic PairTripProbe marks. Elapsed seconds come from the file poll.
    # The F3 strings are service times on the shared railway timetable.
    rows = (
        (96.59, "host.pair.doors", "ticket=11 partner=11 page=Ride"),
        (96.59, "guest.pair.doors", "ticket=11 partner=11 page=Ride"),
        (97.06, "host.split.open", "OnboardWait"),
        (97.18, "guest.split.open", "JoinTrain"),
        (128.98, "guest.split.missed", "NextService"),
        (129.11, "host.split.missed", "Regroup"),
        (129.11, "host.split.departure", "966.838"),
        (129.11, "host.split.interval", "126.547"),
        (129.49, "host.pair.aboard", "ticket=11 partner=11 page=Ride"),
        (207.87, "host.finish.local", "JB 御茶ノ水 Walk stamps=0"),
        (222.83, "guest.split.departure", "1093.385"),
        (222.83, "guest.split.interval", "126.547"),
        (223.21, "guest.pair.aboard", "ticket=11 partner=11 page=Ride"),
        (223.35, "host.eta.first", "109 1093.385 111.152 1096.000"),
        (231.35, "host.eta.last", "101 1093.385 111.152 1104.000"),
        (231.45, "guest.split.waiting", "Regroup"),
        (231.55, "host.split.waiting", "WaitHere"),
        (276.80, "host.split.skipped", "1146.715"),
        (276.80, "host.split.rapidInterval", "125.562"),
        (276.80, "host.split.pass", "WaitHere track=4 board=hidden pass=1"),
        (305.10, "host.split.clear", "WaitHere track=4 moving=1 pass=0"),
        (334.43, "guest.finish.local", "JB 御茶ノ水 Walk stamps=0"),
        (338.91, "host.split.rejoined", "WaitDoors"),
        (339.04, "guest.split.rejoined", "WaitDoors"),
        (339.29, "host.finish.crossing", "JC 御茶ノ水 BoardSecond stamps=0"),
        (339.42, "guest.finish.crossing", "JC 御茶ノ水 BoardSecond stamps=0"),
        (401.85, "host.split.readyService", "1272.277"),
        (401.85, "host.split.ready", "Board track=4 board=shown pass=0"),
        (401.98, "rapid.open", "ok"),
        (402.11, "guest.split.rapid", "1272.277"),
        (402.11, "host.split.rapid", "1272.277"),
        (402.48, "guest.finish.rapid", "JC 御茶ノ水 RideSecond stamps=0"),
        (402.48, "host.finish.rapid", "JC 御茶ノ水 RideSecond stamps=0"),
        (518.22, "guest.finish.stamp", "JC 神田 Complete stamps=1"),
        (518.22, "host.finish.stamp", "JC 神田 Complete stamps=1"),
        (518.22, "host.journal", "11 x 1"),
        (518.35, "guest.journal", "11 x 1"),
    )
    steps = {key: {"seconds": t, "value": text} for t, key, text in rows}
    for role, codes in (("host", "en zh-Hans ru es-ES pt-BR de fr ja pl ko"),
                        ("guest", "ja zh-Hans ru es-ES pt-BR de fr en pl ko")):
        for key, time in (("missed", 128.97), ("aboard", 129.30 if role=="host" else 222.95),
                          ("local", 207.55 if role=="host" else 334.21), ("waiting", 223.52),
                          ("crossing", 338.86), ("boarding", 402.02)):
            steps[f"{role}.track.{key}"] = dict(seconds=time, value="4")
        steps[f"{role}.split.arrival"] = dict(seconds=338.88, value="-1")
        steps[f"{role}.split.language"] = dict(seconds=231.23, value=codes.split()[0])
        for n, code in enumerate(codes.split()):
            steps[f"{role}.waitview.{n}"] = dict(seconds=round(224+n*.8,2), value=code)
    return steps


def companion_report():
    """Add the ordinary invitation and ticket checks preceding the two locals."""
    steps = observations()
    for host in (True, False):
        role = "host" if host else "guest"
        peer = -18349271 if host else 0
        def mark(t, name, value):
            steps[f"{role}.{name}"] = {"seconds": t, "value": value}

        mark(518.01, "final.doors", "aboard")
        mark(518.10, "final.outside" if host else "final.inside", "pairRiding" if host else "GetOff")
        mark(518.24, "final.print", "JC 神田 2 seals")
        if host:
            mark(518.28, "final.languages", "10")
        mark(518.32, "final.away", "ordinary")
        mark(1.28 if host else 2.68, "ready", "0" if host else "-18349271")
        mark(12.43, "privacy.hidden", "hidden meet=0 tickets=1")
        mark(12.81, "privacy.restored", "visible tickets=2")
        sent, received = ("Sent", "Received") if host else ("Received", "Sent")
        for t, phase, state in (
            (2.81, "roster", "None"), (2.93, "invitation", sent), (3.06, "declined", "None"),
            (3.19, "reverse", received), (3.31, "paired", "Paired"), (3.44, "hud", "Paired"),
            (4.62, "walking", "Paired"), (4.74, "muted", "None"), (4.86, "unmuted", "None"),
            (7.98, "renew", sent), (8.11, "renewed", "Paired"), (12.43, "blocked", "None"),
            (12.81, "unblocked", "None"), (15.93, "again", received),
            (16.06, "accepted", "Paired"), (16.19, "ended", "None"),
        ):
            z = (-1 if t < 4.62 else 1) if host else (7 if t < 4.62 else 5)
            mark(t, "companion." + phase, f"{state} peer={peer if state != 'None' else -1} "
                 f"visible={int(state == 'Paired')} ticket=2 z={z:.2f}")
        for t, phase, a, b, panel in (
            (19.31, "ready", 2, 2, False), (19.43, "review", 2, 13, host),
            (19.81, "expired", 2, 11, host), (20.19, "offer", 2, 11, True),
            (23.81, "confirm", 2, 11, host), (24.18, "platform", 11, 11, False),
        ):
            own, other = (a, b) if host else (b, a)
            mark(t, "pair." + phase, f"ticket={own} partner={other} page={'Together' if panel else 'Ride'}")
    return steps


class ReunionReports(unittest.TestCase):
    def test_track_language_and_cleared_arrival(self):
        for key in observations():
            if any(part in key for part in (".track.", ".waitview.", ".split.language", ".split.arrival")):
                steps = observations()
                steps[key]["value"] = "3"
                with self.subTest(key=key), self.assertRaises(RuntimeError):
                    journey.verify_reunion(steps)

    def test_remaining_seconds_follow_guest_service_and_count_down(self):
        for value in ("", "108", "nan 1093.385 111 1096", "9 966.838 111.152 1068.9",
                      "109 1093.385 111.152 nan", "109 1093.385 111.152 1103.000",
                      "109 1093.385 111.152 1096.000", "101 1093.385 119.152 1112.000"):
            steps = observations()
            steps["host.eta.last"]["value"] = value
            with self.subTest(value=value), self.assertRaises(RuntimeError):
                journey.verify_reunion(steps)
        steps = observations()
        steps["host.eta.first"]["value"] = "30 1093.385 111.152 1175.000"
        steps["host.eta.last"]["value"] = "22 1093.385 111.152 1183.000"
        with self.assertRaises(RuntimeError):
            journey.verify_reunion(steps)

    def test_arrival_requires_both_prints_frames_and_turn_away(self):
        for key in ("host.final.print", "guest.final.print", "host.final.languages",
                    "guest.final.inside", "host.final.outside", "guest.final.away", "host.final.away"):
            steps = companion_report()
            steps[key]["value"] = "ordinary print"
            with self.subTest(key=key), self.assertRaisesRegex(RuntimeError, "arrival photo"):
                journey.verify_companion(steps, complete=True)

    def test_missed_capture_inventory_and_distinct_hashes(self):
        def chunk(kind, payload):
            return struct.pack(">I",len(payload))+kind+payload+struct.pack(">I",zlib.crc32(kind+payload))
        def png(i, print_size=False):
            w, h = (1920, 1280) if print_size else (640, 360)
            raw = (b"\0"+bytes((i,10,20))*w)*h
            return (b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",w,h,8,2,0,0,0))
                    +chunk(b"IDAT",zlib.compress(raw,1))+chunk(b"IEND",b""))
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            views = root/"views"
            views.mkdir()
            phases = (*journey.COMPANION_VIEWS, *journey.FINISH_VIEWS, "arrival", "open", "missed", "waiting")
            names = {f"{phase}-{role}.png" for phase in phases for role in ("host","guest")}
            for code in "en zh-Hans ru es-ES pt-BR de fr ja pl ko".split():
                if code != "en":
                    names.update((f"ticket-{code}-host.png", f"wait-{code}-host.png", f"arrival-{code}-host.png"))
                if code != "ja":
                    names.add(f"wait-{code}-guest.png")
            names.update(("pass-host.png", "ready-host.png"))
            for i, name in enumerate(sorted(names)):
                (views/name).write_bytes(png(i,name in ("arrival-host.png","arrival-guest.png")))
            hashes = journey.save_views(root, root/"out", "companion", missed=True)
            self.assertEqual(len(set(hashes.values())),76)
            self.assertEqual(set(hashes),names)
            (views/"ready-host.png").rename(views/"ready-guest.png")
            with self.assertRaisesRegex(RuntimeError,"76"):
                journey.save_views(root,root/"bad","companion",missed=True)
            (views/"ready-guest.png").rename(views/"ready-host.png")
            guest = views/"wait-en-guest.png"
            guest.write_bytes((views/"waiting-guest.png").read_bytes())
            with self.assertRaisesRegex(RuntimeError,"Duplicate"):
                journey.save_views(root,root/"bad","companion",missed=True)
            guest.unlink()
            with self.assertRaisesRegex(RuntimeError,"76"):
                journey.save_views(root,root/"bad","companion",missed=True)
            # The ordinary --complete path includes 50 frames.
            for path in views.iterdir():
                if path.name.startswith(("pass-", "ready-", "open-", "missed-", "wait-", "waiting-")):
                    path.unlink()
            ordinary = journey.save_views(root, root/"ordinary", "companion", complete=True)
            self.assertEqual(len(ordinary),50)

    def test_earlier_rapid_is_declined_and_prompt_restored_for_the_next(self):
        for key, value in (("pass", "WaitHere track=4 board=shown pass=1"),
                           ("clear", "WaitHere track=4 moving=1 pass=1"),
                           ("ready", "Board track=4 board=hidden pass=0"),
                           ("skipped", "1272.277"), ("readyService", "1146.715"),
                           ("rapidInterval", "126.547"), ("rapidInterval", "nan")):
            steps = observations()
            steps["host.split." + key]["value"] = value
            with self.subTest(key=key, value=value), self.assertRaises(RuntimeError):
                journey.verify_reunion(steps)
        # The guest could catch this service. Passing it cannot prove the
        # guidance even though the interval still matches the two rapids.
        steps = observations()
        steps["host.split.skipped"]["value"] = "1180.000"
        steps["host.split.rapidInterval"]["value"] = "92.277"
        with self.assertRaises(RuntimeError):
            journey.verify_reunion(steps)

    def test_consecutive_locals_one_rapid_and_individual_journals(self):
        journey.verify_companion(companion_report(), missed=True)

    def test_adjacent_poll_ties_door_transition_and_clock_rounding(self):
        steps = observations()
        steps["guest.split.rejoined"]["value"] = "Board"
        steps["host.split.departure"]["seconds"] = 129.10
        steps["guest.split.departure"]["value"] = "1093.386"
        steps["host.split.rapid"]["value"] = "1272.276"
        journey.verify_reunion(steps)

    def test_each_split_observation_required(self):
        with self.assertRaises(RuntimeError):
            journey.verify_reunion(None)
        for key in observations():
            if ".split." in key or key == "rapid.open":
                steps = observations()
                del steps[key]
                with self.subTest(key=key), self.assertRaises(RuntimeError):
                    journey.verify_reunion(steps)

    def test_direction_and_platform_cues_are_role_specific(self):
        for phase in ("open", "missed", "waiting", "rejoined"):
            for role in ("host", "guest"):
                steps = observations()
                other = "guest" if role == "host" else "host"
                steps[f"{role}.split.{phase}"]["value"] = (
                    "WaitHere" if phase == "rejoined" else steps[f"{other}.split.{phase}"]["value"])
                with self.subTest(phase=phase, role=role), self.assertRaises(RuntimeError):
                    journey.verify_reunion(steps)

    def test_invalid_service_values_fail_as_report_errors(self):
        for phase in ("interval", "departure", "rapid"):
            for bad in ("", "12:30", "NaN", "inf", "-Infinity", None, True):
                steps = observations()
                steps["guest.split." + phase]["value"] = bad
                with self.subTest(phase=phase, bad=bad), self.assertRaises(RuntimeError):
                    journey.verify_reunion(steps)

    def test_same_skipped_or_reversed_locals_and_early_or_different_rapid(self):
        for changes in (
            {"guest.interval": "125.562"},
            {"guest.interval": "0", "host.interval": "0"},
            {"guest.departure": "966.838"}, {"guest.departure": "1219.933"},
            {"guest.departure": "840.291"}, {"guest.departure": "1093.397"},
            {"host.rapid": "1146.715"}, {"guest.rapid": "1272.289"},
            {"host.rapid": "1021.153", "guest.rapid": "1021.153"},
        ):
            steps = observations()
            for field, value in changes.items():
                role, phase = field.split(".")
                steps[f"{role}.split.{phase}"]["value"] = value
            with self.subTest(changes=changes), self.assertRaises(RuntimeError):
                journey.verify_reunion(steps)

    def test_bad_elapsed_times_and_out_of_order_observations(self):
        for key, seconds in (
            ("host.split.interval", None), ("guest.split.open", float("nan")),
            ("guest.split.waiting", float("inf")), ("host.pair.doors", -1),
            ("guest.split.rapid", "402"), ("host.split.missed", 91.1),
            ("host.split.waiting", 205.8), ("guest.finish.local", 222.2),
            ("host.split.clear", 334.9), ("host.split.pass", 306.0), ("host.split.ready", 403.1),
            ("host.split.rejoined", 300.0), ("rapid.open", 330.0),
            ("host.finish.stamp", 401.4), ("guest.journal", 411.0),
        ):
            steps = observations()
            steps[key]["seconds"] = seconds
            with self.subTest(key=key, seconds=seconds), self.assertRaises(RuntimeError):
                journey.verify_reunion(steps)

    def test_missed_mode_requires_split_evidence_and_complete_ticket(self):
        for key, bad in (
            ("guest.split.missed", "Together"), ("host.finish.crossing", "JB 御茶ノ水 Walk stamps=0"),
            ("rapid.open", "closed"), ("guest.finish.stamp", "JC 神田 Complete stamps=2"),
            ("host.journal", "11 x 0"),
        ):
            steps = companion_report()
            steps[key]["value"] = bad
            with self.subTest(key=key), self.assertRaises(RuntimeError):
                journey.verify_companion(steps, missed=True)
        ordinary = {key: mark for key, mark in companion_report().items() if ".split." not in key}
        journey.verify_companion(ordinary, complete=True)
        with self.assertRaises(RuntimeError):
            journey.verify_companion(ordinary, missed=True)


if __name__ == "__main__":
    unittest.main()
