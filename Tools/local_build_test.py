"""Offline orchestration tests. No editor, player, signing tools or child processes."""
import json
import os
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest.mock import patch

if __package__:
    from . import local_build as build
else:
    import local_build as build

release = build.release


def suite(mode):
    return ('<test-run result="Passed" total="1" passed="1" failed="0" skipped="0" inconclusive="0">'
            f'<test-suite type="Assembly" name="{release.TESTS[mode]}" testcasecount="1">'
            f'<property name="platform" value="{mode}"/><test-case result="Passed"/>'
            '</test-suite></test-run>')


class LocalBuild(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name).resolve() / "Project with spaces"
        for directory in ("Assets", "Packages", "ProjectSettings", "Docs", "Licenses", "Tools"):
            (self.root / directory).mkdir(parents=True)
        for guide in ("First", "Demo", "Playtest"):
            (self.root / "Docs" / (guide + "-journey.txt")).write_text(guide)
        (self.root / "ProjectSettings/ProjectSettings.asset").write_text("bundleVersion: 0.8.8")
        (self.root / "ProjectSettings/ProjectVersion.txt").write_text("m_EditorVersion: 6000.7.0f1")
        self.out = self.root / "Builds" / "First run"
        self.editor = self.root / "Fake Unity"
        self.results = {mode: suite(mode) for mode in release.TESTS}
        self.jobs = []
        self.after = lambda job: None
        self.stub(patch.object(release, "ROOT", self.root))
        self.stub(patch("builtins.print"))
        self.child = self.stub(patch.object(build.subprocess, "run", side_effect=self.run_stub))

    def stub(self, replacement):
        value = replacement.start()
        self.addCleanup(replacement.stop)
        return value

    def run_stub(self, command, *, check, cwd=None, env=None):
        self.assertTrue(check)
        if command[0] == self.editor:
            self.assertEqual(cwd, self.root)
            scratch = command[command.index("-projectPath")+1]
            self.assertNotEqual(scratch, self.root)
            self.assertTrue((scratch / "ProjectSettings/ProjectSettings.asset").is_file())
            self.assertTrue((scratch / "Docs/Demo-journey.txt").is_file())
            self.scratch = scratch
            (scratch / "Assets/Generated.meta").write_text("Unity import")
            for flag in ("-batchmode", "-noaudio", "-nsj-offline"):
                self.assertIn(flag, command)
            self.assertEqual([k for k in env if k.startswith("NSJ_")], ["NSJ_BUILD_ROOT"])
            target = Path(env["NSJ_BUILD_ROOT"])
            if "-runTests" in command:
                self.assertNotIn("-quit", command)
                job = command[command.index("-testPlatform")+1]
                path = command[command.index("-testResults")+1]
                self.assertEqual(path, target / "Verification" / (job+".xml"))
                if self.results[job] is not None:
                    path.write_text(self.results[job])
            else:
                self.assertIn("-quit", command)
                job = command[command.index("-executeMethod")+1].split(".")[-1]
                platform = "StandaloneOSX" if job.endswith("Mac") else "StandaloneWindows64"
                self.assertEqual(command[command.index("-buildTarget")+1], platform)
            folder = "Lab" if job == "LabMac" else "Demo" if job.startswith("Demo") else "Test"
            self.assertEqual(target.name, folder)
            self.assertEqual(command[command.index("-logFile")+1], target.parent / "Logs" / (job+".log"))
        elif "Tools/steam_release.py" in command:
            job = command[command.index("Tools/steam_release.py")+1]
            self.assertIn(job, ("local", "demo", "verify"))
            packages = command[command.index("--out")+1]
            if job != "verify":
                packages.mkdir()
                for platform in (release.WIN, release.MAC):
                    (packages / release.archive_name(platform, job == "demo")).write_text(platform+job)
        elif command[0] == "codesign":
            self.assertIn("--verify", command)
            self.assertIn("--strict", command)
            job = "signature"
        else:
            self.assertIn("Tools/check_windows.py", command)
            self.assertIn("--kit", command)
            self.assertNotIn("--play", command)
            job = "kit"
        self.jobs.append(job)
        self.after(job)

    def test_separate_editions_with_optional_lab_and_no_inherited_steam_settings(self):
        fingerprint = release.source_fingerprint()
        with patch.dict(os.environ, {"NSJ_BUILD_ROOT": "stale", "NSJ_STEAM_APP_ID": "480"}):
            build.build(self.out, self.editor, True)
        self.assertEqual(self.jobs, ["EditMode", "PlayMode", "LabMac", "Mac", "Windows", "local",
                                     "verify", "signature", "kit", "DemoMac", "DemoWindows", "demo",
                                     "verify", "signature", "kit"])
        report = json.loads((self.out / "LocalBuild.json").read_text())
        self.assertEqual(report["sourceSha256"], fingerprint)
        self.assertTrue(report["lab"])
        self.assertFalse(self.scratch.exists())
        self.assertFalse((self.root / "Assets/Generated.meta").exists())
        self.assertEqual((report["version"], report["editor"]), ("0.8.8", "6000.7.0f1"))
        for folder, mode in (("Test", "local"), ("Demo", "demo")):
            root = self.out / folder
            self.assertEqual(report["tests"], release.test_records(root / "Verification"))
            zips = {p.name: release.checksum(p) for p in (root / "Packages").glob("*.zip")}
            self.assertEqual(report["zipSha256"][mode], zips)
            launcher = root / "Start-silent.command"
            self.assertTrue(launcher.stat().st_mode & 0o100)
            self.assertIn('Next Station: Japan" -noaudio -nsj-offline', launcher.read_text())

    def test_dedicated_work_drive_cleans_only_its_own_copy_even_on_failure(self):
        parent = self.root / "Builds" / "Unity work"
        parent.mkdir(parents=True)
        keep = parent / "earlier"
        keep.write_text("preserve")
        self.results["PlayMode"] = None
        with self.assertRaises((release.Invalid, FileNotFoundError)):
            build.build(self.out, self.editor, False, work_dir=parent)
        self.assertEqual(self.scratch.parent, parent)
        self.assertEqual(list(parent.iterdir()), [keep])
        self.assertEqual(keep.read_text(), "preserve")

    def test_work_folder_rejects_build_inputs_and_directory_aliases_before_writing(self):
        link = self.root / "redirect"
        link.symlink_to(self.root / "Packages", target_is_directory=True)
        for target in (link, self.root / "Assets", self.root / "Docs", self.editor):
            with self.subTest(work=target), self.assertRaises((release.Invalid, FileNotFoundError)):
                build.build(self.out, self.editor, False, work_dir=target)
            self.assertFalse(self.out.exists())
        self.assertEqual(self.jobs, [])

    def test_incomplete_or_invalid_suites_stop_before_building_any_player(self):
        valid = suite("PlayMode")
        for index, result in enumerate((None, suite("EditMode"), valid.replace('skipped="0"', 'skipped="1"'),
                                        valid.replace('testcasecount="1"', 'testcasecount="2"'),
                                        valid.replace('test-case result="Passed"', 'test-case result="Failed"'))):
            self.jobs.clear()
            self.results["PlayMode"] = result
            out = self.out / str(index)
            with self.subTest(index=index), self.assertRaises((release.Invalid, FileNotFoundError)):
                build.build(out, self.editor, True)
            self.assertEqual(self.jobs, ["EditMode", "PlayMode"])
            self.assertFalse((out / "LocalBuild.json").exists())

    def test_preserves_prior_evidence_and_refuses_project_subtrees(self):
        self.out.mkdir(parents=True)
        marker = self.out / "LocalBuild.json"
        marker.write_text("previous")
        alias = self.root / "Builds/alias"
        alias.symlink_to(self.root / "Assets", target_is_directory=True)
        for directory in ("Assets", "Packages", "ProjectSettings", "Tools", "Docs", "Licenses", "Builds/alias"):
            path = self.root / directory / "new" / "run"
            with self.subTest(directory=directory), self.assertRaises(release.Invalid):
                build.build(path, self.editor, False)
            self.assertFalse(path.parent.exists())
        with self.assertRaises((release.Invalid, FileExistsError)):
            build.build(self.out, self.editor, False)
        self.assertEqual(marker.read_text(), "previous")
        self.child.assert_not_called()

    def test_case_alias_cannot_create_output_inside_assets(self):
        alias = self.root / "assets"
        if not alias.exists():
            self.skipTest("Case-sensitive filesystem")
        with self.assertRaises(release.Invalid):
            build.build(alias / "nested" / "run", self.editor, False)
        self.assertFalse((self.root / "Assets/nested").exists())
        self.child.assert_not_called()

    def test_dangling_output_link_cannot_redirect_a_fresh_build(self):
        destination = self.root / "redirected"
        link = self.root / "output"
        link.symlink_to(destination, target_is_directory=True)
        with self.assertRaises(release.Invalid):
            build.build(link, self.editor, False)
        self.assertTrue(link.is_symlink())
        self.assertFalse(destination.exists())
        self.child.assert_not_called()

    def test_source_edits_during_tests_build_or_packaging_invalidate_the_run(self):
        for phase, forbidden in (("PlayMode", "Mac"), ("Windows", "local"), ("demo", None)):
            self.jobs.clear()
            out = self.out / phase
            def edit(job):
                if job == phase:
                    (self.root / "Assets/station.cs").write_text(phase)
            self.after = edit
            with self.subTest(phase=phase), self.assertRaisesRegex(release.Invalid, "Project changed"):
                build.build(out, self.editor, False)
            self.assertIn(phase, self.jobs)
            if forbidden:
                self.assertNotIn(forbidden, self.jobs)
            self.assertNotIn("LabMac", self.jobs)
            self.assertFalse((out / "LocalBuild.json").exists())

    def test_second_edition_failure_preserves_first_without_success_report(self):
        def fail(job):
            if job == "DemoWindows":
                raise subprocess.CalledProcessError(1, job)
        self.after = fail
        with self.assertRaises(subprocess.CalledProcessError):
            build.build(self.out, self.editor, False)
        self.assertTrue((self.out / "Test/Start-silent.command").is_file())
        self.assertFalse((self.out / "Demo/Packages").exists())
        self.assertFalse((self.out / "LocalBuild.json").exists())


if __name__ == "__main__":
    unittest.main()
