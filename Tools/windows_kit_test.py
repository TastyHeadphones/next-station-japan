"""Offline paired-kit checks. No player, Windows registry or child processes."""
import contextlib
import io
import json
from pathlib import Path
import tempfile
from types import SimpleNamespace
import unittest
from unittest.mock import patch
import zipfile

if __package__:
    from . import windows_kit as kit, ride_view
else:
    import windows_kit as kit, ride_view


class WindowsKit(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.home = Path(tmp.name)
        self.full, self.demo = (self.home / p for p in ("Test", "Demo"))
        self.out = self.home / "Pair.zip"
        self.root = self.home / "Test user (A&B)"
        self.record = self.home / "LocalBuild.json"
        build = dict(version="0.10.29", editor="6000.7.0f1", tests={"EditMode": {"passed": 4}},
                     zipSha256={}, windowsRunnerSha256=kit.runner_hashes())
        for folder, edition in ((self.full, "local"), (self.demo, "demo")):
            packages = folder / "Packages"
            packages.mkdir(parents=True)
            verification = folder / "Verification"
            verification.mkdir()
            name = kit.release.archive_name(kit.qa.WIN, edition == "demo")
            archive = packages / name
            archive.write_bytes(edition.encode())
            sha = kit.release.checksum(archive)
            build["zipSha256"][edition] = {name: sha}
            (packages / "extra-not-for-tester.txt").write_text("private")
            (packages / "manifest.json").write_text(json.dumps(dict(
                version=build["version"], edition=edition, tests=build["tests"])))
            report = dict(mode="package-only", runnerSha256=kit.qa.runner_hashes(), passed=True, stage="complete", version=build["version"],
                          engine=build["editor"], archive=name, edition=edition, zipSha256=sha,
                          packageVerified=True, manifestSha256=kit.release.checksum(packages / "manifest.json"),
                          gameplaySha256=sha)
            (verification / "WindowsPackage.json").write_text(json.dumps(report))
        self.record.write_text(json.dumps(build))

        def install(folder, tmp, sha, checked):
            # The real native-player checks have dedicated check_windows_test cases.
            checked.update(manifestSha256=kit.release.checksum(folder / "manifest.json"))
        mocks = contextlib.ExitStack()
        self.addCleanup(mocks.close)
        self.enter = mocks.enter_context
        self.install = self.enter(patch.object(kit.qa, "install", side_effect=install))
        self.guest = self.enter(patch.object(kit.qa, "guest", return_value=(0, set(), 0)))
        self.single = kit.qa.main
        self.runner = self.enter(patch.object(kit.qa, "main", return_value=0))
        self.enter(patch.object(kit.sys, "platform", "win32"))
        self.enter(contextlib.redirect_stdout(io.StringIO()))

    def prepare(self):
        sha = kit.pack(self.full, self.demo, self.out)
        self.assertEqual(sha, kit.release.checksum(self.out))
        with zipfile.ZipFile(self.out) as z:
            z.extractall(self.root)
            self.assertEqual(set(z.namelist()), {
                "Start here.txt", "Kit.json", "Tools/check_windows.py", "Tools/steam_release.py",
                "Tools/windows_kit.py", "Full/manifest.json", "Demo/manifest.json",
                "Full/Next-Station-Japan-Windows-x64.zip", "Demo/Next-Station-Japan-Demo-Windows-x64.zip"})

    def test_edited_runner_or_missing_pins_stop_export_before_install(self):
        for original in kit.SCRIPTS:
            edited = self.home / original.name
            edited.write_bytes(original.read_bytes() + b"\n# edited")
            scripts = tuple(edited if p == original else p for p in kit.SCRIPTS)
            with patch.object(kit, "SCRIPTS", scripts), self.assertRaisesRegex(kit.release.Invalid, "scripts"):
                kit.pack(self.full, self.demo, self.out)
        build = json.loads(self.record.read_bytes())
        del build["windowsRunnerSha256"]
        self.record.write_text(json.dumps(build))
        with self.assertRaisesRegex(kit.release.Invalid, "lack pins"):
            kit.pack(self.full, self.demo, self.out)
        self.install.assert_not_called()
        self.assertFalse(self.out.exists())

    def test_demo_runner_disagrees_with_original_package(self):
        path = self.demo / "Verification/WindowsPackage.json"
        saved = json.loads(path.read_bytes())
        saved["runnerSha256"]["check_windows.py"] = "0" * 64
        path.write_text(json.dumps(saved))
        with self.assertRaisesRegex(kit.release.Invalid, "Demo runner scripts"):
            kit.pack(self.full, self.demo, self.out)
        self.assertFalse(self.out.exists())

    def test_both_edition_pins_and_separate_reports_in_path_with_spaces(self):
        self.prepare()
        kit.play(self.root)
        self.assertEqual(self.runner.call_count, 2)
        for (role, edition), call in zip(kit.EDITIONS, self.runner.call_args_list):
            archive = self.root / role / kit.release.archive_name(kit.qa.WIN, edition == "demo")
            self.assertEqual(call.args[0], ["--packages", str(self.root / role), "--play",
                "--sha256", kit.release.checksum(archive), "--report", str(self.root / (role + "-WindowsQA.json"))])

    def test_relocated_record_and_repeat_export_identical(self):
        self.prepare()
        self.record.rename(self.full / "Verification" / self.record.name)
        other = self.home / "other.zip"
        self.assertEqual(kit.pack(self.full, self.demo, other), kit.release.checksum(self.out))
        with self.assertRaises(kit.release.Invalid):
            kit.pack(self.full, self.demo, self.out)

    def simulate_pair(self, solo=False):
        if solo:
            # The assembly added a shortcut before the retained package
            # verifier started recording it. Re-inspect the checked binary.
            original = self.install.side_effect
            def detect(folder, tmp, sha, checked):
                original(folder, tmp, sha, checked)
                if folder == self.full / "Packages":
                    checked.update(soloRide=True, edition="local")
            self.install.side_effect = detect
        self.prepare()
        originals = {role: json.loads((folder / "Verification/WindowsPackage.json").read_bytes())
                     for role, folder in (("Full", self.full), ("Demo", self.demo))}

        if solo:
            originals["Full"]["soloRide"] = True

        def install(folder, tmp, sha, checked):
            saved = originals["Full" if folder == self.full / "Packages" else
                              "Demo" if folder == self.demo / "Packages" else folder.name]
            self.assertEqual(sha, saved["zipSha256"])
            for field in ("engine", "edition", "version", "archive", "zipSha256", "gameplaySha256",
                          "manifestSha256", "packageVerified"):
                checked[field] = saved[field]
            if saved.get("soloRide"):
                checked.update(soloRide=True, edition="local")
            return tmp / "simulated"

        self.runner.side_effect = self.single
        self.install.side_effect = install
        launch = self.enter(patch.object(kit.qa, "launch", side_effect=lambda exe, log, engine, stage, flags:
                                        stage.update(exitCode=0, renderer="Direct3D 11")))
        self.enter(patch.object(kit.sys, "getwindowsversion", return_value=SimpleNamespace(build=22631), create=True))
        empty = (0, set(), 0)
        subway = [empty, (1, {"M"}, 0), (2, {"M", "T"}, 0)]
        self.guest.side_effect = [empty, empty] + subway + ([(3, {"M", "T", "JY"}, 0)] if solo else []) + subway
        kit.play(self.root)
        self.assertEqual(launch.call_count, 5 if solo else 4)
        return originals

    def test_solo_full_and_demo_require_five_rides(self):
        self.simulate_pair(solo=True)
        self.assertIn("Shibuya", (self.root / "Start here.txt").read_text())
        kit.review_pair(self.full, self.demo, self.root)
        demo = json.loads((self.root / "Demo-WindowsQA.json").read_text())
        self.assertNotIn("-nsj-solo", demo["launchFlags"])
        self.assertEqual(len(demo["rides"]), 2)

    def observation(self, solo=True):
        self.simulate_pair(solo=solo)
        return dict(mode="ride-view-v1", fullSha256=kit.release.checksum(self.root / "Full-WindowsQA.json"),
                    checks=dict.fromkeys(ride_view.CHECKS, "clear"), outcome="clear", notes="")

    def view(self, note):
        (self.root / "RideView.json").write_text(json.dumps(note))
        return ride_view.review(self.full, self.demo, self.root)

    def test_visual_review_keeps_misses_and_defects_separate(self):
        note = self.observation()
        self.assertEqual(self.view(note)["observerOutcome"], "clear")
        note["checks"]["traffic"] = "unseen"
        with self.assertRaisesRegex(kit.release.Invalid, "summary"):
            self.view(note)
        note["outcome"] = "unseen"
        self.assertEqual(self.view(note)["missed"], ["traffic"])
        note["checks"]["track"] = note["outcome"] = "issue"
        with self.assertRaisesRegex(kit.release.Invalid, "notes"):
            self.view(note)
        note["notes"] = "Rails flickered on the right as the train left Harajuku."
        result = self.view(note)
        self.assertEqual((result["issues"], result["missed"]), (["track"], ["traffic"]))
        self.assertNotIn(note["notes"], json.dumps(result))

    def test_visual_review_requires_exact_report_and_all_answers(self):
        note = self.observation()
        with self.assertRaisesRegex(kit.release.Invalid, "original full"):
            self.view(dict(note, fullSha256="0" * 64))
        del note["checks"]["route"]
        with self.assertRaisesRegex(kit.release.Invalid, "Incomplete"):
            self.view(note)

    def test_visual_review_rejects_subway_only_pair(self):
        with self.assertRaisesRegex(kit.release.Invalid, "Yamanote"):
            self.view(self.observation(solo=False))

    def test_all_four_simulated_rides_produce_independently_reviewable_reports(self):
        originals = self.simulate_pair()
        for role in originals:
            report = self.root / (role + "-WindowsQA.json")
            self.assertEqual(kit.qa.review(report, originals[role]), kit.release.checksum(report))
        with self.assertRaises(kit.release.Invalid):
            kit.qa.review(self.root / "Full-WindowsQA.json", originals["Demo"])

    def test_paired_review_uses_verified_reports_without_launch_or_overwrite(self):
        self.simulate_pair()
        self.runner.reset_mock()
        result = self.home / "review.json"
        args = ["--review", str(self.root), "--full", str(self.full), "--demo", str(self.demo),
                "--out", str(result)]
        self.assertEqual(kit.main(args), 0)
        self.runner.assert_not_called()
        review = json.loads(result.read_bytes())
        self.assertEqual(review["mode"], "windows-pair-review")
        for role, _ in kit.EDITIONS:
            self.assertEqual(review["reports"][role], kit.release.checksum(self.root / (role + "-WindowsQA.json")))
        self.assertNotIn("windowsGameplayVerified", review)
        self.assertEqual(kit.main(args), 1)
        self.assertEqual(json.loads(result.read_bytes()), review)

    def test_two_independent_passes_can_still_fail_paired_review(self):
        originals = self.simulate_pair()
        demo = self.root / "Demo-WindowsQA.json"
        data = json.loads(demo.read_bytes())
        full = json.loads((self.root / "Full-WindowsQA.json").read_bytes())
        for change, error in [
                ({"pairedRun": dict(data["pairedRun"], session="1"*32)}, "different Windows sessions"),
                ({"pairedRun": dict(data["pairedRun"], kitSha256="2"*64)}, "original paired kit"),
                ({"windowsBuild": 26000}, "Different Windows builds"),
                ({"startedUtc": full["startedUtc"]}, "finish before")]:
            with self.subTest(error=error):
                demo.write_text(json.dumps(dict(data, **change)))
                kit.qa.review(demo, originals["Demo"])
                with self.assertRaisesRegex(kit.release.Invalid, error):
                    kit.review_pair(self.full, self.demo, self.root)
        del data["pairedRun"]
        demo.write_text(json.dumps(data))
        kit.qa.review(demo, originals["Demo"])
        with self.assertRaisesRegex(kit.release.Invalid, "original paired kit"):
            kit.review_pair(self.full, self.demo, self.root)
        demo.write_text(json.dumps(dict(data, pairedRun={"session": "bad"})))
        with self.assertRaisesRegex(kit.release.Invalid, "Invalid paired"):
            kit.review_pair(self.full, self.demo, self.root)
        demo.write_text(json.dumps(dict(data, engine="6000.7.1f1")))
        with self.assertRaisesRegex(kit.release.Invalid, "engine"):
            kit.review_pair(self.full, self.demo, self.root)

    def test_mixed_builds_or_swapped_products_rejected(self):
        with self.assertRaises(kit.release.Invalid):
            kit.pack(self.demo, self.full, self.out)
        build = json.loads(self.record.read_text())
        name = kit.release.archive_name(kit.qa.WIN, True)
        build["zipSha256"]["demo"][name] = "a" * 64
        self.record.write_text(json.dumps(build))
        with self.assertRaises(kit.release.Invalid):
            kit.pack(self.full, self.demo, self.out)
        self.assertFalse(self.out.exists())

    def test_changed_file_during_export_cannot_leave_partial_zip(self):
        (self.demo / "Packages" / kit.release.archive_name(kit.qa.WIN, True)).write_bytes(b"new demo")
        with self.assertRaisesRegex(kit.release.Invalid, "during export"):
            kit.pack(self.full, self.demo, self.out)
        self.assertFalse(self.out.exists())

    def test_corrupt_second_package_or_script_stops_before_first_play(self):
        self.prepare()
        for name in ("Demo/manifest.json", "Demo/Next-Station-Japan-Demo-Windows-x64.zip",
                     "Tools/steam_release.py", "Tools/check_windows.py", "Tools/windows_kit.py"):
            path = self.root / name
            original = path.read_bytes()
            path.write_bytes(b"changed")
            with self.assertRaises(kit.release.Invalid):
                kit.play(self.root)
            path.write_bytes(original)
        self.runner.assert_not_called()
        self.guest.assert_not_called()

    def test_prior_report_or_occupied_demo_save_prevents_both_runs(self):
        self.prepare()
        report = self.root / "Demo-WindowsQA.json"
        report.write_text("earlier")
        with self.assertRaises(kit.release.Invalid):
            kit.play(self.root)
        self.assertEqual(report.read_text(), "earlier")
        report.unlink()
        self.guest.side_effect = [(0, set(), 0), (0, set(), 1)]
        with self.assertRaisesRegex(kit.release.Invalid, "Demo already"):
            kit.play(self.root)
        self.runner.assert_not_called()

    def test_stop_if_first_edition_fails(self):
        self.prepare()
        self.runner.return_value = 1
        with self.assertRaisesRegex(kit.release.Invalid, "Full rides failed"):
            kit.play(self.root)
        self.runner.assert_called_once()

    def test_play_is_opt_in_and_requires_windows(self):
        self.prepare()
        self.runner.assert_not_called()
        with patch.object(kit.sys, "platform", "darwin"), self.assertRaisesRegex(kit.release.Invalid, "Windows PC"):
            kit.play(self.root)
        self.runner.assert_not_called()


if __name__ == "__main__":
    unittest.main()
