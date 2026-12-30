"""Verify the shipping walkthrough independently of Unity, including its route and images."""
import hashlib
import io
import json
from pathlib import Path
import unittest

if __package__:
    from .check_station_walk import inspect
else:
    from check_station_walk import inspect

GUIDE = Path(__file__).resolve().parents[1] / "Docs/StationWalk"


class OtemachiTourTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.trace = (GUIDE / "path.csv").read_text().splitlines(keepends=True)

    def test_published_points_and_images(self):
        js = (GUIDE / "walk.js").read_text()
        self.assertTrue(js.startswith("window.walk = ") and js.endswith(";\n"))
        saved = json.loads(js[len("window.walk = "):-2])
        data = inspect(iter(self.trace))
        for key in ("steps", "points", "visited", "metres"):
            self.assertEqual(saved[key], data[key])
        self.assertEqual(saved["visited"], ["M", "T", "C", "I"])
        self.assertEqual(len(saved["points"]), 16)
        self.assertEqual(len(saved["sha256"]), 17)
        self.assertEqual(len(set(saved["sha256"].values())), 17)
        for name in ["path.csv"] + [f"{i:02d}.jpg" for i in range(1, 17)]:
            expected = saved["sha256"][name]
            self.assertEqual(hashlib.sha256((GUIDE / name).read_bytes()).hexdigest(), expected)
        page = (GUIDE / "index.html").read_text()
        self.assertIn('src="walk.js"', page)
        for point in saved["points"]:
            self.assertIn("['"+point["id"]+"',", page)

    def test_no_missing_or_reordered_strides(self):
        for index in (1, len(self.trace)//2, len(self.trace)-2):
            with self.assertRaises(ValueError):
                inspect(iter(self.trace[:index] + self.trace[index+1:]))

    def test_a_single_jump_or_invalid_position_is_rejected(self):
        row = self.trace[20].split(",")
        for bad in ("0", "nan", "inf"):
            row[5] = bad
            with self.assertRaises(ValueError):
                inspect(iter(self.trace[:20] + [",".join(row)] + self.trace[21:]))

    def test_reject_wrong_line_floor_or_progress(self):
        text = "".join(self.trace)
        for error in (",tozai,C,3,2,", ",tozai,T,2,2,", ",tozai,T,3,3,"):
            with self.assertRaises(ValueError):
                inspect(io.StringIO(text.replace(",tozai,T,3,2,", error)))

    def test_all_four_lines_in_one_visit(self):
        with self.assertRaises(ValueError):
            inspect(iter(self.trace[:-1]))
        with self.assertRaises(ValueError):
            inspect(iter(self.trace+self.trace[1:]))


if __name__ == "__main__":
    unittest.main()
