"""Check the buyer guide against TokyoNetwork's resource, or regenerate with --write."""

import argparse
import json
from pathlib import Path
import re
import sys


TOOLS = Path(__file__).resolve().parent
SOURCE = TOOLS.parent / "Assets/Resources/Tokyo1980.txt"
OUTPUT = TOOLS / "ServiceData.js"
DEMO = {"M", "T", "C", "I"}
# Selectable stops in each service, excluding the extra row closing the loop.
COUNTS = {
    "M": 24, "G": 18, "H": 21, "T": 21, "C": 19, "Y": 12,
    "Z": 4, "A": 20, "I": 24, "S": 16, "Mb": 4, "Cb": 2,
    "JY": 29, "JC": 24, "JB": 37, "JK": 45, "JA": 4, "JO": 25,
    "JT": 21, "JJ": 10, "JL": 12, "JN": 25, "JM": 21, "JH": 18,
    "JE": 25, "JI": 7, "JU": 13, "JX": 9, "JTk": 21,
}


def parse(text):
    services = {}
    for number, raw in enumerate(text.splitlines(), 1):
        row = raw.strip()
        if not row:
            continue
        fields = row.split("|")
        header = row.startswith("@")
        if len(fields) != (4 if header else 6) or not all(f.strip() for f in fields):
            raise ValueError(f"line {number}: missing or malformed fields")
        if header:
            tag, ja, en, color = fields
            code = tag[1:]
            if code in services or code not in COUNTS:
                raise ValueError(f"line {number}: duplicate or unrecognized service {code!r}")
            if not re.fullmatch(r"[0-9a-fA-F]{6}", color):
                raise ValueError(f"line {number}: invalid color for {code}")
            stops = []
            services[code] = dict(code=code, ja=ja, en=en, color="#" + color.lower(),
                                  demo=code in DEMO, circular=code == "JY", stops=stops)
            continue
        if not services:
            raise ValueError(f"line {number}: stop before first service")
        ja, en, x, y, layout, distance = fields
        if not (re.fullmatch(r"[UD][IS]", layout) and re.fullmatch(r"-?\d+", x)
                and re.fullmatch(r"-?\d+", y) and distance.isdecimal()
                and (int(distance) > 0) == bool(stops)):
            raise ValueError(f"line {number}: invalid stop data for {code}")
        stops.append(dict(ja=ja, en=en))

    missing = COUNTS.keys() - services.keys()
    if missing:
        raise ValueError("missing services " + ", ".join(sorted(missing)))
    loop = services["JY"]["stops"]
    if not loop or loop[0] != loop[-1] or loop[0]["ja"] != "東京":
        raise ValueError("JY must return to its first Tokyo stop")
    loop.pop()
    for code, service in services.items():
        stops = service["stops"]
        if len(stops) != COUNTS[code] or len({s["ja"] for s in stops}) != len(stops):
            raise ValueError(f"{code} must have {COUNTS[code]} distinct stops")
    return list(services.values())


def generate(text):
    services = parse(text)
    subway = [s for s in services if not s["code"].startswith("J")]
    demo = [s for s in services if s["demo"]]
    stops = [stop for s in services for stop in s["stops"]]
    totals = (len(services), len(subway), len(demo), len(stops),
              len({s["ja"] for s in stops}), sum(len(s["stops"]) for s in demo))
    if totals != (29, 12, 4, 531, 396, 88):
        raise ValueError(f"unexpected service or station totals {totals}")
    rows = ",\n  ".join(json.dumps(s, ensure_ascii=False, separators=(",", ":")) for s in services)
    return ("window.NSJ_SERVICES = [\n  " + rows + "\n];\n").encode("utf-8")


def main():
    parser = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    parser.add_argument("--write", action="store_true", help="replace the generated ServiceData.js")
    args = parser.parse_args()
    try:
        expected = generate(SOURCE.read_text(encoding="utf-8-sig"))
        if args.write:
            OUTPUT.write_bytes(expected)
        elif not OUTPUT.is_file() or OUTPUT.read_bytes() != expected:
            sys.exit("ServiceData.js is missing or stale. Run python3 Tools/service_data.py --write from the repository root.")
    except (ValueError, OSError) as error:
        sys.exit(f"ServiceData.js: {error}")
    print(("Wrote" if args.write else "Verified") + " ServiceData.js (29 services, 12 subway, 4 demo, 531 stops across services)")


if __name__ == "__main__":
    main()
