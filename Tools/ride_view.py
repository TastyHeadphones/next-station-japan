"""Review a Windows Yamanote observation alongside both original paired reports."""
import argparse
import hashlib
import json
from pathlib import Path

if __package__:
    from . import windows_kit as kit
else:
    import windows_kit as kit

CHECKS = {"route", "doors", "traffic", "track", "arrival"}
require = kit.require


def distinct(pairs):
    result = dict(pairs)
    require(len(result) == len(pairs), "Duplicate observation fields")
    return result


def review(full, demo, folder):
    pair = kit.review_pair(full, demo, folder)
    report = (folder / "Full-WindowsQA.json").read_bytes()
    digest = hashlib.sha256(report).hexdigest()
    require(digest == pair["reports"]["Full"] and json.loads(report).get("soloRide") is True,
            "Expected a verified full game Yamanote ride")
    with (folder / "RideView.json").open("rb") as stream:
        raw = stream.read(8193)
    require(len(raw) <= 8192, "Oversized observation file")
    note = json.loads(raw.decode("utf-8"), object_pairs_hook=distinct)
    require(isinstance(note, dict) and set(note) == {"mode", "fullSha256", "outcome", "checks", "notes"}
            and note["mode"] == "ride-view-v1" and note["fullSha256"] == digest,
            "Observation does not match the original full game report")
    checks = note["checks"]
    require(isinstance(checks, dict) and set(checks) == CHECKS
            and all(v in ("clear", "issue", "unseen") for v in checks.values()), "Incomplete observations")
    issues = sorted(k for k, value in checks.items() if value == "issue")
    missed = sorted(k for k, value in checks.items() if value == "unseen")
    outcome = "issue" if issues else "unseen" if missed else "clear"
    text = note["notes"]
    require(note["outcome"] == outcome and isinstance(text, str) and len(text) <= 600
            and (not issues or text.strip()), "Observation summary or issue notes are inconsistent")
    return dict(mode="ride-view-review", pair=pair, observerOutcome=outcome,
                observationSha256=hashlib.sha256(raw).hexdigest(), issues=issues, missed=missed)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for flag in ("full", "demo", "review", "out"):
        parser.add_argument("--" + flag, type=Path, required=True)
    args = parser.parse_args()
    try:
        result = review(args.full, args.demo, args.review)
        with args.out.open("x", encoding="utf-8") as stream:
            json.dump(result, stream, indent=2)
            stream.write("\n")
    except (kit.release.Invalid, OSError, ValueError, RecursionError, KeyError, TypeError) as exc:
        parser.error(str(exc))
    print("Observer result", result["observerOutcome"])
    return 0 if result["observerOutcome"] == "clear" else 1


if __name__ == "__main__":
    raise SystemExit(main())
