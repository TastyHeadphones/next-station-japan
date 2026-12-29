"""Offline regression tests for the ticket 11 missed-departure report."""
import unittest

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
        (223.59, "guest.split.waiting", "Regroup"),
        (226.79, "host.split.waiting", "WaitHere"),
        (334.43, "guest.finish.local", "JB 御茶ノ水 Walk stamps=0"),
        (338.91, "host.split.rejoined", "WaitDoors"),
        (339.04, "guest.split.rejoined", "WaitDoors"),
        (339.29, "host.finish.crossing", "JC 御茶ノ水 BoardSecond stamps=0"),
        (339.42, "guest.finish.crossing", "JC 御茶ノ水 BoardSecond stamps=0"),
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
    return {key: {"seconds": t, "value": text} for t, key, text in rows}


def companion_report():
    """Add the ordinary invitation and ticket checks preceding the two locals."""
    steps = observations()
    for host in (True, False):
        role = "host" if host else "guest"
        peer = -18349271 if host else 0
        def mark(t, name, value):
            steps[f"{role}.{name}"] = {"seconds": t, "value": value}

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
