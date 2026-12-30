"""Check paired greeting reports without launching a player."""
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

if __package__:
    from . import check_platforms as platforms
else:
    import check_platforms as platforms


class GreetingViews(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        root = Path(tmp.name)
        self.views, self.log, self.output = root / 'Views', root / 'trial.log', root / 'Output'
        self.views.mkdir()
        self.lines = []
        for profile in range(6):
            for pose in ('idle', 'wave'):
                key = f'T{profile}-{pose}'
                self.lines.append(f'[WindowTest] {key} seed={71 + profile} feet=(0.0, 0.0, 1.2)')
                (self.views / (key + '.png')).write_text(key)
        self.lines.append('[WindowTest] PASS-Greetings 1.2.3')

    def publish(self):
        self.log.write_text('\n'.join(self.lines))
        with patch.object(platforms, 'verify_png', side_effect=lambda file, **kwargs: file.read_text()):
            platforms.publish_views(self.views, self.log, self.output, greetings=True)

    def test_six_distinct_pairs(self):
        self.publish()
        result = json.loads((self.output / 'report.json').read_text())
        self.assertEqual(result['version'], '1.2.3')
        self.assertEqual(len(result['sha256']), 12)

    def test_frozen_or_repeated_pose(self):
        (self.views / 'T5-wave.png').write_text('T5-idle')
        with self.assertRaisesRegex(RuntimeError, 'Duplicate'):
            self.publish()
        self.assertFalse(self.output.exists())

    def test_moved_rider(self):
        self.lines[1] = self.lines[1].replace('1.2)', '1.4)')
        with self.assertRaisesRegex(RuntimeError, 'moved'):
            self.publish()
        self.assertFalse(self.output.exists())

    def test_swapped_faces(self):
        self.lines[2] = self.lines[2].replace('seed=72', 'seed=75')
        with self.assertRaisesRegex(RuntimeError, 'camera key'):
            self.publish()
        self.assertFalse(self.output.exists())


if __name__ == '__main__':
    unittest.main()
