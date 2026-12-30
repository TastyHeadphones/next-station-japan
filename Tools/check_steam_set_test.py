"""Cross-product checks for otherwise individually valid Steam staging outputs."""
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

if __package__:
    from . import check_steam_set as batch
else:
    import check_steam_set as batch


class Editions(unittest.TestCase):
    def setUp(self):
        def product(role, app, win):
            return dict(edition=role, appId=app, version="0.10.21", depots={"Windows": win},
                        verification={"sourceSha256": "0"*64}, uploadScript=False)
        self.main = product("steam", "93000", "93001")
        self.demo = dict(product("steam-demo", "93010", "93011"), fullAppId="93000")
        self.trial = dict(product("steam-playtest", "93020", "93021"), fullAppId="93000", demoAppId="93010")
        self.all = {p["edition"]: p for p in (self.main, self.demo, self.trial)}

    def test_staged_before_demo_has_no_demo_reference(self):
        self.trial["demoAppId"] = None
        batch.check_products(self.all)
        del self.all["steam-demo"]
        batch.check_products(self.all)
        self.trial["demoAppId"] = "93001"
        with self.assertRaisesRegex(ValueError, "demo reference"):
            batch.check_products(self.all)

    def test_checks_app_and_depot_crossovers_even_between_different_platforms(self):
        for value in ("93011", "93010", "93020", "93021"):
            self.main["depots"]["macOS"] = value
            with self.subTest(value=value), self.assertRaisesRegex(ValueError, "reuses"):
                batch.check_products(self.all)

    def test_identical_version_can_mask_a_different_source_snapshot(self):
        self.demo["verification"]["sourceSha256"] = "a"*64
        with self.assertRaisesRegex(ValueError, "source snapshot"):
            batch.check_products(self.all)

    def test_rejects_substitute_product_or_parent(self):
        for product, field, value, reason in (
                (self.demo, "edition", "demo", "Wrong product"),
                (self.demo, "fullAppId", "94000", "different base"),
                (self.trial, "demoAppId", "94010", "different demo"),
                (self.trial, "version", "0.10.22", "version")):
            with self.subTest(field=field), patch.dict(product, {field: value}), self.assertRaisesRegex(ValueError, reason):
                batch.check_products(self.all)

    def test_dummy_depots_need_explicit_rehearsal_mode(self):
        self.demo["depots"]["Windows"] = batch.steam_rehearsal.PRODUCTS["SteamDemo"][3]
        with self.assertRaisesRegex(ValueError, "rehearsal ID"):
            batch.check_products(self.all)
        batch.check_products(self.all, rehearsal=True)
        with self.assertRaisesRegex(ValueError, "previews only"):
            batch.verify_set({}, candidates=True, rehearsal=True)

    def test_each_candidate_binds_to_its_own_preview_and_builder(self):
        with tempfile.TemporaryDirectory() as folder:
            roots = {k: Path(folder) / k for k in self.all}
            for root in roots.values():
                for name in ("Preview", "Verification", "Candidate"):
                    (root / name).mkdir(parents=True)
            def verify(path, *, builds, reviewed_preview=None):
                self.assertEqual(builds, path.parent)
                upload = path.name == "Candidate"
                self.assertEqual(reviewed_preview, builds / "Preview" if upload else None)
                return dict(self.all[builds.name], uploadScript=upload)
            with patch.object(batch.release, "verify", side_effect=verify) as check:
                batch.verify_set(roots, candidates=True)
                self.assertEqual(check.call_count, 6)
                (roots["steam-demo"] / "Candidate").rmdir()
                with self.assertRaisesRegex(ValueError, "Missing steam-demo candidate"):
                    batch.verify_set(roots, candidates=True)
