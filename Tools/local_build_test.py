"""Offline orchestration tests. No editor, player, signing tools or child processes."""
import hashlib
import json
import os
from pathlib import Path
import shutil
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
        for guide, subject, body in (("First", "Tokyo, October 1980", "Start journey or Travel together"),
                                     ("Demo", "Ōtemachi offline demo / October 1980", "Start journey in the demo"),
                                     ("Playtest", "Steam Playtest", "Travel together in the Steam Playtest")):
            (self.root / "Docs" / (guide + "-journey.txt")).write_text(
                f"Next Station Japan / {subject} / 0.8.8\n{body}", encoding="utf-8")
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

    def test_runner_change_during_build_prevents_record(self):
        initial = build.windows_kit.runner_hashes()
        with patch.object(build.windows_kit, "runner_hashes", side_effect=[initial, {}]):
            with self.assertRaisesRegex(release.Invalid, "scripts changed"):
                build.build(self.out, self.editor, False)
        self.assertFalse((self.out / "LocalBuild.json").exists())

    def test_separate_editions_with_optional_lab_and_no_inherited_steam_settings(self):
        fingerprint = release.source_fingerprint()
        with patch.dict(os.environ, {"NSJ_BUILD_ROOT": "stale", "NSJ_STEAM_APP_ID": "480"}):
            build.build(self.out, self.editor, True)
        self.assertEqual(self.jobs, ["EditMode", "PlayMode", "LabMac", "Mac", "Windows", "local",
                                     "verify", "signature", "kit", "DemoMac", "DemoWindows", "demo",
                                     "verify", "signature", "kit"])
        report = json.loads((self.out / "LocalBuild.json").read_text())
        self.assertEqual(report["sourceSha256"], fingerprint)
        self.assertEqual(report["windowsRunnerSha256"], build.windows_kit.runner_hashes())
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

    def test_only_exact_urp_runtime_list_clear_and_restore_are_allowed(self):
        source = self.root / release.URP_SETTINGS
        source.parent.mkdir()
        full = "    m_RuntimeSettings:\n      m_List:\n      - rid: 42\n      - rid: 43\n  m_AssetVersion: 14\n"
        empty = "    m_RuntimeSettings:\n      m_List: []\n  m_AssetVersion: 14\n"
        source.write_text(full)
        scratch = self.root.parent / "import"
        scratch.mkdir()
        inputs = release.copy_build_inputs(scratch, release.source_fingerprint())
        for data in (empty, full):
            (scratch / release.URP_SETTINGS).write_text(data)
            release.check_editor_inputs(scratch, inputs, "Unity")
        for data in (empty.replace("14", "15"), full.replace("42", "41"), full.replace("      - rid: 42\n", "")):
            (scratch / release.URP_SETTINGS).write_text(data)
            with self.assertRaisesRegex(release.Invalid, "GlobalSettings"):
                release.check_editor_inputs(scratch, inputs, "Unity")
        (scratch / release.URP_SETTINGS).unlink()
        with self.assertRaisesRegex(release.Invalid, "GlobalSettings"):
            release.check_editor_inputs(scratch, inputs, "Unity")

    def test_bad_project_copy_fails_before_import_even_for_editor_metadata(self):
        original = self.root / "Assets/station.cs.meta"
        original.write_text("guid: original")
        copytree = shutil.copytree

        def bad_copy(src, dst, *args, **kwargs):
            result = copytree(src, dst, *args, **kwargs)
            if src == self.root / "Assets":
                (dst / "station.cs.meta").write_text("guid: other")
            return result

        with patch.object(shutil, "copytree", side_effect=bad_copy), self.assertRaisesRegex(release.Invalid, "copy"):
            build.build(self.out, self.editor, False)
        self.assertEqual(original.read_text(), "guid: original")
        self.child.assert_not_called()

    def test_stale_guides_are_reported_together_before_any_editor_job(self):
        (self.root / "ProjectSettings/ProjectSettings.asset").write_text("bundleVersion: 0.8.9")
        with self.assertRaises(release.Invalid) as failure:
            build.build(self.out, self.editor, True)
        for value in ("0.8.9", "First-journey.txt", "Demo-journey.txt", "Playtest-journey.txt"):
            self.assertIn(value, str(failure.exception))
        self.child.assert_not_called()
        self.assertFalse((self.out / "LocalBuild.json").exists())

    def test_existing_report_fingerprint_keeps_tree_and_guide_order(self):
        paths = ("Assets/Ride.cs", "Packages/manifest.json", "ProjectSettings/ProjectSettings.asset",
                 "ProjectSettings/ProjectVersion.txt", "Licenses/Notice", "Docs/First-journey.txt",
                 "Docs/Demo-journey.txt", "Docs/Playtest-journey.txt")
        old = hashlib.sha256()
        for name in paths:
            path = self.root / name
            if not path.exists():
                path.write_text(name)
            old.update(name.encode() + b"\0")
            old.update(hashlib.sha256(path.read_bytes()).digest())
        (self.root / "Assets/.DS_Store").write_text("ignored")
        self.assertEqual(old.hexdigest(), release.source_fingerprint())

    def test_normal_import_writes_are_allowed_only_in_the_temporary_project(self):
        (self.root / "Assets/texture.png.meta").write_text("userData:\n")
        (self.root / "ProjectSettings/UnityConnectSettings.asset").write_text("old")
        source = release.source_fingerprint()

        def migrate(job):
            if job == "EditMode":
                (self.scratch / "Assets/texture.png.meta").write_text("userData: \n")
                (self.scratch / "ProjectSettings/UnityConnectSettings.asset").write_text("updated")
            if job == "Mac":
                settings = self.scratch / "ProjectSettings/Packages/com.unity.dedicated-server"
                settings.mkdir(parents=True)
                (settings / "ContentSelectionSettings.asset").write_text("generated on build")

        self.after = migrate
        build.build(self.out, self.editor, False)
        self.assertEqual(source, release.source_fingerprint())
        self.assertEqual(source, json.loads((self.out / "LocalBuild.json").read_text())["sourceSha256"])

    def test_editor_must_build_the_tested_copy_through_the_last_player(self):
        source = self.root / "Assets/station.cs"
        source.write_text("v1")
        for phase in ("EditMode", "LabMac", "Mac", "DemoWindows"):
            self.jobs.clear()
            out = self.out / phase
            def edit(job):
                if job == phase:
                    (self.scratch / "Assets/station.cs").write_text("v2")
            self.after = edit
            with self.subTest(phase=phase):
                with self.assertRaisesRegex(release.Invalid, "Assets/station.cs"):
                    build.build(out, self.editor, True)
                self.assertEqual(self.jobs[-1], phase)
                self.assertEqual(source.read_text(), "v1")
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
