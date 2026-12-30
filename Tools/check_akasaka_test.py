"""Offline regression checks for the Akasaka-mitsuke shared train views."""
import unittest

if __package__:
    from .check_journey import verify_akasaka
else:
    from check_journey import verify_akasaka


def observations():
    steps = {"akasaka.service": dict(value="861.684")}
    for seq, (phase, host, guest) in enumerate((
        ("origin", ("M 1", 8.13, 0, -3), ("G 1", -8.13, 0, 3)),
        ("cross", ("G 1", -8.13, 0, -3), ("M 1", 8.13, 0, 3)),
        ("stairs", ("G 1", -6, 2.8, 21.6), ("M -1", 6, -2.8, 20)),
        ("slab", ("G 1", -8.13, 4.8, 15), ("M -1", 8.13, -4.8, 15)),
        ("lower", ("G -1", -8.13, 0, -3), ("M -1", 8.13, 0, 3)),
        ("across", ("G -1", -8.13, 0, -3), ("M -1", 10.62, 0, 3)),
        ("aboard", ("M -1", -.28, 0, -3), ("M -1", -.28, 0, 3)),
    ), 1):
        for role, (line, x, y, z), yaw in (("host", host, -90), ("guest", guest, 90)):
            rider = phase == "aboard" or phase == "across" and role == "guest"
            steps[f"{role}.akasaka.{phase}"] = dict(value=(
                f"{line} seq={seq} x={x} y={y} z={z} yaw={yaw} near={int(phase != 'slab')} "
                f"rider={int(rider)} arrival={861.684 if rider else 832.930}"))
    for phase, host, guest in (
        ("wave", "wave 82 24.00 0 3 .50 .53", "wave 86 24.01 0 3 .50 .53"),
        ("moving", "wave 307 36 -2.666 5.666 .695 .534", "wave 313 36 -2.666 .334 .695 .534"),
        ("next", "hidden 2010 110.26 0", "hidden 2011 110.26 86"),
    ):
        steps[f"host.akasaka.{phase}"] = dict(value=host)
        steps[f"guest.akasaka.{phase}"] = dict(value=guest)
    return steps


class AkasakaReports(unittest.TestCase):
    def test_both_observers_and_same_service_required(self):
        verify_akasaka(observations())
        for missing in observations():
            steps = observations()
            del steps[missing]
            with self.subTest(missing=missing), self.assertRaises(RuntimeError):
                verify_akasaka(steps)

    def test_wrong_motion_and_camera_or_missing_gesture_rejected(self):
        for key, value in (
            ("host.akasaka.wave", "wave 7 24 0 3 .50 .53"),
            ("guest.akasaka.wave", "walker 86 24 0 3 .50 .53"),
            ("guest.akasaka.moving", "wave 313 35.25 -1.646 1.354 .613 .534"),
            ("guest.akasaka.moving", "wave 313 36 -11.875 -8.875 .61 .53"),
            ("host.akasaka.moving", "wave 307 36 -2.666 5.666 1.15 .534"),
            ("host.akasaka.moving", "wave 307 36 -2.666 .334 .695 .534"),
            ("host.akasaka.moving", "wave 307 36 nan 5.666 .695 .534"),
        ):
            with self.subTest(value=value), self.assertRaises(RuntimeError):
                verify_akasaka({**observations(), key: dict(value=value)})

    def test_replacement_requires_fresh_poses_and_an_actual_incoming_train(self):
        for value in ("hidden 2011 110.26 0", "hidden 313 110.26 86", "wave 2011 110.26 86"):
            with self.subTest(value=value), self.assertRaises(RuntimeError):
                verify_akasaka({**observations(), "guest.akasaka.next": dict(value=value)})


if __name__ == "__main__":
    unittest.main()
