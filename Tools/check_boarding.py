"""Render and validate track 5 instructions in a disposable silent Mac player."""
import argparse
import json
from pathlib import Path
import shutil
import sys
import tempfile

if __package__:
    from . import check_mac_window as window
    from .check_companion_window import install_plan_hold
    from .check_journey import verify_png
else:
    import check_mac_window as window
    from check_companion_window import install_plan_hold
    from check_journey import verify_png

STEPS = ('Departing', 'Wait', 'Arriving', 'Opening', 'Approach', 'Board', 'Closing')
CODES = 'en zh-Hans ru es-ES pt-BR de fr ja pl ko'.split()


def configure(work):
    window.configure(work)
    scripts = work / 'Assets/Scripts'
    for name in ('Window', 'Counter', 'Postcard'):
        (scripts / (name + 'Probe.cs')).unlink()
    install_plan_hold(work)
    shutil.copyfile(Path(__file__).with_name('BoardingProbe.cs'), scripts / 'BoardingProbe.cs')


def run(work, unity, output):
    app = window.build(work, unity)
    images = work / 'views'
    images.mkdir()
    records = window.check(app, work / 'boarding.log',
                           ['-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720',
                            '-nsj-boarding', str(images)], 'PASS-Boarding ')
    if records[:-1] != ['[WindowTest] Doors '+step+' verified' for step in STEPS]:
        raise RuntimeError('Missing or unexpected boarding observation')
    expected = {f'door{step}-{code}.png' for step in STEPS for code in CODES}
    expected.update(f'{mode}-{code}.png' for mode in ('transfer', 'full') for code in CODES)
    expected.update(f'{view}{n}-en.png' for view in ('near', 'correct') for n in (2, 5))
    expected.update(f'{direction}-en.png' for direction in ('west', 'east', 'south'))
    hashes = {p.name: verify_png(p, True) for p in sorted(images.glob('*.png'))}
    if set(hashes) != expected or len(set(hashes.values())) != len(expected):
        raise RuntimeError('Missing or duplicate boarding view')
    report = {'method': 'Hidden Mac player, scripted solo times and held map, sound off. Inspect text visually.',
              'observations': records, 'captureSha256': hashes}
    (images / 'report.json').write_text(json.dumps(report, indent=2)+'\n')
    shutil.copytree(images, output)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--captures', type=Path, required=True, help='New local folder for 97 PNGs and report')
    parser.add_argument('--unity', type=Path)
    args = parser.parse_args()
    if sys.platform != 'darwin' or args.captures.exists():
        parser.error('Use a Mac desktop session and a fresh output folder')
    version = (window.ROOT / 'ProjectSettings/ProjectVersion.txt').read_text().splitlines()[0].split()[-1]
    unity = args.unity or Path('/Applications/Unity/Hub/Editor') / version / 'Unity.app/Contents/MacOS/Unity'
    if not unity.is_file():
        parser.error('Supply the Unity executable using --unity')
    with tempfile.TemporaryDirectory(prefix='nsj-boarding-') as root:
        work = Path(root)
        configure(work)
        run(work, unity, args.captures)


if __name__ == '__main__':
    main()
