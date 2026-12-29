import json
from pathlib import Path
import struct
import tempfile
import unittest
import zlib

if __package__:
    from .platform_pixels import _unfilter, inspect_floor
else:
    from platform_pixels import _unfilter, inspect_floor


def frame(rgb, *, alpha=None, ceiling=0, speck=False):
    """Unfiltered frame with a flat floor starting at row 960 and independent ceiling."""
    def chunk(kind, payload):
        return (struct.pack(">I", len(payload)) + kind + payload +
                struct.pack(">I", zlib.crc32(kind + payload)))

    a = b"" if alpha is None else bytes([alpha])
    header = struct.pack(">IIBBBBB", 1920, 1080, 8, 6 if a else 2, 0, 0, 0)
    top = b"\x00" + (bytes([ceiling]*3) + a)*1920
    middle = b"\x00" + (bytes(3) + a)*1920
    bottom = b"\x00" + (bytes(rgb) + a)*1920
    rows = bytearray(top*800 + middle*160 + bottom*120)
    if speck:
        rows[1000*len(bottom) + 1 + 1000*(3+len(a))] ^= 255
    stream = zlib.compress(rows, 1)
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", stream[:10]) +
            chunk(b"IDAT", stream[10:]) + chunk(b"IEND", b""))


class PlatformPixelsTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        for key, rgb in (("2", (20, 30, 40)), ("off", (20, 30, 37)),
                         ("plain", (15, 40, 60)), ("lit", (17, 42, 62))):
            (self.root / f"T{key}.png").write_bytes(frame(rgb))

    def test_independent_pairs_ignore_alpha_and_measure_only_the_strip(self):
        (self.root / "T2.png").write_bytes(frame((20, 30, 40), alpha=255, ceiling=250))
        report = inspect_floor(self.root, "T")
        self.assertEqual(json.loads(json.dumps(report)), report)
        self.assertEqual(report["pixels"], 640*224)
        self.assertEqual(report["reflections"]["changed_pixels"], 640*96)
        self.assertAlmostEqual(report["reflections"]["mean_abs_rgb"], 96/224)
        self.assertAlmostEqual(report["detail"]["changed_fraction"], 96/224)
        self.assertAlmostEqual(report["detail"]["mean_abs_rgb"], 2*96/224)

    def test_identical_detail_pair_fails_even_if_reflections_work(self):
        (self.root / "Tlit.png").write_bytes((self.root / "Tplain.png").read_bytes())
        with self.assertRaisesRegex(RuntimeError, "unchanged for detail"):
            inspect_floor(self.root, "T")

    def test_no_reflection_or_only_unrelated_changes_fail(self):
        for image in (frame((20, 30, 37)), frame((20, 30, 37), alpha=80, ceiling=255),
                      frame((21, 31, 38), speck=True)):
            (self.root / "T2.png").write_bytes(image)
            with self.assertRaisesRegex(RuntimeError, "unchanged for reflections"):
                inspect_floor(self.root, "T")

    def test_damaged_or_absent_frame_is_not_a_visual_difference(self):
        path = self.root / "T2.png"
        damaged = bytearray(path.read_bytes())
        damaged[42] ^= 1
        path.write_bytes(damaged)
        with self.assertRaisesRegex(RuntimeError, "Corrupt PNG chunk"):
            inspect_floor(self.root, "T")
        path.unlink()
        with self.assertRaisesRegex(RuntimeError, "Missing"):
            inspect_floor(self.root, "T")

    def test_filter_reconstruction_and_unsigned_wrap(self):
        above = bytes([10, 50, 80, 30, 48, 70])
        expected = bytes([20, 53, 100, 14, 61, 23])
        # Paeth picks above, upper-left, then left (on a tie) for pixel two.
        for mode, predictor in enumerate(([0]*6, [0, 0, 0, 20, 53, 100], above,
                                          [5, 25, 40, 25, 50, 85], [10, 50, 80, 30, 50, 100])):
            row = bytearray((x-y) % 256 for x, y in zip(expected, predictor))
            _unfilter(row, above, mode)
            self.assertEqual(row, expected, mode)


if __name__ == "__main__":
    unittest.main()
