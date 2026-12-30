"""Check native Mac window confirmation, rollback and saved settings in a temporary player."""
import argparse
import json
import statistics
import os
from pathlib import Path
import plistlib
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[1]
IDENTITY = 'jp.shiosai.windowtrial'


def configure(work):
    # Build with a clean preference domain, offline networking and a disabled mixer.
    # The probe has its own Unity Library and save path.
    for folder in ('Assets', 'Docs', 'Licenses', 'Packages', 'ProjectSettings'):
        shutil.copytree(ROOT / folder, work / folder, ignore=shutil.ignore_patterns('.DS_Store', 'ContentSelectionSettings.asset'))
    shutil.copyfile(ROOT / 'Tools/CounterProbe.cs', work / 'Assets/Scripts/CounterProbe.cs')
    shutil.copyfile(ROOT / 'Tools/PostcardProbe.cs', work / 'Assets/Scripts/PostcardProbe.cs')
    shutil.copyfile(ROOT / 'Tools/WindowProbe.cs', work / 'Assets/Scripts/WindowProbe.cs')
    for filename, fields in (
        ('ProjectSettings', {'  productName': 'NSJ Window Probe', '  companyName': 'NSJ Tests',
                             '    Standalone': IDENTITY}),
        ('AudioManager', {'  m_DisableAudio': '1', '  m_Volume': '0'})
    ):
        path = work / 'ProjectSettings' / (filename + '.asset')
        text = path.read_text()
        for key, value in fields.items():
            pattern = '^' + re.escape(key) + ': ' + (re.escape('jp.shiosai.nextstation') if value == IDENTITY else '.*') + '$'
            text, count = re.subn(pattern, key + ': ' + value, text, flags=re.M)
            if count != 1:
                raise RuntimeError(f'Unexpected {key} setting')
        path.write_text(text)


def install_hud_trial(work):
    # Inject only in the test player. The launcher does not take desktop focus.
    hud = work / 'Assets/Scripts/Hud.cs'
    start = '            BeginMenuPad();'
    source = hud.read_text()
    if source.count(start) != 1:
        raise RuntimeError('Menu dispatch changed')
    hud.write_text(source.replace(start, start + '\n#if UNITY_STANDALONE_OSX && !UNITY_EDITOR\n            ProbeHudRow();\n#endif'))


def build(work, unity, *, demo=False):
    log = work / 'editor.log'
    method = 'DemoMac' if demo else 'Mac'
    result = subprocess.run([unity, '-batchmode', '-noaudio', '-nsj-offline', '-quit',
                             '-projectPath', work, '-buildTarget', 'StandaloneOSX',
                             '-executeMethod', 'Shiosai.Editor.DesktopBuild.' + method, '-logFile', log],
                            env=dict(os.environ, NSJ_BUILD_ROOT=str(work / 'Builds')))
    if result.returncode:
        lines = log.read_text(errors='replace').splitlines()
        for line in lines:
            if 'error' in line.lower():
                print(line[:220], file=sys.stderr)
        raise RuntimeError('Unity build failed')
    app = work / 'Builds/macOS/Next Station Japan.app'
    info = plistlib.loads((app / 'Contents/Info.plist').read_bytes())
    if info.get('CFBundleIdentifier') != IDENTITY:
        raise RuntimeError('Wrong preference domain')
    return app


def check(app, log, options, expected):
    # Launch hidden, without foreground activation. Batch mode disables display changes.
    # The ticket preview now encodes 71 full-HD images and exercises all
    # ten locales. Give it the same allowance as the platform capture.
    capture = any(flag in options for flag in ('-nsj-frame-test', '-nsj-platforms', '-nsj-journey11', '-nsj-station-walk'))
    subprocess.run(['/usr/bin/open', '-g', '-j', '-n', '-W', app, '--args',
                    '-noaudio', '-nsj-offline', '-nsj-window-test', '-logFile', log, *options],
                   timeout=180 if capture else 65, check=True)
    return check_records(log, expected)


def check_records(log, expected):
    lines = log.read_text(errors='replace').splitlines()
    records = [line for line in lines if line.startswith('[WindowTest]')]
    for line in records:
        print(line, flush=True)
    if any('Exception:' in line or 'Shader error:' in line or 'AudioClip.SetData failed' in line
           or 'has been stripped from the build' in line or 'pass will not execute' in line
           for line in lines) or not records or expected not in records[-1]:
        raise RuntimeError('Native player did not complete ' + expected)
    return records


def frame_summary(lines, pairs=False, *, views=None):
    views = views or {'M': 'Marunouchi platform', 'C': 'Chiyoda passage',
             'Tunnel': 'Marunouchi window', 'Rain': 'Yamanote window in rain'}
    if pairs:
        views = {'M': 'Marunouchi platform', 'Readers': 'Marunouchi bench'}
    steps = 8 if pairs else 4
    results = []
    for line in lines:
        if not line.startswith('[WindowFrames] '):
            continue
        _, route, level, draws, numbers = line.split()
        values = [int(t) for t in numbers.split(',')]
        key = len(results)
        if (key >= steps * len(views) or route != tuple(views)[key // steps] or int(level) != key % steps or
                int(draws) < 120 or len(values) != 120 or min(values) <= 0):
            raise RuntimeError('Unexpected frame data')
        results.append({
            'view': views[route],
            **({'preset': 'High', 'focusMetres': 2 if key % 4 in (1, 2) else 0,
                'fStop': 2.8, 'step': int(level)} if pairs else {'preset': ('Low', 'Balanced', 'High', 'Ultra')[int(level)]}),
            'cameraRenders': int(draws),
            'meanFps': round(1e6 / statistics.mean(values), 2),
            'medianMs': statistics.median(values) / 1000,
            'p95Ms': sorted(values)[113] / 1000,
            'over33ms': sum(t > 1e6 / 30 for t in values),
            'intervalsUs': values,
        })
    if len(results) != steps * len(views):
        raise RuntimeError('Missing frame observations')
    return results


def check_counter(app, work, output):
    output = output.resolve()
    output.mkdir(parents=True)
    flags = ['-screen-fullscreen', '0', '-screen-width', '1600', '-screen-height', '900',
             '-nsj-counter', str(output)]
    records = check(app, work / 'counter.log', flags, 'PASS-Counter ')
    records += check(app, work / 'restart-counter.log', flags + ['-nsj-restart'], 'PASS-CounterRestart')
    (output / 'result.log').write_text(chr(10).join(records) + chr(10))
    if len(list(output.glob('*.png'))) != 22:
        raise RuntimeError('Incomplete counter run')


def check_postcards(app, work, output):
    output = output.resolve()
    output.mkdir(parents=True)
    options = ['-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720',
               '-nsj-postcards', str(output)]
    records = check(app, work / 'postcards.log', options, 'PASS-Postcards')
    records += check(app, work / 'restart-cards.log', options + ['-nsj-restart'], 'PASS-PostcardRestart')
    (output / 'result.log').write_text(chr(10).join(records) + chr(10))
    for i in range(4):
        data = (output / f'print{i}.png').read_bytes()
        if data[16:24] != bytes.fromhex('0000078000000500'):
            raise RuntimeError('Postcard resolution')


def measure_lens(app, work):
    log = work / 'lens.log'
    info = check(app, log, ['-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height',
                           '720', '-nsj-frame-test', '-nsj-focus-pairs'], 'PASS-Lens')
    rows = frame_summary(log.read_text(errors='replace').splitlines(), True)
    return {'player': info[-1],
            'method': 'Hidden native Mac player at High, Busy crowds. Simulation stopped, 36 warm-up '
                      'frames, 120 real intervals per pan. Per scene, off / 2 m / 2 m / off twice, '
                      'f/2.8. Includes background load. Not a visible or sustained benchmark.',
            'measurements': rows}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--unity', type=Path, help='Path to the Unity Editor executable')
    parser.add_argument('--report', type=Path, help='New text file for verified observations')
    parser.add_argument('--menus', type=Path, help='New folder for ten localized 1280 × 720 graphics captures')
    parser.add_argument('--tickets', type=Path, help='New folder for tickets 13 through 16 in all ten languages')
    parser.add_argument('--portraits', type=Path, help='New folder for front and side views of all six passengers')
    parser.add_argument('--timings', type=Path, help='New JSON path for an optional four-view frame interval sample')
    parser.add_argument('--lens', type=Path, help='Fresh paired focus timing JSON, without changing display preferences')
    parser.add_argument('--postcards', type=Path, help='New folder for native photo and album tests')
    parser.add_argument('--counter', type=Path, help='Fresh folder for the paper fare and journal replay')
    args = parser.parse_args()
    if args.counter and (args.counter.exists() or args.report or args.menus or args.tickets or
                         args.portraits or args.timings or args.lens or args.postcards):
        parser.error('Run --counter alone with a fresh output folder')
    if args.postcards and (args.postcards.exists() or args.report or args.menus or args.tickets or
                           args.portraits or args.timings or args.lens):
        parser.error('Run --postcards alone with a fresh output folder')
    if args.lens and (args.lens.exists() or args.report or args.menus or args.tickets or args.portraits or args.timings):
        parser.error('Run --lens alone with a fresh report path')
    if args.tickets and (args.tickets.exists() or args.tickets in (args.report, args.menus, args.portraits, args.timings)):
        parser.error('Choose a separate new ticket capture folder')
    if args.timings and (args.timings.exists() or args.timings in (args.report, args.menus, args.portraits)):
        parser.error('Choose a new and separate timing report path')
    if args.portraits and (args.portraits.exists() or args.portraits == args.menus):
        parser.error('Choose a separate new portrait folder')
    if args.menus and args.menus.exists():
        parser.error('Choose a new menu capture folder')
    if sys.platform != 'darwin':
        parser.error('Run in a Mac desktop session')
    if args.report and args.report.exists():
        parser.error('Choose a fresh report path')
    version = (ROOT / 'ProjectSettings/ProjectVersion.txt').read_text().splitlines()[0].split()[-1]
    unity = args.unity or Path('/Applications/Unity/Hub/Editor') / version / 'Unity.app/Contents/MacOS/Unity'
    if not unity.is_file():
        parser.error('Pass --unity with a valid Unity executable')
    with tempfile.TemporaryDirectory(prefix='nsj-window-') as folder:
        work = Path(folder)
        configure(work)
        install_hud_trial(work)
        app = build(work, unity)
        if args.counter:
            check_counter(app, work, args.counter)
            return
        if args.postcards:
            check_postcards(app, work, args.postcards)
            return
        if args.lens:
            data = measure_lens(app, work)
            with args.lens.open('x', encoding='utf-8') as output:
                json.dump(data, output, indent=2)
                output.write('\n')
            return
        if args.timings:
            log = work / 'frames.log'
            info = check(app, log, ['-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height',
                                   '720', '-nsj-frame-test'], 'PASS-Frames')
            rows = frame_summary(log.read_text(errors='replace').splitlines())
            data = {'player': info[-1], 'method': 'Hidden native Mac test player. Busy crowds, HUD hidden, '
                    'uncapped, 36 warm-up frames then 120 real intervals while panning. '
                    'Includes system load. Not a measure of visible presentation or sustained performance.',
                    'measurements': rows}
            with args.timings.open('x', encoding='utf-8') as output:
                json.dump(data, output, indent=2)
                output.write('\n')
        options = []
        if args.menus:
            (work / 'Menus').mkdir()
            options = ['-nsj-menus', str(work / 'Menus')]
        if args.portraits:
            (work / 'Portraits').mkdir()
            options.extend(['-nsj-portraits', str(work / 'Portraits')])
        if args.tickets:
            (work / 'Tickets').mkdir()
            options.extend(['-nsj-ticket-screens', str(work / 'Tickets')])
        records = check(app, work / 'window.log', ['-screen-fullscreen', '0', '-screen-width', '1280',
                        '-screen-height', '720', *options], 'PASS-Confirm')
        restart = ['-nsj-restart'] + (['-nsj-70'] if 'fov=70 ' in records[-1] else [])
        if 'crowd=12 ' in records[-1]:
            restart.append('-nsj-light')
        records += check(app, work / 'restart.log', restart, 'PASS-Restart')
        if args.menus:
            for i in range(10):
                with (work / 'Menus' / f'{i}.png').open('rb') as image:
                    if image.read(8) != b'\x89PNG\r\n\x1a\n':
                        raise RuntimeError('Invalid menu capture')
            shutil.copytree(work / 'Menus', args.menus)
        if args.portraits:
            images = [(work / 'Portraits' / f'{i}.png').read_bytes() for i in range(12)]
            if len(set(images)) != 12 or any(image[:8] != b'\x89PNG\r\n\x1a\n' or
                    image[16:24] != bytes.fromhex('00000500000002d0') for image in images):
                raise RuntimeError('Missing or duplicate portrait views')
            shutil.copytree(work / 'Portraits', args.portraits)
        if args.tickets:
            images = [(work / 'Tickets' / f'{n}-{i}.png').read_bytes() for n in range(13, 17) for i in range(10)]
            if len(set(images)) != 40 or any(image[:8] != bytes.fromhex('89504e470d0a1a0a') or
                    image[16:24] != bytes.fromhex('00000500000002d0') for image in images):
                raise RuntimeError('Missing or duplicate ticket views')
            shutil.copytree(work / 'Tickets', args.tickets)
        if args.report:
            with args.report.open('x', encoding='utf-8') as report:
                report.write('Mac window test in a temporary offline player with sound disabled.\n')
                report.write('Windowed mode only. Native dimensions reported by Unity.\n')
                report.write('\n'.join(records) + '\n')


if __name__ == '__main__':
    main()
