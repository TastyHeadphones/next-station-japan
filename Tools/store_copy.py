"""Export the two solo Steam listings as individual UTF-8 fields for review."""
import argparse
import json
from pathlib import Path
import zipfile

ROOT = Path(__file__).resolve().parents[1]


def listing_fields(root):
    source = root / "Assets/Resources"
    lines = {}
    for row in (source / "Tokyo1980.txt").read_text(encoding="utf-8-sig").splitlines():
        if row.startswith("@"):
            code = row.split("|")[0][1:]
            stops = lines[code] = []
        elif "|" in row:
            stops.append(row.split("|")[0])
    if len(lines) != 29 or {k for k, v in lines.items() if "大手町" in v} != {"M", "T", "C", "I"}:
        raise ValueError("Review advertised service counts and transfers")
    for key, origin, end, direction in (("JY", "原宿", "渋谷", 1), ("T", "日本橋", "大手町", -1),
                                         ("M", "大手町", "東京", 1)):
        stops = lines[key]
        if stops.index(end) - stops.index(origin) != direction:
            raise ValueError("Review station order for " + key)
    labels = [row.split("|") for row in (source / "Passenger.txt").read_text(encoding="utf-8-sig").splitlines()]
    fields = {}
    for lang in ("en", "ja"):
        column = labels[0].index(lang)
        names = {row[0]: row[column] for row in labels[1:] if len(row) > column}
        content = json.loads((root / "Docs/StoreCopy" / (lang + ".json")).read_text(encoding="utf-8"))
        if set(content) != {"full", "demo"}:
            raise ValueError("Expected full game and demo")
        for role, copy in content.items():
            if set(copy) != {"short", "about"} or not 1 <= len(copy["short"]) <= 300:
                raise ValueError("Review the short description or missing fields")
            for key in (("tickets", "other", "tour") if role == "demo" else ("tickets", "other")):
                if names[key] not in copy["about"]:
                    raise ValueError(f"Review {role} {lang} menu label {key}")
            for field, text in copy.items():
                if not text.strip() or text != text.strip() or any(c in text for c in "\x00\r<>"):
                    raise ValueError("Invalid plain-text field")
                fields[f"{role}/{lang}/{field}.txt"] = text.encode("utf-8")
    return fields


def export(target):
    fields = listing_fields(ROOT)
    with zipfile.ZipFile(target, "x") as archive:
        for name, data in fields.items():
            archive.writestr(zipfile.ZipInfo(name), data)
    with zipfile.ZipFile(target) as archive:
        if {name: archive.read(name) for name in archive.namelist()} != fields:
            raise ValueError("Listing archive mismatch")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("output", type=Path)
    export(cli.parse_args().output)
