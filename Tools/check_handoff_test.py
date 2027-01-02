"""Silent transfer and crash rehearsal evidence checks."""
import unittest

if __package__:
    from .check_journey import verify_crash, verify_transfer
else:
    from check_journey import verify_crash, verify_transfer


class HandoffTests(unittest.TestCase):
    def setUp(self):
        self.rows = {key: dict(seconds=at, value="" if key == "elected" else "ok")
                     for at, keys in [(2, "removed.passed removed.finished next.waiting rider.waiting"),
                                      (3, "kill"), (9, "elected listening"),
                                      (10, "restored reunited"), (11, "vacant next.finished"),
                                      (25, "timed-out rider.finished")]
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


class TransferTests(unittest.TestCase):
    def setUp(self):
        self.swap = "elected listening next.switched next.finished first.switched first.finished"
        self.leave = ("removed.passed removed.finished next.waiting rider.waiting elected listening "
                      "left first.finished restored reunited vacant next.finished cancelled rider.finished")

    def scenarios(self):
        for swap, sequence in ((True, self.swap), (False, self.leave)):
            yield swap, {key: dict(seconds=at, value="ok") for at, key in enumerate(sequence.split())}

    def test_independent_finishes_and_shared_poll(self):
        for swap, rows in self.scenarios():
            verify_transfer(rows, swap)
            for row in rows.values():
                row["seconds"] = 1
            verify_transfer(rows, swap)

    def test_each_marker_required_and_confirmed(self):
        for swap, rows in self.scenarios():
            for key in rows:
                with self.subTest(swap=swap, key=key):
                    for value in (None, "", "failed"):
                        changed = rows.copy()
                        if value is None:
                            del changed[key]
                        else:
                            changed[key] = dict(rows[key], value=value)
                        with self.assertRaisesRegex(RuntimeError, key):
                            verify_transfer(changed, swap)

    def test_reject_premature_finish_and_bad_clock(self):
        for swap, rows in self.scenarios():
            for seconds in (0, float("nan"), float("inf"), False, None):
                rows["first.finished"]["seconds"] = seconds
                with self.assertRaisesRegex(RuntimeError, "first.finished"):
                    verify_transfer(rows, swap)

    def test_reject_guest_before_removal_and_solo_before_vacancy(self):
        for swap, rows in self.scenarios():
            if not swap:
                for key, at in (("removed.passed", 3), ("cancelled", 9)):
                    changed = dict(rows)
                    changed[key] = dict(rows[key], seconds=at)
                    with self.assertRaisesRegex(RuntimeError, "Out-of-order"):
                        verify_transfer(changed, swap)


class TokyoSwapTests(unittest.TestCase):
    def test_each_service_requires_retention_before_chat(self):
        sequence = ("next.ready first.moving elected listening next.retained first.retained "
                    "first.switched next.switched next.finished first.finished")
        rows = {key: dict(seconds=i, value="ok") for i, key in enumerate(sequence.split())}
        verify_transfer(rows, True, tokyo=True)
        for key in ("first.moving", "next.ready", "first.retained", "next.retained"):
            with self.subTest(key=key):
                broken = rows.copy()
                del broken[key]
                with self.assertRaises(RuntimeError):
                    verify_transfer(broken, True, tokyo=True)
                broken[key] = dict(seconds=10, value="ok")
                with self.assertRaises(RuntimeError):
                    verify_transfer(broken, True, tokyo=True)


if __name__ == "__main__":
    unittest.main()
