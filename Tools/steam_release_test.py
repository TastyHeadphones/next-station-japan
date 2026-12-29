"""Offline regression checks for Steam staging. Run with python3 -B Tools/steam_release_test.py."""
import argparse
from contextlib import contextmanager
import json
import os
from pathlib import Path
import plistlib
import shutil
import stat
import struct
import sys
import tempfile
import time
import unittest
from unittest.mock import patch
import warnings
import zipfile

import steam_release as release


class ReleaseChecks(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)

    def player_metadata(self, data, version, target=19):
        (self.root / "ProjectSettings").mkdir(exist_ok=True)
        (self.root / "ProjectSettings/ProjectVersion.txt").write_text("m_EditorVersion: 6000.7.0f1")
        (data / "app.info").write_text("Shiosai Works\nNext Station: Japan")
        (data / "Resources").mkdir(exist_ok=True)
        for name in ("globalgamemanagers", "level0", "Resources/unity default resources",
                     "Resources/unity_builtin_extra", "globalgamemanagers.assets", "sharedassets0.assets",
                     "resources.assets"):
            header = bytearray(48)
            struct.pack_into(">I", header, 8, 26)
            header.extend(b"6000.7.0f1\0" + struct.pack("<I", target) + b"\0")
            if name == "globalgamemanagers":
                header.extend(struct.pack("<I", len(version)) + version.encode())
            if name.endswith(".assets"):
                stream = name + ".resS"
                # Two blocks in physical order 0, 16, with padding. The
                # serialized records may list those blocks in either order.
                for offset, length in ((16, 29), (0, 13)):
                    header.extend(struct.pack("<QII", offset, length, len(stream)) + stream.encode())
                (data / stream).write_bytes(b"x"*48)
            struct.pack_into(">Q", header, 24, len(header))
            (data / name).write_bytes(header)
        managed = data / "Managed"
        managed.mkdir(exist_ok=True)
        names = ["Shiosai.dll", "Unity.Cinemachine.dll", "UnityEngine.CoreModule.dll", "Mirror.dll",
                 "FizzySteamworks.dll", "com.rlabrecque.steamworks.net.dll"]
        for name in names + ["mscorlib.dll", "System.dll", "System.Core.dll", "netstandard.dll"]:
            if not (managed / name).exists():
                (managed / name).write_bytes(b"assembly")
        (data / "ScriptingAssemblies.json").write_text(json.dumps(dict(names=names, types=[16]*len(names))))
        (data / "RuntimeInitializeOnLoads.json").write_text(
            '{"root":[{"assemblyName":"Shiosai","nameSpace":"Mirror","className":"GeneratedNetworkCode",'
            '"methodName":"InitReadWriters","loadTypes":1,"isUnityClass":false}]}')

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
        for file in ["STEAM_APPID.TXT", "foo.PDB", "password.pfx", ".env", "config.vdf", "ssfn111",
                     "SteamGuard.bin", "credentials.ini", "loginusers.vdf", "publisher-api_key.txt", "id_ed25519",
                     "Shiosai.NetworkLab.dll", "SHIOSAI.EDIT.DLL", "settings.json", ".netrc", "SteamCMD",
                     "Start-silent.cmd", "Start-silent.command"]:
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

    def test_commercial_start_fingerprints_sources_and_requires_fresh_root(self):
        for name in ["Assets", "Packages", "ProjectSettings", "Licenses", "Docs"]:
            (self.root / name).mkdir()
        source = self.root / "Assets/Journey.cs"
        source.write_text("v1")
        (self.root / "Docs/First-journey.txt").write_text("guide")
        (self.root / "Docs/Demo-journey.txt").write_text("solo guide")
        (self.root / "Docs/Playtest-journey.txt").write_text("test guide")
        output = self.root / "Builds"
        records = output / "Verification"
        with patch.object(release, "ROOT", self.root), patch("builtins.print"):
            release.begin(output)
            with self.assertRaisesRegex(release.Invalid, "fresh"):
                release.begin(output)
            with self.assertRaisesRegex(release.Invalid, "receipt"):
                release.commercial_run(records, ["Windows"])
            (records / "SteamWindows.json").write_text("{}")
            source.touch()
            self.assertEqual(release.commercial_run(records, ["Windows"])[0]["sourceSha256"],
                             release.source_fingerprint())
            for path in (source, self.root / "Docs/First-journey.txt", self.root / "Docs/Demo-journey.txt",
                         self.root / "Docs/Playtest-journey.txt"):
                original = path.read_bytes()
                path.write_text("v2")
                with self.assertRaisesRegex(release.Invalid, "changed"):
                    release.commercial_run(records, ["Windows"])
                path.write_bytes(original)

    def test_stale_filtered_wrong_platform_or_post_build_tests_rejected(self):
        for mode, assembly in release.TESTS.items():
            xml = ('<test-run result="Passed" passed="1" total="1" failed="0" skipped="0" inconclusive="0" '
                   'start-time="2025-01-01 00:00:00Z" end-time="2025-01-01 00:00:05Z">'
                   f'<test-suite type="Assembly" name="{assembly}" testcasecount="1">'
                   f'<properties><property name="platform" value="{mode}"/></properties>'
                   '<test-case result="Passed"/></test-suite></test-run>')
            (self.root / f"{mode}.xml").write_text(xml)
        start = 1735689600
        release.test_records(self.root, (start, start + 5))
        for window in ((start + 1, start + 10), (start - 1, start + 4)):
            with self.assertRaisesRegex(release.Invalid, "Stale"):
                release.test_records(self.root, window)
        for bad in (xml.replace('testcasecount="1"', 'testcasecount="2"'),
                    xml.replace('value="PlayMode"', 'value="EditMode"')):
            (self.root / "PlayMode.xml").write_text(bad)
            with self.assertRaises(release.Invalid):
                release.test_records(self.root)

    def test_serialized_version_engine_platform_and_lab_registration(self):
        with patch.object(release, "ROOT", self.root):
            self.player_metadata(self.root, "0.4.10")
            release.player_identity(self.root, "Windows", "0.4.10")
            with self.assertRaisesRegex(release.Invalid, "does not match"):
                release.player_identity(self.root, "Windows", "0.4.1")
            with self.assertRaisesRegex(release.Invalid, "build target"):
                release.player_identity(self.root, "macOS", "0.4.10")
            (self.root / "ProjectSettings/ProjectVersion.txt").write_text("m_EditorVersion: 6000.7.1f1")
            with self.assertRaisesRegex(release.Invalid, "Unity version"):
                release.player_identity(self.root, "Windows", "0.4.10")
            self.player_metadata(self.root, "0.4.10", 2)
            (self.root / "ScriptingAssemblies.json").write_text(
                '{"names":["Shiosai.dll","Shiosai.NetworkLab.dll"]}')
            with self.assertRaisesRegex(release.Invalid, "lab"):
                release.player_identity(self.root, "macOS", "0.4.10")

    def test_unity_scene_and_asset_files_need_correct_lengths_and_targets(self):
        for platform, target in (("Windows", 19), ("macOS", 2)):
            self.player_metadata(self.root, "0.5.4", target)
            def inspect():
                release.player_identity(self.root, platform, "0.5.4", packaged=True)
            inspect()
            for name in ("globalgamemanagers", "level0", "Resources/unity default resources",
                         "Resources/unity_builtin_extra", "globalgamemanagers.assets", "sharedassets0.assets",
                         "resources.assets"):
                with self.subTest(platform=platform, name=name):
                    file = self.root / name
                    original = file.read_bytes()
                    file.write_bytes(original[:-1])
                    with self.assertRaisesRegex(release.Invalid, "serialized file"):
                        inspect()
                    file.write_bytes(original)
            file = self.root / "resources.assets"
            other = 19 if target == 2 else 2
            file.write_bytes(file.read_bytes().replace(b"6000.7.0f1\0" + bytes([target]),
                                                      b"6000.7.0f1\0" + bytes([other])))
            with self.assertRaisesRegex(release.Invalid, "build target"):
                inspect()

    def test_reject_missing_truncated_or_mismatched_texture_stream_before_preview(self):
        with self.commercial_fixture() as (args, data):
            for name in ("resources.assets.resS", "sharedassets0.assets.resS", "globalgamemanagers.assets.resS"):
                path = data / name
                original = path.read_bytes()
                for length, error in [(None, "Missing or empty"), (44, "stream range"),
                                      (47, "stream size"), (64, "stream size")]:
                    with self.subTest(name=name, length=length):
                        if length is None:
                            path.unlink()
                        else:
                            path.write_bytes(b"x"*length)
                        with self.assertRaisesRegex(release.Invalid, error):
                            release.stage(args)
                        self.assertFalse(args.out.exists())
                path.write_bytes(original)
            release.stage(args)
            # Broken content must also fail a standalone recheck after a
            # repack has regenerated all the outer integrity records.
            stream = args.out / "content/Windows" / data.name / "resources.assets.resS"
            stream.write_bytes(original[:27])
            release.archive(args.out, "Windows")
            manifest = args.out / "manifest.json"
            info = json.loads(manifest.read_text())
            archive = next(args.out.glob("*.zip"))
            digest = release.checksum(archive)
            info.update(files=release.hashes(args.out), archives={archive.name: digest})
            manifest.write_text(json.dumps(info))
            (args.out / "SHA256SUMS").write_text(f"{digest}  {archive.name}\n")
            with self.assertRaisesRegex(release.Invalid, "stream range"):
                release.verify(args.out)

    def test_unchanged_size_cannot_hide_overlapping_gapped_or_unreferenced_streams(self):
        self.player_metadata(self.root, "0.5.4")
        path = self.root / "resources.assets"
        index = path.read_bytes()
        for field, value in (("<Q", 0), ("<Q", 17), ("<Q", 1 << 63), ("<I", 0), ("<I", 48)):
            with self.subTest(field=field, value=value):
                changed = bytearray(index)
                struct.pack_into(field, changed, 64 if field == "<Q" else 72, value)
                path.write_bytes(changed)
                with self.assertRaisesRegex(release.Invalid, "stream range"):
                    release.check_unity_files(self.root, "Windows", b"6000.7.0f1")
        path.write_bytes(index.replace(b".resS", b".lost"))
        with self.assertRaisesRegex(release.Invalid, "stream size"):
            release.check_unity_files(self.root, "Windows", b"6000.7.0f1")

    def test_unity_registered_dependencies_and_runtime_hooks_must_exist(self):
        with self.commercial_fixture() as (args, data):
            for name in ("Unity.Cinemachine.dll", "UnityEngine.CoreModule.dll", "mscorlib.dll", "System.dll"):
                path = data / "Managed" / name
                original = path.read_bytes()
                path.unlink()
                with self.assertRaisesRegex(release.Invalid, "Missing Windows managed assemblies"):
                    release.stage(args)
                path.write_bytes(b"")
                with self.assertRaisesRegex(release.Invalid, "Empty or unexpected"):
                    release.stage(args)
                path.write_bytes(original)
            init = data / "RuntimeInitializeOnLoads.json"
            init.unlink()
            with self.assertRaisesRegex(release.Invalid, "Missing or empty"):
                release.stage(args)
            for broken in ('{}', '{"root":[]}', '{"root":[{"assemblyName":"Shiosai.NetworkLab"}]}'):
                init.write_text(broken)
                with self.assertRaisesRegex(release.Invalid, "initialization"):
                    release.stage(args)
            self.assertFalse(args.out.exists())

    def test_consistent_registration_lists_cannot_silently_omit_game_dependencies(self):
        with self.commercial_fixture(playtest=True) as (args, data):
            index = data / "ScriptingAssemblies.json"
            original = json.loads(index.read_text())
            names = original["names"]
            for registered, expected in (
                (names[:-1], "Unregistered"), (names + ["mirror.DLL"], "Invalid"),
                (names + ["../unavailable.dll"], "Missing Windows managed assemblies"),
            ):
                index.write_text(json.dumps(dict(names=registered, types=[16]*len(registered))))
                with self.assertRaisesRegex(release.Invalid, expected):
                    release.stage(args)
            index.write_text(json.dumps(original))
            hooks = data / "RuntimeInitializeOnLoads.json"
            hooks.write_text(hooks.read_text().replace("InitReadWriters", "DifferentMethod"))
            with self.assertRaisesRegex(release.Invalid, "Mirror startup registration"):
                release.stage(args)
            self.assertFalse(args.out.exists())

    @contextmanager
    def commercial_fixture(self, demo=False, playtest=False):
        # Synthetic fixture. No real player is rebranded, signed, launched or sent.
        for name in ("Assets", "Packages", "ProjectSettings", "Licenses", "Docs"):
            (self.root / name).mkdir()
        (self.root / "ProjectSettings/ProjectVersion.txt").write_text("m_EditorVersion: 6000.7.0f1")
        (self.root / "ProjectSettings/ProjectSettings.asset").write_text("bundleVersion: 0.4.1")
        (self.root / "Docs/First-journey.txt").write_text("guide")
        (self.root / "Docs/Demo-journey.txt").write_text("solo guide")
        (self.root / "Docs/Playtest-journey.txt").write_text("test guide")
        builds = self.root / ("SteamPlaytest" if playtest else "SteamDemo" if demo else "Steam")
        records, out = builds / "Verification", builds / "Preview"
        ids = {"NSJ_STEAM_APP_ID": "90000", "NSJ_STEAM_DEMO_APP_ID": "90010",
               "NSJ_STEAM_PLAYTEST_APP_ID": "90020"}
        command = "steam-playtest" if playtest else "steam-demo" if demo else "steam"
        app = ids[release.APP_VARIABLE[command]]
        with patch.object(release, "ROOT", self.root), patch("builtins.print"), patch.dict(os.environ, ids):
            release.begin(builds)
            stamp = time.strftime("%Y-%m-%d %H:%M:%SZ", time.gmtime())
            for mode, assembly in release.TESTS.items():
                (records / f"{mode}.xml").write_text(
                    f'<test-run start-time="{stamp}" end-time="{stamp}" result="Passed" passed="1" total="1" '
                    f'failed="0" skipped="0" inconclusive="0"><test-suite type="Assembly" name="{assembly}">'
                    f'<properties><property name="platform" value="{mode}"/></properties>'
                    '<test-case result="Passed"/></test-suite></test-run>')
            base = builds / "Windows"
            data = base / (release.GAME + "_Data")
            (data / "StreamingAssets").mkdir(parents=True)
            (data / "Managed").mkdir()
            self.player_metadata(data, "0.4.1")
            (base / "Licenses").mkdir()
            (base / release.guide_name(demo, playtest)).write_text("test guide" if playtest else "solo guide" if demo else "guide")
            for file in [base / (release.GAME + ".exe"), base / "UnityPlayer.dll",
                         base / "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll",
                         data / "Plugins/x86_64/steam_api64.dll", data / "Plugins/x86_64/lib_burst_generated.dll"]:
                file.parent.mkdir(parents=True, exist_ok=True)
                file.write_bytes(b"MZ" + b"\0"*58 + struct.pack("<I", 64) + b"PE\0\0\x64\x86")
            (data / "boot.config").write_bytes(b"fixture")
            (data / "StreamingAssets/nsj-steam.txt").write_text(app)
            assembly = data / "Managed/Shiosai.dll"
            # The offline switch disables Steam for a no-access screen check.
            # It never enables the local KCP transport.
            code = "nsj-steam.txt -nsj-offline" + (" SteamPlaytest." if playtest else "")
            assembly.write_bytes(release.DEMO_PREFIX if demo else code.encode("utf-16-le"))
            receipt = {
                "appId": app, "platform": "Windows", "version": "0.4.1",
                "unity": "6000.7.0f1", "assemblySha256": release.checksum(assembly)}
            if playtest:
                receipt["playtest"] = True
            (records / ("SteamPlaytestWindows.json" if playtest else "SteamWindows.json")).write_text(json.dumps(receipt))
            args = argparse.Namespace(command=command, builds=builds,
                                      windows_only=True, out=out, app_id=app, windows_depot=str(int(app)+1),
                                      mac_depot=None, upload_script=False)
            yield args, data

    def test_commercial_run_to_preview_uses_only_approved_depot_files(self):
        with self.commercial_fixture() as (args, data):
            builds, out = args.builds, args.out
            release.stage(args)
            release.verify(out)
            self.assertFalse((out / "scripts/app_upload.vdf").exists())
            self.assertFalse(any((out / "content").rglob("*.xml")))
            with zipfile.ZipFile(out / release.archive_name("Windows", False)) as z:
                self.assertFalse(any(p.endswith((".command", ".cmd")) for p in z.namelist()))
            self.assertEqual(json.loads((out / "manifest.json").read_text())["verification"]["sourceSha256"],
                             release.source_fingerprint())
            args.out = builds / "Rejected"
            (data / "StreamingAssets/personal.txt").write_text("unrelated notes")
            with self.assertRaisesRegex(release.Invalid, "Unexpected depot document"):
                release.stage(args)
            self.assertFalse(args.out.exists())

    def test_candidate_requires_reviewed_preview_with_same_depots_player_and_evidence(self):
        with self.commercial_fixture() as (args, data):
            preview = args.out
            args.upload_script = True
            args.out = args.builds / "Candidate"
            with self.assertRaisesRegex(release.Invalid, "Missing reviewed preview"):
                release.stage(args)
            self.assertFalse(args.out.exists())
            release.stage(argparse.Namespace(**dict(vars(args), upload_script=False, out=preview)))
            for target in ("depot", "scene", "evidence"):
                with self.subTest(target=target):
                    if target == "depot":
                        args.windows_depot = "90003"
                    else:
                        path = data / "level0" if target == "scene" else args.builds / "Verification/EditMode.xml"
                        original = path.read_bytes()
                        path.write_bytes(original[:-1] + b"x" if target == "scene" else original + b"\n")
                    with self.assertRaisesRegex(release.Invalid, "differs from reviewed preview"):
                        release.stage(args)
                    self.assertFalse(args.out.exists())
                    if target == "depot":
                        args.windows_depot = "90001"
                    else:
                        path.write_bytes(original)
            # A different ZIP modification timestamp is fine if the payload is unchanged.
            os.utime(data / "level0", (1_700_000_000, 1_700_000_000))
            release.stage(args)
            report = release.verify(args.out, preview)
            self.assertEqual(report["reviewedPreview"]["manifestSha256"], release.checksum(preview / "manifest.json"))
            self.assertNotEqual(report["archives"], release.verify(preview)["archives"])
            with self.assertRaisesRegex(release.Invalid, "preview-only"):
                release.verify(args.out, args.out)
            with self.assertRaisesRegex(release.Invalid, "only to an upload candidate"):
                release.verify(preview, preview)
            # Retain the same pass count but substitute evidence after staging.
            report["tests"]["EditMode"]["sha256"] = "f"*64
            (args.out / "manifest.json").write_text(json.dumps(report))
            with self.assertRaisesRegex(release.Invalid, "differs from reviewed preview"):
                release.verify(args.out)

    def test_custom_preview_path_cli_checks_reviewed_files_and_exact_manifest(self):
        with self.commercial_fixture() as (args, _):
            args.out = args.builds / "Publisher review"
            release.stage(args)
            candidate = args.builds / "Candidate"
            review = ["--reviewed-preview", str(args.out)]
            stage = ["steam_release.py", "steam", "--builds", str(args.builds), "--windows-only",
                     "--windows-depot", args.windows_depot, "--out", str(candidate), *review]
            with patch("sys.argv", stage), patch("sys.stderr"), self.assertRaises(SystemExit):
                release.main()
            self.assertFalse(candidate.exists())
            with patch("sys.argv", stage + ["--upload-script"]):
                release.main()
            with patch("sys.argv", ["steam_release.py", "verify", "--out", str(candidate), *review]):
                release.main()
            path = args.out / "manifest.json"
            path.write_bytes(path.read_bytes() + b"\n")
            with self.assertRaisesRegex(release.Invalid, "different preview manifest"):
                release.verify(candidate, args.out)
            (args.out / "content/Windows/UnityPlayer.dll").write_bytes(b"changed after review")
            with self.assertRaisesRegex(release.Invalid, "Staged content"):
                release.verify(candidate, args.out)

    def test_candidate_cannot_be_staged_inside_the_preview(self):
        with self.commercial_fixture() as (args, _):
            release.stage(args)
            preview = args.out
            args.out = preview / "content/Windows/Candidate"
            args.upload_script = True
            with self.assertRaisesRegex(release.Invalid, "inside the reviewed preview"):
                release.stage(args)
            release.verify(preview)

    def test_playtest_preview_and_explicit_candidate_are_separate(self):
        with self.commercial_fixture(playtest=True) as (args, data):
            out = args.out
            argv = ["steam_release.py", "steam-playtest", "--builds", str(args.builds), "--windows-only",
                    "--windows-depot", args.windows_depot, "--out", str(out)]
            with patch("sys.argv", argv + ["--u"]), patch("sys.stderr"), self.assertRaises(SystemExit):
                release.main()
            self.assertFalse(out.exists())
            with patch("sys.argv", argv):
                release.main()
            with patch.dict(os.environ, {}, clear=True):
                release.verify(out)
            info = json.loads((out / "manifest.json").read_text())
            self.assertEqual(("steam-playtest", "90000", "90010", "90020", {"Windows": "90021"}),
                             (info["edition"], info["fullAppId"], info["demoAppId"], info["appId"], info["depots"]))
            preview = (out / "scripts/app_preview.vdf").read_text()
            self.assertIn('"Preview" "1"', preview)
            self.assertIn('"AppID" "90020"', preview)
            self.assertIn("Next Station Japan Playtest 0.4.1", preview)
            for banned in ("90000", "90010", "SetLive"):
                self.assertNotIn(banned, preview)
            self.assertFalse((out / "scripts/app_upload.vdf").exists())
            with zipfile.ZipFile(out / "Next-Station-Japan-Playtest-Windows-x64.zip") as z:
                self.assertFalse(any(p.endswith((".command", ".cmd")) for p in z.namelist()))
                self.assertEqual(z.read("Windows/Playtest-journey.txt"), b"test guide")
                self.assertEqual(z.read(f"Windows/{data.name}/StreamingAssets/nsj-steam.txt"), b"90020")
                self.assertNotIn("Windows/First-journey.txt", z.namelist())
                self.assertNotIn("Windows/Demo-journey.txt", z.namelist())
                self.assertEqual({p for p in z.namelist() if p.endswith((".json", ".xml"))},
                                 {f"Windows/{data.name}/{n}.json" for n in
                                  ("ScriptingAssemblies", "RuntimeInitializeOnLoads")})
            args.out = args.builds / "Candidate"
            args.upload_script = True
            del os.environ["NSJ_STEAM_DEMO_APP_ID"]
            release.stage(args)
            release.verify(args.out)
            self.assertIsNone(json.loads((args.out / "manifest.json").read_text())["demoAppId"])
            upload = (args.out / "scripts/app_upload.vdf").read_text()
            self.assertEqual(preview.replace('"Preview" "1"', '"Preview" "0"'), upload)

    def test_playtest_rejects_missing_or_colliding_app_and_depot_ids(self):
        with self.commercial_fixture(playtest=True) as (args, _):
            for full, demo, trial, override, depot in [
                (None, None, "90020", "90020", "90021"), ("90000", None, None, "90020", "90021"),
                ("480", None, "90020", "90020", "90021"), ("90000", "480", "90020", "90020", "90021"),
                ("90000", "", "90020", "90020", "90021"), ("90000", None, "480", "480", "90021"),
                ("90020", "90010", "90020", "90020", "90021"), ("90000", "90020", "90020", "90020", "90021"),
                ("90000", "90000", "90020", "90020", "90021"), ("90000", None, "90020", "90000", "90021"),
                ("90000", "90010", "90020", "90020", "90000"), ("90000", "90010", "90020", "90020", "90010"),
                ("90000", "90010", "90020", "90020", "90020"),
            ]:
                ids = dict(NSJ_STEAM_APP_ID=full, NSJ_STEAM_DEMO_APP_ID=demo, NSJ_STEAM_PLAYTEST_APP_ID=trial)
                env = {k: v for k, v in ids.items() if v is not None}
                args.app_id, args.windows_depot = override, depot
                with self.subTest(env=env, override=override, depot=depot), patch.dict(os.environ, env, clear=True):
                    with self.assertRaises(release.Invalid):
                        release.stage(args)
                    self.assertFalse(args.out.exists())

    def test_playtest_requires_own_receipt_and_release_runtime(self):
        with self.commercial_fixture(playtest=True) as (args, data):
            receipt = args.builds / "Verification/SteamPlaytestWindows.json"
            old = receipt.with_name("SteamWindows.json")
            receipt.rename(old)
            with self.assertRaisesRegex(release.Invalid, "Missing commercial build receipt"):
                release.stage(args)
            old.rename(receipt)
            identity = json.loads(receipt.read_text())
            for field, value in [("playtest", False), ("playtest", 1), ("appId", "90000"),
                                 ("platform", "macOS"), ("version", "0.4.2"), ("assemblySha256", "bad")]:
                receipt.write_text(json.dumps(dict(identity, **{field: value})))
                with self.subTest(field=field), self.assertRaisesRegex(release.Invalid, "receipt mismatch"):
                    release.stage(args)
            receipt.write_text(json.dumps(identity))
            marker = data / "StreamingAssets/nsj-steam.txt"
            marker.write_bytes(b"90000")
            with self.assertRaisesRegex(release.Invalid, "App ID mismatch"):
                release.stage(args)
            marker.write_bytes(b"90020")
            code = data / "Managed/Shiosai.dll"
            for bad in ["nsj-steam.txt", "SteamPlaytest.", "nsj-steam.txt SteamPlaytest",
                        *["nsj-steam.txt SteamPlaytest. " + flag for flag in
                          ("OtemachiDemo", "-nsj-client", "-nsj-host", "-nsj-tokyo", "-nsj-lab", "-nsj-retry-file")]]:
                code.write_bytes(bad.encode("utf-16-le"))
                receipt.write_text(json.dumps(dict(identity, assemblySha256=release.checksum(code))))
                with self.subTest(bad=bad), self.assertRaisesRegex(release.Invalid, "NSJ_|lab|retry"):
                    release.stage(args)
                self.assertFalse(args.out.exists())

    def test_full_game_rejects_playtest_even_with_matching_full_receipt(self):
        with self.commercial_fixture() as (args, data):
            code = data / "Managed/Shiosai.dll"
            code.write_bytes(code.read_bytes() + " SteamPlaytest.".encode("utf-16-le"))
            path = args.builds / "Verification/SteamWindows.json"
            receipt = json.loads(path.read_text())
            path.write_text(json.dumps(dict(receipt, assemblySha256=release.checksum(code))))
            with self.assertRaisesRegex(release.Invalid, "NSJ_STEAM_PLAYTEST"):
                release.stage(args)
            self.assertFalse(args.out.exists())

    def test_playtest_mac_uses_platform_specific_receipt_and_distribution_signing(self):
        with self.commercial_fixture(playtest=True) as (args, source), patch.object(release, "check_mac") as signing:
            records = args.builds / "Verification"
            base = args.builds / "macOS"
            app = base / (release.GAME + ".app")
            data = app / "Contents/Resources/Data"
            shutil.copytree(source, data)
            self.player_metadata(data, "0.4.1", target=2)
            (base / "Licenses").mkdir()
            (base / "Playtest-journey.txt").write_text("test guide")
            win = json.loads((records / "SteamPlaytestWindows.json").read_text())
            (records / "SteammacOS.json").write_text(json.dumps(dict(win, platform="macOS")))
            with self.assertRaisesRegex(release.Invalid, "Missing commercial build receipt"):
                release.commercial_run(records, ["Windows", "macOS"], playtest=True)
            (records / "SteamPlaytestmacOS.json").write_text(json.dumps(dict(win, platform="macOS")))
            release.commercial_run(records, ["Windows", "macOS"], playtest=True)
            release.validate_player(base, "macOS", "90020", records, "0.4.1", playtest=True)
            signing.assert_called_once_with(app, True, "0.4.1", demo=False)
            self.assertEqual(release.archive_name("macOS", False, True), "Next-Station-Japan-Playtest-macOS.zip")

    def test_playtest_verify_fails_after_id_script_or_runtime_substitution(self):
        with self.commercial_fixture(playtest=True) as (args, data):
            release.stage(args)
            out = args.out
            manifest = out / "manifest.json"
            metadata = json.loads(manifest.read_text())
            manifest.write_text(json.dumps(dict(metadata, demoAppId="90020")))
            with self.assertRaisesRegex(release.Invalid, "distinct"):
                release.verify(out)
            manifest.write_text(json.dumps(metadata))
            player = out / "content/Windows" / data.name
            for path, bad, reason in [
                (out / "scripts/app_preview.vdf", b"Preview 0", "SteamPipe instructions"),
                (player / "StreamingAssets/nsj-steam.txt", b"90000", "App ID mismatch"),
                (player / "Managed/Shiosai.dll", "nsj-steam.txt".encode("utf-16-le"), "NSJ_STEAM_PLAYTEST"),
            ]:
                original = path.read_bytes()
                path.write_bytes(bad)
                manifest.write_text(json.dumps(dict(metadata, files=release.hashes(out))))
                with self.assertRaisesRegex(release.Invalid, reason):
                    release.verify(out)
                path.write_bytes(original)
            manifest.write_text(json.dumps(metadata))
            archive = next(out.glob("*.zip"))
            archive.write_bytes(b"unexpected")
            with self.assertRaisesRegex(release.Invalid, "Archive changed"):
                release.verify(out)

    def test_steam_demo_cli_stages_preview_then_optional_candidate(self):
        with self.commercial_fixture(demo=True) as (args, data):
            out = args.out
            argv = ["steam_release.py", "steam-demo", "--builds", str(args.builds), "--windows-only",
                    "--windows-depot", args.windows_depot, "--out", str(out)]
            with patch("sys.argv", argv + ["--u"]), patch("sys.stderr"), self.assertRaises(SystemExit):
                release.main()
            self.assertFalse(out.exists())
            with patch("sys.argv", argv):
                release.main()
            release.verify(out)
            info = json.loads((out / "manifest.json").read_text())
            self.assertEqual(("steam-demo", "90000", "90010", {"Windows": "90011"}),
                             (info["edition"], info["fullAppId"], info["appId"], info["depots"]))
            preview = (out / "scripts/app_preview.vdf").read_text()
            self.assertIn('"Preview" "1"', preview)
            self.assertIn('"AppID" "90010"', preview)
            self.assertIn("Next Station Japan Demo 0.4.1", preview)
            self.assertNotIn("90000", preview)
            self.assertNotIn("SetLive", preview)
            self.assertFalse((out / "scripts/app_upload.vdf").exists())
            with zipfile.ZipFile(out / "Next-Station-Japan-Demo-Windows-x64.zip") as z:
                self.assertEqual(z.read("Windows/Demo-journey.txt"), b"solo guide")
                self.assertEqual(z.read(f"Windows/{data.name}/StreamingAssets/nsj-steam.txt"), b"90010")
                self.assertFalse(any(p.endswith((".command", ".cmd")) for p in z.namelist()))
                self.assertNotIn("Windows/First-journey.txt", z.namelist())
            with self.assertRaisesRegex(release.Invalid, "Already exists"):
                release.stage(args)
            args.out = args.builds / "Candidate"
            args.upload_script = True
            release.stage(args)
            with patch.dict(os.environ, {}, clear=True):
                release.verify(args.out)
            upload = (args.out / "scripts/app_upload.vdf").read_text()
            self.assertEqual(preview.replace('"Preview" "1"', '"Preview" "0"'), upload)
            info["fullAppId"] = info["appId"]
            (out / "manifest.json").write_text(json.dumps(info))
            with self.assertRaisesRegex(release.Invalid, "distinct"):
                release.verify(out)

    def test_steam_demo_mac_requires_separate_receipt_and_commercial_signing_checks(self):
        with self.commercial_fixture(demo=True) as (args, source), patch.object(release, "check_mac") as signing:
            records = args.builds / "Verification"
            base = args.builds / "macOS"
            app = base / (release.GAME + ".app")
            data = app / "Contents/Resources/Data"
            shutil.copytree(source, data)
            self.player_metadata(data, "0.4.1", target=2)
            (base / "Licenses").mkdir()
            (base / "Demo-journey.txt").write_text("solo guide")
            with self.assertRaisesRegex(release.Invalid, "Missing commercial build receipt"):
                release.commercial_run(records, ["Windows", "macOS"])
            receipt = json.loads((records / "SteamWindows.json").read_text())
            mac = records / "SteammacOS.json"
            mac.write_text(json.dumps(receipt))
            with self.assertRaisesRegex(release.Invalid, "receipt mismatch"):
                release.validate_player(base, "macOS", args.app_id, records, "0.4.1", demo=True)
            signing.assert_not_called()
            mac.write_text(json.dumps(dict(receipt, platform="macOS")))
            release.commercial_run(records, ["Windows", "macOS"])
            release.validate_player(base, "macOS", args.app_id, records, "0.4.1", demo=True)
            signing.assert_called_once_with(app, True, "0.4.1", demo=True)

    def test_steam_demo_requires_both_assigned_ids_and_disallows_overrides(self):
        with self.commercial_fixture(demo=True) as (args, _):
            for full, demo, override, depot in [
                (None, "90010", "90010", "90011"), ("90000", None, "90010", "90011"),
                ("480", "90010", "90010", "90011"), ("90000", "480", "480", "90011"),
                ("90010", "90010", "90010", "90011"), ("90000", "90010", "90000", "90011"),
                ("90000", "90010", "90010", "90000"), ("90000", "90010", "90010", "90010"),
            ]:
                env = {k: v for k, v in (("NSJ_STEAM_APP_ID", full), ("NSJ_STEAM_DEMO_APP_ID", demo)) if v}
                args.app_id, args.windows_depot = override, depot
                with self.subTest(ids=(full, demo, override, depot)), patch.dict(os.environ, env, clear=True):
                    with self.assertRaises(release.Invalid):
                        release.stage(args)
                    self.assertFalse(args.out.exists())

    def test_steam_demo_rejects_full_game_qa_or_mixed_builds(self):
        with self.commercial_fixture(demo=True) as (args, data):
            marker = data / "StreamingAssets/nsj-steam.txt"
            code = data / "Managed/Shiosai.dll"
            receipt = args.builds / "Verification/SteamWindows.json"
            report = json.loads(receipt.read_text())
            for path, bad, reason in [
                (marker, b"90000", "App ID mismatch"),
                (marker, b"", "Missing or empty"),
                (receipt, json.dumps(dict(report, appId="90000")).encode(), "receipt mismatch"),
                (code, "nsj-steam.txt".encode("utf-16-le"), "NSJ_OTEMACHI_DEMO"),
                (code, release.DEMO_PREFIX + b"other build", "receipt mismatch"),
                (code, release.DEMO_PREFIX + "nsj-steam.txt".encode("utf-16-le"), "NSJ_STEAM_RELEASE"),
                (code, release.DEMO_PREFIX + "-nsj-host".encode("utf-16-le"), "NSJ_STEAM_RELEASE"),
                (code, release.DEMO_PREFIX + "-nsj-lab".encode("utf-16-le"), "Network lab"),
                (data.parent / "Demo-journey.txt", b"guide", "Outdated player guide"),
            ]:
                original = path.read_bytes()
                path.write_bytes(bad)
                with self.subTest(reason=reason), self.assertRaisesRegex(release.Invalid, reason):
                    release.stage(args)
                self.assertFalse(args.out.exists())
                path.write_bytes(original)
            args.command = "demo"
            with self.assertRaisesRegex(release.Invalid, "Steam identity"):
                release.stage(args)
            args.command = "steam-demo"
            receipt.unlink()
            with self.assertRaisesRegex(release.Invalid, "Missing commercial build receipt"):
                release.stage(args)

    def test_mac_bundle_languages_names_and_optional_voice(self):
        table = (release.ROOT / "Assets/Editor/MacLanguages.txt").read_text(encoding="utf-8").splitlines()
        strings = dict(row.split("|") for row in table)
        languages = ["en", "zh-Hans", "ru", "es-ES", "pt-BR", "de", "fr", "ja", "pl", "ko"]
        self.assertEqual(list(strings), languages)
        self.assertEqual(len(set(strings.values())), 10)
        resources = self.root / "Contents/Resources"
        for demo in (True, False):
            info = dict(CFBundleDevelopmentRegion="en", CFBundleDisplayName="Next Station Japan",
                        LSHasLocalizedDisplayName=True, CFBundleLocalizations=languages)
            if not demo:
                info["NSMicrophoneUsageDescription"] = strings["en"]
            for code, voice in strings.items():
                folder = resources / (code + ".lproj")
                folder.mkdir(exist_ok=True, parents=True)
                text = '"CFBundleDisplayName" = "Next Station Japan";\n"CFBundleName" = "Next Station Japan";\n'
                if not demo:
                    text += f'"NSMicrophoneUsageDescription" = "{voice}";\n'
                (folder / "InfoPlist.strings").write_bytes(b"\xff\xfe" + text.encode("utf-16-le"))
            release.check_mac_languages(self.root, info, demo)
            with self.assertRaisesRegex(release.Invalid, "microphone"):
                release.check_mac_languages(self.root, info, not demo)
            with self.assertRaisesRegex(release.Invalid, "languages"):
                release.check_mac_languages(self.root, dict(info, CFBundleLocalizations=languages[:-1]), demo)
            path = resources / "ja.lproj/InfoPlist.strings"
            path.write_bytes((resources / "fr.lproj/InfoPlist.strings").read_bytes() if not demo else
                             path.read_bytes() + b"unintended microphone prompt")
            with self.assertRaisesRegex(release.Invalid, "localization for ja"):
                release.check_mac_languages(self.root, info, demo)
            path.unlink()
            with self.assertRaisesRegex(release.Invalid, "localization for ja"):
                release.check_mac_languages(self.root, info, demo)

    def test_mac_version_and_executable_checked_before_running_platform_tools(self):
        (self.root / "Contents").mkdir()
        info = {"NSMicrophoneUsageDescription": "Optional voice", "CFBundleIdentifier": "jp.shiosai.nextstation",
                "CFBundleExecutable": "../unexpected", "CFBundleShortVersionString": "0.4.0"}
        (self.root / "Contents/Info.plist").write_bytes(plistlib.dumps(info))
        with self.assertRaisesRegex(release.Invalid, "version"):
            release.check_mac(self.root, False, "0.4.1")
        with self.assertRaisesRegex(release.Invalid, "executable"):
            release.check_mac(self.root, False, "0.4.0")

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
            self.player_metadata(data, "1.0")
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
            marker.unlink()
            for identity in ["nsj-steam.txt", "-nsj-host", "-nsj-host-nsj-client-nsj-tokyo-nsj-lab"]:
                mixed.write_bytes(identity.encode("utf-16-le"))
                with self.assertRaisesRegex(release.Invalid, "offline|lab"):
                    release.validate_player(self.root, "Windows", None, self.root, "1.0")
            mixed.write_bytes("-nsj-host-nsj-client-nsj-tokyo".encode("utf-16-le"))
            release.validate_player(self.root, "Windows", None, self.root, "1.0")

    def test_qa_archives_have_only_the_generated_silent_launcher(self):
        with self.commercial_fixture() as (args, data), patch.object(release, "check_mac"):
            (data / "StreamingAssets/nsj-steam.txt").unlink()
            args.windows_only = sys.platform != "darwin"
            if not args.windows_only:
                base = args.builds / "macOS"
                mac = release.player_data(base, "macOS")
                shutil.copytree(data, mac)
                self.player_metadata(mac, "0.4.1", target=2)
                (base / "Licenses").mkdir()
                binary = base / (release.GAME + ".app/Contents/MacOS/Next Station: Japan")
                binary.parent.mkdir()
                binary.write_bytes(b"fixture")
                binary.chmod(0o755)
            for demo in (False, True):
                args.command = "demo" if demo else "local"
                args.out = args.builds / ("Test & check ! " + args.command)
                for player in ([data] if args.windows_only else [data, mac]):
                    folder = next(p for p in player.parents if p.name in (release.WIN, release.MAC))
                    (folder / "First-journey.txt").unlink(missing_ok=True)
                    guide = release.guide_name(demo)
                    shutil.copyfile(self.root / "Docs" / guide, folder / guide)
                    code = "OtemachiDemo" if demo else "-nsj-host -nsj-client -nsj-tokyo -nsj-offline"
                    (player / "Managed/Shiosai.dll").write_bytes(code.encode("utf-16-le"))
                release.stage(args)
                release.verify(args.out)
                self.assertFalse(any((args.out / "content").rglob("Start-silent.*")))
                with zipfile.ZipFile(args.out / release.archive_name("Windows", demo)) as z:
                    self.assertIn("Windows/Next Station Japan.exe", z.namelist())
                    self.assertEqual(z.read("Windows/Start-silent.cmd"),
                                     b'@echo off\r\nsetlocal DisableDelayedExpansion\r\n'
                                     b'start "" /D "%~dp0." "%~dp0Next Station Japan.exe" -noaudio -nsj-offline\r\n')
                if not args.windows_only:
                    archive = args.out / release.archive_name("macOS", demo)
                    dest = args.out / "Unpacked for QA"
                    release.run("/usr/bin/ditto", "-x", "-k", archive, dest)
                    script = dest / "macOS/Start-silent.command"
                    self.assertTrue(os.access(script, os.X_OK))
                    self.assertTrue(os.access(dest / binary.relative_to(args.builds), os.X_OK))
                    self.assertIn('cd -- "$(/usr/bin/dirname "$0")"', script.read_text())
                    self.assertIn('exec /usr/bin/open -n "./Next Station Japan.app" --args -noaudio -nsj-offline',
                                  script.read_text())
                    release.run("/bin/sh", "-n", script)  # Syntax only, never run the launcher.

    def test_qa_launcher_rejects_substitutions_and_execute_permission_loss(self):
        name, script, mode = release.qa_launcher("macOS")
        path = self.root / "test.zip"
        for entries in ([], [(name, script, 0o644)], [(name, script.replace(b"-noaudio", b"-noaudix"), mode)],
                        [("macOS/Other.command", script, mode)],
                        [(name, script, mode), ("macOS/extra.cmd", b"test", 0o644)]):
            with zipfile.ZipFile(path, "w") as z:
                for file, payload, permissions in entries:
                    entry = zipfile.ZipInfo(file)
                    entry.create_system = 3
                    entry.external_attr = (stat.S_IFREG | permissions) << 16
                    z.writestr(entry, payload)
            with zipfile.ZipFile(path) as z, self.assertRaisesRegex(release.Invalid, "QA launcher"):
                release.check_qa_launcher(z, "macOS")

    def test_rehashing_an_archive_cannot_remove_the_offline_flag(self):
        with self.commercial_fixture(demo=True) as (args, data):
            args.command = "demo"
            (data / "StreamingAssets/nsj-steam.txt").unlink()
            release.stage(args)
            path = args.out / release.archive_name("Windows", True)
            with zipfile.ZipFile(path) as z:
                contents = [(entry, z.read(entry)) for entry in z.infolist()]
            with zipfile.ZipFile(path, "w") as z:
                for entry, payload in contents:
                    if entry.filename == "Windows/Start-silent.cmd":
                        payload = payload.replace(b"-nsj-offline", b"")
                    z.writestr(entry, payload)
            digest = release.checksum(path)
            manifest = args.out / "manifest.json"
            metadata = json.loads(manifest.read_text())
            metadata["archives"][path.name] = digest
            manifest.write_text(json.dumps(metadata))
            (args.out / "SHA256SUMS").write_text(f"{digest}  {path.name}\n")
            with self.assertRaisesRegex(release.Invalid, "QA launcher"):
                release.verify(args.out)

    def test_rehashed_zip_must_match_the_depot_entry_by_entry(self):
        with self.commercial_fixture() as (args, data):
            release.stage(args)
            path = args.out / release.archive_name("Windows", False)
            manifest = args.out / "manifest.json"
            metadata = json.loads(manifest.read_text())
            with zipfile.ZipFile(path) as z:
                original = {entry.filename: z.read(entry) for entry in z.infolist()}
            scene = f"Windows/{data.name}/level0"
            link = zipfile.ZipInfo(scene)
            link.create_system = 3
            link.external_attr = (stat.S_IFLNK | 0o777) << 16
            for label, replacement, error in [
                ("missing", [], "Missing Windows ZIP file"),
                ("different bytes", [(scene, b"x"*len(original[scene]))], "ZIP data differs"),
                ("duplicate", [(scene, original[scene])]*2, "Duplicate"),
                ("link", [(link, original[scene])], "linked"),
                ("QA script", [("Windows/Start-silent.cmd", b"bad")], "Unexpected ZIP file"),
                ("traversal", [("../Windows/other", b"bad")], "Unexpected ZIP file"),
                ("foreign platform", [("macOS/game", b"bad")], "Unexpected ZIP file"),
            ]:
                with self.subTest(label=label), warnings.catch_warnings():
                    warnings.filterwarnings("ignore", "Duplicate name", UserWarning)
                    with zipfile.ZipFile(path, "w") as z:
                        for name, payload in original.items():
                            if name != scene:
                                z.writestr(name, payload)
                        for name, payload in replacement:
                            z.writestr(name, payload)
                    digest = release.checksum(path)
                    metadata["archives"][path.name] = digest
                    manifest.write_text(json.dumps(metadata))
                    (args.out / "SHA256SUMS").write_text(f"{digest}  {path.name}\n")
                    with self.assertRaisesRegex(release.Invalid, error):
                        release.verify(args.out)

    def test_mac_zip_preserves_executable_and_only_allows_matching_appledouble(self):
        root = self.root / "content"
        folder = "macOS/Next Station Japan.app/Contents/MacOS/"
        binary = folder + "Next Station: Japan"
        (root / folder).mkdir(parents=True)
        (root / binary).write_bytes(b"binary")
        (root / binary).chmod(0o755)
        files = release.hashes(self.root)
        path = self.root / release.archive_name("macOS", False)
        magic = b"\x00\x05\x16\x07\x00\x02\x00\x00"
        def write(mode=0o755, sidecar="Next Station: Japan", metadata=magic):
            with zipfile.ZipFile(path, "w") as z:
                info = zipfile.ZipInfo(binary)
                info.create_system = 3
                info.external_attr = (stat.S_IFREG | mode) << 16
                z.writestr(info, b"binary")
                z.writestr("__MACOSX/" + folder + "._" + sidecar, metadata)
        write()
        release.check_archive(path, release.MAC, files, False)
        write(mode=0o644)
        with self.assertRaisesRegex(release.Invalid, "execut"):
            release.check_archive(path, release.MAC, files, False)
        write(sidecar="missing")
        with self.assertRaisesRegex(release.Invalid, "Unexpected ZIP file"):
            release.check_archive(path, release.MAC, files, False)
        write(metadata=b"not a sidecar")
        with self.assertRaisesRegex(release.Invalid, "Invalid AppleDouble"):
            release.check_archive(path, release.MAC, files, False)

    @unittest.skipUnless(sys.platform == "darwin", "macOS ZIPs require ditto")
    def test_commercial_mac_archives_remain_free_of_launchers(self):
        folder = self.root / "content/macOS/Next Station Japan.app/Contents"
        folder.mkdir(parents=True)
        (folder / "Info.plist").write_bytes(b"fixture")
        for demo, playtest in ((False, False), (True, False), (False, True)):
            release.archive(self.root, "macOS", demo, playtest)
            with zipfile.ZipFile(self.root / release.archive_name("macOS", demo, playtest)) as z:
                self.assertFalse(any(p.endswith((".command", ".cmd")) for p in z.namelist()))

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
        self.player_metadata(data, "0.4.0")
        (base / "Licenses").mkdir()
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
        (self.root / "content/Windows").mkdir(parents=True)
        base = self.root / "content/Windows"
        (base / "First-journey.txt").write_text("guide")
        data = base / (release.GAME + "_Data")
        (data / "Managed").mkdir(parents=True)
        (data / "StreamingAssets").mkdir()
        self.player_metadata(data, "1.0")
        (data / "Managed/Shiosai.dll").write_bytes("nsj-steam.txt".encode("utf-16-le"))
        (data / "StreamingAssets/nsj-steam.txt").write_bytes(b"90000")
        content = self.root / "content/Windows/game"
        content.write_bytes(b"original")
        release.steam_scripts(self.root / "scripts", "90000", {"Windows": "90001"}, "1.0")
        release.archive(self.root, "Windows")
        name = release.archive_name("Windows", False)
        digest = release.checksum(self.root / name)
        (self.root / "SHA256SUMS").write_text(f"{digest}  {name}\n")
        report = {"appId": "90000", "depots": {"Windows": "90001"}, "version": "1.0", "edition": "steam",
                  "files": release.hashes(self.root), "archives": {name: digest}}
        (self.root / "manifest.json").write_text(json.dumps(report))
        release.verify(self.root)
        content.write_bytes(b"replacement")
        with self.assertRaises(release.Invalid):
            release.verify(self.root)
        content.write_bytes(b"original")
        (self.root / "scripts/extra.vdf").write_text("change")
        with self.assertRaises(release.Invalid):
            release.verify(self.root)
        (self.root / "scripts/extra.vdf").unlink()
        (self.root / "leftover.zip").write_text("unexpected")
        with self.assertRaisesRegex(release.Invalid, "ZIP archives"):
            release.verify(self.root)
        (self.root / "leftover.zip").unlink()
        report["appId"] = "90002"
        (self.root / "manifest.json").write_text(json.dumps(report))
        with self.assertRaisesRegex(release.Invalid, "SteamPipe instructions"):
            release.verify(self.root)


if __name__ == "__main__":
    unittest.main()
