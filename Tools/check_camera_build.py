"""Check Unity 6000.7 camera variants in two build logs and compare desktop data files.

A clean build must log shader compilation. Incremental builds can reuse this
evidence only if all four serialized assets match the reference for that target.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re

PASSES = ("CoC", "Prefilter", "Blur", "Post Blur", "Composite")
FILES = ("globalgamemanagers.assets", "globalgamemanagers.assets.resS",
         "resources.assets", "resources.assets.resS")
TARGETS = {"macOS": ("metal",), "Windows": ("dx11", "dx12")}


def require(ok, text):
    if not ok:
        raise ValueError(text)


def variants(log, platform):
    text = log.read_text(errors="replace")
    require("Shiosai "+platform+" build complete (0 errors, 0 warnings)." in text, f"Check {log.name}")
    current = backend = None
    found = {}
    for line in text.splitlines():
        if line.startswith('  Pass "Bokeh Depth Of Field '):
            match = re.fullmatch(r'  Pass "Bokeh Depth Of Field (.*)" \((fp|vp)\)', line)
            require(match, "Unexpected bokeh pass header")
            current = " ".join(match.groups())
        elif line.startswith(('  Pass ', 'Compiling shader ')):
            current = None
        elif current and 'Target graphics API:' in line:
            backend = line.split(':')[-1].strip()
        elif current and 'After scriptable stripping:' in line:
            count = int(line.split(':')[-1])
            require(count > 0, f"{log.name} stripped {current} on {backend}")
            found.setdefault(backend, set()).add(current)
    expected = {f'{name} {stage}' for name in PASSES for stage in ('vp', 'fp')}
    for backend in TARGETS[platform]:
        require(found.get(backend) == expected, f"Need complete shader compilation evidence for {backend}")
    return {key: sorted(values) for key, values in found.items()}


def digest(path):
    sha = hashlib.sha256()
    with path.open('rb') as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b''):
            sha.update(block)
    return sha.hexdigest()


def inspect(folder, platform, plate):
    data = folder / platform / ("Next Station Japan.app/Contents/Resources/Data" if platform == "macOS"
                               else "Next Station Japan_Data")
    shader = (data / FILES[0]).read_bytes()
    for name in PASSES:
        require(("Bokeh Depth Of Field "+name).encode() in shader, f'Missing {name} in {data}')
    require(b'Thin01' in shader and b'Medium01' in shader, f'Missing film grain in {data}')
    resources = (data / 'resources.assets').read_bytes()
    require(plate and plate in resources and b'PassengerCamera' in resources, f'Check print and camera assets in {data}')
    return {name: digest(data / name) for name in FILES}


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--logs', required=True, type=Path, help='Directory containing fresh Mac.log and Windows.log')
    cli.add_argument('--report', type=Path, help='Fresh JSON output path')
    cli.add_argument('builds', type=Path, nargs='+', help='Full build root followed by same-art builds or content folders')
    args = cli.parse_args()
    data = {"scope": "Shader compilation and serialized data only. Rendering requires a live player.", "checks": {}}
    plate = (Path(__file__).resolve().parents[1] / 'Assets/Resources/Postmark.bytes').read_bytes()
    for target, log in [('macOS', 'Mac.log'), ('Windows', 'Windows.log')]:
        evidence = variants(args.logs / log, target)
        reference = inspect(args.builds[0], target, plate)
        for folder in args.builds[1:]:
            require(inspect(folder, target, plate) == reference, f'Asset mismatch for {target} in {folder}')
        data["checks"][target] = {"programs": evidence, "sha256": reference, "builds": len(args.builds)}
        print(f'{target} camera programs and printed cards verified in {len(args.builds)} builds.')
    if args.report:
        with args.report.open('x') as stream:
            json.dump(data, stream, indent=2)
            stream.write('\n')


if __name__ == '__main__':
    try:
        main()
    except (ValueError, OSError) as error:
        raise SystemExit(str(error))
