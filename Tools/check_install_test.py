"""Offline tests for the install rehearsal. No game, preferences or Mono runtime required."""
from pathlib import Path
import struct
import tempfile
import unittest

if __package__:
    from . import check_install as check
else:
    import check_install as check

Invalid = check.release.Invalid


class InstallTests(unittest.TestCase):
    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        self.root = Path(work.name)

    def test_demo_souvenir_survives_restore_without_expanding_the_route_catalog(self):
        old = ["M", "T", "C", "I", "@O"] + ["@T" + str(i) for i in range(8)]
        tokens = old + ["@P"]
        merged = ",".join(tokens)
        for key in ("TokyoJournal1", check.JOURNAL):
            (self.root / key).write_bytes(merged.encode("ascii"))
        (self.root / "Stamps").write_text("7")
        (self.root / "Journeys").write_text("9")
        (self.root / check.PASSPORT).write_bytes(struct.pack("<ii", 7, 9))

        def inspect(catalog, exported):
            result = (catalog, 0, "Current", merged, exported)
            return check.check_save("restore", self.root, result, (set(old), set(tokens)), True)[1]

        proof = inspect(tokens, merged)
        self.assertTrue(proof["paperInLocalExport"] and proof["paperInCloudFixture"])
        for bad, export in [(tokens, ",".join(old)), (old + ["@unknown"], merged), (tokens + ["S"], merged)]:
            with self.assertRaises(Invalid):
                inspect(bad, export)
        (self.root / check.JOURNAL).write_bytes(",".join(old).encode("ascii"))
        with self.assertRaises(Invalid):
            inspect(tokens, merged)

    def test_never_mix_products_or_update_in_reverse(self):
        old = dict(edition="steam-demo", version="0.5.9", appId="95320", fullAppId="95310",
                   depots={"Windows": "95321"})
        new = dict(old, version="0.5.10")
        check.compatible(old, new)
        for key, value in (("edition", "steam"), ("appId", "10000"), ("fullAppId", "95320"),
                           ("depots", {"Windows": "95322"}), ("version", "0.5.9"), ("version", "0.5.8")):
            with self.subTest(key=key), self.assertRaises(Invalid):
                check.compatible(old, dict(new, **{key: value}))

    def test_roundtrip_deletes_only_retired_files_and_keeps_user_notes(self):
        old, new, target = [self.root / name for name in ("old", "new", "東京 Library")]
        for folder in (old, new, target):
            folder.mkdir()
        for folder in (old, new):
            (folder / "shared").write_bytes(b"same")
            (folder / "version").write_text(folder.name)
        (old / "retired").mkdir()
        (old / "retired/was-here").write_text("old")
        (new / "languages").mkdir()
        (new / "languages/ja").write_text("日本語", encoding="utf-8")
        before, after = check.inventory(old), check.inventory(new)
        check.install(old, target, {}, before)
        note = target / "retired/personal"
        note.write_text("mine")
        self.assertEqual(check.install(new, target, before, after),
                         {"added": 1, "removed": 1, "replaced": 1, "kept": 1})
        self.assertFalse((target / "retired/was-here").exists())
        self.assertEqual(note.read_text(), "mine")
        check.install(old, target, after, before)
        self.assertFalse((target / "languages").exists())
        self.assertEqual(note.read_text(), "mine")
        note.unlink()
        self.assertEqual(check.inventory(target), before)

    def test_unowned_file_at_new_depot_path_is_an_error(self):
        src, dst = self.root / "depot", self.root / "install"
        src.mkdir()
        dst.mkdir()
        (src / "new").write_text("new")
        (dst / "new").write_text("mine")
        with self.assertRaisesRegex(Invalid, "unowned file"):
            check.install(src, dst, {}, check.inventory(src))
        self.assertEqual((dst / "new").read_text(), "mine")

    def test_mixed_case_or_unicode_normalization_collisions_rejected(self):
        win = self.root / "content/Windows"
        win.mkdir(parents=True)
        # Some target filesystems collapse these spellings before Python can
        # see them as distinct files. Supply the original two manifest keys.
        for a, b in (("Data", "data"), ("Café", "Cafe\u0301")):
            for name in (a, b):
                (win / name).write_bytes(b"x")
            info = {"files": {"content/Windows/" + n: "unused" for n in (a, b)}}
            with self.assertRaisesRegex(Invalid, "collide"):
                check.depot(self.root, "Windows", info)

    def test_unknown_rollbacks_must_preserve_both_originals_and_use_a_side_slot(self):
        tokens = ["M", "T", "C", "I", "G", "JO", "S", "@O", "@Tfirst"]
        older = ",".join(t for t in tokens if t != "C")
        newer = older + ",@Tnew"
        before = set(newer.split(","))
        record = (tokens, 1, "Unverified", older, ",".join(tokens))
        for key in ("TokyoJournal1", check.JOURNAL):
            (self.root / key).write_bytes(newer.encode())
        (self.root / "TokyoJournal1.1").write_text(record[-1])
        (self.root / "Stamps").write_text("7")
        (self.root / "Journeys").write_text("9")
        (self.root / check.PASSPORT).write_bytes(struct.pack("<ii", 7, 9))

        def inspect(value=record):
            return check.check_save("rollback", self.root, value, (before, before), False)
        self.assertEqual(inspect()[0][1], before | {"C"})
        for broken in ((tokens, 0, *record[2:]), (*record[:2], "Current", *record[3:]),
                       (*record[:3], "M", record[-1])):
            with self.assertRaises(Invalid):
                inspect(broken)
        for name in ("TokyoJournal1", "TokyoJournal1.1", check.JOURNAL, check.PASSPORT):
            path = self.root / name
            original = path.read_bytes()
            path.write_bytes(original[:-2])
            with self.subTest(name=name), self.assertRaises(Invalid):
                inspect()
            path.write_bytes(original)


if __name__ == "__main__":
    unittest.main()
