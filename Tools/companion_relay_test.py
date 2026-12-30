"""Companion impairment checks with synthetic data only. No player or editor launches."""
from contextlib import closing, redirect_stderr, redirect_stdout
import io
import json
from pathlib import Path
import socket
import sys
import tempfile
import unittest
from unittest.mock import Mock, patch

if __package__:
    from . import check_journey as journey
    from . import companion_relay as net
else:
    import check_journey as journey
    import companion_relay as net


class ScheduleTests(unittest.TestCase):
    def test_per_direction_pattern_is_repeatable_independent_of_interleaving(self):
        first = net.PacketSchedule()
        second = net.PacketSchedule()
        for i in range(1, 101):
            for direction in (net.HOST, net.GUEST):
                first.enqueue(direction, bytes([i]), 0)
        for direction in (net.GUEST, net.HOST):
            for i in range(1, 101):
                second.enqueue(direction, bytes([i]), 0)
        for direction, loss in ((net.GUEST, {22, 47, 72, 97}), (net.HOST, {15, 40, 65, 90})):
            def samples(schedule):
                return {p[0]: due // net.NS_PER_MS for due, _, lane, p, _ in schedule.pending if lane == direction}
            values = samples(first)
            self.assertEqual(values, samples(second))
            self.assertEqual(set(range(1, 101)) - values.keys(), loss)
            self.assertEqual((min(values.values()), max(values.values())), (50, 90))
            self.assertEqual(first.lanes[direction].dropped, 4)
            self.assertEqual(first.lanes[direction].received, 100)

    def test_due_order_ties_and_failed_forwarding(self):
        schedule = net.PacketSchedule()
        for index in range(1, 43):
            schedule.enqueue(net.GUEST, bytes([index]), 100)
        calls = []
        schedule.dispatch(50_000_099, lambda d, p: calls.append(p[0]))
        self.assertFalse(calls)
        with self.assertRaises(OSError):
            schedule.dispatch(50_000_100, Mock(side_effect=OSError()))
        self.assertEqual(schedule.lanes[net.GUEST].forwarded, 0)
        schedule.dispatch(50_000_100, lambda d, p: calls.append(p[0]))
        self.assertEqual(calls, [1, 42])
        schedule.dispatch(90_000_100, lambda d, p: calls.append(p[0]))
        self.assertEqual(len(calls), 41)
        self.assertFalse(schedule.pending)
        self.assertEqual(schedule.lanes[net.GUEST].summary()["pendingAtStop"], 0)

    def test_payload_and_queue_bounds(self):
        schedule = net.PacketSchedule()
        for size in (0, net.MAX_DATAGRAM + 1):
            self.assertRaises(RuntimeError, schedule.enqueue, net.HOST, bytes(size), 0)
        with self.assertRaisesRegex(RuntimeError, "queue full"):
            for _ in range(net.MAX_PENDING * 2):
                schedule.enqueue(net.GUEST, b"fixture", 0)
        self.assertEqual(len(schedule.pending), net.MAX_PENDING)

    def test_unprivileged_numeric_target_only_and_no_empty_pass(self):
        for port in (0, 1023, -1, 65536, "127.0.0.1", "9876", 1234.5, True):
            self.assertRaises(ValueError, net.CompanionRelay, port)
        relay = net.CompanionRelay(28441)
        self.assertRaises(RuntimeError, relay.verify)
        for _ in range(25):
            relay.schedule.enqueue(net.GUEST, b"one-way", 0)
        relay.schedule.dispatch(51_000_000, lambda d, p: None)
        relay.schedule.dispatch(95_000_000, lambda d, p: None)
        with self.assertRaisesRegex(RuntimeError, net.HOST):
            relay.verify()


def udp():
    sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    sock.bind((net.LOOPBACK, 0))
    sock.settimeout(1)
    return sock


class OpeningTests(unittest.TestCase):
    @staticmethod
    def record(views=False):
        return {
            "host.pair.opening": {"value": f"11 4 Board 93.5 93.5 .04 62 202 {202 if views else -1} 3"},
            "guest.pair.opening": {"value": f"11 4 Board 93.5 93.5 1.499 81 304 {304 if views else -1} 0"},
        }

    def test_each_rider_observes_a_live_opening_after_any_wait(self):
        for views in (False, True):
            journey.verify_opening(self.record(views), views)
            with self.assertRaises(RuntimeError):
                journey.verify_opening(self.record(views), not views)

    def test_missing_or_corrupt_observer_fails(self):
        for role in ("host", "guest"):
            key = role + ".pair.opening"
            data = self.record(True)
            del data[key]
            with self.assertRaises(RuntimeError):
                journey.verify_opening(data, True)
            for index, invalid in ((0, "0"), (1, "3"), (2, "WaitDoors"), (3, "nan"), (4, "inf"),
                                   (4, "93.6"), (5, "1.5"), (5, "-.01"), (5, "nan"),
                                   (6, "4294967296"), (7, "0"), (8, "201"), (9, "-1"), (9, "")):
                data = self.record(True)
                fields = data[key]["value"].split()
                fields[index] = invalid
                data[key]["value"] = " ".join(fields)
                with self.subTest(role=role, index=index, invalid=invalid), self.assertRaises(RuntimeError):
                    journey.verify_opening(data, True)

    def test_separately_valid_checks_on_two_different_services_fail(self):
        data = self.record()
        data["guest.pair.opening"]["value"] = "11 4 Board 219.5 219.5 .02 82 305 -1 4"
        with self.assertRaisesRegex(RuntimeError, "opening service"):
            journey.verify_opening(data)


class BenchTests(unittest.TestCase):
    def record(self, portraits=False):
        # Both roles measure the car from the same origin, in opposite order.
        data = {
            "host.pair.meeting": {"seconds": 18, "value": "ticket=2 partner=2 page=Together"},
            "guest.pair.meeting": {"seconds": 18, "value": "ticket=2 partner=2 page=Ride"},
            "host.meeting.held": {"seconds": 19, "value": "ticket=2 partner=13 stayed=Tokyo"},
            "guest.bench.ready.first": {"seconds": 100.2, "value": "ready"},
            "host.bench.ready.second": {"seconds": 102.1, "value": "ready"},
            "guest.bench.ready.leave": {"seconds": 103.6, "value": "ready"},
        }
        for role, samples in (
                ("host", ("seated", "seated", "together 966.838 .988 -5.567 .988 -4.927")),
                ("guest", ("approaching", "sit beside", "together 966.838 .988 -4.927 .988 -5.567"))):
            for key, start in (("hello", 5), ("thanks", 8), ("bench-thanks", 103.1)):
                data[role+".quick.ready."+key] = {"seconds": start, "value": "ready"}
                # Frame numbers come from the clients, independently of the
                # directory poller's coarser timestamps.
                frame = int(start * 30) + (0 if role == "host" else 52)
                own, peer = (12, 78) if role == "host" else (78, 12)
                if key == "bench-thanks":
                    data[role+".quick.reply."+key] = {"seconds": start+.1, "value": f"rest {frame+60}"}
                motion = {"hello": .28, "thanks": 11.2, "bench-thanks": 4.3}[key]
                power = 1 if key == "hello" else .89
                data[role+".quick.echo."+key] = {"seconds": start+own/500, "value": f"{frame+own} {power}"}
                data[role+".quick.peer."+key] = {"seconds": start+peer/500,
                    "value": f"{frame+peer} {power} {motion} .061 {frame}"}
                data[role+".quick."+key] = {"seconds": start+.2, "value": "echo peer local-only"}
            data[role+".quick.goodbye"] = {"seconds": 13 if role=="host" else 11,
                                          "value": "muted" if role=="host" else "echo"}
            repaint = 2641 if portraits else -1
            data[role+".pair.opening"] = {"seconds": 99.8,
                "value": f"11 4 Board 966.838149 966.838149 .24 987 2641 {repaint} 0"}
            data[role+".pair.aboard"] = {"seconds": 100, "value": "ticket=11 partner=11 page=Ride"}
            for i, (phase, value) in enumerate(zip(("walk", "near", "seated", "stood"),
                                                    (*samples, "standing clear"))):
                data[role+".bench."+phase] = {"seconds": 101+i, "value": value}
            if portraits:
                data[role+".bench.joined"] = {"seconds": 102.5, "value": "first person"}
                data[role+".bench.print"] = {"seconds": 103.5, "value": "two seals"}
            data[role+".bench.lower"] = {"seconds": 102.2 if role=="host" else 100.6, "value": ".66 .18"}
            data[role+".bench.rise"] = {"seconds": 103.9 if role=="host" else 103.8, "value": ".66 .76"}
        return data

    def test_first_draw_requires_the_host_to_hold_the_old_pose_then_receive_a_new_packet(self):
        data = self.record(portraits=True)
        data["host.bench.ready.return"] = dict(seconds=103.81, value="ready")
        for step, seat, when in (("lower", 1, 102.11), ("rise", -1, 103.82)):
            data["host.bench.pending."+step] = dict(seconds=when, value=f"2500 997 998 {seat} 0 .0001")
            data["host.bench.hold."+step] = dict(seconds=when+.01, value="2501 998 1.343 1.349 1.349 .1 0 0")
            data["host.bench.resumed."+step] = dict(seconds=when+.02, value="2502 999 .045 .145")
        journey.verify_bench(data, portraits=True, first_draw=True)
        for step in ("lower", "rise"):
            for phase, mutations in (
                    ("pending", [(1, "998"), (3, "0"), (4, ".2"), (5, ".08")]),
                    ("hold", [(0, "2502"), (1, "999"), (2, "1"), (3, "nan"), (4, "2"), (5, "0"),
                              (5, ".11"), (6, ".1"), (7, ".4")]),
                    ("resumed", [(0, "2501"), (1, "998"), (2, ".35"), (3, "0"), (3, ".25")])):
                key = f"host.bench.{phase}.{step}"
                item = data[key]
                for i, replacement in mutations:
                    fields = item["value"].split()
                    fields[i] = replacement
                    with self.subTest(key=key, column=i), self.assertRaises(RuntimeError):
                        journey.verify_bench({**data, key: {**item, "value": " ".join(fields)}},
                                             portraits=True, first_draw=True)
                for invalid in (None, {**item, "seconds": 0}, {**item, "value": "bad"}):
                    with self.assertRaises(RuntimeError):
                        journey.verify_bench({**data, key: invalid}, portraits=True, first_draw=True)
            with self.assertRaises(RuntimeError):
                journey.verify_bench({**data, f"host.bench.{step}": None}, portraits=True, first_draw=True)

    def test_first_draw_is_an_opt_in_native_bench_case(self):
        for args in (["--bench"], ["--captures", "unused"], ["--bench", "--captures", "unused", "--bench-stalls"]):
            with patch.object(sys, "argv", ["journey", "--case", "companion", "--exe", "unused",
                                           "--bench-first-draw", *args]), redirect_stderr(io.StringIO()):
                with self.assertRaises(SystemExit) as error:
                    journey.main()
                self.assertEqual(error.exception.code, 2)

    def test_both_peers_must_pause_at_the_expected_point_then_see_motion(self):
        data = self.record()
        for role, step, ms in (("guest", "lower", 692), ("host", "lower", 1464),
                               ("guest", "rise", 1661), ("host", "rise", 692)):
            key = f"{role}.bench.stall.{step}"
            data[key] = dict(seconds=data[f"{role}.bench.{step}"]["seconds"],
                             value=f"{ms} {ms/1000} {ms/1000} {2 if role == 'host' else 0}")
        journey.verify_bench(data, stalls=True)
        key = "host.bench.stall.lower"
        for bad in ("692 1.46 1.47 2", "1464 0.1 1.47 2", "1464 1.47 0.1 2", "1464 1.47 nan 2",
                    "1464 1.47 1.47 0", "1464 2.5 2.5 2", "1464 1.47 1.47"):
            with self.subTest(bad=bad), self.assertRaises(RuntimeError):
                journey.verify_bench({**data, key: dict(seconds=data[key]["seconds"], value=bad)}, stalls=True)
        with self.assertRaises(RuntimeError):
            journey.verify_bench({**data, key: dict(seconds=999, value=data[key]["value"])}, stalls=True)
        with self.assertRaises(RuntimeError):
            journey.verify_bench(self.record(), stalls=True)
        del data["guest.bench.rise"]
        with self.assertRaises(RuntimeError):
            journey.verify_bench(data, stalls=True)

    def test_both_riders_receive_only_their_permitted_gestures(self):
        for views in (True, False):
            for key in list(self.record(views)):
                if ".quick." not in key:
                    continue
                data = self.record(views)
                del data[key]
                with self.assertRaises(RuntimeError, msg=key):
                    journey.verify_bench(data, portraits=views)
        data = self.record()
        data["host.quick.goodbye"]["value"] = "echo"
        with self.assertRaises(RuntimeError):
            journey.verify_bench(data)
        data = self.record()
        data["guest.quick.bench-thanks"]["seconds"] = 100.6
        with self.assertRaises(RuntimeError):
            journey.verify_bench(data)

    def test_bow_requires_both_actual_movements_and_separate_server_echoes(self):
        for role in ("host", "guest"):
            for signal, threshold in (("hello", ".24"), ("thanks", "8"), ("bench-thanks", "3")):
                for part, field, value in (("echo", 1, ".81"), ("peer", 1, "nan"), ("peer", 2, threshold),
                                           ("peer", 2, "inf"), ("peer", 3, ".35"), ("peer", 4, "-1")):
                    data = self.record()
                    event = data[f"{role}.quick.{part}.{signal}"]
                    fields = event["value"].split()
                    fields[field] = value
                    event["value"] = " ".join(fields)
                    with self.subTest(role=role, signal=signal, field=field, value=value), self.assertRaises(RuntimeError):
                        journey.verify_bench(data)

    def test_seated_reply_waits_for_recovery_even_when_one_poll_observes_both_signals(self):
        for role in ("host", "guest"):
            for value in ("active 3153", "rest 0", "rest 9999", None):
                data = self.record()
                data[role+".quick.reply.bench-thanks"]["value"] = value
                with self.subTest(role=role, value=value), self.assertRaises(RuntimeError):
                    journey.verify_bench(data)
            data = self.record()
            for step in data.values():
                step["seconds"] = 102.24
            journey.verify_bench(data)
            peer = data[role+".quick.peer.bench-thanks"]
            own = data[role+".quick.echo.bench-thanks"]
            peer["value"] = own["value"].split()[0] + " " + peer["value"].split(" ", 1)[1]
            with self.assertRaises(RuntimeError):
                journey.verify_bench(data)
        data = self.record()
        # Both local timelines are valid, but the host isn't ready for the reply yet.
        data["guest.quick.echo.bench-thanks"]["seconds"] = 103.21
        data["host.quick.reply.bench-thanks"]["seconds"] = 103.22
        with self.assertRaises(RuntimeError):
            journey.verify_bench(data)

    def test_changed_destination_must_preserve_ticket_before_departure(self):
        for when, value in ((17, "ticket=2 partner=13 stayed=Tokyo"),
                            (19, "ticket=13 partner=13 stayed=Tokyo"),
                            (101, "ticket=2 partner=13 stayed=Tokyo")):
            data = self.record()
            data["host.meeting.held"] = {"seconds": when, "value": value}
            with self.assertRaises(RuntimeError):
                journey.verify_bench(data)

    def test_three_fresh_pose_signals_are_required_before_each_observation(self):
        for key, early, late in (("guest.bench.ready.first", 99.9, 100.7),
                                 ("host.bench.ready.second", 101.9, 102.3),
                                 ("guest.bench.ready.leave", 103.4, 103.9)):
            for field, value in (("seconds", early), ("seconds", late), ("value", "waiting")):
                data = self.record(True)
                data[key][field] = value
                with self.subTest(key=key, field=field, value=value), self.assertRaises(RuntimeError):
                    journey.verify_bench(data, portraits=True)

    def test_both_views_wait_for_the_remote_bend(self):
        # An older impaired rehearsal published guest.seated before the
        # host had seen the guest lower. A local-only ordering check missed it.
        for views, key, when in ((False, "host.bench.walk", 100.4),
                                 (False, "guest.bench.seated", 102.15),
                                 (True, "guest.bench.joined", 102.15),
                                 (True, "host.bench.rise", 103.7)):
            data = self.record(views)
            data[key]["seconds"] = when
            with self.subTest(key=key), self.assertRaises(RuntimeError):
                journey.verify_bench(data, portraits=views)

    def test_delayed_observer_can_receive_the_second_rise_after_guest_stood(self):
        data = self.record(True)
        data["guest.bench.stood"]["seconds"] = 103.85
        data["guest.bench.rise"]["value"] = "0.5673 0.9478"
        data["host.bench.rise"]["value"] = "0.6126 0.8961"
        journey.verify_bench(data, portraits=True)

    def test_lower_and_rise_use_distinct_committed_endpoints(self):
        for role in ("host", "guest"):
            for step, incorrect in (("lower", ".69 .76"), ("rise", ".69 .19")):
                data = self.record()
                data[f"{role}.bench.{step}"]["value"] = incorrect
                with self.subTest(role=role, step=step), self.assertRaisesRegex(RuntimeError, step):
                    journey.verify_bench(data)

    def test_reciprocal_seated_measurements_must_still_match_the_opening(self):
        data = self.record()
        for role in ("host", "guest"):
            sample = data[role+".bench.seated"]
            sample["value"] = sample["value"].replace("966.838", "1092.838")
        with self.assertRaisesRegex(RuntimeError, "changed service"):
            journey.verify_bench(data)

    def test_opening_precision_and_early_bends_leave_room_for_rounding(self):
        data = self.record()
        for role in ("host", "guest"):
            opening = data[role+".pair.opening"]
            opening["value"] = opening["value"].replace("966.838149", "966.8881")
            data[role+".bench.lower"]["value"] = "0.7400 0.3875"
            data[role+".bench.rise"]["value"] = "0.5600 0.9601"
        # A 49.8 ms timing difference plus up to half a millisecond lost
        # when printing the seat's run start to three decimal places.
        journey.verify_bench(data)
        data["guest.pair.opening"]["seconds"] = 100.1
        with self.assertRaises(RuntimeError):
            journey.verify_bench(data)

    def test_pose_endpoints_cannot_pass_for_a_remote_sit_or_rise(self):
        for role in ("host", "guest"):
            for step in ("lower", "rise"):
                key = role+".bench."+step
                for field, value in (("value", ".535 .0"), ("value", ".8 .25"), ("value", ".67 0"),
                                     ("value", ".64 nan"), ("value", ".65"), ("seconds", True),
                                     ("seconds", 105), ("seconds", 99)):
                    data = self.record()
                    data[key][field] = value
                    with self.assertRaises(RuntimeError):
                        journey.verify_bench(data)
                del data[key]
                with self.assertRaises(RuntimeError):
                    journey.verify_bench(data)

    def test_simultaneous_barriers_in_one_poll_are_valid(self):
        for portraits in (False, True):
            steps = self.record(portraits)
            journey.verify_bench(steps, portraits=portraits)
            for step in steps.values():
                step["seconds"] = 102.24
            journey.verify_bench(steps, portraits=portraits)

    def test_views_require_both_first_person_checks_and_two_prints(self):
        with self.assertRaises(RuntimeError):
            journey.verify_bench(self.record(), portraits=True)
        for role in ("host", "guest"):
            for phase, wrong in (("joined", "third person"), ("print", "one seal")):
                key = f"{role}.bench.{phase}"
                steps = self.record(portraits=True)
                del steps[key]
                with self.subTest(missing=key), self.assertRaises(RuntimeError):
                    journey.verify_bench(steps, portraits=True)
                steps = self.record(portraits=True)
                steps[key]["value"] = wrong
                with self.subTest(wrong=key), self.assertRaises(RuntimeError):
                    journey.verify_bench(steps, portraits=True)

    def test_each_portrait_step_waits_for_both_riders_and_precedes_the_next_barrier(self):
        for earlier, later in (("near", "joined"), ("joined", "seated"),
                               ("seated", "print"), ("print", "stood")):
            for role, other in (("host", "guest"), ("guest", "host")):
                steps = self.record(portraits=True)
                # Each rider's own markers remain in order, but one moved
                # on before their partner could confirm the previous step.
                steps[f"{other}.bench.{earlier}"]["seconds"] += .35
                steps[f"{role}.bench.{later}"]["seconds"] -= .35
                with self.subTest(phase=later, role=role), self.assertRaises(RuntimeError):
                    journey.verify_bench(steps, portraits=True)

    def test_both_players_must_observe_each_stage(self):
        for key in self.record():
            steps = self.record()
            del steps[key]
            with self.subTest(key=key), self.assertRaises(RuntimeError):
                journey.verify_bench(steps)
        for seconds in (102.5, float("inf"), float("nan"), "101", -1, False):
            steps = self.record()
            steps["host.bench.walk"]["seconds"] = seconds
            with self.subTest(seconds=seconds), self.assertRaises(RuntimeError):
                journey.verify_bench(steps)
        steps = self.record()
        steps["host.bench.walk"]["seconds"] = 101.9
        steps["guest.bench.near"]["seconds"] = 101.5
        with self.assertRaises(RuntimeError):
            journey.verify_bench(steps)

    def test_each_client_needs_a_valid_prompt_service_and_reciprocal_pose(self):
        for phase, value in (("near", "take a seat"), ("stood", "seated"), ("seated", None),
                             ("seated", "together nan .988 -4.927 .988 -5.567"),
                             ("seated", "together 990 .988 -4.927 .988 -5.567"),
                             ("seated", "together 966.838 .988 -4.927 .988 -5.000"),
                             ("seated", "together 966.838 -.988 -4.927 .988 -5.567")):
            steps = self.record()
            steps["guest.bench."+phase]["value"] = value
            with self.subTest(phase=phase, value=value), self.assertRaises(RuntimeError):
                journey.verify_bench(steps)

    def test_reciprocal_claims_cannot_share_one_place(self):
        steps = self.record()
        for role in ("host", "guest"):
            steps[role+".bench.seated"]["value"] = "together 966.838 .988 -5.567 .988 -5.567"
        with self.assertRaises(RuntimeError):
            journey.verify_bench(steps)


class RelayTests(unittest.TestCase):
    def test_interruption_drops_pending_and_new_packets_then_requires_both_directions(self):
        r = net.CompanionRelay(28441)
        with self.assertRaises(RuntimeError):
            r.interrupt()
        r._socket = Mock()
        r._socket.sendto.side_effect = lambda data, address: len(data)
        with patch.object(net.time, "monotonic_ns", return_value=20_000_000) as clock:
            def send_both(packet):
                for port in (28443, 28441):
                    r._receive(packet, (net.LOOPBACK, port))
            send_both(b"stale")
            self.assertEqual(len(r.schedule.pending), 2)
            r.interrupt()
            with self.assertRaises(RuntimeError):
                r.interrupt()
            self.assertFalse(r.schedule.pending)
            clock.return_value += net.GAP_MS * net.NS_PER_MS - 1
            send_both(b"lost")
            self.assertFalse(r.schedule.pending)
            with self.assertRaises(RuntimeError):
                r.verify_interruption()
            clock.return_value += 1
            send_both(b"resumed")
            r.schedule.dispatch(clock.return_value + 200_000_000, r._send)
            r.verify_interruption()
            self.assertEqual([a.args[0] for a in r._socket.sendto.call_args_list], [b"resumed"] * 2)
            self.assertEqual(r.summary()["gapDrops"], {net.GUEST: 2, net.HOST: 2})
            for direction in (net.GUEST, net.HOST):
                self.assertEqual(r.summary()[direction]["pendingAtStop"], 0)

    def test_gap_requires_verified_hold_expiry_and_recovery_on_both_players(self):
        phases = [("pair.doors", ""), ("gap.signal", "held"), ("gap.absent", "hidden"),
                  ("gap.resumed", "ready"), ("pair.aboard", "")]
        steps = {role + "." + phase: {"seconds": i, "value": text}
                 for role in ("guest", "host") for i, (phase, text) in enumerate(phases)}
        journey.verify_gap(steps)
        for key in ("guest.gap.signal", "host.gap.absent", "guest.gap.resumed"):
            broken = dict(steps)
            broken.pop(key)
            with self.assertRaisesRegex(RuntimeError, "signal observation"):
                journey.verify_gap(broken)
        steps["host.gap.absent"]["seconds"] = 3
        with self.assertRaisesRegex(RuntimeError, "signal observation"):
            journey.verify_gap(steps)

    def test_board_gap_needs_both_choices_opposite_sides_and_reciprocal_live_positions(self):
        phases = [("pair.doors", "", ""), ("gap.signal", "held", "held"),
                  ("gap.choice", "boarded alone", "waited outside"), ("gap.absent", "hidden", "hidden"),
                  ("gap.resumed", "pairOutside OnboardWait", "pairOnTrain JoinTrain"),
                  ("gap.joined", "pairAboard 98.15 -0.28 -0.9 -0.28 -3", "pairAboard 98.15 -0.28 -3 -0.28 -0.9"),
                  ("pair.aboard", "", "")]
        steps = {role + "." + phase: {"seconds": i, "value": text}
                 for i, (phase, h, g) in enumerate(phases) for role, text in (("host", h), ("guest", g))}
        journey.verify_gap(steps, board_gap=True)
        with self.assertRaises(RuntimeError):
            journey.verify_gap(steps)
        for key, value in (("host.gap.choice", "waited outside"), ("guest.gap.choice", "boarded alone"),
                           ("host.gap.resumed", "ready"), ("guest.gap.resumed", "pairOutside OnboardWait"),
                           ("guest.gap.joined", "pairAboard 99.15 -0.28 -3 -0.28 -0.9"),
                           ("host.gap.joined", "pairAboard 98.15 -0.28 -0.9 -3.98 -3"),
                           ("host.gap.joined", "pairAboard 98.15 -0.28 -0.9 nan -3"),
                           ("guest.gap.joined", "pairAboard 98.15 bad"), ("guest.gap.absent", "visible")):
            with self.subTest(key=key, value=value), self.assertRaises(RuntimeError):
                journey.verify_gap({**steps, key: {**steps[key], "value": value}}, board_gap=True)
        for key, seconds in (("host.gap.choice", 0), ("guest.gap.choice", 4), ("guest.gap.joined", 3)):
            with self.assertRaises(RuntimeError):
                journey.verify_gap({**steps, key: {**steps[key], "seconds": seconds}}, board_gap=True)
        for key in ("host.gap.choice", "guest.gap.resumed", "host.gap.joined"):
            with self.assertRaises(RuntimeError):
                journey.verify_gap({k: v for k, v in steps.items() if k != key}, board_gap=True)

    def test_gap_never_activates_on_a_different_lab(self):
        for flag in ("--gap", "--board-gap"):
            for options in ([], ["--case", "platform"], ["--case", "sample"],
                            ["--case", "companion", "--complete", "--captures", "unused"],
                            ["--case", "companion", "--board-gap" if flag == "--gap" else "--gap"]):
                with patch.object(sys, "argv", ["journey", "--exe", "unused", flag, *options]), \
                        patch.object(journey.subprocess, "Popen") as launch, redirect_stderr(io.StringIO()):
                    with self.assertRaises(SystemExit) as error:
                        journey.main()
                    self.assertEqual(error.exception.code, 2)
                    launch.assert_not_called()

    def test_pinned_guest_and_host_only(self):
        with udp() as host, closing(net.CompanionRelay(host.getsockname()[1])) as relay:
            relay.open()
            self.assertEqual(relay._socket.getsockname(), (net.LOOPBACK, relay.port))
            relay._receive(b"a", host.getsockname())  # no guest yet
            relay._receive(b"b", ("127.0.0.2", 32123))  # synthetic input, never sent
            relay._receive(b"c", (net.LOOPBACK, relay.port))
            self.assertIsNone(relay.guest_port)
            with udp() as a, udp() as b:
                relay._receive(b"valid", a.getsockname())
                relay._receive(b"wrong guest", b.getsockname())
                self.assertEqual(relay.guest_port, a.getsockname()[1])
            self.assertEqual(relay.ignored, 4)
            self.assertEqual(len(relay.schedule.pending), 1)
        self.assertEqual(relay.summary()[net.GUEST]["pendingAtStop"], 1)
        self.assertFalse(relay.schedule.pending)
        relay.close()
        self.assertRaises(RuntimeError, relay.open)

    def test_local_udp_roundtrip_and_socket_release(self):
        with udp() as host, udp() as guest:
            with closing(net.CompanionRelay(host.getsockname()[1])) as relay:
                relay.open()
                address = (net.LOOPBACK, relay.port)
                bound = relay._socket
                self.assertNotEqual(relay.port, relay.host_port)
                for src, dst, lost in ((guest, host, 22), (host, guest, 15)):
                    for i in range(1, 26):
                        src.sendto(bytes([i]), address)
                    relay.pump(.18)
                    packets = [dst.recvfrom(2048) for _ in range(24)]
                    self.assertEqual({sender for _, sender in packets}, {address})
                    self.assertEqual({p[0] for p, _ in packets}, set(range(1, 26)) - {lost})
                relay.verify()
                report = relay.summary()
                for lane in (net.HOST, net.GUEST):
                    self.assertEqual(report[lane]["forwarded"], 24)
                    self.assertEqual(report[lane]["dropped"], 1)
                    self.assertGreaterEqual(report[lane]["observedDelayMs"]["min"], 50)
            self.assertEqual(bound.fileno(), -1)

    def test_controller_can_be_occupied_during_both_directions_of_a_greeting(self):
        # The original synchronous pump stopped relaying while the controller
        # inspected the player logs. Do not call it between these two receipts.
        with udp() as host, udp() as guest:
            with closing(net.CompanionRelay(host.getsockname()[1])) as relay:
                relay.open()
                relay.pump(.001)
                worker = relay._thread
                address = (net.LOOPBACK, relay.port)
                guest.sendto(b"hello", address)
                self.assertEqual(host.recvfrom(2048), (b"hello", address))
                host.sendto(b"echo", address)
                self.assertEqual(guest.recvfrom(2048), (b"echo", address))
                report = relay.summary()
                self.assertEqual(report["profile"], "companion-v1")
                self.assertEqual((report["oneWayDelayMs"], report["jitterMs"], report["dropEvery"]), (70, 20, 25))
                for direction in (net.HOST, net.GUEST):
                    self.assertGreaterEqual(report[direction]["observedDelayMs"]["min"], 50)
            self.assertFalse(worker.is_alive())

    def test_worker_failure_aborts_evidence_and_still_joins_the_worker(self):
        with udp() as host, closing(net.CompanionRelay(host.getsockname()[1])) as relay:
            relay.open()
            with patch.object(net.select, "select", side_effect=OSError("fixture read error")):
                with self.assertRaisesRegex(RuntimeError, "forwarding failed") as failure:
                    relay.pump(1)
                self.assertIsInstance(failure.exception.__cause__, OSError)
                with self.assertRaisesRegex(RuntimeError, "forwarding failed"):
                    relay.verify()
                worker = relay._thread
        self.assertFalse(worker.is_alive())

    def test_only_guest_is_rerouted_and_failed_start_releases_socket(self):
        with tempfile.TemporaryDirectory() as temp, udp() as host:
            root = Path(temp)
            port = host.getsockname()[1]
            (root / "host.ready").write_text("0")
            relay = net.CompanionRelay(port)
            player = Mock()
            player.poll.return_value = None
            with patch.object(journey.subprocess, "Popen", side_effect=[player, OSError("fixture")]) as launch, \
                    redirect_stdout(io.StringIO()), self.assertRaisesRegex(OSError, "fixture"):
                journey.rehearse(root / "unused", root, "companion", port, relay=relay)
            for invocation, expected in zip(launch.call_args_list, [port, relay.port]):
                args = invocation.args[0]
                self.assertEqual(args[args.index("-nsj-lab-port") + 1], str(expected))
                for flag in ("-noaudio", "-nsj-offline", "-nographics", "-batchmode", "-nsj-companion"):
                    self.assertIn(flag, args)
            self.assertEqual(launch.call_count, 2)
            player.terminate.assert_called_once()
            with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as check:
                check.bind((net.LOOPBACK, relay.port))

    def test_cli_rejects_other_cases_and_invalid_ports_before_launch(self):
        for options in ([], ["--case", "tickets"], ["--case", "platform"],
                        ["--case", "companion", "--port", "1023"], ["--case", "companion", "--port", "65536"]):
            with patch.object(sys, "argv", ["journey", "--exe", "unused", "--impaired", *options]), \
                    patch.object(journey.subprocess, "Popen") as launch, redirect_stderr(io.StringIO()):
                with self.assertRaises(SystemExit) as error:
                    journey.main()
                self.assertEqual(error.exception.code, 2)
                launch.assert_not_called()

    def test_cli_keeps_baseline_and_reports_opt_in_conditions(self):
        with tempfile.TemporaryDirectory() as temp, redirect_stdout(io.StringIO()):
            root = Path(temp)
            exe = root / "Mock.app/Contents/MacOS/Lab"
            exe.parent.mkdir(parents=True)
            exe.touch()
            data = exe.parents[1] / "Resources/Data" if sys.platform == "darwin" else exe.with_name("Lab_Data")
            (data / "Managed").mkdir(parents=True)
            (data / "Managed/Shiosai.NetworkLab.dll").touch()
            out = root / "evidence.json"
            for option in (None, "--impaired", "--gap", "--board-gap", "--bench"):
                argv = ["journey", "--exe", str(exe), "--case", "companion", "--report", str(out)]
                if option:
                    argv.append(option)
                with patch.object(sys, "argv", argv), patch.object(journey, "rehearse", return_value={}) as run:
                    journey.main()
                evidence = json.loads(out.read_text())
                self.assertEqual(run.call_args.kwargs["gap"], option == "--gap")
                self.assertEqual(run.call_args.kwargs["board_gap"], option == "--board-gap")
                self.assertEqual(evidence.get("boardingDuringGap"), "host" if option == "--board-gap" else None)
                self.assertEqual(run.call_args.kwargs["bench"], option == "--bench")
                self.assertEqual(evidence.get("bench", False), option == "--bench")
                impaired = option in ("--impaired", "--gap", "--board-gap")
                self.assertEqual(run.call_args.kwargs["relay"] is not None, impaired)
                self.assertEqual("relay" in evidence, impaired)
                if impaired:
                    self.assertEqual(evidence["relay"]["address"], "127.0.0.1")
                    self.assertEqual(evidence["relay"]["dropEvery"], 25)


if __name__ == "__main__":
    unittest.main()
