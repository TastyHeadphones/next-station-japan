"""Measure rendered single-line text in a silent, temporary Unity player."""
import argparse
from itertools import product
import json
from pathlib import Path
import shutil
import sys
import tempfile

if __package__:
    from . import check_mac_window as window
    from .check_boarding import CODES
else:
    import check_mac_window as window
    from check_boarding import CODES

SIZES = [(960, 540), (1024, 768), (1280, 800), (1920, 1080)]
SCREENS = ('settings', 'board', 'walk')
MODES = ('compact', 'full')


def configure(work):
    window.configure(work)
    scripts = work / 'Assets/Scripts'
    for name in ('Window', 'Counter', 'Postcard'):
        (scripts / (name + 'Probe.cs')).unlink()
    shutil.copyfile(Path(__file__).with_name('HudFitProbe.cs'), scripts / 'HudFitProbe.cs')
    hud = scripts / 'Hud.cs'
    text = hud.read_text()
    draw = '            GUI.Label(R(x,y,w,h),text,type);'
    if text.count(draw) != 1:
        raise RuntimeError('Cannot locate the text drawing call')
    hud.write_text(text.replace(draw, draw + """
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            MeasureLabel(text,R(x,y,w,h));
#endif"""))


def results(records, size):
    found = {}
    for line in records:
        prefix, tag, resolution, screen, mode, lang, labels, pixels, overlaps, outside = line.split()
        key = screen, mode, lang
        if prefix != '[WindowTest]' or tag != 'Fit' or resolution != size or key in found:
            raise ValueError(line)
        counts = list(map(int, (labels, pixels, overlaps, outside)))
        if min(counts) < 0 or counts[0] < 4 or counts[1] == 0:
            raise ValueError(line)
        found[key] = dict(screen=screen, mode=mode, language=lang, labels=counts[0],
                          minimumFont=counts[1], overlaps=counts[2], offscreen=counts[3])
    if set(found) != set(product(SCREENS, MODES, CODES)):
        raise ValueError('Expected both layouts on all three screens in all ten languages')
    return list(found.values())


def run(work, unity, report):
    app = window.build(work, unity)
    data = {}
    versions = set()
    for width, height in SIZES:
        size = f'{width}x{height}'
        log = work / (size + '.log')
        records = window.check(app, log, ['-screen-fullscreen', '0', '-screen-width', str(width),
                                        '-screen-height', str(height), '-nsj-fit'], 'PASS-Fit ')
        versions.add(records[-1].split()[-1])
        data[size] = results(records[:-1], size)
        for line in log.read_text(errors='replace').splitlines():
            if line.startswith('[Fit]'):
                print(size, line)
    if len(versions) != 1:
        raise ValueError('Mismatched players')
    result = dict(version=versions.pop(), windows=data,
                  method='Offline Mac text bounds in Settings, boarding at Tokyo and alighting at Ōtemachi. '
                         'Single-line labels, excluding the centre dot. One pixel overlap tolerance. '
                         'Inspect legibility, signs and translation quality separately.')
    with report.open('x') as output:
        json.dump(result, output, indent=2)
        output.write('\n')
    all_rows = [row for rows in data.values() for row in rows]
    if any(r['overlaps'] or r['offscreen'] for r in all_rows):
        raise RuntimeError('HUD fit failures. Inspect the report and colliding labels.')
    print(len(all_rows), 'layouts measured,', sum(r['labels'] for r in all_rows), 'labels')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--report', type=Path, required=True)
    parser.add_argument('--unity', type=Path)
    args = parser.parse_args()
    if sys.platform != 'darwin' or args.report.exists():
        parser.error('Run in a Mac desktop session with a fresh report path')
    version = (window.ROOT / 'ProjectSettings/ProjectVersion.txt').read_text().splitlines()[0].split()[-1]
    unity = args.unity or Path('/Applications/Unity/Hub/Editor') / version / 'Unity.app/Contents/MacOS/Unity'
    if not unity.is_file():
        parser.error('Supply the Unity executable using --unity')
    with tempfile.TemporaryDirectory(prefix='nsj-hud-') as root:
        work = Path(root)
        configure(work)
        run(work, unity, args.report)


if __name__ == '__main__':
    main()
