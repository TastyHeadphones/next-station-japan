"""Offline regression checks for Steam staging. Run with python3 -B Tools/steam_release_test.py."""
import argparse
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch
import zipfile

import steam_release as release


class ReleaseChecks(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)

    def test_no_sample_blank_or_vdf_injection_ids(self):
        for value in ("", "0", "480", "0480", "4294967296", "-1", " 123", None, "123\n", '123"{}'):
            with self.assertRaises(release.Invalid, msg=str(value)):
                release.number(value)
        self.assertEqual("4294967295", release.number("4294967295"))

    def test_preview_is_default_and_depots_are_separate(self):
        scripts = self.root / "scripts"
        release.steam_scripts(scripts, "90000", {"Windows": "90001", "macOS": "90002"}, "0.4.0")
        preview = (scripts / "app_preview.vdf").read_text()
        self.assertIn('"Preview" "1"', preview)
        self.assertFalse((scripts / "app_upload.vdf").exists())
        self.assertNotIn("SetLive", preview)
        for depot, os_name in [("90001", "Windows"), ("90002", "macOS")]:
            self.assertIn(f'"{depot}" "depot_{depot}.vdf"', preview)
            text = (scripts / f"depot_{depot}.vdf").read_text()
            self.assertIn(f'"ContentRoot" "../content/{os_name}"', text)
            self.assertIn('"Recursive" "1"', text)
            self.assertIn('"DepotPath" "."', text)
            self.assertIn('"FileExclusion" "steam_appid.txt"', text)

    def test_explicit_upload_script_never_sets_a_live_branch(self):
        scripts = self.root / "scripts"
        release.steam_scripts(scripts, "90000", {"Windows": "90001"}, "1.0", upload=True)
        text = (scripts / "app_upload.vdf").read_text()
        self.assertIn('"Preview" "0"', text)
        self.assertNotIn("SetLive", text)
        self.assertEqual(text.replace('"Preview" "0"', '"Preview" "1"'), (scripts / "app_preview.vdf").read_text())

    def test_colliding_depots_do_not_write_scripts(self):
        scripts = self.root / "scripts"
        with self.assertRaises(release.Invalid):
            release.steam_scripts(scripts, "90000", {"Windows": "90001", "macOS": "90001"}, "0.4.0")
        self.assertFalse(scripts.exists())

    def test_nested_development_files_and_links_block_staging(self):
        data = self.root / "player"
        data.mkdir()
        for file in ["STEAM_APPID.TXT", "foo.PDB", "password.pfx", ".env", "config.vdf", "ssfn111"]:
            bad = data / file
            bad.touch()
            with self.assertRaises(release.Invalid):
                release.check_tree(self.root)
            bad.unlink()
        (data / "unsafe").symlink_to(self.root / "secrets")
        with self.assertRaises(release.Invalid):
            release.check_tree(self.root)

    def test_backup_folder_removed_but_unknown_root_items_rejected(self):
        source, dest = self.root / "source", self.root / "dest"
        (source / (release.GAME + "_BackUpThisFolder_ButDontShipItWithYourGame")).mkdir(parents=True)
        (source / "UnityPlayer.dll").touch()
        release.copy_player(source, dest, "Windows")
        self.assertEqual([p.name for p in dest.iterdir()], ["UnityPlayer.dll"])
        (source / "notes.txt").touch()
        with self.assertRaises(release.Invalid):
            release.copy_player(source, self.root / "second", "Windows")

    def test_null_and_skipped_test_runs_do_not_pass(self):
        xml = '<test-run result="Passed" total="1" passed="1" skipped="0" inconclusive="0" failed="0">' \
              '<test-suite type="Assembly" name="{}"><test-case result="Passed"/></test-suite></test-run>'
        for mode, assembly in release.TESTS.items():
            (self.root / f"{mode}.xml").write_text(xml.format(assembly))
        self.assertEqual(release.test_records(self.root)["EditMode"]["passed"], 1)
        for invalid in ('<test-run result="Passed"/>', xml.format("Other.dll"),
                        xml.format("Shiosai.Play.dll").replace('skipped="0"', 'skipped="1"'),
                        xml.format("Shiosai.Play.dll").replace('test-case result="Passed"', 'test-case result="Failed"')):
            (self.root / "PlayMode.xml").write_text(invalid)
            with self.assertRaises(release.Invalid):
                release.test_records(self.root)

    def test_commercial_receipt_and_identity_bind_the_game_assembly(self):
        with patch.object(release, "ROOT", self.root), patch.object(release, "win64"):
            (self.root / "Licenses").mkdir()
            (self.root / "Docs").mkdir()
            (self.root / "Docs/First-journey.txt").write_text("guide")
            (self.root / "First-journey.txt").write_text("guide")
            (self.root / "ProjectSettings").mkdir()
            (self.root / "ProjectSettings/ProjectVersion.txt").write_text("m_EditorVersion: 6000.7.0f1")
            data = self.root / (release.GAME + "_Data")
            (data / "Managed").mkdir(parents=True)
            (data / "StreamingAssets").mkdir()
            for name in ("Managed/Shiosai.dll", "Managed/Mirror.dll", "Managed/FizzySteamworks.dll",
                         "Managed/com.rlabrecque.steamworks.net.dll", "globalgamemanagers", "level0",
                         "resources.assets", "boot.config"):
                (data / name).write_bytes(b"placeholder")
            marker = data / "StreamingAssets/nsj-steam.txt"
            marker.write_text("480")
            with self.assertRaises(release.Invalid):
                release.validate_player(self.root, "Windows", "90000", self.root, "1.0")
            marker.write_text("90000")
            (data / "Managed/Shiosai.dll").write_bytes("nsj-steam.txt-nsj-client".encode("utf-16-le"))
            with self.assertRaisesRegex(release.Invalid, "NSJ_STEAM_RELEASE"):
                release.validate_player(self.root, "Windows", "90000", self.root, "1.0")
            (data / "Managed/Shiosai.dll").write_bytes("nsj-steam.txt".encode("utf-16-le"))
            receipt = {"appId": "90000", "platform": "Windows", "version": "1.0", "unity": "6000.7.0f1",
                       "assemblySha256": release.checksum(data / "Managed/Shiosai.dll")}
            (self.root / "SteamWindows.json").write_text(json.dumps(receipt))
            release.validate_player(self.root, "Windows", "90000", self.root, "1.0")
            (data / "Managed/Shiosai.dll").write_bytes("nsj-steam.txt different build".encode("utf-16-le"))
            with self.assertRaisesRegex(release.Invalid, "receipt mismatch"):
                release.validate_player(self.root, "Windows", "90000", self.root, "1.0")
            mixed = data / "Managed/Shiosai.dll"
            mixed.write_bytes("nsj-steam.txt OtemachiDemo".encode("utf-16-le"))
            receipt["assemblySha256"] = release.checksum(mixed)
            (self.root / "SteamWindows.json").write_text(json.dumps(receipt))
            with self.assertRaisesRegex(release.Invalid, "NSJ_OTEMACHI_DEMO"):
                release.validate_player(self.root, "Windows", "90000", self.root, "1.0")

    def test_demo_staging_requires_offline_runtime_and_matching_guide(self):
        base = self.root / "Windows"
        records = self.root / "Verification"
        records.mkdir()
        for mode, assembly in release.TESTS.items():
            (records / f"{mode}.xml").write_text(
                '<test-run result="Passed" total="1" passed="1" skipped="0" inconclusive="0" failed="0">'
                f'<test-suite type="Assembly" name="{assembly}"><test-case result="Passed"/></test-suite></test-run>')
        data = base / (release.GAME + "_Data")
        (data / "Managed").mkdir(parents=True)
        for name in ("Managed/Mirror.dll", "Managed/FizzySteamworks.dll", "Managed/com.rlabrecque.steamworks.net.dll",
                     "globalgamemanagers", "level0", "resources.assets", "boot.config"):
            (data / name).write_bytes(b"placeholder")
        code = data / "Managed/Shiosai.dll"
        code.write_bytes(release.DEMO_PREFIX)
        (self.root / "Licenses").mkdir()
        (self.root / "ProjectSettings").mkdir()
        (self.root / "ProjectSettings/ProjectSettings.asset").write_text("bundleVersion: 0.4.0")
        (self.root / "Docs").mkdir()
        (self.root / "Docs/Demo-journey.txt").write_text("solo guide")
        guide = base / "Demo-journey.txt"
        guide.write_text("solo guide")
        out = self.root / "Packages"
        args = argparse.Namespace(command="demo", builds=self.root, windows_only=True, out=out)
        with patch.object(release, "ROOT", self.root), patch.object(release, "win64"), patch("builtins.print"):
            release.stage(args)
            release.verify(out)
            self.assertFalse((out / "scripts").exists())
            info = json.loads((out / "manifest.json").read_text())
            self.assertEqual(("demo", None, {}), (info["edition"], info["appId"], info["depots"]))
            with zipfile.ZipFile(out / "Next-Station-Japan-Demo-Windows-x64.zip") as z:
                self.assertEqual(z.read("Windows/Demo-journey.txt"), b"solo guide")
                self.assertNotIn("Windows/First-journey.txt", z.namelist())
            args.out = self.root / "Rejected"
            for invalid in ("Local", "OtemachiDemo-nsj-host", "OtemachiDemo-nsj-client", "OtemachiDemo-nsj-steam.txt"):
                code.write_bytes(invalid.encode("utf-16-le"))
                with self.assertRaisesRegex(release.Invalid, "NSJ_OTEMACHI_DEMO|offline"):
                    release.stage(args)
                self.assertFalse(args.out.exists())
            code.write_bytes(release.DEMO_PREFIX)
            guide.write_text("full version")
            with self.assertRaisesRegex(release.Invalid, "Outdated player guide"):
                release.stage(args)
            guide.rename(base / "First-journey.txt")
            args.command = "local"
            with self.assertRaisesRegex(release.Invalid, "NSJ_OTEMACHI_DEMO"):
                release.stage(args)

    def test_changed_or_added_content_fails_verification(self):
        (self.root / "content").mkdir()
        content = self.root / "content/game"
        content.write_bytes(b"original")
        release.steam_scripts(self.root / "scripts", "90000", {"Windows": "90001"}, "1.0")
        report = {"appId": "90000", "files": release.hashes(self.root), "archives": {}}
        (self.root / "manifest.json").write_text(json.dumps(report))
        release.verify(self.root)
        content.write_bytes(b"replacement")
        with self.assertRaises(release.Invalid):
            release.verify(self.root)
        content.write_bytes(b"original")
        (self.root / "scripts/extra.vdf").write_text("change")
        with self.assertRaises(release.Invalid):
            release.verify(self.root)


if __name__ == "__main__":
    unittest.main()
