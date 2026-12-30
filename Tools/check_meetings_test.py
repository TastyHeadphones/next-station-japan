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
            "guest.vestibule": {"value": "gap=1.73 screen=0.49,0.51 visitor=0.88"},
        }

    def test_report_requires_both_meetings_and_both_visitors(self):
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
