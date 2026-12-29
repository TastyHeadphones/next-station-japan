"""Exercise the native HUD evidence checks without running Unity."""
from itertools import product
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

if __package__:
    from . import check_hud as hud
else:
    import check_hud as hud


def rows(size):
    return [f'[WindowTest] Fit {size} {screen} {mode} {code} 17 12 0 0'
            for screen, mode, code in product(hud.SCREENS, hud.MODES, hud.CODES)]


class HudEvidence(unittest.TestCase):
    def test_complete(self):
        records = rows('1280x800')
        found = hud.results(reversed(records), '1280x800')
        self.assertEqual(len(found), 60)
        self.assertEqual(found[0], dict(screen='walk', mode='full', language='ko',
                                       labels=17, minimumFont=12, overlaps=0, offscreen=0))

    def test_missing_or_replaced_view(self):
        views = rows('960x540')
        for altered in (views[1:], views[:-1] + [views[0]], views[:-1] + [views[-1].replace('ko', 'xx')]):
            with self.assertRaises(ValueError):
                hud.results(altered, '960x540')

    def test_wrong_window(self):
        with self.assertRaises(ValueError):
            hud.results(rows('1280x800'), '1024x768')

    def test_blank_or_invalid_metrics(self):
        for data in ('0 8 0 0', '12 0 0 0', '12 10 -1 0', '12 10 0 -1', '12 10 0'):
            views = rows('1280x800')
            views[0] = views[0].replace('17 12 0 0', data)
            with self.assertRaises(ValueError):
                hud.results(views, '1280x800')

    def test_collision_fails_and_preserves_report(self):
        with tempfile.TemporaryDirectory() as tmp:
            base = Path(tmp)
            def observe(app, log, options, expected):
                log.write_text('')
                records = rows(log.stem)
                if log.stem == '1280x800':
                    records[0] = records[0].replace('17 12 0 0', '17 12 1 0')
                return records + ['[WindowTest] PASS-Fit example']
            path = base / 'report.json'
            with patch.object(hud.window, 'build'), patch.object(hud.window, 'check', observe):
                with self.assertRaisesRegex(RuntimeError, 'HUD fit failures'):
                    hud.run(base, None, path)
            self.assertIn('"overlaps": 1', path.read_text())


if __name__ == '__main__':
    unittest.main()
