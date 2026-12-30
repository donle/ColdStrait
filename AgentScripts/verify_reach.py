"""Run independent Cold Strait checks against an open Unity editor.

The project must already be open in the ColdStrait scene, in edit mode.
Use --tide for the 0.5.0 naval tests. Defaults to listing exact entries without starting a simulation.
"""
import argparse
from pathlib import Path
import re
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
GROUPS = {
    'coast': (
        "ReachAllLots.Part01 ReachAllLots.Part02 ReachAllLots.Part03 ReachAllLots.Part04"
        " ReachAllLots.Part05 ReachAllLots.Part06 ReachAllLots.Part07 ReachAllLots.Part08"
        " ReachAllLots.Part09 ReachAllLots.Part10 ReachAllLots.Part11 ReachAllLots.Part12"
        " ReachAllLots.Part13 ReachAllLots.Part14 ReachAllLots.Part15 ReachAllLots.Part16"
        " ReachAllLots.Part17"
    ).split(),
    'haul': "ReachHaul.First ReachHaul.Second ReachHaul.Third ReachHaul.Fourth ReachHaul.Fifth".split(),
    'movement': (
        "ReachFlow.Cape ReachFlow.Regiments ReachFlow.Peninsulas ReachFlow.All ReachFlow.Gates"
        " ReachFlow.Closures ReachRegroup ReachRegroup.Mass"
    ).split(),
    'ridges': [f'ReachFlow.Ridge{n}' for n in range(1, 9)],
    'free': (
        "ReachShorelines.First ReachShorelines.Second ReachShorelines.Third ReachShorelines.Fourth"
        " ReachShorelines.Fifth ReachShorelines.Sixth ReachShorelines.SecondPassA"
        " ReachShorelines.SecondPassB ReachShorelines.SecondPassC ReachShorelines.SecondPassD"
        " ReachShorelines.SecondPassE ReachShorelines.SecondPassF ReachShorelines.Crowds"
    ).split(),
    'passing': ['ReachShorelines.Columns','ReachShorelines.Files', 'ReachShorelines.Tanks','ReachShorelines.Flood'],
    'strategy': (
        "ReachMatches.Recruit ReachMatches ReachMatches.Veteran ReachMatches.Defence"
    ).split(),
    'challenge': (
        "ReachMatches.Positions ReachMatches.Swapped ReachMatches.Bays ReachMatches.Ridges ReachMatches.Replays"
    ).split(),
    'systems': (
        "ReachChecks.Geography ReachChecks.Deployment ReachEconomy.Mines ReachEconomy.Columns"
        " ReachEconomy.Reversals ReachEconomy.Fronts ReachEconomy.Openings ReachEconomy.Simultaneous"
        " ReachRally ReachCodes.Forces ReachCodes LinkChecks.Reach ReachWar ReachStrategies"
        " ReachWorksites ReachWorksites.Loading ReachCodes.Guide ReachGuide ReachLotsCheck ReachVectors ReachCost"
    ).split(),
    'play': (
        "ContactChecks BudgetChecks WestBankChecks.Verify ReadoutChecks CompanyChecks MapChecks"
        " EstuaryLesson FacingChecks EstuaryChecks.Controls RecordChecks.Verify"
        " ChordChecks.BothLayouts ModelChecks ReachControls ReachPlanChecks"
    ).split(),
    'classic': (
        "RouteChecks SquadChecks DispatchCost.Redirect GrandColumn.Forecast EstuaryChecks.Terrain"
        " EstuaryTrials.Geography BuildAreas SimulationChecks.Expanded SimulationChecks.Matrix"
        " EstuaryMatches RouteReplay EstuaryFlow.Shoals EstuaryFlow.Full GrandColumn"
        " DiagonalBerths.Verify Countermarch ThreeFronts Confluence EstuaryTrials.Columns"
        " EstuaryTrials.Ambush FocusColumn Muster FrontierTrials FrontierTrials.Mines"
        " FrontierTrials.Escorts Haulage.Full EstuaryStrategy.Full EstuaryStrategy.Large"
        " EstuaryStrategy.Inspect PowerChecks LinkChecks.Delta LinkChecks"
    ).split(),
}


TIDE = {
    'chart': (
        "TideSurvey TideCoverage TideBriefs TideCoasts TideCoasts.Beach TideChecks TideChecks.Dock TideChecks.Bridge"
    ).split(),
    'lots': [f"TideAllLots.Part{i:02d}" for i in range(1, 8)],
    'routes': (
        "TideRoutes TideRoutes.Banks TideCorridor TideDispatch TideDispatch.Redirect TideStalls.Long"
        " TideConvoys TideConvoys.Gathering TideConvoys.Oil TideJam"
    ).split(),
    'amphibious': (
        "TideTactics TideTactics.Convoy TideTactics.Wing TidePassages TidePassages.Coast"
        " TidePassages.Charter TidePassages.Voyage TidePassages.Fields TideMining TideMining.Home"
    ).split(),
    'combat': (
        "TideOil TideOil.Active TideOil.Opponent TideAction TideAction.Frontier TideAction.Armour"
        " TideAction.Assault TideAction.Siege TideMatches TideMatches.Recruit TideMatches.Veteran"
    ).split(),
    'strategy': ["TideBlockade", "TideBlockade.Inlets", "TideBlockade.Proof"],
    'network': ["TideLink", "TideLink.Oil"],
    'legacy': ["ReachCodes", "ReachChecks.Geography", "ReachChecks.Deployment"],
    'play': ["TideLesson", "TideOpening", "TideControls", "ReachControls", "RecordChecks.Verify"],
}


def cli(*args):
    command = ['unity', 'command', *args]
    result = subprocess.run(command, cwd=ROOT, stdout=subprocess.PIPE,
                            stderr=subprocess.STDOUT, text=True)
    text = result.stdout
    if result.returncode or re.search(r'(?mi)^error:|^failed: true|error CS\d+|\bException:|^\s*(?:result:\s*)?FAIL\b', text):
        raise RuntimeError(text[-1800:])
    return text


def run(entries, out):
    for method in entries:
        stem = method.partition('.')[0]
        entry = method if '.' in method else method+'.Run'
        print('  '+entry, flush=True)
        value = cli('script', 'run', '--file', f'AgentScripts/{stem}.cs',
                    '--entry', entry, '--timeout', '180')
        if 'result:' not in value or 'assemblyName:' not in value:
            raise RuntimeError(value[-1800:])
        out.write(value+'\n')
        out.flush()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--tide', action='store_true', help='Use the 0.5.0 naval checks')
    parser.add_argument('groups', nargs='*', help='Space-separated group names, or all')
    parser.add_argument('--run', action='store_true', help='Execute in the current open Unity project')
    parser.add_argument('--log', type=Path, help='Save to a new log file, never replace a previous run')
    opts = parser.parse_args()
    catalogue = TIDE if opts.tide else GROUPS
    keys = list(catalogue) if opts.groups in ([], ['all']) else opts.groups
    if not set(keys).issubset(catalogue) or len(keys)!=len(set(keys)):
        parser.error('Use each test group only once. Choices include '+', '.join(catalogue))
    for key in keys:
        for method in catalogue[key]:
            path = ROOT / 'AgentScripts' / (method.partition('.')[0]+'.cs')
            if not path.is_file():
                raise FileNotFoundError(path)
        print(key, len(catalogue[key]), '' if opts.run else ' '.join(catalogue[key]))
    if not opts.run:
        return
    if not opts.log:
        parser.error('Supply --log with a fresh filename')
    if 'systems' in keys and not (ROOT/'Logs/ReachBook/Openings.txt').is_file():
        parser.error('Run node AgentScripts/reach_check.cjs first for the offline import samples')
    opts.log.parent.mkdir(parents=True, exist_ok=True)
    with opts.log.open('x', encoding='utf-8') as out:
        for key in keys:
            if key=='play':
                cli('editor.playmode','start')
                try:
                    run(catalogue[key],out)
                finally:
                    cli('editor.playmode','stop')
            else:
                run(catalogue[key],out)
    print('Completed', opts.log)


if __name__=='__main__':
    try:
        main()
    except (RuntimeError,OSError) as problem:
        print(problem, file=sys.stderr)
        sys.exit(1)
