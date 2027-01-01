"""Synthetic desktop rehearsal. All subprocesses are intercepted, including the editor."""
import argparse
import json
import os
from pathlib import Path
import shutil
import sys
import tempfile
import time
import unittest
from unittest.mock import patch

if __package__:
    from . import steam_rehearsal as rehearsal
    with patch.dict(sys.modules, {"steam_release": rehearsal.release}):
        from . import steam_release_test as fixtures
else:
    import steam_rehearsal as rehearsal
    import steam_release_test as fixtures

release = rehearsal.release


class RehearsalTests(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name).resolve() / "Project copy"
        self.out = self.root / "Builds/Rehearsal"
        self.editor = self.root / "Synthetic editor"
        self.jobs = []
        self.projects = set()
        self.after = lambda job: None
        self.assets = fixtures.ReleaseChecks()
        self.assets.root = self.root
        for folder in (*rehearsal.INPUTS, "Docs", "Tools"):
            (self.root / folder).mkdir(parents=True)
        self.assets.text_assets()
        for demo, trial in ((False, False), (True, False), (False, True)):
            guide = release.guide_name(demo, trial)
            (self.root / "Docs" / guide).write_bytes(fixtures.guide_fixture(demo=demo, playtest=trial))
        (self.root / "ProjectSettings/ProjectSettings.asset").write_text("bundleVersion: 0.4.1")
        (self.root / "ProjectSettings/ProjectVersion.txt").write_text("m_EditorVersion: 6000.7.0f1")
        self.mock(patch.object(release, "ROOT", self.root))
        self.mock(patch("builtins.print"))
        self.mock(patch.object(release, "check_mac_languages"))
        self.signing = self.mock(patch.object(release, "run", return_value=b"arm64"))
        self.mock(patch.object(rehearsal.subprocess, "run", side_effect=self.command))

    def mock(self, item):
        self.addCleanup(item.stop)
        return item.start()

    def command(self, args, *, cwd, env, check):
        self.assertTrue(check)
        self.assertNotIn("SteamAppId", env)
        self.assertNotIn("STEAM_PASSWORD", env)
        self.assertNotIn("NSJ_TOKEN", env)
        root = Path(env["NSJ_BUILD_ROOT"])
        self.assertEqual(root.parent, self.out)
        _, mode, app, win, _ = rehearsal.PRODUCTS[root.name]
        self.assertEqual(app, env[release.APP_VARIABLE[mode]])
        if args[0] == self.editor:
            self.assertNotEqual(cwd, self.root)
            self.projects.add(cwd)
            self.assertEqual(args[1:6], ["-batchmode", "-noaudio", "-nsj-offline", "-projectPath", cwd])
            (cwd / "Assets/Import.meta").write_text("Generated")
            if "-runTests" in args:
                self.assertNotIn("-quit", args)
                for name in rehearsal.PRODUCTS:
                    self.assertTrue((self.out / name / "Verification/SteamRun.json").is_file())
                job = args[args.index("-testPlatform")+1]
                xml = args[args.index("-testResults")+1]
                stamp = time.strftime("%Y-%m-%d %H:%M:%SZ", time.gmtime())
                xml.write_text(f'<test-run start-time="{stamp}" end-time="{stamp}" result="Passed" '
                               'total="1" passed="1" failed="0" skipped="0" inconclusive="0">'
                               f'<test-suite type="Assembly" name="{release.TESTS[job]}">'
                               f'<property name="platform" value="{job}"/><test-case result="Passed"/>'
                               '</test-suite></test-run>')
            else:
                self.assertIn("-quit", args)
                platform = release.WIN if args[args.index("-buildTarget")+1] == "StandaloneWindows64" else release.MAC
                job = root.name + rehearsal.TARGETS[platform][0]
                self.assertEqual(args[args.index("-executeMethod")+1], "Shiosai.Editor.DesktopBuild." + job)
                self.player(root, platform, app)
        else:
            self.assertEqual(args, [sys.executable, "-B", "Tools/steam_release.py", mode, "--windows-only",
                                    "--windows-depot", win, "--builds", root, "--out", root / "Preview"])
            self.assertEqual(cwd, self.root)
            with patch.dict(os.environ, env, clear=True):
                release.stage(argparse.Namespace(builds=root, command=mode, windows_depot=win, mac_depot=None,
                              windows_only=True, app_id=app, upload_script=False, out=root / "Preview"))
            job = mode
        self.jobs.append(job)
        self.after(job)

    def player(self, root, platform, app):
        demo, trial = root.name == "SteamDemo", root.name == "SteamPlaytest"
        base = root / platform
        data = release.player_data(base, platform)
        (data / "StreamingAssets").mkdir(parents=True)
        self.assets.player_metadata(data, "0.4.1", 19 if platform == release.WIN else 2)
        if platform == release.WIN:
            self.assets.native_metadata(base)
        else:
            self.assets.mac_metadata(base / (release.GAME + ".app"))
        (base / "Licenses").mkdir()
        guide = release.guide_name(demo, trial)
        shutil.copyfile(self.root / "Docs" / guide, base / guide)
        (data / "boot.config").write_text("fixture")
        (data / "StreamingAssets/nsj-steam.txt").write_text(app)
        code = "OtemachiDemo" if demo else "nsj-steam.txt -nsj-offline"
        if trial:
            code += " SteamPlaytest. -nsj-otemachi-solo -nsj-otemachi-pair"
        asm = data / "Managed/Shiosai.dll"
        asm.write_bytes(self.assets.shared_image(asm.name, code, build=1 if platform == release.WIN else 2))
        receipt = dict(platform=platform, appId=app, version="0.4.1", unity="6000.7.0f1",
                       assemblySha256=release.checksum(asm))
        if trial:
            receipt.update(playtest=True)
        (root / "Verification" / release.receipt_name(platform, trial)).write_text(json.dumps(receipt))

    def test_six_players_three_windows_previews_silent_and_repeatable(self):
        with patch.dict(os.environ, {"SteamAppId":"480", "STEAM_PASSWORD":"unused", "NSJ_TOKEN":"unused",
                                     "NSJ_STEAM_APP_ID":"480", "NSJ_WINDOWS_DEPOT":"480"}):
            rehearsal.build(self.out, self.editor)
        self.assertEqual(self.jobs, ["EditMode", "PlayMode", "SteamWindows", "SteamDemoWindows",
                                    "SteamPlaytestWindows", "SteamMac", "SteamDemoMac", "SteamPlaytestMac",
                                    "steam", "steam-demo", "steam-playtest"])
        self.assertFalse((self.root / "Assets/Import.meta").exists())
        report = json.loads((self.out / "Preview.json").read_text())
        self.assertEqual(len(report["editions"]), 3)
        for edition in report["editions"].values():
            self.assertTrue(edition["Windows preview only"])
            self.assertEqual(set(edition["media"]), set(rehearsal.TARGETS))
            self.assertEqual(edition["tests"], {"EditMode": 1, "PlayMode": 1})
        self.jobs.clear()
        rehearsal.verify(self.out)
        self.assertEqual(self.jobs, [])
        for call in self.signing.call_args_list:
            self.assertIn(call.args[:2], (("/usr/bin/lipo", "-archs"), ("/usr/bin/codesign", "--verify")))
        # Same byte length, untouched gameplay DLL and receipt. This mutation
        # would still pass the Unity stream layout and receipt alone.
        asset = release.player_data(self.out / "Steam/macOS", release.MAC) / "resources.assets.resS"
        original = asset.read_bytes()
        asset.write_bytes(b"z" * len(original))
        with self.assertRaisesRegex(release.Invalid, "Different shared asset resources.assets.resS"):
            rehearsal.verify(self.out)

        asset.write_bytes(original)
        # Matching shared streams do not supersede the complete player digest.
        (asset.parent / "boot.config").write_text("changed")
        with self.assertRaisesRegex(release.Invalid, "evidence changed"):
            rehearsal.verify(self.out)

    def test_stale_demo_on_both_platforms_stops_before_preview(self):
        def replace(job):
            for platform, (suffix, *_) in rehearsal.TARGETS.items():
                if job == "SteamDemo" + suffix:
                    data = release.player_data(self.out / "SteamDemo" / platform, platform)
                    stream = data / "resources.assets.resS"
                    stream.write_bytes(b"w" * stream.stat().st_size)
        self.after = replace
        with self.assertRaisesRegex(release.Invalid, "Different shared asset resources.assets.resS"):
            rehearsal.build(self.out, self.editor)
        self.assertFalse(any(self.out.glob("*/Preview")))
        self.assertFalse((self.out / "Preview.json").exists())

    def test_incomplete_tests_fail_before_building(self):
        def remove(job):
            if job == "PlayMode":
                (self.out / "Steam/Verification/PlayMode.xml").unlink()
        self.after = remove
        with self.assertRaises(FileNotFoundError):
            rehearsal.build(self.out, self.editor)
        self.assertEqual(self.jobs, ["EditMode", "PlayMode"])
        self.assertFalse((self.out / "Preview.json").exists())

    def test_work_directory_survives_rehearsal_without_project_or_import_cache(self):
        parent = self.root / "Rehearsal work"
        parent.mkdir()
        rehearsal.build(self.out, self.editor, work_dir=parent)
        self.assertEqual(len(self.projects), 1)
        self.assertEqual(next(iter(self.projects)).parent, parent)
        self.assertEqual(list(parent.iterdir()), [])
        rehearsal.verify(self.out)

    def test_no_reuse_or_project_overwrite(self):
        self.out.mkdir(parents=True)
        marker = self.out / "Preview.json"
        marker.write_text("retain")
        alias = self.root / "alias"
        alias.symlink_to(self.root / "Assets", target_is_directory=True)
        for path in (self.out, self.root / "ProjectSettings/new", alias / "new", alias):
            with self.subTest(path=path), self.assertRaises((FileExistsError, release.Invalid)):
                rehearsal.build(path, self.editor)
        self.assertEqual(marker.read_text(), "retain")
        self.assertEqual(self.jobs, [])

    def test_source_edit_stops_the_rehearsal_before_player_builds(self):
        def change(job):
            if job == "EditMode":
                (self.root / "Assets/Changed.cs").write_text("Edited during tests")
        self.after = change
        with self.assertRaisesRegex(release.Invalid, "Inputs changed"):
            rehearsal.build(self.out, self.editor)
        self.assertEqual(self.jobs, ["EditMode", "PlayMode"])
        self.assertFalse((self.out / "Preview.json").exists())

    def test_wrong_edition_guide_stops_before_import_or_build_records(self):
        (self.root / "Docs/Playtest-journey.txt").write_bytes(fixtures.guide_fixture())
        with self.assertRaisesRegex(release.Invalid, "guide product.*Playtest-journey.txt"):
            rehearsal.build(self.out, self.editor)
        self.assertEqual(self.jobs, [])
        self.assertFalse((self.out / "Steam/Verification/SteamRun.json").exists())

    def test_untracked_probes_in_the_editor_copy_stop_before_first_player(self):
        def inject(job):
            if job == "PlayMode":
                project = next(iter(self.projects))
                (project / "Assets/Probe.cs").write_text("unintended test probe")
        self.after = inject
        with self.assertRaisesRegex(release.Invalid, "Assets/Probe.cs"):
            rehearsal.build(self.out, self.editor)
        self.assertEqual(self.jobs, ["EditMode", "PlayMode"])
        self.assertFalse((self.root / "Assets/Probe.cs").exists())
        self.assertFalse((self.out / "Preview.json").exists())

    def test_package_removed_from_last_mac_build_stops_before_previews(self):
        (self.root / "Packages/Transport.cs").write_text("networking")
        def remove(job):
            if job == "SteamPlaytestMac":
                project = next(iter(self.projects))
                (project / "Packages/Transport.cs").unlink()
        self.after = remove
        with self.assertRaisesRegex(release.Invalid, "Packages/Transport.cs"):
            rehearsal.build(self.out, self.editor)
        self.assertEqual(self.jobs[-1], "SteamPlaytestMac")
        self.assertFalse((self.out / "Preview.json").exists())

    def test_stale_passing_xml_cannot_cover_a_new_rehearsal(self):
        def backdate(job):
            if job == "PlayMode":
                old = self.out / "Steam/Verification/EditMode.xml"
                old.write_text(old.read_text().replace('start-time="', 'start-time="2001-01-01 00:00:00Z" old="'))
        self.after = backdate
        with self.assertRaisesRegex(release.Invalid, "Stale or out-of-order"):
            rehearsal.build(self.out, self.editor)
        self.assertEqual(self.jobs, ["EditMode", "PlayMode"])
        self.assertFalse((self.out / "Preview.json").exists())

    def test_an_individually_passing_but_different_suite_is_not_the_shared_run(self):
        def alter(job):
            if job == "SteamPlaytestMac":
                xml = self.out / "SteamDemo/Verification/EditMode.xml"
                xml.write_text(xml.read_text().replace("<test-case ", '<test-case name="different" '))
        self.after = alter
        with self.assertRaisesRegex(release.Invalid, "same tested inputs"):
            rehearsal.build(self.out, self.editor)
        self.assertFalse((self.out / "Preview.json").exists())

    def test_wrong_mac_receipt_stops_before_preview(self):
        def replace(job):
            if job == "SteamMac":
                records = self.out / "Steam/Verification"
                shutil.copyfile(records / "SteamWindows.json", records / "SteammacOS.json")
        self.after = replace
        with self.assertRaisesRegex(release.Invalid, "receipt mismatch"):
            rehearsal.build(self.out, self.editor)
        self.assertEqual(self.jobs[-1], "SteamMac")
        self.assertFalse((self.out / "Preview.json").exists())

    def test_a_changed_player_between_receipt_and_staging_never_gets_a_report(self):
        def replace(job):
            if job == "SteamPlaytestMac":
                # A platform-specific file is outside the shared texture
                # check but still bound to the original build record.
                data = release.player_data(self.out / "Steam/Windows", release.WIN)
                (data / "boot.config").write_text("changed")
        self.after = replace
        with self.assertRaisesRegex(release.Invalid, "changed after building"):
            rehearsal.build(self.out, self.editor)
        self.assertFalse((self.out / "Preview.json").exists())


if __name__ == "__main__":
    unittest.main()
