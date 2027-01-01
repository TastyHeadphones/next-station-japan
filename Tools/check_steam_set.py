"""Cross-check related Steam editions on the builder. Never uploads or starts a player."""
import argparse
from pathlib import Path
import plistlib
import struct
import xml.etree.ElementTree as ET
import zipfile

if __package__:
    from . import steam_rehearsal, steam_release as release
else:
    import steam_rehearsal
    import steam_release as release


def check_products(packages, rehearsal=False):
    """Each input must already have passed steam_release.verify."""
    require = release.require
    require("steam" in packages and len(packages) >= 2, "Include the full game and at least one related edition")
    full = packages["steam"]
    synthetic = {value for _, _, *ids in steam_rehearsal.PRODUCTS.values() for value in ids}
    assigned = {}
    for role, package in packages.items():
        require(role in release.APP_VARIABLE and package["edition"] == role, f"Wrong product for {role}")
        require(package["version"] == full["version"] and
                package["verification"]["sourceSha256"] == full["verification"]["sourceSha256"],
                f"{role} was staged from a different version or source snapshot")
        if role != "steam":
            require(package["fullAppId"] == full["appId"], f"{role} references a different base game")
        if role == "steam-playtest" and "steam-demo" in packages:
            # Playtest can be built before a demo ID is issued. Reconcile
            # an ID whenever the Playtest manifest actually supplies one.
            require(package["demoAppId"] in (None, packages["steam-demo"]["appId"]),
                    "Playtest references a different demo")
        for field, value in [("app", package["appId"]), *package["depots"].items()]:
            name = f"{role} {field}"
            require(value not in assigned, f"{name} reuses {assigned.get(value)} ID {value}")
            require(rehearsal or value not in synthetic, f"{name} uses a rehearsal ID")
            assigned[value] = name
    release.check_shared_assets((f"{role} {platform}", platform, package["files"])
                                for role, package in packages.items() for platform in package["depots"])
    # A reference to an unstaged demo still must not point at a base depot.
    trial = packages.get("steam-playtest")
    if trial and "steam-demo" not in packages and trial["demoAppId"] is not None:
        require(trial["demoAppId"] not in assigned, "Playtest demo reference overlaps another product")
        require(rehearsal or trial["demoAppId"] not in synthetic, "Playtest references a rehearsal demo ID")


def verify_set(roots, candidates=False, rehearsal=False):
    """Read the source record, original XML, player receipts and complete archives for each role."""
    release.require(not (candidates and rehearsal), "A rehearsal has previews only")
    grouped = {}
    previews = {}
    for role, root in roots.items():
        preview = root / "Preview"
        for folder in (root, preview, root / "Verification"):
            release.require(folder.is_dir() and not folder.is_symlink(), f"Missing or linked {role} input {folder}")
        meta = release.verify(preview, builds=root)
        release.require(meta["uploadScript"] is False, f"Expected a preview for {role}")
        previews[role] = meta
        if candidates:
            candidate = root / "Candidate"
            release.require(candidate.is_dir() and not candidate.is_symlink(), f"Missing {role} candidate")
            meta = release.verify(candidate, reviewed_preview=preview, builds=root)
            release.require(meta["uploadScript"] is True, f"Expected a candidate for {role}")
        grouped[role] = meta
    check_products(previews, rehearsal)
    if candidates:
        check_products(grouped)
    return grouped


def main():
    parser = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    parser.add_argument("--full", type=Path, required=True, help="Full game build root containing Preview and Verification")
    parser.add_argument("--demo", type=Path, help="Demo build root")
    parser.add_argument("--playtest", type=Path, help="Steam Playtest build root")
    modes = parser.add_mutually_exclusive_group()
    modes.add_argument("--candidates", action="store_true", help="Also match every Candidate against its Preview")
    modes.add_argument("--rehearsal", action="store_true", help="Allow the project's synthetic IDs for an offline preview check")
    args = parser.parse_args()
    if not (args.demo or args.playtest):
        parser.error("Include --demo, --playtest or both")
    roots = {k: v for k, v in (("steam", args.full), ("steam-demo", args.demo),
                               ("steam-playtest", args.playtest)) if v}
    try:
        checked = verify_set(roots, args.candidates, args.rehearsal)
    except (OSError, ValueError, ET.ParseError, KeyError, TypeError, struct.error,
            zipfile.BadZipFile, plistlib.InvalidFileException) as error:
        parser.error(str(error))
    mode = "Rehearsal only" if args.rehearsal else "Candidate" if args.candidates else "Preview"
    for role, data in checked.items():
        platforms = ", ".join(f"{p} {v}" for p, v in data["depots"].items())
        print(f"{mode} · {role} {data['version']} · App {data['appId']} · {platforms}")
    print("Cross-check passed locally. No Steam access, ID ownership check or distribution approval.")


if __name__ == "__main__":
    main()
