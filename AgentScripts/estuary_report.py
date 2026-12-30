"""Check CLI test output and write portable tables for the Estuary playtest.

Execute EstuaryFlow.Shoals followed by EstuaryFlow.Full in that order.
Include Muster, FrontierTrials.Mines, FrontierTrials.Escorts, Haulage.Full
and EstuaryStrategy.Full. Add EstuaryStrategy.Large and Countermarch.Run for
the Reserves and Countermarch tables. Run this script at the project root on
the resulting UTF-8 logs. Only recognised simulation measurements are exported.
"""
import argparse
import csv
import re
from pathlib import Path


def require(condition, detail):
    if not condition:
        raise ValueError(detail)


def read_tables(log):
    tables = {}

    def rows(name, columns, pattern, size):
        data = re.findall(pattern, log)
        require(len(data) == size, f'{name}: expected {size} rows, found {len(data)}')
        require(all(len(row) == len(columns.split()) for row in data), f'{name}: field count')
        tables[name] = [columns.split()] + data
        return data

    require(not re.search(r'\b(?:FAIL|ERROR|Exception)\b|error CS\d+', log), 'Test failed')
    crossings = rows(
        'Crossings', 'wallX barrierTick heading shape side orders perOrder targetZOffset ford '
        'westSouth westLowerFord westMiddle westUpperFord westNorth '
        'eastSouth eastLowerFord eastMiddle eastUpperFord eastNorth '
        'arrived started split bankSeconds p90Seconds doneSeconds waitingPeak longestWaitSeconds '
        'maxSpread meanBerthError blocked wrongPassage planMs',
        r'wall(-?\d+)@(-?\d+) dir(\d+) (\w+) side(\d+) (\d+)x(\d+) z(-?\d+) viaFord(\w+) '
        + r'(\d+)/' * 9 + r'(\d+) arrived (\d+)/(\d+) split (\d+) past ([\d.]+)s '
        r'done ([\d.]+)/([\d.]+)s stopped (\d+)x(\d+)s lag ([\d.]+) drift ([\d.]+) '
        r'invalid (\d+)/(\d+) order ([\d.]+)ms', 30)
    for row in crossings:
        total = int(row[5]) * int(row[6])
        require(all(sum(map(int, row[i:i+5])) == total for i in (9, 14)), row)
        require(int(row[19]) == int(row[20]) == total, row)
        require(int(row[21]) == int(row[-3]) == int(row[-2]) == 0, row)

    # Keep the radius statistics separate from the destination statistics.
    # The latter can look perfect even if the individual groups scatter.
    samples = re.findall(
        r'Cohesion (\d+)x(\d+) (-?\d+) ford(\w+) 70% spread median([\d.]+) p90 ([\d.]+) '
        r'tail ([\d.]+)/([\d.]+) length on island ([\d.]+)/([\d.]+) stall(\d+)s '
        r'done([\d.]+)s split(\d+) pending(\d+)', log)
    require(len(samples) == len(crossings), 'Missing in-transit samples')
    cohesion = [tables['Crossings'][0][:9] + ('measuredGroup r70Median r70P90 rMaxMedian '
                'rMaxP90 corridorLengthMedian corridorLengthP90').split()]
    for route, group in zip(crossings, samples):
        require(route[5:9] == group[:4] and group[10:13] == (route[26], route[24], route[21])
                and int(group[13]) == 0, 'Inconsistent data for ' + str(route[:9]))
        require(all(0 <= float(group[i]) <= float(group[j])
                    for i, j in [(4, 5), (6, 7), (8, 9), (4, 6), (5, 7)]), group)
        n = 10 if int(route[5]) == 1 and int(route[6]) >= 50 else int(route[6])
        cohesion.append([*route[:9], n, *group[4:10]])
    tables['Cohesion'] = cohesion

    flags = rows(
        'Reinforcements', 'units wall vehicleX vehicleZ infantryX infantryZ within29 pending '
        'stableSeconds productionSeconds peakOnDeck wrongBank p90Radius farthest blocked contacts',
        r'MUSTER (\d+) wall(\w+) at\((-?\d+), (-?\d+)\)/\((-?\d+), (-?\d+)\) near (\d+) '
        r'pending (\d+) finish (\d+)s last trained (\d+)s peak deck (\d+), banks (\d+), '
        r'p90 ([\d.]+) max ([\d.]+), invalid (\d+), contacts (\d+)', 5)
    for row in flags:
        require(all(int(row[i]) == 0 for i in (7, 11, 14, 15)) and float(row[13]) < 38, row)

    mines = rows(
        'Mines', 'side depositIndex startSeconds plantX plantZ cargo40s trips40s',
        r'([01])/(\d+) starts ([\d.]+)s at \((-?\d+), (-?\d+)\) ore=(\d+) trips=(\d+)', 20)
    require(len({(s, i) for s, i, *_ in mines}) == 20, 'Duplicate site')
    for side, i, t, x, z, cargo, trips in mines:
        require(int(cargo) == int(trips) * (510 if int(i) >= 8 else 340) > 0, i)
    escorts = rows('Escorts', 'escorts depositIndex startSeconds cargo50s',
                   r'(\d+) / (\d+) at ([\d.]+)s built cargo (\d+)', 20)
    require(all(int(r[-1]) > 0 for r in escorts), 'Empty convoy')
    loads = rows('Haulage', 'depositIndex trucks trips100s longestGapSeconds x z plantX plantZ',
                 r'outpost M(\d+)x(\d+) trips (\d+) gap ([\d.]+)s deposit \((-?\d+), (-?\d+)\) '
                 r'plant \((-?\d+), (-?\d+)\) ok', 48)
    require(len({(i, n) for i, n, *_ in loads}) == 48, 'Duplicate cargo sample')

    schema = ('mode difficulty startingCombatUnits result reason seconds waves usScore aiScore '
        'ourPeakMines aiPeakMines ourPeakSites activeLines income peakArmy peakCombined blocked '
        'kills losses usHQ aiHQ cpuSeconds')
    game = (r'(\w+) (\w+) start (\d+) (Victory|Defeat)/(\w+) ([\d.]+)s waves (\d+) score '
        r'(\d+)/(\d+) mines (\d+)/(\d+) sites (\d+) parallel (\d+) income (\d+) army (\d+) '
        r'peak (\d+) blocked (\d+) cas (\d+)/(\d+) HQ (-?\d+)/(-?\d+) cpu ([\d.]+)')
    matches = rows('Matches', schema, r'(?:^|\n|result:)\s*'+game, 12)
    require(len({(mode, difficulty) for mode, difficulty, *_ in matches}) == 12, 'Duplicate match')
    require(all(int(row[16]) == 0 for row in matches), 'Blocked unit')
    if re.search(r'large \d+ \w+ \w+ start ', log):
        extended = rows('Reserves', 'earliestOffensiveSeconds '+schema, r'large (\d+) '+game, 12)
        require(len({row[:3] for row in extended}) == 12, 'Duplicate reserve match')
        require(all(int(row[17]) == 0 for row in extended), 'Blocked reinforcement')
    if "redirect " in log:
        rerouted = rows(
            'Countermarch', 'order side changedAtSeconds beyondFirstBank total stableSeconds pending '
            'wrongBank blocked r90 farthest',
            r'redirect (\w+) side ([01]) at (\d+)s across (\d+)/(\d+) settle (\d+)s '
            r'pending (\d+) wrong (\d+) invalid (\d+) r90 ([\d.]+) max ([\d.]+)', 12)
        require(len({row[:2] for row in rerouted}) == 12, 'Duplicate direction change')
        for row in rerouted:
            require(int(row[4]) == 80 and int(row[5]) > 0
                    and all(int(i) == 0 for i in row[6:9]), row)
    return tables


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('logs', type=Path, nargs='+')
    parser.add_argument('--out', type=Path, default=Path('docs/Estuary'))
    opts = parser.parse_args()
    data = read_tables('\n'.join(p.read_text(encoding='utf-8') for p in opts.logs))
    opts.out.mkdir(exist_ok=True, parents=True)
    for name, table in data.items():
        with (opts.out / (name + '.csv')).open('w', newline='', encoding='utf-8') as out:
            csv.writer(out, lineterminator='\n').writerows(table)
        print(name, len(table) - 1)


if __name__ == '__main__':
    main()
