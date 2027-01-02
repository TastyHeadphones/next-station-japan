"""Unit tests for check_beams.compare() using generated captures and no fixture files."""
import hashlib
import json
from pathlib import Path
import tempfile
import unittest
from unittest import mock

if __package__:
    from . import check_beams, platform_pixels
else:
    import check_beams
    import platform_pixels

AHEAD, FRONT = (310, 815, 620, 935), (410, 760, 545, 825)
BUILDING, RAILS = (240, 185, 690, 315), (1480, 650, 1760, 920)
LIT = ((AHEAD, (90,) * 3), (FRONT, (90,) * 3))
digest = lambda side, mode: hashlib.sha256(f"road:{side}:{mode}".encode()).hexdigest()


def _rows(rect, bg, regions):
    """RGB rows for rect: a grey background with flat-coloured regions painted on top."""
    left, top, right, bottom = rect
    out = bytearray()
    for y in range(top, bottom):
        row = bytearray((bg,) * 3) * (right - left)
        for (x0, y0, x1, y1), colour in regions:
            a, z = max(left, x0), min(right, x1)
            if y0 <= y < y1 and a < z:
                row[(a - left) * 3:(z - left) * 3] = bytes(colour) * (z - a)
        out += row
    return bytes(out)


class CompareTest(unittest.TestCase):
    def compare(self, night_after=LIT, day_after=(), edit=None):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        root = Path(tmp.name)
        scenes = {("before", "Day"): (140, ()), ("after", "Day"): (140, day_after),
                  ("before", "Night"): (20, ()), ("after", "Night"): (20, night_after)}
        for side, mode in scenes:
            (root / side / mode).mkdir(parents=True)
            (root / side / mode / "Road.png").write_bytes(f"road:{side}:{mode}".encode())
            report = {"line": "JY", "origin": "原宿", "destination": "渋谷", "version": "0.10.30",
                      "external": ["Bogie", "Train", "Road"], "oneSecondMetres": 24.5,
                      "continuity": {"lines": 29, "directedLinks": 1006, "carDeltaMetres": -0.3228},
                      "sha256": {"Train": "d0" * 32, "Road": digest(side, mode)},
                      **({"roadLighting": "night"} if mode == "Night" else {})}
            (edit or {}).get((side, mode), lambda r: None)(report)
            (root / side / mode / "report.json").write_text(json.dumps(report), encoding="utf-8")
        self.calls = []

        def fake_strip(path, rect, expected=None):
            path = Path(path)
            self.calls.append((tuple(rect), expected))
            if expected != hashlib.sha256(path.read_bytes()).hexdigest():
                raise RuntimeError(f"Wrong capture digest for {path.name}")
            bg, regions = scenes[path.parent.parent.name, path.parent.name]
            return _rows(rect, bg, regions)

        with mock.patch.object(platform_pixels, "_strip", fake_strip):
            return check_beams.compare(root / "before", root / "after")

    def reject(self, cases):
        for label, (pattern, kwargs) in cases.items():
            with self.subTest(label), self.assertRaisesRegex(ValueError, pattern):
                self.compare(**kwargs)

    def test_night_beam_passes(self):
        result = self.compare()
        json.dumps(result, ensure_ascii=False)
        self.assertEqual([result[k] for k in ("passed", "line", "origin", "destination")],
                         [True, "JY", "原宿", "渋谷"])
        self.assertEqual(set(result["regions"]["Night"]), {"ahead", "front", "behind", "building", "rails"})
        ahead = result["regions"]["Night"]["ahead"]
        self.assertEqual((ahead["rect_px"], ahead["p50_rise"], ahead["brightened"]), (list(AHEAD), 70.0, 1.0))
        self.assertEqual(result["regions"]["Day"]["ahead"]["p50_rise"], 0.0)
        self.assertEqual(sorted(e for _, e in self.calls), sorted(digest(s, m) for s in ("before", "after")
                                                                 for m in ("Day", "Night")))
        self.assertTrue(all(rect == check_beams.BOUNDS for rect, _ in self.calls))

    def test_rejects_bad_digest(self):
        self.reject({
            "wrong": ("Bad capture", {"edit": {("after", "Night"): lambda r: r["sha256"].update(Road="0" * 64)}}),
            "missing": ("Bad report", {"edit": {("before", "Day"): lambda r: r["sha256"].pop("Road")}}),
            "shared": ("share a digest", {"edit": {("after", "Day"): lambda r: r["sha256"].update(
                Road=digest("after", "Night"))}})})

    def test_rejects_wrong_lighting(self):
        self.reject({
            "night missing": ("roadLighting is None", {"edit": {("after", "Night"): lambda r: r.pop("roadLighting")}}),
            "night as day": ("roadLighting is 'day'", {"edit": {("before", "Night"): lambda r: r.update(roadLighting="day")}}),
            "day as night": ("Day report has roadLighting", {"edit": {("after", "Day"): lambda r: r.update(roadLighting="night")}})})

    def test_rejects_mismatched_route(self):
        self.reject({
            "line": ("line is 'JK'", {"edit": {("after", "Night"): lambda r: r.update(line="JK")}}),
            "origin": ("origin is '新宿'", {"edit": {("after", "Day"): lambda r: r.update(origin="新宿")}}),
            "destination": ("destination is '品川'", {"edit": {("before", "Night"): lambda r: r.update(destination="品川")}}),
            "metres": ("Mismatched oneSecondMetres", {"edit": {("after", "Night"): lambda r: r.update(oneSecondMetres=25.0)}})})

    def test_rejects_missing_effect(self):
        self.reject({"absent": ("Night ahead: beam effect missing", {"night_after": ()}),
                     "negligible": ("Night front: beam effect missing",
                                    {"night_after": ((AHEAD, (21,) * 3), (FRONT, (21,) * 3))})})

    def test_rejects_leaked_effect(self):
        self.reject({"day beams": ("Day ahead: materially brightened", {"day_after": ((AHEAD, (200,) * 3),)}),
                     "night rails": ("Night rails: materially brightened", {"night_after": LIT + ((RAILS, (90,) * 3),)}),
                     "night building": ("Night building: materially brightened",
                                        {"night_after": LIT + ((BUILDING, (98,) * 3),)})})


if __name__ == "__main__":
    unittest.main()
