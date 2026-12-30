"""Ensure a successful late join includes the other riders at the right locations."""
import unittest

if __package__:
    from .check_journey import verify_meetings
else:
    from check_journey import verify_meetings


class MeetingChecks(unittest.TestCase):
    def setUp(self):
        self.fixture = {
            "guest.landing.welcome": {"value": "M y=4.00 gap=1.00"},
            "guest.landing.roster": {"value": "M y=4.00 gap=0.65"},
            "late.vestibule": {"value": "gap=1.62 screen=0.50,0.50"},
            "second.vestibule": {"value": "gap=1.94 screen=0.50,0.49"},
            "late.spacing": {"value": "x=0.62 z=-5.52 otherX=0.00 otherZ=-4.90 guest=1.24"},
            "second.spacing": {"value": "x=0.00 z=-4.90 otherX=0.62 otherZ=-5.52 guest=0.88"},
            "guest.vestibule": {"value": "gap=1.73 screen=0.49,0.51 visitor=0.88"},
        }

    def test_report_requires_both_meetings_and_three_visitors(self):
        verify_meetings(self.fixture)
        for key in self.fixture:
            with self.subTest(missing=key), self.assertRaisesRegex(RuntimeError, "Missing meeting"):
                verify_meetings({k: v for k, v in self.fixture.items() if k != key})

    def test_platform_side_and_a_shared_departure_are_insufficient(self):
        for key, value in [
                ("guest.landing.welcome", "M y=0.00 gap=1.00"),
                ("guest.landing.roster", "M y=4.00 gap=64.92"),
                ("late.vestibule", "gap=61.17 screen=0.50,0.50"),
                ("late.vestibule", "gap=1.62 screen=0.12,0.50"),
                ("guest.vestibule", "gap=1.73 screen=0.49,0.51 visitor=0.01"),
                ("guest.vestibule", "gap=1.73 screen=0.49,0.51")]:
            with self.subTest(event=key, value=value), self.assertRaises(RuntimeError):
                verify_meetings({**self.fixture, key: {"value": value}})

    def test_welcomes_cannot_overlap_or_disagree_across_clients(self):
        for row in ["x=0.00 z=-4.90 otherX=0.00 otherZ=-4.90 guest=1.24",
                    "x=0.62 z=-5.52 otherX=0.00 otherZ=-4.90 guest=0.15",
                    "x=0.62 z=-5.52 otherX=0.62 otherZ=-4.90 guest=1.24",
                    "x=0.62 z=-5.52 otherX=0.00 otherZ=-4.90 guest=nan"]:
            with self.subTest(row=row), self.assertRaises(RuntimeError):
                verify_meetings({**self.fixture, "late.spacing": {"value": row}})
