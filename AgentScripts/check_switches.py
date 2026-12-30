"""Extract real frame intervals around injected load samples in temporary QA builds."""
from pathlib import Path
import sys
import csv
from benchmark_report import fields


def get_switches(path):
    entries = []
    for line in path.read_text(encoding="utf8",errors="replace").splitlines():
        if not line.startswith('SWITCH '):
            continue
        row = fields(line)
        times = row.pop('frames').split(',')
        if len(times)!=12 or int(row['stage'])!=len(entries) or int(row['units'])!=288:
            raise ValueError(f'Incomplete stress test in {path}')
        entries.append({'run':path.stem, **row, 'peakMs':format(max(map(float,times)), '.3f'),
                         **{f'frame{i+1}':v for i,v in enumerate(times)}})
    if len(entries) not in (6,7) or not any(e['resolution']=='1024' for e in entries):
        raise ValueError(f'No switch in {path}')
    if len(entries)==7:
        if entries[-1]['resolution']!='2048' or any(e['pipelineChanged']!='False' or
                e['msaa']!='2' or e['cascades']!='2' for e in entries):
            raise ValueError(f'Unexpected renderer in {path}')
    return entries


if __name__=='__main__':
    rows = [entry for path in sys.argv[1:] for entry in get_switches(Path(path))]
    if not rows:
        raise SystemExit('Provide one or more player logs')
    out = csv.DictWriter(sys.stdout,fieldnames=list(rows[0]),lineterminator='\n')
    out.writeheader()
    out.writerows(rows)
