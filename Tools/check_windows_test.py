"""Offline Windows gate tests. No registry access, display or child processes."""
import contextlib
import hashlib
import io
import json
from pathlib import Path
import stat
import subprocess
import tempfile
from types import SimpleNamespace
import unittest
from unittest.mock import Mock, patch
import zipfile

if __package__:
    from . import check_windows as qa
else:
    import check_windows as qa

Invalid = qa.release.Invalid
UNITY = "6000.7.0f1"
LOG = f"""Initialize engine version: {UNITY} (example)
GfxDevice: creating device client
Direct3D:
    Version:         Direct3D 12 [level 12.1]
    Renderer:        Example GPU (ID=0x0000)
"""


def archive(name="Windows/a.exe", extra=None):
    data = io.BytesIO()
    with zipfile.ZipFile(data, "w") as z:
        launcher, script, mode = qa.release.qa_launcher("Windows")
        cmd = zipfile.ZipInfo(launcher)
        cmd.create_system = 3
        cmd.external_attr = (stat.S_IFREG | mode) << 16
        z.writestr(cmd, script)
        z.writestr(name, b"fixture")
        if extra is not None:
            z.writestr(extra, b"fixture")
    data.seek(0)
    return data


def manifest_files(*names):
    return {"content/" + name: hashlib.sha256(b"fixture").hexdigest() for name in names}


class Package(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name)

    def test_installed_content_excludes_launcher(self):
        qa.unpack(archive(), manifest_files("Windows/a.exe"), self.root)
        self.assertEqual([f.name for f in (self.root / "Windows").iterdir()], ["a.exe"])

    def test_unsafe_paths_rejected_before_writing(self):
        for part in ("../outside", "C:/test", "/bad", "x:stream", "nul.dll", "com1", "a\\b", "a .", "abc "):
            with self.subTest(part=part), self.assertRaises(Invalid):
                name = "Windows/" + part
                qa.unpack(archive(name), manifest_files(name), self.root)
        self.assertEqual(list(self.root.iterdir()), [])

    def test_case_collision_and_link(self):
        with self.assertRaises(Invalid):
            qa.unpack(archive(extra="Windows/A.exe"), manifest_files("Windows/a.exe", "Windows/A.exe"), self.root)
        link = zipfile.ZipInfo("Windows/link")
        link.external_attr = stat.S_IFLNK << 16
        with self.assertRaises(Invalid):
            qa.unpack(archive(link), manifest_files("Windows/link"), self.root)

    def test_file_directory_alias_rejected_before_any_extraction(self):
        names = ("Windows/Game_Data/map", "Windows/Game_Data/MAP/copy")
        for order in (names, names[::-1]):
            with self.subTest(order=order), self.assertRaisesRegex(Invalid, "Conflicting Windows path"):
                qa.unpack(archive(*order), manifest_files(*order), self.root)
            self.assertEqual(list(self.root.iterdir()), [])

    def test_mismatched_content(self):
        with self.assertRaises(Invalid):
            qa.unpack(archive(), {"content/Windows/a.exe": "bad"}, self.root)

    def test_missing_payload(self):
        with self.assertRaises(Invalid):
            qa.unpack(archive(), manifest_files("Windows/a.exe", "Windows/b"), self.root)

    def kit_fixture(self):
        name = qa.release.archive_name("Windows", False)
        (self.root / name).write_bytes(archive().getvalue())
        (self.root / "manifest.json").write_text("{}")
        (self.root / "private.key").write_text("do not copy")
        return dict(archive=name, version="0.5.8", edition="local",
                    runnerSha256=qa.runner_hashes(),
                    zipSha256=qa.release.checksum(self.root / name),
                    manifestSha256=qa.release.checksum(self.root / "manifest.json"))

    def test_kit_copies_only_selected_files(self):
        report = self.kit_fixture()
        kit = self.root / "QA 乗車"
        qa.export_kit(self.root, kit, report)
        files = {p.relative_to(kit).as_posix() for p in kit.rglob("*") if p.is_file()}
        self.assertEqual(files, {report["archive"], "manifest.json", "Start here.txt",
                                 "Tools/check_windows.py", "Tools/steam_release.py"})
        self.assertIn("--sha256 " + report["zipSha256"], (kit / "Start here.txt").read_text(encoding="utf-8"))
        self.assertEqual(qa.runner_hashes(kit / "Tools"), report["runnerSha256"])
        with self.assertRaises(Invalid):
            qa.export_kit(self.root, kit, report)

    def test_mixed_scripts_cannot_publish_portable_kit(self):
        report = self.kit_fixture()
        target = self.root / "Mixed"
        copy = qa.shutil.copyfile

        def stale_copy(source, dest):
            copy(source, dest)
            if dest.name == "steam_release.py":
                dest.write_bytes(b"# earlier release")

        with patch.object(qa.shutil, "copyfile", side_effect=stale_copy):
            with self.assertRaisesRegex(Invalid, "scripts changed"):
                qa.export_kit(self.root, target, report)
        self.assertFalse(target.exists())

    def test_changed_source_does_not_publish_kit(self):
        report = self.kit_fixture()
        (self.root / "manifest.json").write_text("changed")
        with self.assertRaises(Invalid):
            qa.export_kit(self.root, self.root / "QA", report)
        self.assertFalse((self.root / "QA").exists())

    def test_wrong_publisher_hash_and_steam_id(self):
        name = qa.release.archive_name("Windows", False)
        fake = archive().getvalue()
        (self.root / name).write_bytes(fake)
        meta = dict(edition="local", appId=None, depots={}, version="0.5.8",
                    archives={name: hashlib.sha256(fake).hexdigest()})
        manifest = self.root / "manifest.json"
        manifest.write_text(json.dumps(meta))
        with self.assertRaisesRegex(Invalid, "publisher hash"):
            qa.install(self.root, self.root, "0"*64, {})
        for edition, app in (("steam", 1234), ("local", 1234), ("steam-demo", 1234), ("steam-playtest", 1234)):
            manifest.write_text(json.dumps(dict(meta, edition=edition, appId=app)))
            with self.assertRaisesRegex(Invalid, "offline demo"):
                qa.install(self.root, self.root, None, {})

    def test_correctly_named_stale_guide_cannot_pass_portable_install(self):
        name = qa.release.archive_name("Windows", False)
        guide = "Windows/First-journey.txt"
        stale = b"Next Station Japan / Tokyo, October 1980 / 0.9.8\nStart journey. Travel together."
        path = self.root / name
        path.write_bytes(archive().getvalue())
        with zipfile.ZipFile(path, "a") as z:
            z.writestr(guide, stale)
        files = manifest_files("Windows/a.exe")
        files["content/" + guide] = hashlib.sha256(stale).hexdigest()
        sha = qa.release.checksum(path)
        meta = dict(edition="local", appId=None, depots={}, version="0.9.9", archives={name: sha}, files=files)
        (self.root / "manifest.json").write_text(json.dumps(meta))
        with patch.object(qa.release, "player_data"), patch.object(qa.release, "player_identity"), \
             patch.object(qa.release, "check_windows"), patch.object(qa.release, "check_edition"):
            with self.assertRaisesRegex(Invalid, "guide version"):
                qa.install(self.root, self.root / "fresh", sha, {})


class Evidence(unittest.TestCase):
    def test_native_registry_adapter_uses_read_only_guest_branch(self):
        rows = [("Journeys_h111", 1, 4), ("TokyoJournal1_h222", b"M\0", 3)]
        registry = SimpleNamespace(HKEY_CURRENT_USER=10, KEY_READ=16, KEY_WOW64_64KEY=32,
                                   QueryInfoKey=lambda key: (0, len(rows), 0),
                                   EnumValue=lambda key, i: rows[i])
        accesses = []

        def open_key(root, name, reserved, access):
            accesses.append((root, name, access))
            if name == r"Software\Shiosai Works\Next Station: Japan":
                return contextlib.nullcontext()
            raise FileNotFoundError

        registry.OpenKey = open_key
        with patch.dict(qa.sys.modules, winreg=registry):
            self.assertEqual(qa.guest(False), (1, {"M"}, 0))
            self.assertEqual(qa.guest(True), (0, set(), 0))
        self.assertTrue(all(root == 10 and access == 48 and name.startswith("Software\\Shiosai Works\\")
                            for root, name, access in accesses))

    def test_registry_scope(self):
        fields = [("TokyoJournal1_h100", b"M,T\0"), ("Journeys_h201", 2),
                  ("OtemachiDemoTokyoJournal1_h5", "M"), ("OtemachiDemoJourneys", 1),
                  ("Steam.777.Journeys_h32", 500), ("SteamPlaytest.Guest.TokyoJournal1", "JO")]
        self.assertEqual(qa.guest_values(fields, False), (2, {"M", "T"}, 0))
        self.assertEqual(qa.guest_values(fields, True), (1, {"M"}, 0))
        self.assertEqual(qa.guest_values(fields[4:], False), (0, set(), 0))
        self.assertEqual(qa.guest_values([("TokyoJournal1", "M,T".encode("utf-16-le"))], False)[1], {"M", "T"})

    def test_shiosai_stamps_are_separate_by_edition_and_profile(self):
        fields = [("Steam.777.Stamps_h1", 7), ("SteamPlaytest.Guest.Stamps", 7),
                  ("OtemachiPair.Stamps", 3), ("OtemachiSolo.Stamps", 6)]
        for demo in (False, True):
            self.assertEqual(qa.guest_values(fields, demo), (0, set(), 0))
        fields.extend([("Stamps_h-123", 4), ("OtemachiDemoStamps_h123", b"\x03\0\0\0")])
        self.assertEqual(qa.guest_values(fields, False), (0, set(), 4))
        self.assertEqual(qa.guest_values(fields, True), (0, set(), 3))

    def test_ambiguous_and_malformed_shiosai_masks_are_not_empty(self):
        for value in (False, -1, 8, b"\0", "0", None):
            with self.subTest(value=value), self.assertRaises(Invalid):
                qa.guest_values([("Stamps", value)], False)
        with self.assertRaises(Invalid):
            qa.guest_values([("OtemachiDemoStamps", 0), ("OtemachiDemoStamps_h111", 1)], True)

    def test_unknown_registry_data(self):
        for fields in ([("TokyoJournal1.1_h111", "JO")], [("Journeys", -1)], [("TokyoJournal1", ",")],
                       [("Journeys", 0), ("Journeys_h1", 1)]):
            with self.assertRaises(Invalid):
                qa.guest_values(fields, False)

    def test_renderer(self):
        self.assertEqual(qa.check_log(LOG, UNITY), "Direct3D 12")
        self.assertEqual(qa.check_log(LOG.replace("12 [", "11.0 ["), UNITY), "Direct3D 11")

    def test_repeated_hardware_blocks_ignore_unselected_adapters_and_unrelated_versions(self):
        for version, gpu in (("11.0 [level 11.1]", "Intel(R) Iris(R) Xe Graphics"),
                             ("12 [level 12.1]", "NVIDIA GeForce RTX 3060 Laptop GPU"),
                             ("12.0 [level 12.0]", "AMD Radeon(TM) Graphics")):
            block = (f"Direct3D:\n  Version:\tDirect3D {version}\n"
                     f"  Renderer:    {gpu} (ID=0x1234)\n  Vendor: Example\n")
            log = (f"Initialize engine version: {UNITY} (example)\n  Version: 1.19.0+4cc3dda\n"
                   "Adapter 1: Microsoft Basic Render Driver\n" + block +
                   "Driver: AMD Software: Adrenalin Edition\n" + block).replace("\n", "\r\n")
            with self.subTest(version=version):
                self.assertEqual(qa.check_log(log, UNITY), "Direct3D " + version[:2])

    def test_first_hardware_renderer_cannot_hide_later_software_device(self):
        for renderer in ("Microsoft Basic Render Driver", "Microsoft Basic Display Adapter",
                         "NULL Device", "WARP", "Software Rasterizer", "  "):
            with self.subTest(renderer=renderer), self.assertRaisesRegex(qa.PlayerFault, "hardware-renderer"):
                qa.check_log(LOG + f"Direct3D:\nVersion: Direct3D 12\nRenderer: {renderer}\n", UNITY)

    def test_renderer_evidence_must_be_complete_and_unambiguous(self):
        for block in ("Version: Direct3D 12\n", "Version: Direct3D 11.0\nRenderer: GPU\n",
                      "Version: Direct3D 10\nRenderer: GPU\n", "Renderer: Null Device\n",
                      "Version: Direct3D 12\nVersion: Direct3D 12\nRenderer: GPU\n"):
            with self.subTest(block=block), self.assertRaisesRegex(qa.PlayerFault, "hardware-renderer"):
                qa.check_log(LOG + block, UNITY)

    def test_faults(self):
        for log in ("", LOG + LOG, LOG.replace(UNITY, "latest"), LOG.replace("Direct3D", "Null"),
                    LOG.replace("Example GPU", "Microsoft Basic Render Driver"), LOG + "NullReferenceException: x",
                    LOG + "Shader error x", LOG + "DXGI_ERROR_DEVICE_LOST", LOG + "SteamAPI_Init failed"):
            with self.assertRaises(Invalid):
                qa.check_log(log, UNITY)

    def test_timeout_kills_only_launched_process(self):
        proc = Mock()
        proc.wait.side_effect = [subprocess.TimeoutExpired("example", 300), 1]
        proc.poll.return_value = None
        with tempfile.TemporaryDirectory() as folder, patch.object(qa.subprocess, "Popen", return_value=proc):
            with self.assertRaises(subprocess.TimeoutExpired):
                qa.launch(Path(folder) / "mock", Path(folder) / "temp.log", UNITY, {})
        proc.kill.assert_called_once()
        self.assertEqual(proc.wait.call_count, 2)


class Simulation(unittest.TestCase):
    def setUp(self):
        stack = contextlib.ExitStack()
        self.addCleanup(stack.close)
        self.root = Path(stack.enter_context(tempfile.TemporaryDirectory()))
        self.output = self.root / "result.json"
        self.cmd = ["--packages", str(self.root), "--report", str(self.output)]
        self.play = self.cmd + ["--play", "--sha256", "0"*64]
        self.proc = stack.enter_context(patch.object(qa.subprocess, "Popen", side_effect=self.fake_player))
        self.install = stack.enter_context(patch.object(qa, "install", side_effect=self.fake_install))
        self.guest = stack.enter_context(patch.object(qa, "guest", side_effect=[
            (0, set(), 0), (1, {"M"}, 0), (2, {"M", "T"}, 0)]))
        stack.enter_context(patch.object(qa.sys, "platform", "win32"))
        stack.enter_context(patch.object(qa.sys, "getwindowsversion", create=True,
                                         return_value=SimpleNamespace(build=22222)))
        stack.enter_context(contextlib.redirect_stdout(io.StringIO()))
        stack.enter_context(contextlib.redirect_stderr(io.StringIO()))
        self.code = 0
        self.log = LOG
        self.package = dict(version="0.9.9", edition="demo", archive=qa.release.archive_name("Windows", True),
                            zipSha256="0"*64, manifestSha256="1"*64, gameplaySha256="2"*64,
                            packageVerified=True, engine=UNITY)

    def fake_install(self, packages, folder, pin, report):
        report.update(self.package)
        return folder / "Windows" / "Next Station Japan.exe"

    def fake_player(self, args, **kwargs):
        self.assertEqual(args[1:3], ["-noaudio", "-nsj-offline"])
        self.assertFalse(set(args) & {"-batchmode", "-nographics", "-nsj-host", "-nsj-client"})
        self.assertNotIn("shell", kwargs)
        self.assertEqual(Path(args[0]).parent, kwargs["cwd"])
        Path(args[args.index("-logFile")+1]).write_text(self.log)
        process = Mock()
        process.wait.return_value = process.poll.return_value = self.code
        return process

    def solo(self, last):
        self.package.update(version="0.10.30", edition="local", soloRide=True,
                            archive=qa.release.archive_name("Windows", False))
        self.guest.side_effect = [(0, set(), 0), (1, {"M"}, 0), (2, {"M", "T"}, 0), last]
        return qa.main(self.play)

    def test_solo_ride_checks_new_stamp_and_preserves_subway_stamps(self):
        self.assertEqual(self.solo((3, {"M", "T", "JY"}, 0)), 0)
        self.assertEqual(self.proc.call_count, 3)
        for call in self.proc.call_args_list:
            self.assertIn("-nsj-solo", call.args[0])
        result = json.loads(self.output.read_text())
        self.assertEqual(result["shiosaiStamps"], [0] * 4)
        self.assertEqual([ride["line"] for ride in result["rides"]], ["M", "T", "JY"])
        self.assertEqual(qa.review(self.output, self.package), qa.release.checksum(self.output))
        last = result["rides"][-1]
        for change in (dict(soloRide=False), dict(launchFlags=list(qa.FLAGS)),
                       dict(rides=result["rides"][:2]), dict(shiosaiStamps=[0]*3),
                       dict(rides=result["rides"][:2] + [dict(last, journal=["JY", "M"])]),
                       dict(rides=result["rides"][:2] + [dict(last, line="J")])):
            self.output.write_text(json.dumps(dict(result, **change)))
            with self.subTest(change=change), self.assertRaises(Invalid):
                qa.review(self.output, self.package)

    def test_wrong_third_service_fails_at_save(self):
        self.assertNotEqual(self.solo((3, {"M", "T", "C"}, 0)), 0)
        self.assertEqual(json.loads(self.output.read_text())["stage"], "ride-3-save")

    def test_demo_cannot_request_yamanote(self):
        with self.assertRaises(Invalid):
            qa.ride_plan(dict(edition="demo", soloRide=True))

    def test_package_only_cannot_claim_windows_play(self):
        self.assertEqual(qa.main(self.cmd), 0)
        result = json.loads(self.output.read_text())
        self.assertTrue(result["packageVerified"])
        self.assertFalse(result["windowsGameplayVerified"])
        self.proc.assert_not_called()
        self.guest.assert_not_called()

    def test_two_exits_preserve_both_stamps(self):
        self.assertEqual(qa.main(self.play), 0)
        self.assertEqual(self.proc.call_count, 2)
        result = json.loads(self.output.read_text())
        self.assertTrue(result["windowsGameplayVerified"])
        self.assertEqual(result["shiosaiStamps"], [0, 0, 0])
        self.assertEqual(result["rides"][1]["journal"], ["M", "T"])
        self.assertTrue(all(call.args == (True,) for call in self.guest.call_args_list))
        self.assertFalse(Path(self.proc.call_args.args[0][-1]).parent.exists())

    def returned(self):
        # Use the real report writer. Only the hardware, registry and package
        # inspection are simulated. No files from a developer's build required.
        # Windows can give two identical timestamps for a sub-ms simulation.
        clock = [qa.datetime(2026, 1, 2, 8, minute, tzinfo=qa.timezone.utc) for minute in (20, 24)]
        with patch.object(qa, "datetime") as timer:
            timer.now.side_effect = clock
            self.assertEqual(qa.main(self.play), 0)
        self.proc.reset_mock()
        self.guest.reset_mock()
        self.install.reset_mock()
        return json.loads(self.output.read_bytes())

    def test_review_matches_original_play_report_on_builder_without_playing(self):
        self.returned()
        raw = self.output.read_bytes()
        dest = self.root / "review.json"
        cmd = ["--packages", str(self.root), "--review", str(self.output), "--report", str(dest)]
        with patch.object(qa.sys, "platform", "darwin"):
            self.assertEqual(qa.main(cmd), 0)
        self.install.assert_called_once()
        self.proc.assert_not_called()
        self.guest.assert_not_called()
        result = json.loads(dest.read_bytes())
        self.assertEqual(self.output.read_bytes(), raw)
        self.assertEqual(result["reviewedSha256"], hashlib.sha256(raw).hexdigest())
        self.assertEqual(result["mode"], "windows-review")
        self.assertTrue(result["packageVerified"] and result["passed"])
        self.assertFalse(result["windowsGameplayVerified"])
        with self.assertRaises(Invalid):
            qa.review(dest, self.package)

    def test_review_requires_exact_build_even_for_a_repack_of_the_same_version(self):
        self.returned()
        for key, changed in (("version", "0.9.1"), ("engine", "6000.7.1f1"), ("edition", "local"),
                             ("archive", qa.release.archive_name("Windows", False)), ("zipSha256", "a"*64),
                             ("manifestSha256", "b"*64), ("gameplaySha256", "c"*64)):
            with self.subTest(key=key), self.assertRaisesRegex(Invalid, key):
                qa.review(self.output, dict(self.package, **{key: changed}))

    def test_review_requires_both_kit_scripts_even_when_player_is_identical(self):
        self.package["version"] = "0.10.19"
        report = self.returned()
        hashes = report.pop("runnerSha256")
        self.assertEqual(hashes, {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in qa.RUNNERS})
        self.assertEqual(set(hashes), {"check_windows.py", "steam_release.py"})
        self.assertEqual(qa.review(self.output, self.package), qa.release.checksum(self.output))
        for name in hashes:
            for changed in ({**hashes, name: "0"*64}, {name: hashes[name]}):
                self.output.write_text(json.dumps(dict(report, runnerSha256=changed)))
                with self.subTest(name=name, fields=len(changed)), self.assertRaisesRegex(Invalid, "QA scripts"):
                    qa.review(self.output, self.package)
        self.output.write_text(json.dumps(report))
        with self.assertRaisesRegex(Invalid, "QA scripts"):
            qa.review(self.output, self.package)
        report["version"] = "0.10.18"
        self.output.write_text(json.dumps(report))
        legacy = dict(self.package, version=report["version"])
        self.assertEqual(qa.review(self.output, legacy), qa.release.checksum(self.output))

    def test_play_detects_runner_replaced_during_rides(self):
        hashes = qa.runner_hashes()
        with patch.object(qa, "runner_hashes", side_effect=[hashes, {**hashes, "check_windows.py": "0"*64}]):
            self.assertEqual(qa.main(self.play), 1)
        result = json.loads(self.output.read_bytes())
        self.assertFalse(result["passed"])
        self.assertFalse(result["windowsGameplayVerified"])

    def test_review_detects_runner_replaced_even_if_new_scripts_match_tester(self):
        self.package["version"] = "0.10.19"
        hashes = self.returned()["runnerSha256"]
        dest = self.root / "review.json"
        initial = {**hashes, "steam_release.py": "0"*64}
        with patch.object(qa, "runner_hashes", side_effect=[initial, hashes]):
            self.assertEqual(qa.main(["--packages", str(self.root), "--review", str(self.output),
                                      "--report", str(dest)]), 1)
        result = json.loads(dest.read_bytes())
        self.assertFalse(result["passed"])
        self.assertIn("scripts changed during review", result["reviewIssue"])
        self.assertNotIn("reviewedSha256", result)
        self.proc.assert_not_called()

    def test_review_requires_three_zero_stamp_observations_on_current_players(self):
        source = self.returned()
        del source["shiosaiStamps"]
        for stamps in (None, [0, 0], [0, 0, 0, 0], [1, 0, 0], [0, 2, 0], [0, 0, 4], [0, False, 0]):
            report = source if stamps is None else dict(source, shiosaiStamps=stamps)
            self.output.write_text(json.dumps(report))
            with self.subTest(stamps=stamps), self.assertRaisesRegex(Invalid, "Shiosai"):
                qa.review(self.output, self.package)
        self.output.write_text(json.dumps(dict(source, version="0.9.8")))
        self.assertEqual(qa.review(self.output, dict(self.package, version="0.9.8")), qa.release.checksum(self.output))

    def test_review_requires_complete_silent_run_with_ordered_times(self):
        source = self.returned()
        for key, value in (("mode", "package-only"), ("stage", "cleanup"), ("passed", 1),
                           ("packageVerified", False), ("windowsGameplayVerified", False),
                           ("failure", "PlayerFault"), ("logFault", "runtime"),
                           ("windowsBuild", True), ("windowsBuild", 0),
                           ("launchFlags", list(qa.FLAGS[1:])), ("launchFlags", [*qa.FLAGS, "-batchmode"]),
                           ("startedUtc", "2026-01-01T12:00:00"), ("startedUtc", "bad"),
                           ("finishedUtc", source["startedUtc"]), ("finishedUtc", "2000-01-01T00:00:00+00:00"),
                           ("rides", source["rides"][:1]), ("rides", source["rides"][::-1]),
                           ("rides", source["rides"] * 2)):
            with self.subTest(key=key, value=value), self.assertRaises(Invalid):
                self.output.write_text(json.dumps(dict(source, **{key: value})))
                qa.review(self.output, self.package)

    def test_review_checks_each_exit_renderer_line_and_saved_progress(self):
        source = self.returned()
        for index in range(2):
            for key, value in (("exitCode", 1), ("exitCode", False), ("renderer", "Null"),
                               ("line", "T" if index == 0 else "M"), ("journeys", True),
                               ("journeys", index+2), ("journal", ["T"]), ("journal", ["M", "M"])):
                runs = source["rides"].copy()
                runs[index] = dict(runs[index], **{key: value})
                with self.subTest(ride=index, key=key, value=value), self.assertRaisesRegex(Invalid, f"ride {index+1}"):
                    self.output.write_text(json.dumps(dict(source, rides=runs)))
                    qa.review(self.output, self.package)

    def test_review_rejects_malformed_or_ambiguous_json_without_copying_input(self):
        source = self.returned()
        raw = json.dumps(source)
        for bad in (b"", b"\xff", b"[]", b" " * 65537 + raw.encode(),
                    raw.replace('"exitCode": 0', '"exitCode": 1, "exitCode": 0').encode(),
                    raw.replace('"passed": true', '"passed": false, "passed": true').encode()):
            self.output.write_bytes(bad)
            with self.assertRaises(Invalid):
                qa.review(self.output, self.package)
        self.output.write_text(json.dumps(dict(source, private="do not echo")))
        dest = self.root / "review.json"
        self.assertEqual(qa.main(["--packages", str(self.root), "--review", str(self.output),
                                  "--report", str(dest)]), 1)
        result = json.loads(dest.read_bytes())
        self.assertEqual(result["stage"], "review")
        self.assertTrue(result["packageVerified"])
        self.assertFalse(result["passed"])
        self.assertNotIn("reviewedSha256", result)
        self.assertNotIn("do not echo", dest.read_text())
        self.proc.assert_not_called()
        self.guest.assert_not_called()

    def test_review_cannot_run_a_player_export_a_kit_or_overwrite_evidence(self):
        self.returned()
        raw = self.output.read_bytes()
        with self.assertRaises(SystemExit):
            qa.main(self.cmd + ["--review", str(self.output)])
        cmd = ["--packages", str(self.root), "--report", str(self.root / "unused.json")]
        for options in (["--play", "--sha256", "0"*64], ["--kit", str(self.root / "kit")]):
            with self.subTest(options=options), self.assertRaises(SystemExit):
                qa.main(cmd + ["--review", str(self.output)] + options)
        self.assertEqual(self.output.read_bytes(), raw)
        self.install.assert_not_called()
        self.proc.assert_not_called()
        self.guest.assert_not_called()

    def test_clean_quit_without_ride_is_failure(self):
        self.guest.side_effect = [(0, set(), 0), (0, set(), 0)]
        self.assertEqual(qa.main(self.play), 1)
        self.assertEqual(self.proc.call_count, 1)
        self.assertEqual(json.loads(self.output.read_text())["stage"], "ride-1-save")

    def test_lost_progress_is_failure(self):
        self.guest.side_effect = [(0, set(), 0), (1, {"M"}, 0), (2, {"T"}, 0)]
        self.assertEqual(qa.main(self.play), 1)
        result = json.loads(self.output.read_text())
        self.assertEqual(result["stage"], "ride-2-save")
        self.assertFalse(result["windowsGameplayVerified"])

    def test_existing_progress_not_touched(self):
        self.guest.side_effect = [(42, {"M"}, 0)]
        self.assertEqual(qa.main(self.play), 1)
        self.proc.assert_not_called()

    def test_stamp_without_any_journey_stops_before_player_launch_in_both_editions(self):
        fields = [("Stamps_h111", 1), ("OtemachiDemoStamps_h222", b"\x01\0\0\0")]
        self.guest.side_effect = lambda demo: qa.guest_values(fields, demo)
        for edition in ("local", "demo"):
            self.package["edition"] = edition
            with self.subTest(edition=edition):
                self.assertEqual(qa.main(self.play), 1)
                self.assertEqual(json.loads(self.output.read_text())["stage"], "empty-guest")
                self.proc.assert_not_called()
                self.output.unlink()

    def test_extra_shiosai_stamp_after_either_ride_prevents_success(self):
        for i in (1, 2):
            states = [(0, set(), 0), (1, {"M"}, 0), (2, {"M", "T"}, 0)]
            states[i] = (*states[i][:2], 4)
            self.guest.side_effect = states
            self.proc.reset_mock()
            with self.subTest(ride=i):
                self.assertEqual(qa.main(self.play), 1)
                self.assertEqual(self.proc.call_count, i)
                result = json.loads(self.output.read_text())
                self.assertEqual(result["stage"], f"ride-{i}-save")
                self.assertFalse(result["windowsGameplayVerified"])
                self.output.unlink()

    def test_crash(self):
        self.code = 1
        self.assertEqual(qa.main(self.play), 1)
        self.assertEqual(self.proc.call_count, 1)
        self.assertEqual(json.loads(self.output.read_text())["rides"][0]["exitCode"], 1)

    def test_log_fault_is_sanitized(self):
        self.log += "NullReferenceException: private player log"
        self.assertEqual(qa.main(self.play), 1)
        self.assertEqual(json.loads(self.output.read_text())["logFault"], "runtime")
        self.assertNotIn("private player log", self.output.read_text())

    def test_late_software_fallback_fails_the_ride_without_reporting_device_names(self):
        self.log += "Direct3D:\nVersion: Direct3D 12 [level 12.1]\nRenderer: Microsoft Basic Render Driver\n"
        self.assertEqual(qa.main(self.play), 1)
        self.assertEqual(self.proc.call_count, 1)
        result = json.loads(self.output.read_bytes())
        self.assertEqual(result["stage"], "ride-1-player")
        self.assertEqual(result["logFault"], "hardware-renderer")
        self.assertFalse(result["windowsGameplayVerified"])
        self.assertNotIn("Example GPU", self.output.read_text())
        self.assertNotIn("Basic Render", self.output.read_text())

    def test_launch_requires_opt_in_windows_and_pin(self):
        with self.assertRaises(SystemExit):
            qa.main(self.cmd + ["--play"])
        with patch.object(qa.sys, "platform", "darwin"), self.assertRaises(SystemExit):
            qa.main(self.play)
        self.output.write_text("previous result")
        with self.assertRaises(SystemExit):
            qa.main(self.play)
        self.assertEqual(self.output.read_text(), "previous result")
        self.proc.assert_not_called()


if __name__ == "__main__":
    unittest.main()
