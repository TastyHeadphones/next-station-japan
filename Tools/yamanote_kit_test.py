import unittest
from unittest.mock import patch

if __package__:
    from . import yamanote_kit as kit
else:
    import yamanote_kit as kit


class WindowClip(unittest.TestCase):
    def test_rejects_wrong_role_route_or_sound(self):
        report = dict(version="0.10.30", line="JY", origin="原宿", destination="渋谷",
                      windows=["Left", "LeftLater", "Right"], external=["Bogie", "Train", "Road"],
                      movie=dict(frames=360, fps=30, audio=False))
        kit.validate(report)
        for change in (dict(windows=report["external"]), dict(destination="東京"),
                       dict(movie=dict(report["movie"], audio=True))):
            with self.assertRaises(ValueError):
                kit.validate(dict(report, **change))

    @patch.object(kit.subprocess, "check_output")
    def test_decoded_frame_sequence(self, read):
        valid = ("#tb 0: 1/30\n#dimensions 0: 1920x1080\n#media_type 0: video\n"
                 "0,0,0,1,10,a\n0,1,1,1,10,b\n")
        read.return_value = valid
        kit.frames("encoder", "movie", 2)
        for broken in (valid.replace(",b", ",a"), valid.replace("1,1,1", "2,2,1"),
                       valid.replace("1920", "1280"), valid + "#media_type 1: audio\n"):
            read.return_value = broken
            with self.assertRaises(ValueError):
                kit.frames("encoder", "movie", 2)
