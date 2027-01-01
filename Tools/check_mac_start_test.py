"""Offline Mac startup verifier tests. No game or editor is launched."""
import json
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest.mock import Mock, patch

if __package__:
    from . import check_mac_start as mac
else:
    import check_mac_start as mac

ENGINE = "6000.7.1f1"
LOG = f"""Initialize engine version: {ENGINE} (fixture)
Initializing Metal device caps: Apple M6
ThreadLog initialized.
"""


class Startup(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        self.log = self.root / "player.log"
        self.log.write_text(LOG)
        self.proc = Mock(returncode=0)
        self.proc.poll.return_value = None
        self.proc.terminate.side_effect = lambda: self.log.write_text(LOG + mac.STOP)

    def launch(self, solo=False):
        with patch.object(mac.subprocess, "Popen", return_value=self.proc) as popen, patch.object(mac.time, "sleep"):
            self.assertEqual(mac.start(self.root / "player", self.log, ENGINE, False, solo=solo), 0)
            args = popen.call_args.args[0]
            for flag in ("-batchmode", "-noaudio", "-nsj-offline"):
                self.assertIn(flag, args)
            self.assertNotIn("-nographics", args)
            self.assertEqual("-nsj-solo" in args, solo)

    def test_solo_preview_stays_silent_and_offline(self):
        self.launch(solo=True)

    def test_stops_only_the_child_after_metal(self):
        self.launch()
        self.proc.terminate.assert_called_once()
        self.proc.kill.assert_not_called()

    def test_early_exit_is_not_a_pass(self):
        self.proc.poll.return_value = 0
        with self.assertRaisesRegex(mac.release.Invalid, "exited"):
            self.launch()
        self.proc.terminate.assert_not_called()

    def test_fault_on_shutdown_is_not_missed(self):
        self.proc.terminate.side_effect = lambda: self.log.write_text(LOG + mac.STOP + "\nNullReferenceException")
        with self.assertRaisesRegex(mac.release.Invalid, "runtime"):
            self.launch()

    def test_unresponsive_process_is_reaped_and_fails(self):
        self.proc.wait.side_effect = [subprocess.TimeoutExpired("fixture", 10), -9]
        with self.assertRaisesRegex(mac.release.Invalid, "shut down"):
            self.launch()
        self.proc.kill.assert_called_once()
        self.assertEqual(self.proc.wait.call_count, 2)

    def test_device_engine_edition_and_runtime_faults(self):
        mac.check_log(LOG + mac.DEMO, ENGINE, True)
        for log in (LOG + mac.DEMO, LOG + mac.STOP, LOG + "SteamAPI_Init", LOG + "Shader error",
                    LOG + "AudioClip.SetData failed", LOG.replace(ENGINE, "6000.7.0f1"),
                    LOG.replace("Initializing Metal device caps", "Metal devices available"), LOG + LOG):
            with self.subTest(log=log), self.assertRaises(mac.release.Invalid):
                mac.check_log(log, ENGINE, False)
        with self.assertRaisesRegex(mac.release.Invalid, "demo"):
            mac.check_log(LOG, ENGINE, True)

    def test_stale_demo_stops_both_before_play(self):
        archives = {mac.release.archive_name(mac.release.MAC, True): "2" * 64}
        record = dict(version="0.10.30", editor=ENGINE, tests={}, zipSha256={"demo": archives})
        (self.root / "LocalBuild.json").write_text(json.dumps(record))
        prepare = mac.prepare

        def simulate(builds, work, record, role, edition):
            if role == "Test":
                return self.root / "exe", "full.zip", "full"
            return prepare(builds, work, record, role, edition)

        meta = dict(version=record["version"], edition="demo", tests={}, archives=archives)
        with patch.object(mac.sys, "platform", "darwin"), patch.object(mac, "prepare", side_effect=simulate), \
                patch.object(mac.release, "verify_with_engine", return_value=(meta, "6000.7.0f1")), \
                patch.object(mac, "start") as start, patch.object(mac.subprocess, "run") as extract:
            with self.assertRaisesRegex(mac.release.Invalid, "Demo does not match"):
                mac.check(self.root)
            start.assert_not_called()
            extract.assert_not_called()


if __name__ == "__main__":
    unittest.main()
