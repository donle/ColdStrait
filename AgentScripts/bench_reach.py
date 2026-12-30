"""Measure the installed game at the requested display size, one scene at a time.

Use --tide for 潮门三角洲 (0.5.0), or omit it for 回澜群岬 (0.4.0).
Run from the project folder. Start with --quick, then repeat without --quick.
No game launches until --run is specified. Uses the released executable.
"""
import argparse
import csv
from pathlib import Path
import re
import subprocess
import sys
from benchmark_report import FIELDS, INTERVAL, DISPATCH, WINDOW, summary

ROOT = Path(__file__).resolve().parents[1]
LOADS = ('march', 'redirect', 'mass', 'industry', 'chart')


def export(path, keys, rows):
    if rows:
        with path.open('x', encoding='utf-8', newline='') as f:
            out = csv.DictWriter(f, fieldnames=keys, lineterminator='\n')
            out.writeheader()
            out.writerows(rows)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--tide', action='store_true', help='Use the 0.5.0 naval map and player')
    parser.add_argument('--player', type=Path, help='Path to the compatible Mac app or player executable')
    parser.add_argument('--out', type=Path, help='New directory under which to save logs and CSV files')
    parser.add_argument('--size', default='1920x1080', help='Window width and height in pixels')
    parser.add_argument('--quality', choices=('auto', 'fine', 'low'), default='auto')
    parser.add_argument('--cases', nargs='+', choices=('tide', 'reach', *LOADS))
    parser.add_argument('--quick', action='store_true', help='Shorter timing samples')
    parser.add_argument('--screens', action='store_true', help='Save a screenshot during the warm-up of each trial')
    parser.add_argument('--run', action='store_true', help='Run the selected benchmarks in a new window')
    a = parser.parse_args()
    if not re.fullmatch(r'[1-9]\d{2,4}x[1-9]\d{2,4}', a.size):
        parser.error('Expected dimensions such as 1920x1080')
    sector = 'Tide' if a.tide else 'Reach'
    normal = sector.lower()
    allowed = (normal, *LOADS)
    a.cases = a.cases or allowed
    if not set(a.cases) <= set(allowed):
        parser.error('Use --tide with the tide case only. Choices for this build are ' + ', '.join(allowed))
    if len(set(a.cases)) != len(a.cases):
        parser.error('Use each case only once')
    player = (a.player or ROOT / 'Builds' / (sector + '.app')).resolve()
    if player.suffix == '.app':
        player = player/'Contents/MacOS/Cold Strait'
    if a.run:
        if not player.is_file():
            parser.error(f'Player not found at {player}')
        if not a.out or a.out.exists():
            parser.error('Supply --out and the name of a new folder')
        a.out.mkdir(parents=True, exist_ok=False)
    w, h = a.size.split('x')
    flags = ['-screen-fullscreen', '0', '-screen-width', w, '-screen-height', h,
             '-straitBenchmark', '-strait' + sector]
    if a.quality != 'auto':
        flags.append('-strait' + a.quality.capitalize())
    if a.quick:
        flags.append('-straitQuick')
    if a.screens:
        flags.append('-straitScreens')
    results, orders, intervals, windows = [], [], [], []
    for case in a.cases:
        args = flags + ([] if case == normal else ['-strait'+case.capitalize()])
        log = (a.out or Path('Logs'))/(case+'.log')
        print(player.name, *args, '-logFile', log, flush=True)
        if not a.run:
            continue
        subprocess.run([str(player), *args, '-logFile', str(log.resolve())],
                       check=True, timeout=600)
        rows = summary(log, orders, intervals, windows)
        if len(rows)!=1 or rows[0]['sector']!=sector or rows[0]['result']!=case or rows[0]['pixels']!=a.size:
            raise ValueError(f'Unexpected scene or window size. Check {log}')
        row = rows[0]
        results.append(row)
        print("  {fps} fps, 1% low {low1}, worst second {worst1s}, "
              "{missed}/{n} over 16.67 ms, longest streak {streak}".format(**row), flush=True)
    if a.run:
        export(a.out/'Benchmarks.csv', FIELDS, results)
        export(a.out/'Orders.csv', DISPATCH, orders)
        export(a.out/'Intervals.csv', INTERVAL, intervals)
        export(a.out/'Windows.csv', WINDOW, windows)


if __name__ == '__main__':
    try:
        main()
    except (subprocess.SubprocessError, OSError, ValueError) as error:
        print(error, file=sys.stderr)
        sys.exit(1)
