"""Evidence checks without launching players."""
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

if __package__:
    from . import check_transfers as suite
else:
    import check_transfers as suite


class TransferSuiteTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.out = Path(temp.name) / "suite"
        self.calls = []
        self.bad = None

    def trial(self, exe, root, case, port, election_delay):
        self.calls.append((case, port, election_delay))
        for role in ("first", "next", "removed", "rider"):
            if case.endswith("-swap") and role in ("removed", "rider"):
                continue
            version = "Initialize engine version: test (revision)\n"
            line = f"Shiosai lab port {port}\n"
            if case == "tokyo-crash" and role == "first" and self.bad:
                version, line = self.bad
            (root / (role + ".log")).write_text(version + line)
        return {key: {"seconds": t} for key, t in
                (("elected", 1), ("first.switched", 3), ("next.switched", 4), ("reunited", 2))}

    def exercise(self, hashes=None):
        with patch.object(suite, "fingerprint", side_effect=hashes, return_value={}), \
             patch.object(suite, "rehearse", self.trial):
            suite.run(Path("player"), self.out, 65530, "test")

    def test_complete_matrix(self):
        self.exercise()
        self.assertEqual(self.calls, [("shiosai-swap", 65530, 0), ("tokyo-swap", 65531, 0), ("shiosai", 65532, 0),
                                      ("tokyo", 65533, 0), ("shiosai-crash", 65534, 10),
                                      ("tokyo-crash", 65535, 10)])
        report = json.loads((self.out / "Transfers.json").read_text())
        self.assertEqual([case["secondsAfterElection"] for case in report["cases"]], [3, 3, 1, 1, 1, 1])
        with self.assertRaises(FileExistsError):
            self.exercise()

    def test_changed_build(self):
        with self.assertRaisesRegex(RuntimeError, "changed"):
            self.exercise([{}, {}, {"player": "different"}])
        self.assertTrue((self.out / "shiosai-swap.json").exists())
        self.assertFalse((self.out / "Transfers.json").exists())

    def test_killed_host_wrong_engine(self):
        self.bad = ("Initialize engine version: prior\n", "Shiosai lab port 65535\n")
        with self.assertRaisesRegex(RuntimeError, "first log"):
            self.exercise()
        self.assertFalse((self.out / "Transfers.json").exists())

    def test_killed_host_wrong_port(self):
        self.bad = ("Initialize engine version: test\n", "Shiosai lab port 65534\n")
        with self.assertRaisesRegex(RuntimeError, "first did not confirm"):
            self.exercise()
        self.assertFalse((self.out / "Transfers.json").exists())

    def test_port_overflow(self):
        with self.assertRaises(ValueError):
            suite.run(Path("unused"), self.out, 65531, "test")


if __name__ == "__main__":
    unittest.main()
