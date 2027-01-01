"""Exercise the local-only packaging boundary without launching Unity."""
from pathlib import Path
import plistlib
import tempfile
import unittest
from unittest.mock import patch

if __package__:
    from . import studio_mac_preview as preview
else:
    import studio_mac_preview as preview

release = preview.release


class LocalPlayer(unittest.TestCase):
    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        self.app = Path(work.name) / "Player.app"
        (self.app / "Contents/Resources").mkdir(parents=True)
        self.plist = self.app / "Contents/Info.plist"
        self.info = dict(CFBundleIdentifier="jp.shiosai.nextstation", CFBundleShortVersionString="1.2.3",
                         CFBundleExecutable=release.MAC_EXECUTABLE, CFBundleVersion="42")
        self.plist.write_bytes(plistlib.dumps(self.info))

    def test_solo_command_is_relative_and_silent(self):
        with patch.object(release, "run"):
            preview.solo_launcher(self.app.parent)
        command = self.app.parent / "Start-solo-silent.command"
        self.assertTrue(command.stat().st_mode & 0o100)
        self.assertIn('exec "${0:A:h}/macOS/Next Station Japan.app/Contents/MacOS/Next Station: Japan" '
                      '-noaudio -nsj-offline -nsj-solo\n', command.read_text())

    def test_languages_preserve_build_number(self):
        preview.localize(self.app, "1.2.3")
        info = release.mac_info(self.app, "1.2.3")
        release.check_mac_languages(self.app, info, False)
        self.assertEqual(info["CFBundleVersion"], "42")

    def test_wrong_build_or_trial_app_untouched(self):
        for version, identifier in (("1.2.4", "jp.shiosai.nextstation"), ("1.2.3", "jp.shiosai.windowtrial")):
            before = plistlib.dumps(dict(self.info, CFBundleIdentifier=identifier))
            self.plist.write_bytes(before)
            with self.assertRaises(release.Invalid):
                preview.localize(self.app, version)
            self.assertEqual(self.plist.read_bytes(), before)

    def test_never_resign_distribution_app(self):
        destination = self.app.parent / "QA"
        with patch.object(release, "check_mac_payload"), patch.object(preview.subprocess, "run") as run:
            run.return_value.stderr = b"Authority=Developer ID Application"
            with self.assertRaisesRegex(release.Invalid, "ad-hoc"):
                preview.package(self.app, destination)
            run.assert_called_once()
        self.assertFalse(destination.exists())


if __name__ == "__main__":
    unittest.main()
