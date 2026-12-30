"""Summarise the independent UI measurements from full -straitAtlas QA runs.

Run on the Mac test player logs, alongside the original game screenshots.
The production app does not contain the recorder or virtual input devices.
"""
import argparse
import csv
from pathlib import Path
import re
import sys
from PIL import Image

VIEWS = set("""Home Landing Pads Mirror Rivals Frontier Siege Close Towers Race Contest Plan Ready Hold Start Selected
Radial Overview Outpost Chart Relief Routes Vanguard Forward Build Siting Mine Local LocalWheel
Rules Link Host Story Manual Army March Battle Contact Pioneer Fabrication""".split())
HEADER = ('pixels', 'view', 'gameTime', 'zoom', 'selected', 'hudPercent', 'visible',
          'friendly', 'widgets', 'targets', 'labels')
ROW = re.compile(r'^ATLAS (\w+) time=([0-9.]+) (\d+)x(\d+) (.+)$', re.M)
HUD = re.compile(r'selected=(\d+), zoom=([\d.]+), HUD=([\d.]+)%, friendly mobiles in clear view='
                 r'(\d+)/(\d+), widgets=(\d+), events=1, InputSystem=True, issues=\[\]$')
PANEL = re.compile(r'module=True hit=(\d+) text=(\d+) issues=\[\]$')


def report(log):
    source = log.read_text(encoding='utf-8', errors='replace')
    seen = set()
    rows = []
    size = None
    if 'ATLAS reach complete' not in source or 'Exception:' in source or 'REVIEW ' in source:
        raise ValueError(f'Incomplete atlas in {log}')
    for shot, tick, width, height, result in ROW.findall(source):
        if shot in seen or shot not in VIEWS:
            raise ValueError(f'Unexpected view {shot}')
        seen.add(shot)
        dimensions = (int(width), int(height))
        image = log.parent/(log.stem+'-'+shot+'.jpg')
        with Image.open(image) as frame:
            frame.load()
            if frame.size!=dimensions or size and size!=dimensions:
                raise ValueError(f'Unexpected resolution for {image}')
        size = dimensions
        hud, panel = HUD.search(result), PANEL.search(result)
        row = dict(pixels=width+'x'+height, view=shot, gameTime=tick)
        if hud:
            selected, zoom, area, visible, friendly, widgets = hud.groups()
            row.update(selected=selected, zoom=zoom, hudPercent=area, visible=visible,
                       friendly=friendly, widgets=widgets)
            if shot in ('Start','Selected','Overview','Army','Pioneer') and (visible!=friendly or not int(friendly)):
                raise ValueError(f'Opening offscreen: {shot} {visible}/{friendly} at {size}')
        elif panel:
            row.update(targets=panel[1], labels=panel[2])
        else:
            raise ValueError(f'{image} / {result}')
        rows.append(row)
    if seen!=VIEWS:
        raise ValueError(f'Missing screens {VIEWS-seen}')
    return rows


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('logs', type=Path, nargs='+')
    rows = [row for log in parser.parse_args().logs for row in report(log)]
    if len({(r['pixels'],r['view']) for r in rows})!=len(rows):
        raise ValueError('Repeat measurement for one resolution')
    data = csv.DictWriter(sys.stdout, fieldnames=HEADER, lineterminator='\n')
    data.writeheader()
    data.writerows(rows)
