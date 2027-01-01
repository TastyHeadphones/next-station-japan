"""Silent crash rehearsal evidence checks."""
import unittest

if __package__:
    from .check_journey import verify_crash
else:
    from check_journey import verify_crash


class HandoffTests(unittest.TestCase):
    def setUp(self):
        self.rows = {key: dict(seconds=at, value="" if key == "elected" else "ok")
                     for at, keys in [(2, "removed.passed next.waiting rider.waiting"),
                                      (3, "kill"), (9, "elected listening"),
                                      (10, "restored reunited"), (11, "vacant"), (25, "timed-out")]
                     for key in keys.split()}

    def test_shared_poll(self):
        verify_crash(self.rows, 6)

    def test_premature_successor(self):
        with self.assertRaisesRegex(RuntimeError, "requested delay"):
            verify_crash(self.rows, 7)

    def test_missing_evidence(self):
        for key in self.rows:
            with self.subTest(key=key), self.assertRaisesRegex(RuntimeError, key):
                verify_crash({k:v for k,v in self.rows.items() if k != key}, 6)

    def test_unconfirmed_restore(self):
        self.rows["restored"]["value"] = "failed"
        with self.assertRaisesRegex(RuntimeError, "restored"):
            verify_crash(self.rows, 6)

    def test_wrong_order(self):
        self.rows["timed-out"]["seconds"] = 10
        with self.assertRaisesRegex(RuntimeError, "timed-out"):
            verify_crash(self.rows, 6)


if __name__ == "__main__":
    unittest.main()
