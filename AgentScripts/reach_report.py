"""Convert complete Unity Pipeline runs into portable, checked QA tables.

Run from the project root on the UTF-8 logs. Include all entries listed in
docs/Reach/验证.md. Only the named metrics are written, never machine paths.
"""
import argparse
import csv
from pathlib import Path
import re


def check(ok, label):
    if not ok:
        raise ValueError(label)


def parse(source):
    check(not re.search(r'\b(FAIL|ERROR|Exception)\b|error CS[0-9]', source), 'Log contains a failed test')
    tables = {}

    def table(name, label, fields, length, first=None):
        rows = []
        for row in re.findall(r'^(?:result:)?\s*' + label + r' ([^\n]+)', source, re.M):
            record = {}
            if first:
                value, row = row.split(' ', 1)
                record[first] = value
            for k, v in re.findall(r'(\w+)=(\([^)]+\)|[A-Za-z0-9.>,/-]+)', row):
                record[k] = v.strip('()').replace(' ', '')
            check(list(record) == fields.split(), name + ' invalid fields ' + str(record))
            rows.append(record)
        check(len(rows) == length, f'{name}: got {len(rows)} instead of {length}')
        tables[name] = rows
        return rows

    lots = table('Landings','LOTS','start count mobile exact separation widest opening isolated blocked collision wrong trucks failed bad',17)
    next_site = 0
    for row in lots:
        count = int(row['count'])
        check(int(row['start'])==next_site and count>0 and int(row['mobile'])==count*162 and int(row['trucks'])==count*2,
              'Missing deployment or units')
        check(float(row['separation'])>=76 and all(row[k]=='0' for k in
              ('isolated','blocked','collision','wrong','failed','bad')), 'Invalid opening at '+row['start'])
        next_site += count
    check(next_site==17007,'Incomplete coverage of approved sites')
    check('10 locked-home cases' in source,'Missing boundary checks for fixed home')
    check('690417 live placement previews' in source,'Placement masks not checked')
    check('8704 round trips' in source and '480 asymmetric and matched plans' in source
          and '108 offline guide codes imported' in source, 'Opening code coverage')
    check('OPEN errors=0' in source and 'MULTI errors=0' in source and
          not re.search(r'(?:[Ff]ailures|errors)=[1-9]',source), 'Missing economic coverage')
    check('2400 matching ticks' in source and 'two hand-picked bases' in source, 'Missing local two-player check')
    check('12 worksites cleared' in source and '6 hidden plans unaffected' in source,'Missing site reservation check')
    vectors = table('Search', 'PATH', 'model requests queue mean peak visits cost delta longer shorter length detours gates trace',4,'model')
    old, tentative, current, warm = vectors
    check([r['model'] for r in vectors]==['regular','unadjusted','release','warm']
          and old['visits']==warm['visits'] and old['trace']==warm['trace']
          and int(current['requests'])>100 and int(current['visits'])<int(old['visits'])
          and float(current['length'])<=2 and float(current['delta'])<=2,
          'Wide company routing regression')
    check('NAV w125 count=1360' in source and not re.search(r'NAV .* blocked=[1-9]', source),
          'Path clearance regression')
    haul = table('Haulage', 'HAUL', 'yard code kind lane metres exit arrived return trips other income',327)
    variants = [('Armour','1'), ('Industry','1'), ('Industry','2')]
    sites = {r['yard'] for r in haul}
    check(len(sites)==109 and {(r['yard'],r['kind'],r['lane']) for r in haul} ==
          {(site,kind,lane) for site in sites for kind,lane in variants}, 'Missing haulage run')
    check(all(r['arrived']=='True' and int(r['trips'])>=3 and int(r['income'])>=1020 and
              0 < float(r['return']) <= 90 and 0 < float(r['exit']) <= 90 and
              (r['kind']=='Armour' or int(r['other'])>=2)
              for r in haul), 'Incomplete haulage or hand-off')
    check('65s west inlet' in source and source.count('after resuming.')>=2,
          'Missing west inlet return test')
    routes = table('Movement', 'RTE', 'pair n shape gate hit closed sec p50 p90 pending wrong invalid overlap '
                   'stalled longest cmd missBank deposit flow', 47, 'pair')
    troops = sum(int(r['n'].split('/')[0]) for r in routes)
    check(troops == 4288, 'Missing movement cases')
    check(len({tuple(r[k] for k in ('pair','n','shape','gate','closed','deposit')) for r in routes}) == 47,
          'Duplicate movement case')
    check(all(r[key] == '0' for r in routes for key in ('pending','wrong','invalid','overlap','missBank')),
          'Movement regression')
    forced = [r for r in routes if int(r['gate']) and r['closed'] == 'False']
    check(sorted(int(r['gate']) for r in forced) == list(range(1,11)) and
          all(r['hit'] == '40' for r in forced), 'Crossing assignments')
    check(sum(r['closed'] == 'True' for r in routes) == 3, 'Missing obstructions')
    ridges = table('Ridges','RIDGE','pair n shape gate hit closed sec p50 p90 pending wrong invalid overlap '
                   'stalled longest cmd missBank deposit flow',144,'pair')
    check({(int(r['pair'].split('>')[0]),int(r['deposit'])) for r in ridges} ==
          {(start,vein) for start in range(1,9) for vein in range(2,20)}, 'Missing landing/vein combination')
    check(all(r['n'].split('/')[0]=='143' and float(r['sec'])<360 and all(
              r[k]=='0' for k in ('pending','wrong','invalid','overlap','missBank')) for r in ridges),
          'Full army failed to reach a peninsula')
    for r in routes + ridges:
        r['n'], r['batch'] = r['n'].split('/')
        counts = r.pop('flow').split('/')
        check(len(counts)==10, 'Flow columns')
        r.update({f'cross{i+1:02}': x for i,x in enumerate(counts)})
    groups = table('Regroup','GATHER','start to n redirect step interrupted took overlap duplicate invalid pending wrong far',24)
    check(all(int(r[k])==0 for r in groups for k in ('overlap','duplicate','invalid')),
          'Regroup overlap, blocked cell or duplicate slot')
    complete = [r for r in groups if r['interrupted']=='False']
    check(len(complete)==16 and sum(r['step']=='2' for r in complete)==8 and
          all(r['pending']=='0' and r['wrong']=='0' for r in complete), 'Incomplete regroup')
    shore_fields = ('seed opening style n batch sec pending wrong invalid overlap duplicate '
                    'reserved far remote settled samples contacts peak longest depth '
                    'ticks affected pairs together consecutive maximum')
    marches = table('Shorelines', 'SHORE', shore_fields, 192)
    check(sorted(int(r['seed']) for r in marches)==list(range(192)), 'Independent seed coverage')
    check(all(r[key]=='0' for key in ('wrong','invalid','overlap','duplicate','pending','remote','settled') for r in marches),
          'Random movement regression')
    check(sum(int(r['n']) for r in marches)==14624, 'Missing independent movements')
    crowds = table('Crowds', 'PRESS', shore_fields, 16)
    check({int(r['seed']) for r in crowds}=={221+29*i for i in range(16)}, 'Missing contact probe')
    for row in marches + crowds:
        check(all(row[k]=='0' for k in ('wrong','invalid','overlap','duplicate','pending','remote','settled')),
              'Incomplete march '+row['seed'])
        steps = int(row['ticks'])
        check(steps == round(30*(float(row['sec'])+6)) and int(row['samples'])==steps//30,
              'Incomplete simulation sampling')
        check(0 <= int(row['consecutive']) <= int(row['affected']) <= min(steps,int(row['pairs']))
              and int(row['contacts'])<=int(row['pairs']) and float(row['depth'])<=float(row['maximum'])
              and int(row['peak'])<=int(row['together']), 'Invalid pressure counters')
    for title, marker, batches, expected in (
            ('Passing','MEET',(10,40),'80'),
            ('Armour','STEEL',(40,),'80'),
            ('Traffic','FULLGATE',(10,),'140')):
        meetings = table(title,marker,'gate batch n a b stage cross setup failed invalid hit early late firstClear lastClear cleared together '
                         'peak longest ticks affected pairs consecutive maximum settled',10*len(batches))
        check({(int(r['gate']), int(r['batch'])) for r in meetings} ==
              {(gate,batch) for gate in range(1,11) for batch in batches}, 'Missing opposing columns for '+title)
        for r in meetings:
            check(r['n']==r['hit']==r['cleared']==expected and all(r[k]=='0' for k in ('setup','failed','invalid','settled')),
                  'Crossing or deployment failure in '+title+' at '+r['gate'])
            check(0<int(r['early'])<=int(r['late'])<=int(r['lastClear'])<int(r['ticks']) and
                  int(r['early'])<=int(r['firstClear'])<=int(r['lastClear']) and 1<=int(r['peak'])<=int(r['n']) and
                  abs(int(r['ticks'])-(float(r['cross'])+6)*30)<1.51 and
                  0<=int(r['consecutive'])<=int(r['affected'])<=min(int(r['ticks']),int(r['pairs'])),
                  'Invalid timing or pressure data in '+title+' at '+r['gate'])
    tactics = table('Tactics','TACTIC','code rule level base a b c guns trucks',32)
    check(len({r['code'] for r in tactics})==32,'Duplicate choice of opponent')
    for group, key in ((marches+crowds,'opening'),(tactics,'code'),(lots,'opening')):
        check(all(re.fullmatch(r'R41/-?\d+,-?\d+/-?\d+,-?\d+/\d{4}',r[key]) for r in group),
              'Incomplete landing code')
    starts = table('Economy','START','mode pairs income low high mines workers',3,'mode')
    check({r['mode'] for r in starts}=={'Frontier','Control','Assault'} and
          all(int(r['pairs'])==80 and int(r['low'])>0 and int(r['mines'])==80 for r in starts),
          'Missing opening economics')
    mines = table('Deposits','MINE','start crew deposit rich build first receipts staffed valid',36)
    for size in ('6','40'):
        subset = [r for r in mines if r['crew']==size]
        check(sorted(int(r['deposit']) for r in subset) == list(range(3,21)), 'Deposit coverage '+size)
        check(all(r['valid']=='True' and int(r['receipts'])>0 and float(r['first'])>=float(r['build'])
                  for r in subset), 'Deposit revenue')
    sites = table('Fronts','SITE','pair start post built foundry extent lancer time funds',8,'pair')
    check(all(0 < float(r['built']) < float(r['time']) for r in sites), 'Forward factory')
    multi = table('Expansions',r'MULTI(?= opening=)','opening sites paying earned forces',8)
    check(all(int(r['paying'])==10 and int(r['sites'])==11 for r in multi), 'Ten simultaneous mines')
    ai = table('Opponent','AI','mode spawn force level time result first waves max sites posts claims '
               'mines nearest attacks kills losses bank',24)
    check(all(r['result'].startswith('Defeat.') for r in ai), 'Idle-opponent match did not finish')
    matches = table('Matches','MATCH','opening rule level expansion time result orders first peak '
                    'sites mines kills losses blocked towers',48,'opening')
    check(len({m['opening'] for m in matches})==48, 'Repeated opening')
    check(all(m['result'].startswith(('Victory.','Defeat.')) and m['blocked']=='0'
              and int(m['orders'])>0 for m in matches), 'Unresolved scripted match or invalid position')
    defence = table('Defence','GUARD','opening rule level expansion time result orders first peak '
                    'sites mines kills losses blocked towers',12,'opening')
    check({m['opening'] for m in defence} == {m['opening'] for m in matches if m['rule']=='Siege'},
          'Mismatched defence trials')
    check(all(m['result'].startswith(('Victory.','Defeat.')) and m['blocked']=='0' and
              m['rule']=='Siege' and int(m['orders'])>0 for m in defence), 'Invalid defence trial')
    pairs = []
    for name, label in (('Mirror','MIRROR'), ('Reversed','HOLDOUT')):
        records = table(name,label,'opening rule level expansion time result orders first peak sites mines kills losses '
                        'blocked towers mean foot tanks arty bank idle home towersIdle low plants',16,'opening')
        index = {r['opening']:r['expansion'] for r in records}
        check(len(index)==16, 'Duplicate starting positions in '+name)
        for r in records:
            prefix,home,away,code = r['opening'].split('/')
            swapped = '/'.join((prefix,away,home,code))
            check(prefix=='R41' and re.fullmatch('23[2-6][1-4]',code) and
                  (label!='MIRROR' or code=='2343') and index.get(swapped)==r['expansion'],
                  'Missing reverse of '+r['opening'])
            check(r['rule']=='Control' and r['level']=='Veteran' and r['blocked']=='0' and
                  r['result'].startswith(('Victory.','Defeat.')) and int(r['orders'])>0,
                  'Invalid paired contest '+r['opening'])
            for key in 'towers mean foot tanks arty bank idle home towersIdle low plants'.split():
                a,b=r[key].split('/')
                check(min(float(a),float(b))>=0, 'Invalid sample of '+key)
        print(name,'computer wins',sum(r['result'].startswith('Defeat.') for r in records))
        pairs.extend(records)
    check(len({r['opening'].rsplit('/',1)[0] for r in pairs})==32,'Repeated pair across test sets')
    recon = table('Replays','REBUILD','opening ticks orders signature result kills losses',4,'opening')
    check(len({r['opening'] for r in recon})==4 and
          all(int(r['ticks'])>0 and int(r['orders'])>0 and r['result'].startswith(('Victory.','Defeat.')) for r in recon),
          'Missing deterministic control game')
    for m in matches + defence + pairs:
        m['scoreA'], m['scoreB'] = m.pop('towers').split('/')
    print('Movers', troops, 'longest wait',max(int(r['longest']) for r in routes),
          'active wins',sum(m['result'].startswith('Victory.') for m in matches),
          'active defeats',sum(m['result'].startswith('Defeat.') for m in matches))
    return tables


if __name__ == '__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('logs',type=Path,nargs='+')
    parser.add_argument('--out',type=Path,default=Path('docs/Reach'))
    options=parser.parse_args()
    checked=parse('\n'.join(p.read_text(encoding='utf-8') for p in options.logs))
    options.out.mkdir(exist_ok=True, parents=True)
    for name, data in checked.items():
        with (options.out/(name+'.csv')).open('w',newline='',encoding='utf-8') as file:
            writer=csv.DictWriter(file,fieldnames=list(data[0]),lineterminator='\n')
            writer.writeheader()
            writer.writerows(data)
        print(name,len(data))
